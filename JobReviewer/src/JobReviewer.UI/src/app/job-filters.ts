import { httpResource } from '@angular/common/http';
import { Component, model, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { JobsFilter, Options } from './jobs';

const TYPING_PAUSE_MS = 300;

@Component({
  selector: 'app-job-filters',
  imports: [MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  styleUrl: './job-filters.css',
  templateUrl: './job-filters.html',
})
export class JobFilters {
  readonly filter = model.required<JobsFilter>();

  protected readonly options = httpResource<Options>(() => '/api/options');

  /** The text in the field; it reaches the filter after a pause in typing. */
  protected readonly title = signal('');

  private typingPause?: ReturnType<typeof setTimeout>;

  protected change(values: Partial<JobsFilter>): void {
    this.filter.update((filter) => ({ ...filter, ...values }));
  }

  protected typeTitle(title: string): void {
    this.title.set(title);
    clearTimeout(this.typingPause);
    this.typingPause = setTimeout(() => this.change({ title: title.trim() }), TYPING_PAUSE_MS);
  }

  protected clearTitle(): void {
    clearTimeout(this.typingPause);
    this.title.set('');
    this.change({ title: '' });
  }
}
