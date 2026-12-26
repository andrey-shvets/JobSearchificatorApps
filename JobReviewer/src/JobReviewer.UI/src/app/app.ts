import { DatePipe } from '@angular/common';
import { Component, computed, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import { getJobResource, getJobsResource, GetJobsParams, JobListItem } from './api/api';
import { JobFilters } from './job-filters';
import { JobsFilter } from './jobs';

@Component({
  selector: 'app-root',
  imports: [DatePipe, JobFilters, MatButtonModule, MatToolbarModule],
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

  protected evaluationLabel(job: JobListItem): string {
    if (job.evaluationStatus === null) return 'not evaluated';
    if (job.evaluationStatus === 'failed') return 'evaluation failed';

    return `${job.verdict ?? 'no verdict'} ${job.evaluationScore ?? ''}`.trim();
  }
}
