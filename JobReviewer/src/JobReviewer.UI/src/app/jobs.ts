// Request and response types of the JobReviewer API.

/** Query parameters of the job list. An empty value does not restrict the list. */
export type JobsFilter = {
  title: string;
  verdict: string[];
  titleType: string[];
  workplaceType: string[];
  reviewStatus: string[];
  fetchedFrom: string;
  fetchedTo: string;
};

export interface Options {
  reviewStatuses: string[];
  verdictFilters: string[];
  titleTypes: string[];
  workplaceTypes: string[];
}

export interface JobList {
  items: JobListItem[];
  totalCount: number;
}

export interface JobListItem {
  id: number;
  title: string;
  company: string;
  location: string;
  titleType: string;
  verdict: 'strong' | 'stretch' | 'weak' | 'skip' | null;
  evaluationScore: number | null;
  evaluationStatus: 'completed' | 'failed' | null;
  linkedInMatch: string | null;
  reviewStatus: 'new' | 'applied' | 'skipped';
  fetchedAt: string;
}

export interface JobDetail extends JobListItem {
  url: string;
  workplaceType: string;
  description: string;
  employmentType: string | null;
  salary: string | null;
  easyApply: boolean | null;
  searchName: string;
  reasons: string[] | null;
  missingRequirements: string[] | null;
  model: string | null;
  evaluatedAt: string | null;
  evaluationError: string | null;
  reviewReason: string | null;
  reviewNote: string | null;
  reviewUpdatedAt: string | null;
}
