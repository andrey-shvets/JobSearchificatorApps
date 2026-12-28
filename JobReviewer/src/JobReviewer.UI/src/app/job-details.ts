import { DatePipe } from '@angular/common';
import {
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  linkedSignal,
  viewChild,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { Title } from '@angular/platform-browser';
import { getJobResource, JobDetail } from './api/api';
import { jobIdOf, jobLink } from './job-link';
import { JobReview, ReviewChanges } from './job-review';
import { evaluationLabel } from './jobs';
import { JobsStore } from './jobs-store';
import { TitleType } from './title-type';

export const APP_TITLE = 'Job Reviewer';

const COPIED_MESSAGE_MS = 2000;

/** The details of the job in the address, `/jobs/{id}-{title}`. */
@Component({
  selector: 'app-job-details',
  imports: [DatePipe, JobReview, MatButtonModule, TitleType],
  styleUrl: './job-details.css',
  templateUrl: './job-details.html',
})
export class JobDetails {
  /** The last part of the address, `{id}-{title}`; it may be any text. */
  readonly idAndTitle = input.required<string>();

  protected readonly store = inject(JobsStore);

  protected readonly evaluationLabel = evaluationLabel;

  private readonly jobId = computed(() => jobIdOf(`/jobs/${this.idAndTitle()}`));

  /** What the address asks for: the ID, or the whole text when it has none. */
  protected readonly requestedId = computed(() => this.jobId() ?? this.idAndTitle());

  // No request is sent for an address without an ID.
  protected readonly job = getJobResource(this.jobId);

  protected readonly notFound = computed(
    () => this.jobId() === undefined || (!!this.job.error() && this.job.statusCode() === 404),
  );

  /** Whether the link of this job was copied a moment ago. */
  protected readonly linkCopied = linkedSignal({ source: this.jobId, computation: () => false });

  private copiedMessageEnd?: ReturnType<typeof setTimeout>;

  private readonly review = viewChild(JobReview);

  private readonly titleType = viewChild(TitleType);

  constructor() {
    const browserTab = inject(Title);
    effect(() =>
      browserTab.setTitle(
        this.job.hasValue() ? `${this.job.value().title} - ${APP_TITLE}` : APP_TITLE,
      ),
    );
    inject(DestroyRef).onDestroy(() => clearTimeout(this.copiedMessageEnd));
  }

  /** Whether another page can be opened: waits for a running save, and asks the user when the review is not saved. */
  async canLeave(nextJobId: number | undefined): Promise<boolean> {
    // The same job with another title part in the address.
    if (nextJobId !== undefined && nextJobId === this.jobId()) return true;

    const isTitleTypeSaved = (await this.titleType()?.canLeave()) ?? true;

    if (!isTitleTypeSaved) return false;

    const review = this.review();

    return !review?.hasUnsavedChanges() || review.confirmLeaving();
  }

  protected async copyLink(job: JobDetail): Promise<void> {
    // Not the address bar: after Back it changes before a running save ends and the page follows.
    await navigator.clipboard.writeText(location.origin + jobLink(job));

    // Another job may have been opened in the meantime.
    if (job.id !== this.jobId()) return;

    clearTimeout(this.copiedMessageEnd);
    this.linkCopied.set(true);
    this.copiedMessageEnd = setTimeout(() => this.linkCopied.set(false), COPIED_MESSAGE_MS);
  }

  /** Shows a saved review without reloading. */
  protected showReview(id: number, { choice, note }: ReviewChanges): void {
    this.job.update(
      (job) =>
        job && {
          ...job,
          review: {
            ...job.review,
            status: choice?.status ?? job.review.status,
            reason: choice ? choice.reason : job.review.reason,
            note: note ?? job.review.note,
          },
        },
    );

    if (choice) this.store.updateJob(id, { reviewStatus: choice.status });
  }

  /** Shows a saved title type without reloading. */
  protected showTitleType(id: number, titleType: string): void {
    this.job.update((job) => job && { ...job, metadata: { ...job.metadata, titleType } });
    this.store.updateJob(id, { titleType });
    this.store.addTitleType(titleType);
  }
}
