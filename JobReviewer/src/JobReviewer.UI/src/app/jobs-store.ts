import { Location } from '@angular/common';
import { computed, effect, inject, Injectable, linkedSignal, untracked } from '@angular/core';
import { Navigation, Router } from '@angular/router';
import { getJobsResource, GetJobsParams, getOptionsResource, JobListItem } from './api/api';
import { areSameQueries, JobsQuery, paramsOf, queryOf } from './jobs-query';

/** The job list, its filters and order, and the choices, shared by the list and the job details. */
@Injectable({ providedIn: 'root' })
export class JobsStore {
  private readonly router = inject(Router);

  private readonly location = inject(Location);

  /**
   * The filters and the order. They are read from the address when the page opens and after Back and Forward.
   * Opening a job keeps them, so a change made while the job was waiting to open is not lost.
   */
  readonly query = linkedSignal<Navigation | null, JobsQuery>({
    source: this.router.lastSuccessfulNavigation,
    computation: (navigation, previous) => {
      if (previous && navigation?.trigger !== 'popstate') return previous.value;

      const address = navigation?.finalUrl ?? this.router.parseUrl(this.location.path());

      return queryOf(address.queryParamMap);
    },
    equal: areSameQueries,
  });

  /** The parameters of the query, for links and for the API. */
  readonly params = computed(() => paramsOf(this.query()));

  // ISO dates compare correctly as text.
  readonly wrongDateRange = computed(() => {
    const { fetchedFrom, fetchedTo } = this.query();

    return fetchedFrom !== '' && fetchedTo !== '' && fetchedFrom > fetchedTo;
  });

  // Undefined sends no request: the API rejects a wrong date range.
  private readonly jobsParams = computed<GetJobsParams | undefined>(() =>
    this.wrongDateRange() ? undefined : this.params(),
  );

  readonly jobs = getJobsResource(this.jobsParams);

  readonly options = getOptionsResource();

  readonly choices = computed(() => (this.options.hasValue() ? this.options.value() : undefined));

  constructor() {
    effect(() => {
      const queryParams = this.params();
      const isNavigating = this.router.currentNavigation() !== null;
      const isPageOpen = this.router.lastSuccessfulNavigation() !== null;

      // A new navigation would cancel the running one; the address follows when that has ended.
      if (isPageOpen && !isNavigating) untracked(() => this.showInAddress(queryParams));
    });
  }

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

  /** Shows new values on a job's card without reloading, so the job keeps its place even if it no longer matches the filters or the order. */
  updateJob(id: number, values: Partial<JobListItem>): void {
    // The list may be loading or have failed after a filter was changed.
    if (!this.jobs.hasValue()) return;

    this.jobs.update((page) => ({
      ...page,
      items: page.items.map((item) => (item.id === id ? { ...item, ...values } : item)),
    }));
  }

  /** Changes the current step of the browser history, so Back still opens the previous job. */
  private showInAddress(queryParams: GetJobsParams): void {
    const address = this.router.createUrlTree([], { queryParams, preserveFragment: true });

    if (address.toString() === this.router.url) return;

    void this.router.navigateByUrl(address, { replaceUrl: true });
  }
}
