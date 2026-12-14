import {CdkScrollable} from '@angular/cdk/scrolling';
import {ChangeDetectionStrategy, Component, inject} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {FormBuilder, ReactiveFormsModule} from '@angular/forms';
import {MatOption} from '@angular/material/autocomplete';
import {MatButton, MatIconButton} from '@angular/material/button';
import {MatDialogActions, MatDialogClose, MatDialogContent, MatDialogRef, MatDialogTitle} from '@angular/material/dialog';
import {MatFormField} from '@angular/material/form-field';
import {MatIcon} from '@angular/material/icon';
import {MatSelect} from '@angular/material/select';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {catchError, EMPTY, merge, of, switchMap} from 'rxjs';
import {EntryTemplateService} from '../../shared/entry-template/entry-template.service';

@Component({
    selector: 'td-entry-template-selection-dialog',
    templateUrl: './entry-template-selection-dialog.component.html',
    styleUrls: ['./entry-template-selection-dialog.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [
        MatDialogTitle,
        MatIconButton,
        MatDialogClose,
        MatIcon,
        CdkScrollable,
        MatDialogContent,
        ReactiveFormsModule,
        MatFormField,
        MatSelect,
        MatOption,
        MatDialogActions,
        MatButton,
        TranslatePipe,
    ],
})
export class EntryTemplateSelectionDialogComponent {
    private readonly translateService = inject(TranslateService);
    private readonly entryTemplateService = inject(EntryTemplateService);
    private readonly formBuilder = inject(FormBuilder);
    private readonly dialogRef = inject<MatDialogRef<EntryTemplateSelectionDialogComponent>>(MatDialogRef);

    readonly templateSelectionForm = this.formBuilder.group({
        entryTemplateId: this.formBuilder.control<number | null>(null),
    });
    readonly entryTemplates = toSignal(
        merge(of(undefined), this.translateService.onLangChange).pipe(
            switchMap(() => this.entryTemplateService.getEntryTemplates().pipe(catchError(() => EMPTY)))
        ),
        {initialValue: []}
    );

    selectTemplate(): void {
        const templateId = this.templateSelectionForm.controls.entryTemplateId.value;

        if (templateId !== null) {
            this.dialogRef.close(templateId);
        }
    }
}
