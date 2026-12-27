import { jobIdOf, jobLink } from './job-link';

describe('Job link', () => {
  it.each([
    { name: 'words', title: 'Senior SDET', link: '/jobs/1-senior-sdet' },
    {
      name: 'other characters',
      title: ' C#/.NET Developer (m/f) ',
      link: '/jobs/1-c-net-developer-m-f',
    },
    { name: 'no Latin letters or digits', title: 'Тестировщик', link: '/jobs/1' },
  ])('holds the ID and the title: $name', ({ title, link }) => {
    expect(jobLink({ id: 1, title })).toBe(link);
  });

  it.each([
    { address: '/jobs/12-senior-sdet', id: 12 },
    { address: '/jobs/12', id: 12 },
    { address: '/jobs/12?ref=mail', id: 12 },
    { address: '/jobs/12#top', id: 12 },
    { address: '/jobs/12abc', id: undefined },
    { address: '/jobs/abc-12', id: undefined },
    { address: '/', id: undefined },
  ])('takes only the ID from $address', ({ address, id }) => {
    expect(jobIdOf(address)).toBe(id);
  });
});
