import {
  afterRenderEffect,
  Component,
  computed,
  ElementRef,
  input,
  linkedSignal,
  model,
  viewChild,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { OptionsResponse } from './api/api';
import { JobsQuery } from './jobs-query';

const TYPING_PAUSE_MS = 300;

@Component({
  selector: 'app-job-filters',
  imports: [MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  styleUrl: './job-filters.css',
  templateUrl: './job-filters.html',
})
export class JobFilters {
  readonly query = model.required<JobsQuery>();

  /** The choices of the filters; undefined until they are loaded. */
  readonly choices = input<OptionsResponse>();

  /** Whether the choices could not be loaded. */
  readonly failed = input(false);

  /** The choices to show: a selected value that is not offered comes last, so that it can be cleared. */
  protected readonly shownChoices = computed(() => {
    const choices = this.choices();
    const query = this.query();

    return {
      verdict: withSelected(choices?.verdictFilters, query.verdict),
      titleType: withSelected(choices?.titleTypes, query.titleType),
      workplaceType: withSelected(choices?.workplaceTypes, query.workplaceType),
      reviewStatus: withSelected(choices?.reviewStatuses, query.reviewStatus),
    };
  });

  /** The text in the field; it reaches the filter, trimmed, after a pause in typing. */
  protected readonly title = linkedSignal<string, string>({
    source: () => this.query().title,
    computation: (title, previous) => (previous?.value.trim() === title ? previous.value : title),
  });

  private typingPause?: ReturnType<typeof setTimeout>;

  private readonly fetchedFrom = viewChild.required<ElementRef<HTMLInputElement>>('fetchedFrom');

  private readonly fetchedTo = viewChild.required<ElementRef<HTMLInputElement>>('fetchedTo');

  constructor() {
    afterRenderEffect({
      write: () => {
        showDate(this.fetchedFrom().nativeElement, this.query().fetchedFrom);
        showDate(this.fetchedTo().nativeElement, this.query().fetchedTo);
      },
    });
  }

  protected change(values: Partial<JobsQuery>): void {
    this.query.update((query) => ({ ...query, ...values }));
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

function withSelected(offered: string[] = [], selected: string[]): string[] {
  return [...new Set([...offered, ...selected])];
}

/** Writes only a different date: writing the same empty value would erase a date that is partly typed. */
function showDate(field: HTMLInputElement, date: string): void {
  if (field.value !== date) field.value = date;
}
