import { RouterStateSnapshot, Routes } from '@angular/router';
import { APP_TITLE, JobDetails } from './job-details';
import { jobIdOf } from './job-link';
import { NoJob } from './no-job';

export const routes: Routes = [
  { path: '', pathMatch: 'full', title: APP_TITLE, component: NoJob },
  {
    path: 'jobs/:idAndTitle',
    component: JobDetails,
    canDeactivate: [
      (details: JobDetails, _route: unknown, _state: unknown, nextState: RouterStateSnapshot) =>
        details.canLeave(jobIdOf(nextState.url)),
    ],
  },
  { path: '**', redirectTo: '' },
];
