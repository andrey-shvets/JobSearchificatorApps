import { AppPage } from './testing/app-page';
import { createJob } from './testing/job-data';

describe('Job sort', () => {
  it.each<{ name: string; choices: 'pending' | 'failed' }>([
    { name: 'loading', choices: 'pending' },
    { name: 'failed', choices: 'failed' },
  ])('works while the choices of the filters are missing: $name', async ({ choices }) => {
    const page = AppPage.open(choices);
    await page.respondWithJobs([createJob(1)]);

    await page.chooseSort('Company');

    const [request] = await page.takeJobsRequests();
    expect(request.request.urlWithParams).toBe('/api/jobs?sort=company');
  });
});
