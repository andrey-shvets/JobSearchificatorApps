import { Component, model } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { JobsQuery, SORT_FIELDS } from './jobs-query';

/** The controls that set the order of the job list. */
@Component({
  selector: 'app-job-sort',
  imports: [MatButtonModule, MatFormFieldModule, MatSelectModule],
  styleUrl: './job-sort.css',
  templateUrl: './job-sort.html',
})
export class JobSort {
  readonly query = model.required<JobsQuery>();

  protected readonly fields = SORT_FIELDS;

  /** Each field starts in its natural order. */
  protected sortBy(sort: string): void {
    this.query.update((query) => ({ ...query, sort, reverse: false }));
  }

  protected toggleReverse(): void {
    this.query.update((query) => ({ ...query, reverse: !query.reverse }));
  }
}
