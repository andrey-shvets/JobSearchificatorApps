import { JobDetail } from './api/api';
import { AppPage, isClosingPrevented, tagsOf } from './testing/app-page';
import { createJob } from './testing/job-data';

const FAILED_MESSAGE = 'Could not save the title type.';
const SALARY = '€80,000';

describe('Title type', () => {
  it.each(['pending', 'failed'] as const)(
    'cannot be changed when the request for the title types is %s',
    async (choices) => {
      const job = createJob(1);
      const page = AppPage.open(choices);
      await page.respondWithJobs([job]);
      await page.selectJob(job);

      await page.showLoadedDetails(job);

      expect(page.titleTypeButton.disabled).toBe(true);
    },
  );

  it('cannot be changed again while it is being saved', async () => {
    const { page, job } = await openTwoJobs();
    expect(page.titleTypeButton.disabled).toBe(false);

    await page.chooseTitleType('SDET');
    expect(page.titleTypeButton.disabled).toBe(true);

    await page.respondToTitleType(job);
    expect(page.titleTypeButton.disabled).toBe(false);
  });

  it('shows the old value and a message after a failed save, until the next successful one', async () => {
    const { page, job } = await openTwoJobs();
    await page.chooseTitleType('SDET');

    await page.failTitleType(job);

    expect(page.titleTypeButton.textContent.trim()).toBe(job.metadata.titleType);
    expect(tagsOf(page.cardOf(job))).toContain(job.metadata.titleType);
    expect(page.details.textContent).toContain(FAILED_MESSAGE);

    await page.chooseTitleType('SDET');
    await page.respondToTitleType(job);

    expect(page.titleTypeButton.textContent.trim()).toBe('SDET');
    expect(tagsOf(page.details)).toContain(SALARY);
    expect(page.details.textContent).not.toContain(FAILED_MESSAGE);
  });

  it('opens a job selected during the save after the save succeeds', async () => {
    const { page, job, otherJob } = await openTwoJobs();
    await page.chooseTitleType('SDET');

    await page.selectJob(otherJob);
    expect(page.shownJobTitle).toBe(job.title);

    await page.respondToTitleType(job);
    await page.respondWithDetails(otherJob);
    expect(page.shownJobTitle).toBe(otherJob.title);
    expect(tagsOf(page.cardOf(job))).toContain('SDET');
  });

  it('does not open a job selected during the save when the save fails', async () => {
    const { page, job, otherJob } = await openTwoJobs();
    await page.chooseTitleType('SDET');
    await page.selectJob(otherJob);

    await page.failTitleType(job);

    expect(page.shownJobTitle).toBe(job.title);
    expect(page.selectedJobTitles).toEqual([job.title]);
    expect(page.details.textContent).toContain(FAILED_MESSAGE);
  });

  it('makes the browser warn when the page is closed during the save', async () => {
    const { page, job } = await openTwoJobs();
    expect(isClosingPrevented()).toBe(false);

    await page.chooseTitleType('SDET');
    expect(isClosingPrevented()).toBe(true);

    await page.respondToTitleType(job);
    expect(isClosingPrevented()).toBe(false);
  });

  it('keeps an unsaved review when it is saved', async () => {
    const note = 'Recruiter answered';
    const { page, job } = await openTwoJobs();
    page.clickReviewButton('Applied');
    page.typeNote(note);

    await page.chooseTitleType('SDET');
    await page.respondToTitleType(job);

    expect(page.chosenReviewButtons).toEqual(['Applied']);
    expect(page.note.value).toBe(note);
  });

  it('adds a new value to the filter in the configured order and keeps the old one', async () => {
    const { page, job } = await openTwoJobs();
    await page.chooseTitleType('SDET');
    await page.respondToTitleType(job);

    const filterChoices = await page.readTitleTypeFilterChoices();

    expect(filterChoices).toEqual(['QA', 'SDET', 'Other', 'Analyst']);
  });

  it('sends no request when the current value is chosen', async () => {
    const { page, job } = await openTwoJobs();

    await page.chooseTitleType(job.metadata.titleType);

    page.expectNoSaveRequest();
    expect(page.titleTypeButton.disabled).toBe(false);
  });
});

/** Opens the app with two jobs and shows the details of the first one; no job is an SDET or a Manager job yet. */
async function openTwoJobs(): Promise<{ page: AppPage; job: JobDetail; otherJob: JobDetail }> {
  const job = createJob(1, { metadata: { titleType: 'Other', salary: SALARY } });
  const otherJob = createJob(2, { metadata: { titleType: 'QA', salary: null } });
  const page = AppPage.open({
    titleTypeChoices: ['QA', 'SDET', 'Manager', 'Other'],
    titleTypes: ['QA', 'Other', 'Analyst'],
  });
  await page.respondWithJobs([job, otherJob]);
  await page.selectJob(job);
  await page.respondWithDetails(job);

  return { page, job, otherJob };
}
