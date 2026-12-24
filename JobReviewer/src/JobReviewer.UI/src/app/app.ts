import { DatePipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import { JobFilters } from './job-filters';
import { JobDetail, JobList, JobListItem, JobsFilter } from './jobs';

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

  // No request is sent for a wrong date range: the API rejects it.
  protected readonly jobs = httpResource<JobList>(() => {
    if (this.wrongDateRange()) return undefined;

    const usedFilters = Object.entries(this.filter()).filter(([, value]) => value.length > 0);

    return { url: '/api/jobs', params: Object.fromEntries(usedFilters) };
  });

  // No request is sent while the URL is undefined.
  protected readonly job = httpResource<JobDetail>(() => {
    const id = this.selectedId();

    return id === undefined ? undefined : `/api/jobs/${id}`;
  });

  protected evaluationLabel(job: JobListItem): string {
    if (job.evaluationStatus === null) return 'not evaluated';
    if (job.evaluationStatus === 'failed') return 'evaluation failed';

    return `${job.verdict ?? 'no verdict'} ${job.evaluationScore ?? ''}`.trim();
  }
}
