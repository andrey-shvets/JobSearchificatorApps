import { EvaluationDetail, JobDetail, JobListItem, ReviewDetail } from '../api/api';

/** A job without evaluation, review and optional fields, so a test sets only what it checks. */
export function createJob(id: number, values: Partial<JobDetail> = {}): JobDetail {
  return {
    id,
    externalId: `${id}`,
    url: 'https://www.linkedin.com/jobs/',
    title: `Job ${id}`,
    company: 'Company',
    location: 'Location',
    workplaceType: 'Remote',
    description: 'Description',
    employmentType: null,
    linkedInMatch: null,
    searchName: 'Search',
    fetchedAt: '2026-12-01T00:00:00+00:00',
    metadata: { titleType: 'Other', salary: null },
    evaluation: null,
    review: createReview(),
    ...values,
  };
}

/** A completed evaluation without a result, so a test sets only what it checks. */
export function createEvaluation(values: Partial<EvaluationDetail> = {}): EvaluationDetail {
  return {
    status: 'completed',
    verdict: null,
    score: null,
    reasons: null,
    missingRequirements: null,
    model: 'model',
    evaluatedAt: '2026-12-01T00:00:00+00:00',
    error: null,
    ...values,
  };
}

/** The review of a job that was not reviewed yet, so a test sets only what it checks. */
export function createReview(values: Partial<ReviewDetail> = {}): ReviewDetail {
  return { status: 'new', reason: null, note: null, updatedAt: null, ...values };
}

/** The same job as the API returns it in the job list. */
export function listItemOf(job: JobDetail): JobListItem {
  return {
    id: job.id,
    title: job.title,
    company: job.company,
    location: job.location,
    titleType: job.metadata.titleType,
    verdict: job.evaluation?.verdict ?? null,
    evaluationScore: job.evaluation?.score ?? null,
    evaluationStatus: job.evaluation?.status ?? null,
    linkedInMatch: job.linkedInMatch,
    reviewStatus: job.review.status,
    fetchedAt: job.fetchedAt,
  };
}
