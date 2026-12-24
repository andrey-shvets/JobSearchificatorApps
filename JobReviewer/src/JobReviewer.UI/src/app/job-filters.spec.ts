import { AppPage } from './testing/app-page';
import { createJob } from './testing/job-data';

describe('Job filters', () => {
  it('sends no filter parameters when nothing is selected', async () => {
    const page = AppPage.open();

    const [request] = await page.takeJobsRequests();

    expect(request.request.urlWithParams).toBe('/api/jobs');
  });

  it('shows a message when no job matches', async () => {
    const page = await AppPage.openWithJobs(createJob(1));
    await page.typeTitleFilter('x');

    const [request] = await page.takeJobsRequests();
    request.flush({ items: [], totalCount: 0 });
    await page.stable();

    expect(page.list.textContent).toContain('No jobs.');
  });

  it('sends one request for a typed title, not one per letter', async () => {
    const title = 'sdet';
    const page = await AppPage.openWithJobs(createJob(1));

    await page.typeTitleFilter(title);

    const requests = await page.takeJobsRequests();
    const sentUrls = requests.map((request) => request.request.urlWithParams);
    expect(sentUrls).toEqual([`/api/jobs?title=${title}`]);
  });

  it('shows the button to clear the title only when there is text', async () => {
    const page = await AppPage.openWithJobs(createJob(1));
    expect(page.clearTitleButton).toBeNull();

    await page.typeTitleFilter('sdet');

    expect(page.clearTitleButton).not.toBeNull();
  });

  it('clears the title and its filter with the button', async () => {
    const page = await AppPage.openWithJobs(createJob(1));
    await page.typeTitleFilter('sdet');
    await page.takeJobsRequests();

    page.clearTitleButton!.click();

    const [request] = await page.takeJobsRequests();
    expect(request.request.urlWithParams).toBe('/api/jobs');
    expect(page.titleFilterText).toBe('');
    expect(page.clearTitleButton).toBeNull();
  });

  it('shows a message instead of requesting jobs when the first date is later than the last', async () => {
    const page = await AppPage.openWithJobs(createJob(1));
    page.enterDateFilter('Fetched from', '2026-12-18');
    await page.takeJobsRequests();

    page.enterDateFilter('Fetched to', '2026-12-15');

    await page.stable();
    page.expectNoJobsRequest();
    expect(page.list.textContent.trim()).toBe('Fetched from must not be later than Fetched to.');
  });

  it('requests jobs again when the date range is corrected', async () => {
    const page = await AppPage.openWithJobs(createJob(1));
    page.enterDateFilter('Fetched from', '2026-12-18');
    page.enterDateFilter('Fetched to', '2026-12-15');

    page.enterDateFilter('Fetched to', '2026-12-20');

    const requests = await page.takeJobsRequests();
    expect(requests.at(-1)!.request.urlWithParams).toBe(
      '/api/jobs?fetchedFrom=2026-12-18&fetchedTo=2026-12-20',
    );
    expect(page.list.textContent).not.toContain('must not be later');
  });
});
