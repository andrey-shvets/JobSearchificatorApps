import type { GetJobsParams } from './api/api';

/** The filters of the job list as the form holds them. An empty value does not restrict the list. */
export type JobsFilter = Required<Omit<GetJobsParams, 'page' | 'pageSize'>>;
