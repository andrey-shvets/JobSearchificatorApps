import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { JobDetail, OptionsResponse } from '../api/api';
import { App } from '../app';
import { appConfig } from '../app.config';
import { listItemOf } from './job-data';

/** What the request for the choices returns; `pending` leaves it unanswered. */
type Choices =
  | Partial<Pick<OptionsResponse, 'skipReasons' | 'titleTypeChoices' | 'titleTypes'>>
  | 'pending'
  | 'failed';

/** The version the API returns; `pending` leaves the request unanswered. */
type Version = { number: string } | 'pending' | 'failed';

/** The rendered app with a mocked API: answers its requests and reads what the user sees. */
export class AppPage {
  private readonly http: HttpTestingController;
  private readonly fixture: ComponentFixture<App>;

  private constructor(choices: Choices, version: Version) {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...appConfig.providers, provideHttpClientTesting()],
    });
    this.http = TestBed.inject(HttpTestingController);
    this.fixture = TestBed.createComponent(App);
    TestBed.inject(Router).initialNavigation();
    this.fixture.detectChanges();
    this.answerVersion(version);
    // The app loads the choices when the page opens.
    const optionsRequests = this.http.match('/api/options');

    if (choices === 'pending') return;

    if (choices === 'failed') {
      optionsRequests.forEach((request) =>
        request.flush(null, { status: 503, statusText: 'Service Unavailable' }),
      );

      return;
    }

    const options: OptionsResponse = {
      reviewStatuses: [],
      verdictFilters: [],
      titleTypes: [],
      workplaceTypes: [],
      skipReasons: [],
      titleTypeChoices: [],
      ...choices,
    };
    optionsRequests.forEach((request) => request.flush(options));
  }

  /** Renders the app; the job list request stays pending. */
  static open(
    choices: Choices = { skipReasons: [] },
    version: Version = { number: '0.1.1' },
  ): AppPage {
    return new AppPage(choices, version);
  }

  /** Renders the app with a loaded job list. */
  static async openWithVersion(version: Version): Promise<AppPage> {
    const page = AppPage.open({ skipReasons: [] }, version);
    await page.respondWithJobs([]);

    return page;
  }

  static async openWithJobs(...jobs: JobDetail[]): Promise<AppPage> {
    const page = AppPage.open();
    await page.respondWithJobs(jobs);

    return page;
  }

  /** Opens the app with one job and shows its details. */
  static async openWithDetails(job: JobDetail, skipReasons: string[] = []): Promise<AppPage> {
    const page = AppPage.open({ skipReasons });
    await page.showDetails(job);

    return page;
  }

  /** Opens the app with one job and shows its details; the choices could not be loaded. */
  static async openWithFailedOptions(job: JobDetail): Promise<AppPage> {
    const page = AppPage.open('failed');
    await page.showDetails(job);

    return page;
  }

  get header(): HTMLElement {
    return this.find('mat-toolbar');
  }

  get headerTexts(): string[] {
    return textsOf(this.header, 'h1, span');
  }

  get list(): HTMLElement {
    return this.find('[aria-label="Jobs"]');
  }

  get details(): HTMLElement {
    return this.find('[aria-label="Job details"]');
  }

  get review(): HTMLElement {
    return this.find('[aria-label="Review"]');
  }

  get note(): HTMLTextAreaElement {
    return this.review.querySelector('textarea')!;
  }

  get reviewButtonNames(): string[] {
    return textsOf(this.review, 'button');
  }

  get reviewMessages(): string[] {
    return textsOf(this.review, 'p');
  }

  /** The line with the saved review; empty when it is not shown. */
  get currentReview(): string[] {
    return this.reviewMessages.filter((text) => text.startsWith('Current: '));
  }

  get chosenReviewButtons(): string[] {
    return textsOf(this.review, 'button[aria-pressed="true"]');
  }

  /** The saved choice, marked while a different one is chosen. */
  get previousReviewButtons(): string[] {
    return textsOf(this.review, 'button[title="Saved choice"]');
  }

  get isSaveEnabled(): boolean {
    return !this.disabledReviewButtons.includes('Save');
  }

  /** The window shown when another job is selected before the review is saved; null when it is closed. */
  get unsavedReviewWindow(): HTMLElement | null {
    return document.querySelector('mat-dialog-container');
  }

  get shownJobTitle(): string {
    return textsOf(this.details, 'h2')[0];
  }

  get filterMessages(): string[] {
    return textsOf(this.filters, 'p');
  }

  /** Labels of the filters that cannot be used. */
  get disabledFilters(): string[] {
    const fields = Array.from(this.filters.querySelectorAll('mat-form-field'));
    const disabledFields = fields.filter((field) =>
      field.querySelector('[aria-disabled="true"], input:disabled'),
    );

    return disabledFields.map((field) => field.querySelector('mat-label')!.textContent.trim());
  }

  get disabledReviewButtons(): string[] {
    return textsOf(this.review, 'button:disabled');
  }

  get selectedJobTitles(): string[] {
    return textsOf(this.list, '[aria-current="page"] .title');
  }

  async respondWithJobs(jobs: JobDetail[], totalCount = jobs.length): Promise<void> {
    const items = jobs.map(listItemOf);
    this.http.expectOne('/api/jobs').flush({ items, totalCount });
    await this.settle();
  }

  get titleFilterText(): string {
    return this.titleFilter.value;
  }

  /** The button that clears the title filter; null when it is not shown. */
  get clearTitleButton(): HTMLButtonElement | null {
    return this.filters.querySelector('button[aria-label="Clear title"]');
  }

  private get copyLinkButton(): HTMLButtonElement {
    return this.find('.links button') as HTMLButtonElement;
  }

  private get filters(): HTMLElement {
    return this.find('[aria-label="Job filters"]');
  }

  private get titleFilter(): HTMLInputElement {
    return this.filters.querySelector<HTMLInputElement>('input[type="text"]')!;
  }

  /** Types into the title filter letter by letter, faster than the pause that starts a request. */
  async typeTitleFilter(text: string): Promise<void> {
    const timeBetweenLetters = 20;
    const input = this.titleFilter;

    for (const letter of text) {
      input.value += letter;
      input.dispatchEvent(new Event('input'));
      TestBed.tick();
      await new Promise((resolve) => setTimeout(resolve, timeBetweenLetters));
    }
  }

  /** Enters a date in the filter with the given label. */
  enterDateFilter(label: 'Fetched from' | 'Fetched to', date: string): void {
    const fields = Array.from(this.filters.querySelectorAll('mat-form-field'));
    const field = fields.find((element) => element.textContent.includes(label))!;
    const input = field.querySelector('input')!;

    input.value = date;
    input.dispatchEvent(new Event('change'));
    TestBed.tick();
  }

  expectNoJobsRequest(): void {
    this.http.expectNone((request) => request.url.split('?')[0] === '/api/jobs');
  }

  /** Waits for job list requests and takes them, so each is returned only once. */
  async takeJobsRequests(): Promise<TestRequest[]> {
    return vi.waitFor(() => {
      const requests = this.http.match((request) => request.url.split('?')[0] === '/api/jobs');

      if (requests.length === 0) throw new Error('No request for the job list.');

      return requests;
    });
  }

  async stable(): Promise<void> {
    await this.fixture.whenStable();
  }

  async failJobs(): Promise<void> {
    await this.fail('/api/jobs');
  }

  /** Clicks the job's card; the details request stays pending. */
  async selectJob(job: JobDetail): Promise<void> {
    this.cardOf(job).click();
    await this.settle();
  }

  cardOf(job: JobDetail): HTMLAnchorElement {
    const cards = Array.from(this.list.querySelectorAll('a'));
    const card = cards.find((link) => link.textContent.includes(job.title));

    if (!card) throw new Error(`No card with the title "${job.title}".`);

    return card;
  }

  get titleTypeButton(): HTMLButtonElement {
    return this.find('button[aria-label^="Title type:"]') as HTMLButtonElement;
  }

  /** Opens the menu of title types and chooses one; the save request stays pending. */
  async chooseTitleType(titleType: string): Promise<void> {
    this.titleTypeButton.click();
    await this.settle();
    const items = Array.from(document.querySelectorAll<HTMLElement>('[role="menuitemradio"]'));
    items.find((item) => item.textContent.trim() === titleType)!.click();
    await this.settle();
  }

  async respondToTitleType(job: JobDetail): Promise<void> {
    this.http
      .expectOne({ method: 'PUT', url: `/api/jobs/${job.id}/title-type` })
      .flush(null, { status: 204, statusText: 'No Content' });
    await this.settle();
  }

  async failTitleType(job: JobDetail): Promise<void> {
    await this.fail(`/api/jobs/${job.id}/title-type`);
  }

  /** Opens the title type filter and returns its choices. */
  async readTitleTypeFilterChoices(): Promise<string[]> {
    const fields = Array.from(this.filters.querySelectorAll('mat-form-field'));
    const field = fields.find((element) => element.textContent.includes('Title type'))!;
    field.querySelector<HTMLElement>('.mat-mdc-select-trigger')!.click();
    await this.settle();

    return textsOf(document.body, 'mat-option');
  }

  /** Opens the list of sort fields and chooses one. */
  async chooseSort(field: string): Promise<void> {
    this.find('app-job-sort .mat-mdc-select-trigger').click();
    await this.settle();
    const options = Array.from(document.querySelectorAll<HTMLElement>('mat-option'));
    options.find((option) => option.textContent.trim() === field)!.click();
    await this.settle();
  }

  reverseOrder(): void {
    this.find('app-job-sort button[aria-label="Reverse order"]').click();
  }

  /** Opens an address of the app, as a link does. */
  async openAddress(address: string): Promise<void> {
    void TestBed.inject(Router).navigateByUrl(address);
    await this.settle();
  }

  get copyLinkButtonName(): string {
    return this.copyLinkButton.textContent.trim();
  }

  /** The error about copying the link, as announced to screen readers; null when it is not shown. */
  get copyLinkError(): string | null {
    return this.details.querySelector('.links + [role="alert"]')?.textContent.trim() ?? null;
  }

  /** Clicks the button and waits until the link is copied or refused. */
  async copyLink(): Promise<void> {
    this.copyLinkButton.click();
    await Promise.resolve();
    this.fixture.detectChanges();
  }

  /** Renders changes made by a timer. */
  render(): void {
    this.fixture.detectChanges();
  }

  typeNote(text: string): void {
    this.note.value = text;
    this.note.dispatchEvent(new Event('input'));
    this.fixture.detectChanges();
  }

  /** Clicks a button of the review; after Save, the request stays pending. */
  clickReviewButton(name: string): void {
    this.clickButton(this.review, name);
  }

  /** Clicks a button of the window and waits until it is closed. */
  async clickUnsavedReviewButton(name: string): Promise<void> {
    this.clickButton(this.unsavedReviewWindow!, name);
    await vi.waitFor(() => expect(this.unsavedReviewWindow).toBeNull());
    await this.settle();
  }

  /** Takes the request that saves the review, without responding to it. */
  takeReviewRequest(job: JobDetail): TestRequest {
    return this.http.expectOne({ method: 'PATCH', url: `/api/jobs/${job.id}/review` });
  }

  expectNoSaveRequest(): void {
    this.http.expectNone((request) => request.method !== 'GET');
  }

  async respondToReview(job: JobDetail): Promise<void> {
    this.http
      .expectOne({ method: 'PATCH', url: `/api/jobs/${job.id}/review` })
      .flush(null, { status: 204, statusText: 'No Content' });
    await this.settle();
  }

  async failReview(job: JobDetail): Promise<void> {
    await this.fail(`/api/jobs/${job.id}/review`);
  }

  async respondWithDetails(job: JobDetail): Promise<void> {
    this.http.expectOne(`/api/jobs/${job.id}`).flush(job);
    await this.fixture.whenStable();
  }

  /** Like respondWithDetails, but does not wait for other pending requests. */
  async showLoadedDetails(job: JobDetail): Promise<void> {
    this.http.expectOne(`/api/jobs/${job.id}`).flush(job);
    await this.settle();
  }

  async failDetails(job: JobDetail): Promise<void> {
    await this.fail(`/api/jobs/${job.id}`);
  }

  async respondWithUnknownJob(id: number): Promise<void> {
    this.http.expectOne(`/api/jobs/${id}`).flush(null, { status: 404, statusText: 'Not Found' });
    await this.settle();
  }

  private answerVersion(version: Version): void {
    const request = this.http.expectOne('/api/version');

    if (version === 'pending') return;

    if (version === 'failed') {
      request.flush(null, { status: 503, statusText: 'Service Unavailable' });

      return;
    }

    request.flush({ version: version.number });
  }

  private clickButton(container: HTMLElement, name: string): void {
    const buttons = Array.from(container.querySelectorAll('button'));
    const button = buttons.find((element) => element.textContent.trim() === name);

    if (!button) throw new Error(`No button "${name}".`);

    button.click();
    this.fixture.detectChanges();
  }

  /** Lets promises finish and renders the result. Unlike whenStable, it does not wait for pending requests. */
  private async settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    this.fixture.detectChanges();
  }

  private async showDetails(job: JobDetail): Promise<void> {
    await this.respondWithJobs([job]);
    await this.selectJob(job);
    await this.respondWithDetails(job);
  }

  private async fail(url: string): Promise<void> {
    this.http.expectOne(url).flush(null, { status: 503, statusText: 'Service Unavailable' });
    await this.settle();
  }

  private find(selector: string): HTMLElement {
    const root: HTMLElement = this.fixture.nativeElement;
    const element = root.querySelector<HTMLElement>(selector);

    if (!element) throw new Error(`No element matches ${selector}.`);

    return element;
  }
}

/** Whether the browser would warn when the page is closed now. */
export function isClosingPrevented(): boolean {
  const event = new Event('beforeunload', { cancelable: true });
  window.dispatchEvent(event);

  return event.defaultPrevented;
}

export function tagsOf(container: HTMLElement): string[] {
  return textsOf(container, '.tag');
}

export function sectionHeadingsOf(container: HTMLElement): string[] {
  return textsOf(container, 'h3, h4');
}

function textsOf(container: HTMLElement, selector: string): string[] {
  return Array.from(container.querySelectorAll(selector), (element) => element.textContent.trim());
}
