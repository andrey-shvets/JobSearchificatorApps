import { JobDetail } from './api/api';
import { AppPage, tagsOf } from './testing/app-page';
import { createJob } from './testing/job-data';

describe('Job list', () => {
  it('shows a loading message until the response arrives', async () => {
    const loadingMessage = 'Loading jobs…';
    const page = AppPage.open();
    expect(page.list.textContent).toContain(loadingMessage);

    await page.respondWithJobs([createJob(1)]);

    expect(page.list.textContent).not.toContain(loadingMessage);
  });

  it('shows an error message and no job count when the request fails', async () => {
    const page = AppPage.open();

    await page.failJobs();

    expect(page.list.textContent).toContain('Could not load jobs.');
    expect(page.header.textContent).not.toContain('Showing');
  });

  it('shows a message when there are no jobs', async () => {
    const page = await AppPage.openWithJobs();

    expect(page.list.textContent).toContain('No jobs.');
  });

  it('shows how many jobs of the total are displayed', async () => {
    const displayedJobs = [createJob(1), createJob(2)];
    const totalCount = 5;
    const page = AppPage.open();

    await page.respondWithJobs(displayedJobs, totalCount);

    expect(page.header.textContent).toContain(`Showing ${displayedJobs.length} of ${totalCount}`);
  });

  it.each<{ name: string; evaluation: Partial<JobDetail>; label: string }>([
    {
      name: 'verdict and score',
      evaluation: { evaluationStatus: 'completed', verdict: 'strong', evaluationScore: 9 },
      label: 'strong 9',
    },
    {
      name: 'verdict without a score',
      evaluation: { evaluationStatus: 'completed', verdict: 'strong' },
      label: 'strong',
    },
    {
      name: 'completed without a verdict',
      evaluation: { evaluationStatus: 'completed' },
      label: 'no verdict',
    },
    { name: 'failed', evaluation: { evaluationStatus: 'failed' }, label: 'evaluation failed' },
    { name: 'not evaluated', evaluation: { evaluationStatus: null }, label: 'not evaluated' },
  ])('shows the evaluation label: $name', async ({ evaluation, label }) => {
    const page = await AppPage.openWithJobs(createJob(1, evaluation));

    expect(tagsOf(page.list)).toContain(label);
  });

  it.each([
    { name: 'value', linkedInMatch: 'match some', matchTags: ['LinkedIn: match some'] },
    { name: 'null', linkedInMatch: null, matchTags: [] },
  ])(
    'shows the LinkedIn match only when there is one: $name',
    async ({ linkedInMatch, matchTags }) => {
      const page = await AppPage.openWithJobs(createJob(1, { linkedInMatch }));

      const shownMatchTags = tagsOf(page.list).filter((tag) => tag.startsWith('LinkedIn'));
      expect(shownMatchTags).toEqual(matchTags);
    },
  );

  it('marks only the selected card as selected', async () => {
    const firstJob = createJob(1);
    const secondJob = createJob(2);
    const page = await AppPage.openWithJobs(firstJob, secondJob);
    expect(page.selectedJobTitles).toEqual([]);

    await page.selectJob(firstJob);
    expect(page.selectedJobTitles).toEqual([firstJob.title]);

    await page.selectJob(secondJob);
    expect(page.selectedJobTitles).toEqual([secondJob.title]);
  });
});
