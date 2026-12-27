import { DatePipe } from '@angular/common';
import { Component, computed, signal, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import {
  getJobResource,
  getJobsResource,
  GetJobsParams,
  getOptionsResource,
  getVersionResource,
  JobDetail,
  JobListItem,
} from './api/api';
import { JobFilters } from './job-filters';
import { JobReview, NewReview } from './job-review';
import { JobsFilter } from './jobs';

@Component({
  selector: 'app-root',
  imports: [DatePipe, JobFilters, JobReview, MatButtonModule, MatToolbarModule],
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly filter = signal<JobsFilter>({
    title: '',
    verdict: [],
    titleType: [],
    workplaceType: [],
    reviewStatus: [],
    fetchedFrom: '',
    fetchedTo: '',
  });

  protected readonly selectedId = signal<number | undefined>(undefined);

  // ISO dates compare correctly as text.
  protected readonly wrongDateRange = computed(() => {
    const { fetchedFrom, fetchedTo } = this.filter();

    return fetchedFrom !== '' && fetchedTo !== '' && fetchedFrom > fetchedTo;
  });

  // Undefined sends no request: the API rejects a wrong date range.
  private readonly jobsParams = computed<GetJobsParams | undefined>(() => {
    if (this.wrongDateRange()) return undefined;

    const usedFilters = Object.entries(this.filter()).filter(([, value]) => value.length > 0);

    return Object.fromEntries(usedFilters);
  });

  protected readonly jobs = getJobsResource(this.jobsParams);

  // No request is sent while no job is selected.
  protected readonly job = getJobResource(this.selectedId);

  protected readonly options = getOptionsResource();

  protected readonly version = getVersionResource();

  protected readonly choices = computed(() =>
    this.options.hasValue() ? this.options.value() : undefined,
  );

  private readonly review = viewChild(JobReview);

  /** Opens a job, unless the review of the current one is not saved and the user goes back to it. */
  protected async selectJob(id: number): Promise<void> {
    const review = this.review();

    if (id === this.selectedId()) return;
    if (review?.hasUnsavedChanges() && !(await review.confirmLeaving())) return;

    this.selectedId.set(id);
  }

  /** Shows a saved review without reloading, so a job that no longer matches the filters stays in the list. */
  protected showReview(job: JobDetail, { status, reason, note }: NewReview): void {
    const keptReason = status === 'skipped' ? job.reviewReason : null;

    this.job.set({
      ...job,
      reviewStatus: status,
      reviewReason: reason ?? keptReason,
      reviewNote: note,
    });

    // The list may be loading or have failed after a filter was changed.
    if (!this.jobs.hasValue()) return;

    this.jobs.update((page) => ({
      ...page,
      items: page.items.map((item) =>
        item.id === job.id ? { ...item, reviewStatus: status } : item,
      ),
    }));
  }

  protected evaluationLabel(job: JobListItem): string {
    if (job.evaluationStatus === null) return 'not evaluated';
    if (job.evaluationStatus === 'failed') return 'evaluation failed';

    return `${job.verdict ?? 'no verdict'} ${job.evaluationScore ?? ''}`.trim();
  }
}
