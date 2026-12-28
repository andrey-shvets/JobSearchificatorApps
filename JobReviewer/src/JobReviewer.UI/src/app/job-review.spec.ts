import { JobDetail, ReviewDetail, UpdateReviewRequest } from './api/api';
import { AppPage, isClosingPrevented, tagsOf } from './testing/app-page';
import { createJob, createReview, listItemOf } from './testing/job-data';

const SKIP_REASONS = ['Low salary', 'Location'];
const SAVE_ERROR = 'Could not save the review.';
const NOTE = 'Recruiter answered';

const NEW = createReview();
const SHORTLISTED = createReview({ status: 'shortlisted' });
const APPLIED = createReview({ status: 'applied' });
const SKIPPED = createReview({ status: 'skipped', reason: 'Location' });
const UNCONFIGURED = createReview({ status: 'skipped', reason: 'Salary too low' });

describe('Job review', () => {
  it.each<{ name: string; review: ReviewDetail; chosen: string[] }>([
    { name: 'new', review: NEW, chosen: [] },
    { name: 'shortlisted', review: SHORTLISTED, chosen: ['Shortlisted'] },
    { name: 'applied', review: APPLIED, chosen: ['Applied'] },
    { name: 'skipped', review: SKIPPED, chosen: ['Location'] },
  ])('highlights the saved choice: $name', async ({ review, chosen }) => {
    const page = await AppPage.openWithDetails(createJob(1, { review }), SKIP_REASONS);

    expect(page.chosenReviewButtons).toEqual(chosen);
    expect(page.previousReviewButtons).toEqual([]);
  });

  it.each<{
    name: string;
    review: ReviewDetail;
    click: string;
    chosen: string[];
    previous: string[];
  }>([
    {
      name: 'status to status',
      review: APPLIED,
      click: 'Shortlisted',
      chosen: ['Shortlisted'],
      previous: ['Applied'],
    },
    {
      name: 'status to reason',
      review: APPLIED,
      click: 'Location',
      chosen: ['Location'],
      previous: ['Applied'],
    },
    {
      name: 'reason to reason',
      review: SKIPPED,
      click: 'Low salary',
      chosen: ['Low salary'],
      previous: ['Location'],
    },
    {
      name: 'reset to new',
      review: SKIPPED,
      click: 'Reset to new',
      chosen: [],
      previous: ['Location'],
    },
  ])(
    'highlights a new choice and still marks the saved one: $name',
    async ({ review, click, chosen, previous }) => {
      const page = await AppPage.openWithDetails(createJob(1, { review }), SKIP_REASONS);

      page.clickReviewButton(click);

      expect(page.chosenReviewButtons).toEqual(chosen);
      expect(page.previousReviewButtons).toEqual(previous);
    },
  );

  it.each<{ name: string; review: ReviewDetail; current: string[] }>([
    { name: 'new', review: NEW, current: [] },
    { name: 'shortlisted', review: SHORTLISTED, current: ['Current: Shortlisted'] },
    { name: 'applied', review: APPLIED, current: ['Current: Applied'] },
    { name: 'skipped', review: SKIPPED, current: ['Current: Skip: Location'] },
    {
      name: 'skipped with a reason that is no longer configured',
      review: UNCONFIGURED,
      current: ['Current: Skip: Salary too low'],
    },
  ])('shows the saved review as current: $name', async ({ review, current }) => {
    const page = await AppPage.openWithDetails(createJob(1, { review }), SKIP_REASONS);

    expect(page.currentReview).toEqual(current);
  });

  it('keeps showing the saved review as current until a new choice is saved', async () => {
    const job = createJob(1, { review: SKIPPED });
    const page = await AppPage.openWithDetails(job, SKIP_REASONS);

    page.clickReviewButton('Applied');
    expect(page.currentReview).toEqual(['Current: Skip: Location']);

    page.clickReviewButton('Save');
    await page.respondToReview(job);
    expect(page.currentReview).toEqual(['Current: Applied']);
  });

  it('keeps showing the skip reason after only the note is saved', async () => {
    const job = createJob(1, { review: SKIPPED });
    const page = await AppPage.openWithDetails(job, SKIP_REASONS);
    page.typeNote(NOTE);

    page.clickReviewButton('Save');
    await page.respondToReview(job);

    expect(page.currentReview).toEqual(['Current: Skip: Location']);
    expect(page.chosenReviewButtons).toEqual(['Location']);
  });

  it('sends no request before Save is clicked', async () => {
    const page = await AppPage.openWithDetails(createJob(1), SKIP_REASONS);

    page.clickReviewButton('Location');
    page.typeNote(NOTE);

    await page.stable();
    page.expectNoSaveRequest();
  });

  it.each<{ name: string; change: (page: AppPage) => void; isEnabled: boolean }>([
    { name: 'no change', change: () => undefined, isEnabled: false },
    {
      name: 'different choice',
      change: (page) => page.clickReviewButton('Applied'),
      isEnabled: true,
    },
    { name: 'different note', change: (page) => page.typeNote(NOTE), isEnabled: true },
    {
      name: 'choice undone',
      change: (page) => {
        page.clickReviewButton('Applied');
        page.clickReviewButton('Location');
      },
      isEnabled: false,
    },
    {
      name: 'note undone',
      change: (page) => {
        page.typeNote(NOTE);
        page.typeNote('');
      },
      isEnabled: false,
    },
    { name: 'only spaces in the note', change: (page) => page.typeNote('  '), isEnabled: false },
  ])('enables Save only when something changed: $name', async ({ change, isEnabled }) => {
    const page = await AppPage.openWithDetails(createJob(1, { review: SKIPPED }), SKIP_REASONS);

    change(page);

    expect(page.isSaveEnabled).toBe(isEnabled);
  });

  it('enables Save for a note on a job without a skip reason', async () => {
    const page = await AppPage.openWithDetails(createJob(1), SKIP_REASONS);

    page.typeNote(NOTE);

    expect(page.isSaveEnabled).toBe(true);
  });

  it.each<{ name: string; change: (page: AppPage) => void; request: UpdateReviewRequest }>([
    {
      name: 'status',
      change: (page) => page.clickReviewButton('Applied'),
      request: { status: 'applied', reason: null },
    },
    {
      name: 'skip reason',
      change: (page) => page.clickReviewButton('Low salary'),
      request: { status: 'skipped', reason: 'Low salary' },
    },
    { name: 'note', change: (page) => page.typeNote(NOTE), request: { note: NOTE } },
  ])('sends only what was changed: $name', async ({ change, request }) => {
    const job = createJob(1, { review: { ...SKIPPED, note: 'Old note' } });
    const page = await AppPage.openWithDetails(job, SKIP_REASONS);
    change(page);

    page.clickReviewButton('Save');

    expect(page.takeReviewRequest(job).request.body).toEqual(request);
  });

  it.each<{ name: string; typed: string; saved: string }>([
    { name: 'text', typed: ' abc  ', saved: 'abc' },
    { name: 'only spaces', typed: '  ', saved: '' },
  ])('saves the note without the spaces around it: $name', async ({ typed, saved }) => {
    const job = createJob(1, { review: createReview({ note: NOTE }) });
    const page = await AppPage.openWithDetails(job, SKIP_REASONS);
    page.typeNote(typed);

    page.clickReviewButton('Save');

    const { request } = page.takeReviewRequest(job);
    expect(request.body).toEqual({ note: saved });
  });

  it('has nothing more to save after another skip reason is saved', async () => {
    const job = createJob(1, { review: SKIPPED });
    const page = await AppPage.openWithDetails(job, SKIP_REASONS);
    page.clickReviewButton('Low salary');

    page.clickReviewButton('Save');
    await page.respondToReview(job);

    expect(page.isSaveEnabled).toBe(false);
    expect(page.chosenReviewButtons).toEqual(['Low salary']);
    expect(page.previousReviewButtons).toEqual([]);
  });

  it('blocks Save until a new choice when the reason is no longer configured', async () => {
    const message =
      "The reason 'Salary too low' is no longer available. Choose another option to save.";
    const page = await AppPage.openWithDetails(
      createJob(1, { review: UNCONFIGURED }),
      SKIP_REASONS,
    );
    expect(page.reviewMessages).toContain(message);

    page.typeNote(NOTE);
    expect(page.isSaveEnabled).toBe(false);

    page.clickReviewButton('Location');
    expect(page.isSaveEnabled).toBe(true);
  });

  it.each<{ name: string; review: ReviewDetail; clicks: string[]; isShown: boolean }>([
    { name: 'new', review: NEW, clicks: [], isShown: false },
    { name: 'new with a choice', review: NEW, clicks: ['Applied'], isShown: true },
    { name: 'new after reset', review: NEW, clicks: ['Applied', 'Reset to new'], isShown: false },
    { name: 'reviewed', review: APPLIED, clicks: [], isShown: true },
  ])('hides "Reset to new" when there is nothing to reset: $name', async (testCase) => {
    const page = await AppPage.openWithDetails(
      createJob(1, { review: testCase.review }),
      SKIP_REASONS,
    );

    testCase.clicks.forEach((name) => page.clickReviewButton(name));

    expect(page.reviewButtonNames.includes('Reset to new')).toBe(testCase.isShown);
  });

  it('disables all buttons while a save is running', async () => {
    const job = createJob(1);
    const page = await AppPage.openWithDetails(job, SKIP_REASONS);
    page.clickReviewButton('Applied');

    page.clickReviewButton('Save');
    expect(page.disabledReviewButtons).toEqual(page.reviewButtonNames);

    await page.respondToReview(job);
    expect(page.disabledReviewButtons).toEqual(['Save']);
  });

  it('keeps the choice and the note when a save fails', async () => {
    const job = createJob(1, { review: SKIPPED });
    const page = await AppPage.openWithDetails(job, SKIP_REASONS);
    page.clickReviewButton('Applied');
    page.typeNote(NOTE);

    page.clickReviewButton('Save');
    await page.failReview(job);

    expect(page.reviewMessages).toContain(SAVE_ERROR);
    expect(page.chosenReviewButtons).toEqual(['Applied']);
    expect(page.previousReviewButtons).toEqual(['Location']);
    expect(page.note.value).toBe(NOTE);
    expect(tagsOf(page.details)).toContain('skipped');
    expect(tagsOf(page.list)).toContain('skipped');
  });

  it('hides the error message after a successful retry', async () => {
    const job = createJob(1);
    const page = await AppPage.openWithDetails(job, SKIP_REASONS);
    page.clickReviewButton('Applied');
    page.clickReviewButton('Save');
    await page.failReview(job);
    expect(page.reviewMessages).toContain(SAVE_ERROR);

    page.clickReviewButton('Save');
    await page.respondToReview(job);

    expect(page.reviewMessages).not.toContain(SAVE_ERROR);
    expect(page.chosenReviewButtons).toEqual(['Applied']);
  });

  it('opens another job without a window when nothing changed', async () => {
    const { page, otherJob } = await openTwoJobs();

    await page.selectJob(otherJob);

    expect(page.unsavedReviewWindow).toBeNull();
    await page.respondWithDetails(otherJob);
    expect(page.shownJobTitle).toBe(otherJob.title);
  });

  it('opens the other job after Discard, without saving', async () => {
    const { page, otherJob } = await openTwoJobs();
    page.clickReviewButton('Applied');
    await page.selectJob(otherJob);

    await page.clickUnsavedReviewButton('Discard');

    page.expectNoSaveRequest();
    await page.respondWithDetails(otherJob);
    expect(page.shownJobTitle).toBe(otherJob.title);
  });

  it('stays on the job with its changes after Back, and asks again', async () => {
    const { page, job, otherJob } = await openTwoJobs();
    page.clickReviewButton('Applied');
    await page.selectJob(otherJob);

    await page.clickUnsavedReviewButton('Back');
    expect(page.shownJobTitle).toBe(job.title);
    expect(page.chosenReviewButtons).toEqual(['Applied']);

    await page.selectJob(otherJob);
    expect(page.unsavedReviewWindow).not.toBeNull();
    await page.clickUnsavedReviewButton('Back');
  });

  it('makes the browser warn when the page is closed with an unsaved review', async () => {
    const page = await AppPage.openWithDetails(createJob(1), SKIP_REASONS);
    expect(isClosingPrevented()).toBe(false);

    page.clickReviewButton('Applied');

    expect(isClosingPrevented()).toBe(true);
  });

  it('stays on the job with its changes when saving from the window fails', async () => {
    const { page, job, otherJob } = await openTwoJobs();
    page.clickReviewButton('Applied');
    page.typeNote(NOTE);
    await page.selectJob(otherJob);

    await page.clickUnsavedReviewButton('Save');
    await page.failReview(job);

    expect(page.shownJobTitle).toBe(job.title);
    expect(page.reviewMessages).toContain(SAVE_ERROR);
    expect(page.chosenReviewButtons).toEqual(['Applied']);
    expect(page.note.value).toBe(NOTE);
  });

  it('opens a job selected during a save only after the save succeeds', async () => {
    const { page, job, otherJob } = await openTwoJobs();
    page.clickReviewButton('Applied');
    page.clickReviewButton('Save');

    await page.selectJob(otherJob);
    expect(page.shownJobTitle).toBe(job.title);

    await page.respondToReview(job);
    await page.respondWithDetails(otherJob);
    expect(page.shownJobTitle).toBe(otherJob.title);
    expect(tagsOf(page.cardOf(job))).toContain('applied');
    expect(tagsOf(page.cardOf(otherJob))).toContain('new');
  });

  it('opens a job selected during a save even when the order is changed meanwhile', async () => {
    const { page, job, otherJob } = await openTwoJobs();
    page.clickReviewButton('Applied');
    page.clickReviewButton('Save');
    await page.selectJob(otherJob);

    await page.chooseSort('Company');
    const [listRequest] = await page.takeJobsRequests();
    listRequest.flush({ items: [job, otherJob].map(listItemOf), totalCount: 2 });
    await page.respondToReview(job);

    await page.respondWithDetails(otherJob);
    expect(page.shownJobTitle).toBe(otherJob.title);
  });

  it('shows a saved review when the job list could not be loaded', async () => {
    const { page, job } = await openTwoJobs();
    await page.typeTitleFilter('x');
    const [listRequest] = await page.takeJobsRequests();
    listRequest.flush(null, { status: 503, statusText: 'Service Unavailable' });
    await page.stable();
    page.clickReviewButton('Applied');
    // Angular reports an error in the code that runs after the save only in the console.
    const consoleError = vi.spyOn(console, 'error');

    try {
      page.clickReviewButton('Save');
      await page.respondToReview(job);

      expect(consoleError).not.toHaveBeenCalled();
    } finally {
      consoleError.mockRestore();
    }

    expect(page.currentReview).toEqual(['Current: Applied']);
    expect(page.reviewMessages).not.toContain(SAVE_ERROR);
    expect(page.list.textContent).toContain('Could not load jobs.');
  });

  it('stays on the job when a save fails after another job was selected', async () => {
    const { page, job, otherJob } = await openTwoJobs();
    page.clickReviewButton('Applied');
    page.clickReviewButton('Save');
    await page.selectJob(otherJob);

    await page.failReview(job);

    expect(page.shownJobTitle).toBe(job.title);
    expect(page.reviewMessages).toContain(SAVE_ERROR);
  });

  it('still saves a status when the skip reasons cannot be loaded', async () => {
    const job = createJob(1, { review: SKIPPED });
    const page = await AppPage.openWithFailedOptions(job);
    expect(page.reviewMessages).toContain('Could not load skip reasons.');

    page.clickReviewButton('Applied');
    page.clickReviewButton('Save');
    await page.respondToReview(job);

    expect(page.chosenReviewButtons).toEqual(['Applied']);
  });
});

/** Opens the app with two jobs and shows the details of the first one. */
async function openTwoJobs(): Promise<{ page: AppPage; job: JobDetail; otherJob: JobDetail }> {
  const job = createJob(1);
  const otherJob = createJob(2);
  const page = await AppPage.openWithJobs(job, otherJob);
  await page.selectJob(job);
  await page.respondWithDetails(job);

  return { page, job, otherJob };
}
