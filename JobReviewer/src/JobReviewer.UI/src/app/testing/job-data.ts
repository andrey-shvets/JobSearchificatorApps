import { JobDetail } from '../api/api';

/**
 * A job without evaluation, review and optional fields, so a test sets only what it checks.
 * Also usable as a list item.
 */
export function createJob(id: number, values: Partial<JobDetail> = {}): JobDetail {
  return {
    id,
    externalId: `${id}`,
    title: `Job ${id}`,
    company: 'Company',
    location: 'Location',
    titleType: 'Other',
    verdict: null,
    evaluationScore: null,
    evaluationStatus: null,
    linkedInMatch: null,
    reviewStatus: 'new',
    fetchedAt: '2026-12-01T00:00:00+00:00',
    url: 'https://www.linkedin.com/jobs/',
    workplaceType: 'Remote',
    description: 'Description',
    employmentType: null,
    salary: null,
    searchName: 'Search',
    reasons: null,
    missingRequirements: null,
    model: null,
    evaluatedAt: null,
    evaluationError: null,
    reviewReason: null,
    reviewNote: null,
    reviewUpdatedAt: null,
    ...values,
  };
}
