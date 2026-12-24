import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { App } from '../app';
import { JobDetail, JobListItem } from '../jobs';

/** The rendered app with a mocked API: answers its requests and reads what the user sees. */
export class AppPage {
  private readonly http: HttpTestingController;
  private readonly fixture: ComponentFixture<App>;

  private constructor() {
    TestBed.configureTestingModule({ imports: [App], providers: [provideHttpClientTesting()] });
    this.http = TestBed.inject(HttpTestingController);
    this.fixture = TestBed.createComponent(App);
    this.fixture.detectChanges();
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
