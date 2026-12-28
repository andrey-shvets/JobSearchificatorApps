import type { EvaluationStatus, Verdict } from './api/api';

/** The evaluation of a job as text; a job without a status is not evaluated. */
export function evaluationLabel(
  status: EvaluationStatus | null | undefined,
  verdict: Verdict | null | undefined,
  score: number | null | undefined,
): string {
  if (!status) return 'not evaluated';
  if (status === 'failed') return 'evaluation failed';

  return `${verdict ?? 'no verdict'} ${score ?? ''}`.trim();
}
