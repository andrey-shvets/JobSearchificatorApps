import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';

/** No answer (Back) keeps the job open. */
export type UnsavedReviewAnswer = 'save' | 'discard' | undefined;

/** The window shown when another job is selected before the review is saved. */
@Component({
  selector: 'app-unsaved-review',
  imports: [MatButtonModule, MatDialogModule],
  template: `
    <h2 mat-dialog-title>The review is not saved.</h2>
    <mat-dialog-actions align="end">
      <button matButton type="button" mat-dialog-close>Back</button>
      <button matButton type="button" mat-dialog-close="discard">Discard</button>
      <button matButton="filled" type="button" mat-dialog-close="save" [disabled]="!data.canSave">
        Save
      </button>
    </mat-dialog-actions>
  `,
})
export class UnsavedReview {
  protected readonly data = inject<{ canSave: boolean }>(MAT_DIALOG_DATA);
}
