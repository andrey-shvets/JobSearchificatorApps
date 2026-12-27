import type { GetJobsParams, JobListItem } from './api/api';

/** The filters of the job list as the form holds them. An empty value does not restrict the list. */
export type JobsFilter = Required<Omit<GetJobsParams, 'page' | 'pageSize'>>;

export function evaluationLabel(job: JobListItem): string {
  if (job.evaluationStatus === null) return 'not evaluated';
  if (job.evaluationStatus === 'failed') return 'evaluation failed';

  return `${job.verdict ?? 'no verdict'} ${job.evaluationScore ?? ''}`.trim();
}
