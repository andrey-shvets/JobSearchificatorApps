// Response types of the JobReviewer API.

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
