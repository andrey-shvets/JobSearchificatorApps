import type { ParamMap } from '@angular/router';
import type { GetJobsParams } from './api/api';

/** The filters and the order of the job list. An empty value does not restrict the list. */
export type JobsQuery = Required<Omit<GetJobsParams, 'page' | 'pageSize'>>;

/** The fields the list can be sorted by, in the order they are offered; the first one is the default. */
export const SORT_FIELDS = [
  { value: 'fetchedAt', label: 'Fetch date' },
  { value: 'verdict', label: 'Verdict' },
  { value: 'title', label: 'Title' },
  { value: 'company', label: 'Company' },
  { value: 'location', label: 'Location' },
  { value: 'titleType', label: 'Title type' },
  { value: 'reviewStatus', label: 'Review status' },
  { value: 'linkedInMatch', label: 'LinkedIn match' },
];

const DEFAULT_SORT = SORT_FIELDS[0].value;

/** Reads the query from the parameters of a link. An unknown sort field and a malformed date are ignored. */
export function queryOf(params: ParamMap): JobsQuery {
  const choices = (name: string) => [
    ...new Set(params.getAll(name).filter((value) => value.trim() !== '')),
  ];
  const date = (name: string) => {
    const value = params.get(name) ?? '';

    return isDate(value) ? value : '';
  };
  const sort = params.get('sort') ?? '';

  return {
    title: params.get('title')?.trim() ?? '',
    verdict: choices('verdict'),
    titleType: choices('titleType'),
    workplaceType: choices('workplaceType'),
    reviewStatus: choices('reviewStatus'),
    fetchedFrom: date('fetchedFrom'),
    fetchedTo: date('fetchedTo'),
    sort: SORT_FIELDS.some((field) => field.value === sort) ? sort : DEFAULT_SORT,
    reverse: params.get('reverse') === 'true',
  };
}

/** The parameters of the query for a link and for the API, without empty and default values. */
export function paramsOf(query: JobsQuery): GetJobsParams {
  const usedValues = Object.entries(query).filter(([name, value]) => {
    if (name === 'sort') return value !== DEFAULT_SORT;
    if (typeof value === 'boolean') return value;

    return value.length > 0;
  });

  return Object.fromEntries(usedValues);
}

export function areSameQueries(first: JobsQuery, second: JobsQuery): boolean {
  return JSON.stringify(paramsOf(first)) === JSON.stringify(paramsOf(second));
}

function isDate(value: string): boolean {
  const date = new Date(`${value}T00:00:00Z`);

  // A day that does not exist, such as 31 February, may be read as another day.
  return !Number.isNaN(date.getTime()) && date.toISOString().startsWith(`${value}T`);
}
