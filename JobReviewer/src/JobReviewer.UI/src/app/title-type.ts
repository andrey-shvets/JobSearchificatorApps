import { Component, computed, inject, input, output, signal } from '@angular/core';
import { MatMenuModule } from '@angular/material/menu';
import { firstValueFrom } from 'rxjs';
import { JobDetail, JobReviewerApiV1Service } from './api/api';

/** The title type of a job: a button with a menu. A choice is saved at once. */
@Component({
  selector: 'app-title-type',
  imports: [MatMenuModule],
  styleUrl: './title-type.css',
  templateUrl: './title-type.html',
  host: { '(window:beforeunload)': 'warnBeforeUnload($event)' },
})
export class TitleType {
  private readonly api = inject(JobReviewerApiV1Service);

  readonly job = input.required<JobDetail>();

  /** The configured title types; undefined until they are loaded. */
  readonly choices = input<string[]>();

  readonly saved = output<string>();

  /** Whether the last save failed. */
  readonly failed = signal(false);

  /** The chosen value while it is being saved. */
  private readonly newValue = signal<string | undefined>(undefined);

  protected readonly value = computed(() => this.newValue() ?? this.job().metadata.titleType);

  protected readonly saving = computed(() => this.newValue() !== undefined);

  /** The running or last save: whether it succeeded. */
  private lastSave = Promise.resolve(true);

  /** Waits for a running save; false when it fails, so that the user sees the message. */
  async canLeave(): Promise<boolean> {
    return !this.saving() || this.lastSave;
  }

  protected choose(titleType: string): void {
    if (titleType !== this.job().metadata.titleType) this.lastSave = this.save(titleType);
  }

  protected warnBeforeUnload(event: BeforeUnloadEvent): void {
    if (this.saving()) event.preventDefault();
  }

  private async save(titleType: string): Promise<boolean> {
    this.newValue.set(titleType);
    this.failed.set(false);

    try {
      await firstValueFrom(this.api.updateTitleType(this.job().id, { titleType }));
      this.saved.emit(titleType);

      return true;
    } catch {
      this.failed.set(true);

      return false;
    } finally {
      this.newValue.set(undefined);
    }
  }
}
