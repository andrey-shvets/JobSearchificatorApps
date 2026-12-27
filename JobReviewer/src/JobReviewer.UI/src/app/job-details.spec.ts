import { JobDetail } from './api/api';
import { AppPage, sectionHeadingsOf, tagsOf } from './testing/app-page';
import { createJob } from './testing/job-data';

describe('Job details', () => {
  it('asks to select a job when none is selected', async () => {
    const page = await AppPage.openWithJobs(createJob(1));

    expect(page.details.textContent).toContain('Select a job to see its details.');
  });

  it('shows a loading message instead of the previous job when another one is selected', async () => {
    const previousJob = createJob(1);
    const nextJob = createJob(2);
    const page = await AppPage.openWithJobs(previousJob, nextJob);
    await page.selectJob(previousJob);
    await page.respondWithDetails(previousJob);
    expect(page.details.textContent).toContain(previousJob.title);

    await page.selectJob(nextJob);

    expect(page.details.textContent).toContain('Loading job…');
    expect(page.details.textContent).not.toContain(previousJob.title);
  });

  it('shows an error message and keeps the list when the request fails', async () => {
    const job = createJob(1);
    const page = await AppPage.openWithJobs(job);
    await page.selectJob(job);

    await page.failDetails(job);

    expect(page.details.textContent).toContain('Could not load the job.');
    expect(page.list.textContent).toContain(job.title);
  });

  it('shows the next selected job after a failed request', async () => {
    const failedJob = createJob(1);
    const nextJob = createJob(2);
    const page = await AppPage.openWithJobs(failedJob, nextJob);
    await page.selectJob(failedJob);
    await page.failDetails(failedJob);

    await page.selectJob(nextJob);
    await page.respondWithDetails(nextJob);

    expect(page.details.textContent).toContain(nextJob.title);
    expect(page.details.textContent).not.toContain('Could not load the job.');
  });

  it.each<{ name: string; values: Partial<JobDetail>; optionalTags: string[] }>([
    {
      name: 'LinkedIn match',
      values: { linkedInMatch: 'match some' },
      optionalTags: ['LinkedIn: match some'],
    },
    {
      name: 'employment type',
      values: { employmentType: 'Full-time' },
      optionalTags: ['Full-time'],
    },
    { name: 'salary', values: { salary: '€80,000' }, optionalTags: ['€80,000'] },
    { name: 'Easy Apply available', values: { easyApply: true }, optionalTags: ['Easy Apply'] },
    { name: 'Easy Apply not available', values: { easyApply: false }, optionalTags: [] },
    { name: 'all null', values: {}, optionalTags: [] },
  ])('shows an optional tag only when it has a value: $name', async ({ values, optionalTags }) => {
    const job = createJob(1, values);

    const page = await AppPage.openWithDetails(job);

    const requiredTags = ['not evaluated', job.titleType, job.reviewStatus];
    expect(tagsOf(page.details)).toEqual([...requiredTags, ...optionalTags]);
  });

  it('copies the link of the shown job, whatever the address bar holds', async () => {
    const writeText = vi.fn(() => Promise.resolve());
    const page = await AppPage.openWithDetails(createJob(1, { title: 'Senior SDET' }));
    vi.stubGlobal('navigator', { clipboard: { writeText } });

    try {
      await page.copyLink();
    } finally {
      vi.unstubAllGlobals();
    }

    // In component tests the address bar never changes.
    expect(writeText).toHaveBeenCalledExactlyOnceWith(`${location.origin}/jobs/1-senior-sdet`);
  });

  it('shows the name of the "Copy link" button again after two seconds', async () => {
    const page = await AppPage.openWithDetails(createJob(1));
    vi.stubGlobal('navigator', { clipboard: { writeText: () => Promise.resolve() } });
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });

    try {
      await page.copyLink();
      vi.advanceTimersByTime(1999);
      page.render();
      expect(page.copyLinkButtonName).toBe('Copied');

      vi.advanceTimersByTime(1);
      page.render();
      expect(page.copyLinkButtonName).toBe('Copy link');
    } finally {
      vi.useRealTimers();
      vi.unstubAllGlobals();
    }
  });

  it('shows reasons and missing requirements of a completed evaluation', async () => {
    const reasons = ['Matches the target role', 'Core stack is C#'];
    const missingRequirements = ['Kubernetes in production'];
    const job = createJob(1, { evaluationStatus: 'completed', reasons, missingRequirements });

    const page = await AppPage.openWithDetails(job);

    expect(sectionHeadingsOf(page.details)).toEqual([
      'Description',
      'Evaluation',
      'Reasons',
      'Missing requirements',
      'Review',
    ]);
    const listItems = Array.from(page.details.querySelectorAll('li'), (item) => item.textContent);
    expect(listItems).toEqual([...reasons, ...missingRequirements]);
  });

  it('hides the headings of empty reasons and missing requirements', async () => {
    const job = createJob(1, {
      evaluationStatus: 'completed',
      reasons: [],
      missingRequirements: [],
    });

    const page = await AppPage.openWithDetails(job);

    expect(sectionHeadingsOf(page.details)).toEqual(['Description', 'Evaluation', 'Review']);
  });

  it('shows the error of a failed evaluation', async () => {
    const evaluationError = 'Response did not match the schema.';
    const job = createJob(1, { evaluationStatus: 'failed', evaluationError });

    const page = await AppPage.openWithDetails(job);

    expect(sectionHeadingsOf(page.details)).toEqual(['Description', 'Evaluation', 'Review']);
    expect(page.details.textContent).toContain(evaluationError);
  });

  it('hides the evaluation section of a job that is not evaluated', async () => {
    const page = await AppPage.openWithDetails(createJob(1));

    expect(sectionHeadingsOf(page.details)).toEqual(['Description', 'Review']);
  });
});
