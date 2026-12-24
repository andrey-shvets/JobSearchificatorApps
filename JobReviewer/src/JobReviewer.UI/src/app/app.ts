import { DatePipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import { JobDetail, JobList, JobListItem } from './jobs';

@Component({
  selector: 'app-root',
  imports: [DatePipe, MatButtonModule, MatToolbarModule],
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly selectedId = signal<number | undefined>(undefined);

  protected readonly jobs = httpResource<JobList>(() => '/api/jobs');

  // No request is sent while the URL is undefined.
  protected readonly job = httpResource<JobDetail>(() => {
    const id = this.selectedId();

    return id === undefined ? undefined : `/api/jobs/${id}`;
  });

  protected evaluationLabel(job: JobListItem): string {
    if (job.evaluationStatus === null) return 'not evaluated';
    if (job.evaluationStatus === 'failed') return 'evaluation failed';

    return `${job.verdict ?? 'no verdict'} ${job.evaluationScore ?? ''}`.trim();
  }
}
