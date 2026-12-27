import type { JobListItem } from './api/api';

export function evaluationLabel(job: JobListItem): string {
  if (job.evaluationStatus === null) return 'not evaluated';
  if (job.evaluationStatus === 'failed') return 'evaluation failed';

  return `${job.verdict ?? 'no verdict'} ${job.evaluationScore ?? ''}`.trim();
}
