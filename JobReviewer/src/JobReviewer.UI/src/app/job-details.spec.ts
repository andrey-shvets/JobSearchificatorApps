import { JobDetail } from './api/api';
import { AppPage, sectionHeadingsOf, tagsOf } from './testing/app-page';
import { createEvaluation, createJob } from './testing/job-data';

const COPY_LINK_ERROR = 'Could not copy the link.';

const refuseCopying = () => Promise.reject(new DOMException('Refused.', 'NotAllowedError'));

/** Clicks "Copy link" in a browser with the given `navigator`. */
async function copyLinkWith(page: AppPage, navigator: object): Promise<void> {
  vi.stubGlobal('navigator', navigator);

  try {
    await page.copyLink();
  } finally {
    vi.unstubAllGlobals();
  }
}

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

  it('says that an unknown job is not found', async () => {
    const unknownId = 999;
    const page = await AppPage.openWithJobs(createJob(1));
    await page.openAddress(`/jobs/${unknownId}`);

    await page.respondWithUnknownJob(unknownId);

    expect(page.details.textContent.trim()).toBe(`Job ${unknownId} not found.`);
  });

  it('says that the job is not found when the address has no ID', async () => {
    const page = await AppPage.openWithJobs(createJob(1));

    await page.openAddress('/jobs/abc');

    expect(page.details.textContent.trim()).toBe('Job abc not found.');
  });

  it('shows no error about saving when a job is opened', async () => {
    const page = await AppPage.openWithDetails(createJob(1));

    expect(page.details.textContent).not.toContain('Could not save');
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
    {
      name: 'salary',
      values: { metadata: { titleType: 'Other', salary: '€80,000' } },
      optionalTags: ['€80,000'],
    },
    { name: 'all null', values: {}, optionalTags: [] },
  ])('shows an optional tag only when it has a value: $name', async ({ values, optionalTags }) => {
    const job = createJob(1, values);

    const page = await AppPage.openWithDetails(job);

    const requiredTags = ['not evaluated', job.metadata.titleType, job.review.status];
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

  it('shows "Copied" for two seconds after the last click', async () => {
    const page = await AppPage.openWithDetails(createJob(1));
    vi.stubGlobal('navigator', { clipboard: { writeText: () => Promise.resolve() } });
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });

    try {
      await page.copyLink();
      vi.advanceTimersByTime(1500);
      await page.copyLink();

      vi.advanceTimersByTime(1999);
      page.render();
      expect(page.copyLinkButtonName).toBe('Copied');
    } finally {
      vi.useRealTimers();
      vi.unstubAllGlobals();
    }
  });

  it('shows the name of the "Copy link" button again after two seconds', async () => {
    const page = await AppPage.openWithDetails(createJob(1));
    vi.stubGlobal('navigator', { clipboard: { writeText: () => Promise.resolve() } });
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });

    try {
      expect(page.copyLinkButtonName).toBe('Copy link');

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

  it.each([
    { name: 'the browser refuses', navigator: { clipboard: { writeText: refuseCopying } } },
    { name: 'the browser offers no clipboard', navigator: {} },
  ])(
    'shows an error instead of "Copied" when the link cannot be copied: $name',
    async ({ navigator }) => {
      const page = await AppPage.openWithDetails(createJob(1));
      expect(page.copyLinkError).toBeNull();

      await copyLinkWith(page, navigator);

      expect(page.copyLinkError).toBe(COPY_LINK_ERROR);
      expect(page.copyLinkButtonName).toBe('Copy link');
    },
  );

  it('keeps the error when a copy is refused while "Copied" is shown', async () => {
    const page = await AppPage.openWithDetails(createJob(1));
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });

    try {
      await copyLinkWith(page, { clipboard: { writeText: () => Promise.resolve() } });
      expect(page.copyLinkButtonName).toBe('Copied');

      await copyLinkWith(page, { clipboard: { writeText: refuseCopying } });
      expect(page.copyLinkButtonName).toBe('Copy link');

      vi.advanceTimersByTime(2000);
      page.render();
      expect(page.copyLinkError).toBe(COPY_LINK_ERROR);
    } finally {
      vi.useRealTimers();
    }
  });

  it('removes the error about copying after a successful copy', async () => {
    const page = await AppPage.openWithDetails(createJob(1));
    await copyLinkWith(page, { clipboard: { writeText: refuseCopying } });
    expect(page.copyLinkError).toBe(COPY_LINK_ERROR);

    await copyLinkWith(page, { clipboard: { writeText: () => Promise.resolve() } });

    expect(page.copyLinkError).toBeNull();
    expect(page.copyLinkButtonName).toBe('Copied');
  });

  it('removes the error about copying when another job is opened', async () => {
    const job = createJob(1);
    const nextJob = createJob(2);
    const page = await AppPage.openWithJobs(job, nextJob);
    await page.selectJob(job);
    await page.respondWithDetails(job);
    await copyLinkWith(page, { clipboard: { writeText: refuseCopying } });
    expect(page.copyLinkError).toBe(COPY_LINK_ERROR);

    await page.selectJob(nextJob);
    await page.respondWithDetails(nextJob);

    expect(page.shownJobTitle).toBe(nextJob.title);
    expect(page.copyLinkError).toBeNull();
  });

  it('shows no error about copying when another job was opened before the refusal', async () => {
    const job = createJob(1);
    const nextJob = createJob(2);
    let refuse!: (reason: DOMException) => void;
    const copying = new Promise<void>((_, reject) => (refuse = reject));
    const page = await AppPage.openWithJobs(job, nextJob);
    await page.selectJob(job);
    await page.respondWithDetails(job);
    await copyLinkWith(page, { clipboard: { writeText: () => copying } });
    await page.selectJob(nextJob);
    await page.respondWithDetails(nextJob);

    refuse(new DOMException('Refused.', 'NotAllowedError'));
    await page.stable();
    page.render();

    expect(page.shownJobTitle).toBe(nextJob.title);
    expect(page.copyLinkError).toBeNull();
  });

  it('shows reasons and missing requirements of a completed evaluation', async () => {
    const reasons = ['Matches the target role', 'Core stack is C#'];
    const missingRequirements = ['Kubernetes in production'];
    const job = createJob(1, {
      evaluation: createEvaluation({ reasons, missingRequirements }),
    });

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
      evaluation: createEvaluation({ reasons: [], missingRequirements: [] }),
    });

    const page = await AppPage.openWithDetails(job);

    expect(sectionHeadingsOf(page.details)).toEqual(['Description', 'Evaluation', 'Review']);
  });

  it('shows the error of a failed evaluation', async () => {
    const error = 'Response did not match the schema.';
    const job = createJob(1, { evaluation: createEvaluation({ status: 'failed', error }) });

    const page = await AppPage.openWithDetails(job);

    expect(sectionHeadingsOf(page.details)).toEqual(['Description', 'Evaluation', 'Review']);
    expect(page.details.textContent).toContain(error);
  });

  it('shows the label of a failed evaluation', async () => {
    const job = createJob(1, { evaluation: createEvaluation({ status: 'failed' }) });

    const page = await AppPage.openWithDetails(job);

    expect(tagsOf(page.details)).toContain('evaluation failed');
  });

  it('hides the evaluation section of a job that is not evaluated', async () => {
    const page = await AppPage.openWithDetails(createJob(1));

    expect(sectionHeadingsOf(page.details)).toEqual(['Description', 'Review']);
  });
});
