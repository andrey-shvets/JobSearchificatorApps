import type { JobListItem } from './api/api';

/** The address of a job. Only the ID identifies it; the title makes the link readable. */
export function jobLink({ id, title }: Pick<JobListItem, 'id' | 'title'>): string {
  const words = title.toLowerCase().match(/[a-z0-9]+/g) ?? [];

  return `/jobs/${[id, ...words].join('-')}`;
}

/** The ID in the address of a job; undefined when there is none. */
export function jobIdOf(address: string): number | undefined {
  const id = /^\/jobs\/(\d+)(?!\w)/.exec(address)?.[1];

  return id === undefined ? undefined : Number(id);
}
