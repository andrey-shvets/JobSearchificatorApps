import { Component } from '@angular/core';

/** Shown in place of the job details while no job is open. */
@Component({
  selector: 'app-no-job',
  template: '<p class="message">Select a job to see its details.</p>',
})
export class NoJob {}
