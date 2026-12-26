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
    page.selectJob(previousJob);
    await page.respondWithDetails(previousJob);
    expect(page.details.textContent).toContain(previousJob.title);

    page.selectJob(nextJob);

    expect(page.details.textContent).toContain('Loading job…');
    expect(page.details.textContent).not.toContain(previousJob.title);
  });

  it('shows an error message and keeps the list when the request fails', async () => {
    const job = createJob(1);
    const page = await AppPage.openWithJobs(job);
    page.selectJob(job);

    await page.failDetails(job);

    expect(page.details.textContent).toContain('Could not load the job.');
    expect(page.list.textContent).toContain(job.title);
  });

  it('shows the next selected job after a failed request', async () => {
    const failedJob = createJob(1);
    const nextJob = createJob(2);
    const page = await AppPage.openWithJobs(failedJob, nextJob);
    page.selectJob(failedJob);
    await page.failDetails(failedJob);

    page.selectJob(nextJob);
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

  it.each<{ name: string; review: Partial<JobDetail>; text: string }>([
    {
      name: 'reason only',
      review: { reviewStatus: 'skipped', reviewReason: 'Salary too low' },
      text: 'Reason: Salary too low',
    },
    {
      name: 'note only',
      review: { reviewNote: 'Ask about relocation' },
      text: 'Ask about relocation',
    },
  ])('shows the review section: $name', async ({ review, text }) => {
    const page = await AppPage.openWithDetails(createJob(1, review));

    expect(sectionHeadingsOf(page.details)).toContain('Review');
    expect(page.details.textContent).toContain(text);
  });

  it('hides the review section when there is no reason and no note', async () => {
    const page = await AppPage.openWithDetails(createJob(1));

    expect(sectionHeadingsOf(page.details)).not.toContain('Review');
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

    expect(sectionHeadingsOf(page.details)).toEqual(['Description', 'Evaluation']);
  });

  it('shows the error of a failed evaluation', async () => {
    const evaluationError = 'Response did not match the schema.';
    const job = createJob(1, { evaluationStatus: 'failed', evaluationError });

    const page = await AppPage.openWithDetails(job);

    expect(sectionHeadingsOf(page.details)).toEqual(['Description', 'Evaluation']);
    expect(page.details.textContent).toContain(evaluationError);
  });

  it('hides the evaluation section of a job that is not evaluated', async () => {
    const page = await AppPage.openWithDetails(createJob(1));

    expect(sectionHeadingsOf(page.details)).toEqual(['Description']);
  });
});
