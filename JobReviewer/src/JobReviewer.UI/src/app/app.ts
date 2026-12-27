import { DatePipe } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { MatToolbarModule } from '@angular/material/toolbar';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { getVersionResource } from './api/api';
import { JobFilters } from './job-filters';
import { jobIdOf, jobLink } from './job-link';
import { JobSort } from './job-sort';
import { evaluationLabel } from './jobs';
import { JobsStore } from './jobs-store';

@Component({
  selector: 'app-root',
  imports: [DatePipe, JobFilters, JobSort, MatToolbarModule, RouterLink, RouterOutlet],
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly store = inject(JobsStore);

  protected readonly version = getVersionResource();

  protected readonly evaluationLabel = evaluationLabel;

  protected readonly jobLink = jobLink;

  private readonly router = inject(Router);

  /** Compared by ID, because the title part of an opened link may differ. */
  protected readonly openJobId = computed(() => {
    const address = this.router.lastSuccessfulNavigation()?.finalUrl?.toString();

    return address === undefined ? undefined : jobIdOf(address);
  });
}
