import { computed, Injectable, signal } from '@angular/core';
import { getJobsResource, GetJobsParams, getOptionsResource, JobListItem } from './api/api';
import { JobsFilter } from './jobs';

/** The job list, its filters and the choices, shared by the list and the job details. */
@Injectable({ providedIn: 'root' })
export class JobsStore {
  readonly filter = signal<JobsFilter>({
    title: '',
    verdict: [],
    titleType: [],
    workplaceType: [],
    reviewStatus: [],
    fetchedFrom: '',
    fetchedTo: '',
  });

  // ISO dates compare correctly as text.
  readonly wrongDateRange = computed(() => {
    const { fetchedFrom, fetchedTo } = this.filter();

    return fetchedFrom !== '' && fetchedTo !== '' && fetchedFrom > fetchedTo;
  });

  // Undefined sends no request: the API rejects a wrong date range.
  private readonly jobsParams = computed<GetJobsParams | undefined>(() => {
    if (this.wrongDateRange()) return undefined;

    const usedFilters = Object.entries(this.filter()).filter(([, value]) => value.length > 0);

    return Object.fromEntries(usedFilters);
  });

  readonly jobs = getJobsResource(this.jobsParams);

  readonly options = getOptionsResource();

  readonly choices = computed(() => (this.options.hasValue() ? this.options.value() : undefined));

  /** Offers a configured title type in the filter. Values that no job has any more stay, because they may be selected. */
  addTitleType(titleType: string): void {
    this.options.update((options) => {
      if (!options || options.titleTypes.includes(titleType)) return options;

      const { titleTypes, titleTypeChoices } = options;
      const configured = titleTypeChoices.filter(
        (choice) => choice === titleType || titleTypes.includes(choice),
      );
      const others = titleTypes.filter((value) => !titleTypeChoices.includes(value));

      return { ...options, titleTypes: [...configured, ...others] };
    });
  }

  /** Shows new values on a job's card without reloading, so a job that no longer matches the filters stays in the list. */
  updateJob(id: number, values: Partial<JobListItem>): void {
    // The list may be loading or have failed after a filter was changed.
    if (!this.jobs.hasValue()) return;

    this.jobs.update((page) => ({
      ...page,
      items: page.items.map((item) => (item.id === id ? { ...item, ...values } : item)),
    }));
  }
}
