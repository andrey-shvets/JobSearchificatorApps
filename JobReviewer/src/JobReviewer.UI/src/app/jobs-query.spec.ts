import { convertToParamMap, Params } from '@angular/router';
import { JobsQuery, paramsOf, queryOf } from './jobs-query';

const DEFAULT_QUERY: JobsQuery = {
  title: '',
  verdict: [],
  titleType: [],
  workplaceType: [],
  reviewStatus: [],
  fetchedFrom: '',
  fetchedTo: '',
  sort: 'fetchedAt',
  reverse: false,
};

describe('Jobs query', () => {
  it.each<{ name: string; params: Params; values: Partial<JobsQuery> }>([
    { name: 'no parameters', params: {}, values: {} },
    { name: 'one choice', params: { verdict: 'strong' }, values: { verdict: ['strong'] } },
    {
      name: 'several choices, one repeated',
      params: { titleType: ['QA', 'SDET', 'QA'] },
      values: { titleType: ['QA', 'SDET'] },
    },
    {
      name: 'workplace type',
      params: { workplaceType: 'Remote' },
      values: { workplaceType: ['Remote'] },
    },
    { name: 'a choice not offered', params: { verdict: 'best' }, values: { verdict: ['best'] } },
    { name: 'a blank choice', params: { verdict: ' ' }, values: {} },
    { name: 'title', params: { title: ' sdet ' }, values: { title: 'sdet' } },
    {
      name: 'dates',
      params: { fetchedFrom: '2026-12-14', fetchedTo: '2026-12-20' },
      values: { fetchedFrom: '2026-12-14', fetchedTo: '2026-12-20' },
    },
    { name: 'text instead of a date', params: { fetchedFrom: 'yesterday' }, values: {} },
    { name: 'a date in another format', params: { fetchedFrom: '14.12.2026' }, values: {} },
    { name: 'a day that does not exist', params: { fetchedTo: '2026-02-31' }, values: {} },
    {
      name: 'order',
      params: { sort: 'company', reverse: 'true' },
      values: { sort: 'company', reverse: true },
    },
    { name: 'an unknown sort field', params: { sort: 'salary' }, values: {} },
    { name: 'an unknown reverse value', params: { reverse: 'yes' }, values: {} },
    { name: 'an unknown parameter', params: { ref: 'mail' }, values: {} },
  ])('reads the parameters of a link: $name', ({ params, values }) => {
    expect(queryOf(convertToParamMap(params))).toEqual({ ...DEFAULT_QUERY, ...values });
  });

  it('writes no parameters for the default query', () => {
    expect(paramsOf(DEFAULT_QUERY)).toEqual({});
  });

  it('writes only the values that are used', () => {
    const query = { ...DEFAULT_QUERY, verdict: ['strong', 'weak'], sort: 'company', reverse: true };

    expect(paramsOf(query)).toEqual({
      verdict: ['strong', 'weak'],
      sort: 'company',
      reverse: true,
    });
  });
});
