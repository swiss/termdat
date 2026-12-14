import {AsyncPipe, KeyValuePipe} from '@angular/common';
import {ChangeDetectionStrategy, Component, EventEmitter, Input, OnChanges, Output} from '@angular/core';
import {FormArray, FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators} from '@angular/forms';
import {MatButton} from '@angular/material/button';
import {MatDivider} from '@angular/material/divider';
import {MatError, MatFormField, MatLabel} from '@angular/material/form-field';
import {MatIcon} from '@angular/material/icon';
import {MatInput} from '@angular/material/input';
import {TranslatePipe} from '@ngx-translate/core';
import {ObButtonDirective, ObUnsavedChangesDirective} from '@oblique/oblique';
import {DomainModification} from 'api/DomainModification';
import {LanguageDescription} from 'api/LanguageDescription';
import {SubjectModification} from 'api/SubjectModification';
import {Observable, of} from 'rxjs';
import {catchError, shareReplay, take} from 'rxjs/operators';
import {TermdatClassificationDomainForm, TermdatClassificationDomainFormComponent} from '../domain-form/domain-form.component';
import {TermdatClassificationService} from '../termdat-classification.service';

export type TermdatClassificationSubjectForm = FormGroup<{
    id: FormControl<number | null | undefined>;
    descriptionDe: FormControl<string | null>;
    descriptionFr: FormControl<string | null>;
    descriptionEn: FormControl<string | null>;
    descriptionRm: FormControl<string | null>;
    descriptionIt: FormControl<string | null>;
    domains: FormArray<TermdatClassificationDomainForm>;
}>;

@Component({
    selector: 'td-classification-subject-form',
    templateUrl: './subject-form.component.html',
    styleUrls: ['./subject-form.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [
        MatButton,
        ObButtonDirective,
        MatIcon,
        ReactiveFormsModule,
        MatFormField,
        MatLabel,
        MatInput,
        MatError,
        TermdatClassificationDomainFormComponent,
        MatDivider,
        AsyncPipe,
        KeyValuePipe,
        TranslatePipe,
        ObUnsavedChangesDirective,
    ],
})
export class TermdatClassificationSubjectFormComponent implements OnChanges {
    @Input() titleTranslateKey!: string;
    @Input() set subject(value: SubjectModification) {
        this.form.reset({
            id: value.id,
            descriptionDe: value.descriptionDe,
            descriptionFr: value.descriptionFr,
            descriptionEn: value.descriptionEn,
            descriptionRm: value.descriptionRm,
            descriptionIt: value.descriptionIt,
            domains: [],
        });

        value.domains.forEach(item => this.domains.push(this.createDomainForm(item)));

        this.handleFormState();
    }
    @Input() disabledSubjectForm = false;
    @Input() disabledDomainForm = false;
    @Output() readonly saved = new EventEmitter<SubjectModification>();
    @Output() readonly canceled = new EventEmitter<void>();

    readonly form: TermdatClassificationSubjectForm;
    readonly domains: FormArray<TermdatClassificationDomainForm>;
    readonly descriptions$: Observable<LanguageDescription[]>;

    constructor(
        private readonly formBuilder: FormBuilder,
        private readonly termdatClassificationService: TermdatClassificationService
    ) {
        this.form = this.formBuilder.group({
            id: this.formBuilder.control<number | undefined>({value: undefined, disabled: true}),
            descriptionDe: this.formBuilder.control<string | null>('', [Validators.maxLength(1000), Validators.required]),
            descriptionFr: this.formBuilder.control<string | null>('', [Validators.maxLength(1000), Validators.required]),
            descriptionEn: this.formBuilder.control<string | null>('', [Validators.maxLength(1000), Validators.required]),
            descriptionRm: this.formBuilder.control<string | null>('', [Validators.maxLength(1000), Validators.required]),
            descriptionIt: this.formBuilder.control<string | null>('', [Validators.maxLength(1000), Validators.required]),
            domains: this.formBuilder.array<TermdatClassificationDomainForm>([]),
        });
        this.domains = this.form.controls.domains;

        this.descriptions$ = this.termdatClassificationService.getDomainLanguageDescriptions().pipe(
            catchError(() => of([])),
            shareReplay(1)
        );

        // Initially preload descriptions
        this.descriptions$.pipe(take(1)).subscribe();
    }

    ngOnChanges(): void {
        this.handleFormState();
    }

    toUppercase(event: Event, controlsName: keyof LanguageDescription) {
        const inputValue = (event.target as HTMLInputElement)?.value;
        this.form.controls[controlsName].patchValue(inputValue.toUpperCase());
    }

    save(): void {
        this.form.markAllAsTouched();
        if (this.form.invalid) {
            return;
        }
        // The required validators make sure the descriptions are set.
        this.saved.emit(this.form.getRawValue() as SubjectModification);
    }

    addDomain(): void {
        this.domains.push(
            this.createDomainForm({
                id: undefined,
                subjectId: undefined,
                descriptionDe: '',
                descriptionFr: '',
                descriptionEn: '',
                descriptionRm: '',
                descriptionIt: '',
            })
        );

        this.handleFormState();
    }

    removeDomain(index: number): void {
        const item = this.domains.at(index);
        if (item.controls.id.value) {
            return;
        }

        this.domains.removeAt(index);
    }

    private handleFormState(): void {
        if (this.disabledSubjectForm) {
            this.form.disable();
        } else {
            this.form.enable();
            this.form.controls.id.disable(); // Id is never editable
        }

        this.domains.controls.forEach(control => {
            if (this.disabledDomainForm && control.controls.id.value) {
                control.disable();
            } else {
                control.enable();

                // Ids are never editable
                control.controls.id.disable();
                control.controls.subjectId.disable();
            }
        });
    }

    private createDomainForm(domain: DomainModification): TermdatClassificationDomainForm {
        return this.formBuilder.group({
            id: this.formBuilder.control<number | undefined>({value: domain.id, disabled: true}),
            subjectId: this.formBuilder.control<number | undefined>({value: domain.subjectId, disabled: true}),
            descriptionDe: this.formBuilder.control<string | null>(domain.descriptionDe, [Validators.maxLength(1000), Validators.required]),
            descriptionFr: this.formBuilder.control<string | null>(domain.descriptionFr, [Validators.maxLength(1000), Validators.required]),
            descriptionEn: this.formBuilder.control<string | null>(domain.descriptionEn, [Validators.maxLength(1000), Validators.required]),
            descriptionRm: this.formBuilder.control<string | null>(domain.descriptionRm, [Validators.maxLength(1000), Validators.required]),
            descriptionIt: this.formBuilder.control<string | null>(domain.descriptionIt, [Validators.maxLength(1000), Validators.required]),
        });
    }
}
