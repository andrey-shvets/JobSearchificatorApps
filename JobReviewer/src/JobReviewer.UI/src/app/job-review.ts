import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  input,
  linkedSignal,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { MatButtonAppearance, MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { firstValueFrom } from 'rxjs';
import { JobDetail, JobReviewerApiV1Service, ReviewStatus, UpdateReviewRequest } from './api/api';
import { UnsavedReview, UnsavedReviewAnswer } from './unsaved-review';

type Choice = { status: ReviewStatus; reason: string | null };

/** What the user changed in a review: the choice, the note, or both. */
export type ReviewChanges = { choice?: Choice; note?: string };

/** The review of a job: a status or a skip reason, and a note. Nothing is sent before Save. */
@Component({
  selector: 'app-job-review',
  imports: [MatButtonModule, MatFormFieldModule, MatInputModule],
  styleUrl: './job-review.css',
  templateUrl: './job-review.html',
  host: { '(window:beforeunload)': 'warnBeforeUnload($event)' },
})
export class JobReview {
  private readonly api = inject(JobReviewerApiV1Service);

  private readonly dialog = inject(MatDialog);

  readonly job = input.required<JobDetail>();

  /** The configured reasons; undefined until they are loaded. */
  readonly skipReasons = input<string[]>();

  readonly skipReasonsFailed = input(false);

  readonly saved = output<ReviewChanges>();

  protected readonly statuses: { status: ReviewStatus; label: string }[] = [
    { status: 'applied', label: 'Applied' },
    { status: 'shortlisted', label: 'Shortlisted' },
  ];

  // Compared by value: a new title type also updates the job, and must not reset unsaved changes.
  private readonly savedNote = computed(() => this.job().reviewNote ?? '');

  private readonly savedChoice = computed<Choice>(
    () => ({ status: this.job().reviewStatus, reason: this.job().reviewReason }),
    { equal: (a, b) => a.status === b.status && a.reason === b.reason },
  );

  /** The text in the field; it starts with the saved note. */
  protected readonly note = linkedSignal(() => this.savedNote());

  /** A choice that differs from the saved one; undefined when there is none. */
  protected readonly newChoice = linkedSignal<Choice, Choice | undefined>({
    source: this.savedChoice,
    computation: () => undefined,
  });

  protected readonly saving = signal(false);

  protected readonly failed = signal(false);

  /** The saved review as text; undefined for a new job. */
  protected readonly savedReview = computed(() => {
    const { reviewStatus, reviewReason } = this.job();

    if (reviewStatus === 'skipped') return `Skip: ${reviewReason}`;

    return this.statuses.find((item) => item.status === reviewStatus)?.label;
  });

  /** The saved reason when it is no longer configured; unknown until the reasons are loaded. */
  protected readonly unavailableReason = computed(() => {
    const reason = this.job().reviewReason;
    const skipReasons = this.skipReasons();

    return reason !== null && skipReasons && !skipReasons.includes(reason) ? reason : undefined;
  });

  /** The note without the spaces around it when it differs from the saved one; undefined otherwise. */
  private readonly newNote = computed(() => {
    const note = this.note().trim();

    return note === this.savedNote().trim() ? undefined : note;
  });

  private readonly changed = computed(
    () => this.newChoice() !== undefined || this.newNote() !== undefined,
  );

  protected readonly canSave = computed(
    () =>
      this.changed() &&
      !this.saving() &&
      (this.newChoice() !== undefined || this.unavailableReason() === undefined),
  );

  private readonly noteField = viewChild.required<ElementRef<HTMLTextAreaElement>>('noteInput');

  constructor() {
    // Once per opened job, so a size set by hand is kept.
    afterNextRender(() => this.fitNoteField());
  }

  /** The running or last save: whether it succeeded. */
  private lastSave = Promise.resolve(true);

  /** Whether opening another job now would lose something. */
  hasUnsavedChanges(): boolean {
    return this.changed() || this.saving();
  }

  /** The open window for unsaved changes. */
  private openQuestion?: Promise<boolean>;

  /** Asks what to do with unsaved changes; true when another job can be opened. */
  async confirmLeaving(): Promise<boolean> {
    if (this.saving()) return this.lastSave;

    // A double click asks twice.
    this.openQuestion ??= this.askToLeave().finally(() => (this.openQuestion = undefined));

    return this.openQuestion;
  }

  private async askToLeave(): Promise<boolean> {
    const window = this.dialog.open<UnsavedReview, { canSave: boolean }, UnsavedReviewAnswer>(
      UnsavedReview,
      // Only the buttons close it: the second click of a double click lands outside the window.
      { data: { canSave: this.canSave() }, disableClose: true },
    );
    const answer = await firstValueFrom(window.afterClosed());

    if (answer === 'save') return this.save();

    return answer === 'discard';
  }

  protected choose(status: ReviewStatus, reason: string | null = null): void {
    const isSaved = this.isSaved(status, reason);
    this.newChoice.set(isSaved ? undefined : { status, reason });
  }

  protected isChosen(status: ReviewStatus, reason: string | null = null): boolean {
    const choice = this.newChoice();

    return choice
      ? choice.status === status && choice.reason === reason
      : this.isSaved(status, reason);
  }

  /** Whether this is the saved choice while a different one is chosen. */
  protected isPrevious(status: ReviewStatus, reason: string | null = null): boolean {
    return this.newChoice() !== undefined && this.isSaved(status, reason);
  }

  protected appearance(status: ReviewStatus, reason: string | null = null): MatButtonAppearance {
    if (this.isChosen(status, reason)) return 'filled';
    if (this.isPrevious(status, reason)) return 'tonal';

    return 'outlined';
  }

  protected save(): Promise<boolean> {
    this.lastSave = this.sendReview();

    return this.lastSave;
  }

  protected warnBeforeUnload(event: BeforeUnloadEvent): void {
    if (this.hasUnsavedChanges()) event.preventDefault();
  }

  /** Makes the field as tall as its text plus one line; the CSS limits the height. */
  private fitNoteField(): void {
    const field = this.noteField().nativeElement;
    field.style.height = '0';
    field.style.height = `calc(${field.scrollHeight}px + 1lh)`;
  }

  private isSaved(status: ReviewStatus, reason: string | null): boolean {
    return this.job().reviewStatus === status && this.job().reviewReason === reason;
  }

  private async sendReview(): Promise<boolean> {
    const changes: ReviewChanges = { choice: this.newChoice(), note: this.newNote() };
    // The API keeps everything left out, so a page with old data does not overwrite newer values.
    const request: UpdateReviewRequest = { ...changes.choice, note: changes.note };
    this.saving.set(true);
    this.failed.set(false);

    try {
      await firstValueFrom(this.api.updateReview(this.job().id, request));
    } catch {
      this.failed.set(true);

      return false;
    } finally {
      this.saving.set(false);
    }

    this.saved.emit(changes);

    return true;
  }
}
