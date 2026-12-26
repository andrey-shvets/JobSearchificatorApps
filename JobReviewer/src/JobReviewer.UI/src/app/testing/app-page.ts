import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { JobDetail, JobListItem, OptionsResponse } from '../api/api';
import { App } from '../app';

/** The rendered app with a mocked API: answers its requests and reads what the user sees. */
export class AppPage {
  private readonly http: HttpTestingController;
  private readonly fixture: ComponentFixture<App>;

  private constructor() {
    TestBed.configureTestingModule({ imports: [App], providers: [provideHttpClientTesting()] });
    this.http = TestBed.inject(HttpTestingController);
    this.fixture = TestBed.createComponent(App);
    this.fixture.detectChanges();
    const options: OptionsResponse = {
      reviewStatuses: [],
      verdictFilters: [],
      titleTypes: [],
      workplaceTypes: [],
      skipReasons: [],
      titleTypeChoices: [],
    };
    // The filters load their choices when the page opens.
    this.http.match('/api/options').forEach((request) => request.flush(options));
  }

  /** Renders the app; the job list request stays pending. */
  static open(): AppPage {
    return new AppPage();
  }

  static async openWithJobs(...jobs: JobListItem[]): Promise<AppPage> {
    const page = AppPage.open();
    await page.respondWithJobs(jobs);

    return page;
  }

  /** Opens the app with one job and shows its details. */
  static async openWithDetails(job: JobDetail): Promise<AppPage> {
    const page = await AppPage.openWithJobs(job);
    page.selectJob(job);
    await page.respondWithDetails(job);

    return page;
  }

  get header(): HTMLElement {
    return this.find('mat-toolbar');
  }

  get list(): HTMLElement {
    return this.find('[aria-label="Jobs"]');
  }

  get details(): HTMLElement {
    return this.find('[aria-label="Job details"]');
  }

  get selectedJobTitles(): string[] {
    return textsOf(this.list, '[aria-pressed="true"] .title');
  }

  async respondWithJobs(items: JobListItem[], totalCount = items.length): Promise<void> {
    this.http.expectOne('/api/jobs').flush({ items, totalCount });
    await this.fixture.whenStable();
  }

  get titleFilterText(): string {
    return this.titleFilter.value;
  }

  /** The button that clears the title filter; null when it is not shown. */
  get clearTitleButton(): HTMLButtonElement | null {
    return this.filters.querySelector('button[aria-label="Clear title"]');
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
  selectJob(job: JobListItem): void {
    const cards = Array.from(this.list.querySelectorAll('button'));
    const card = cards.find((button) => button.textContent.includes(job.title));

    if (!card) throw new Error(`No card with the title "${job.title}".`);

    card.click();
    this.fixture.detectChanges();
  }

  async respondWithDetails(job: JobDetail): Promise<void> {
    this.http.expectOne(`/api/jobs/${job.id}`).flush(job);
    await this.fixture.whenStable();
  }

  async failDetails(job: JobListItem): Promise<void> {
    await this.fail(`/api/jobs/${job.id}`);
  }

  private async fail(url: string): Promise<void> {
    this.http.expectOne(url).flush(null, { status: 503, statusText: 'Service Unavailable' });
    await this.fixture.whenStable();
  }

  private find(selector: string): HTMLElement {
    const root: HTMLElement = this.fixture.nativeElement;
    const element = root.querySelector<HTMLElement>(selector);

    if (!element) throw new Error(`No element matches ${selector}.`);

    return element;
  }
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
