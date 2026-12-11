import {CdkTextareaAutosize} from '@angular/cdk/text-field';
import {KeyValuePipe} from '@angular/common';
import {Component, EventEmitter, Input, Output, ChangeDetectionStrategy} from '@angular/core';
import {FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators} from '@angular/forms';
import {MatButton} from '@angular/material/button';
import {MatError, MatFormField, MatLabel} from '@angular/material/form-field';
import {MatIcon} from '@angular/material/icon';
import {MatInput} from '@angular/material/input';
import {RouterLink} from '@angular/router';
import {TranslatePipe} from '@ngx-translate/core';
import {ObButtonDirective, ObUnsavedChangesDirective} from '@oblique/oblique';
import {OfficeModification} from 'api/OfficeModification';

export type OfficeForm = FormGroup<{
    id: FormControl<number | null>;
    code: FormControl<string | null>;
    descriptionDe: FormControl<string | null>;
    descriptionFr: FormControl<string | null>;
    descriptionIt: FormControl<string | null>;
    descriptionRm: FormControl<string | null>;
    descriptionEn: FormControl<string | null>;
}>;

@Component({
    selector: 'td-office-form',
    templateUrl: './office-form.component.html',
    styleUrls: ['./office-form.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [
        MatButton,
        ObButtonDirective,
        MatIcon,
        RouterLink,
        ReactiveFormsModule,
        MatFormField,
        MatLabel,
        MatInput,
        MatError,
        CdkTextareaAutosize,
        KeyValuePipe,
        TranslatePipe,
        ObUnsavedChangesDirective,
    ],
})
export class OfficeFormComponent {
    form: OfficeForm;

    @Input() titleTranslateKey!: string;
    @Input() set office(value: OfficeModification) {
        this.form.reset(value);
    }
    @Output() readonly saved = new EventEmitter<OfficeModification>();

    constructor(private readonly formBuilder: FormBuilder) {
        this.form = this.formBuilder.group({
            id: this.formBuilder.control<number | null>({value: null, disabled: true}),
            code: this.formBuilder.control<string | null>('', Validators.maxLength(5)),
            descriptionDe: this.formBuilder.control<string | null>(''),
            descriptionFr: this.formBuilder.control<string | null>(''),
            descriptionIt: this.formBuilder.control<string | null>(''),
            descriptionRm: this.formBuilder.control<string | null>(''),
            descriptionEn: this.formBuilder.control<string | null>(''),
        });
    }

    save(): void {
        if (this.form.invalid) {
            return;
        }

        const office = this.form.value as OfficeModification;

        this.saved.emit(office);
    }
}
