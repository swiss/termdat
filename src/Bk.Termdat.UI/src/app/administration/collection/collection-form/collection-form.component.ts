import {CdkTextareaAutosize} from '@angular/cdk/text-field';
import {KeyValuePipe} from '@angular/common';
import {ChangeDetectionStrategy, Component, DestroyRef, EventEmitter, inject, Input, OnInit, Output} from '@angular/core';
import {takeUntilDestroyed, toSignal} from '@angular/core/rxjs-interop';
import {FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators} from '@angular/forms';
import {MatOption} from '@angular/material/autocomplete';
import {MatButton} from '@angular/material/button';
import {MatError, MatFormField, MatLabel} from '@angular/material/form-field';
import {MatIcon} from '@angular/material/icon';
import {MatInput} from '@angular/material/input';
import {MatSelect} from '@angular/material/select';
import {MatSlideToggle} from '@angular/material/slide-toggle';
import {RouterLink} from '@angular/router';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObButtonDirective, ObUnsavedChangesDirective} from '@oblique/oblique';
import {CollectionModification} from 'api/CollectionModification';
import {merge, of} from 'rxjs';
import {catchError, switchMap} from 'rxjs/operators';
import {formatDateTime} from '../../../shared/date-util';
import {ClassificationService} from '../classification.service';

export type CollectionForm = FormGroup<{
    id: FormControl<number | null>;
    active: FormControl<boolean | null>;
    code: FormControl<string | null>;
    classificationId: FormControl<number | null>;
    activeApi: FormControl<boolean | null>;
    exportLindas: FormControl<boolean | null>;
    descriptionDe: FormControl<string | null>;
    descriptionFr: FormControl<string | null>;
    descriptionIt: FormControl<string | null>;
    descriptionRm: FormControl<string | null>;
    descriptionEn: FormControl<string | null>;
    // Holds the title, not the concept system itself.
    conceptSystem: FormControl<string | null>;
    documentation: FormControl<string | null>;
    description: FormControl<string | null>;
    // Audit fields hold the formatted text, not the date.
    created: FormControl<string | null>;
    createdBy: FormControl<string | null>;
    modified: FormControl<string | null>;
    modifiedBy: FormControl<string | null>;
}>;

@Component({
    selector: 'td-collection-form',
    templateUrl: './collection-form.component.html',
    styleUrls: ['./collection-form.component.scss'],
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
        MatSlideToggle,
        MatError,
        MatSelect,
        MatOption,
        CdkTextareaAutosize,
        KeyValuePipe,
        TranslatePipe,
        ObUnsavedChangesDirective,
    ],
})
export class CollectionFormComponent implements OnInit {
    private readonly formBuilder = inject(FormBuilder);
    private readonly translateService = inject(TranslateService);
    private readonly classificationService = inject(ClassificationService);
    private readonly destroyRef = inject(DestroyRef);

    readonly form: CollectionForm = this.formBuilder.group({
        id: this.formBuilder.control<number | null>({value: null, disabled: true}),
        active: this.formBuilder.control<boolean | null>(true),
        code: this.formBuilder.control<string | null>('', [Validators.required, Validators.maxLength(10)]),
        classificationId: this.formBuilder.control<number | null>(null),
        activeApi: this.formBuilder.control<boolean | null>(false),
        exportLindas: this.formBuilder.control<boolean | null>(false),
        descriptionDe: this.formBuilder.control<string | null>('', [Validators.required, Validators.maxLength(1000)]),
        descriptionFr: this.formBuilder.control<string | null>('', [Validators.required, Validators.maxLength(1000)]),
        descriptionIt: this.formBuilder.control<string | null>('', [Validators.required, Validators.maxLength(1000)]),
        descriptionRm: this.formBuilder.control<string | null>('', [Validators.required, Validators.maxLength(1000)]),
        descriptionEn: this.formBuilder.control<string | null>('', [Validators.required, Validators.maxLength(1000)]),
        conceptSystem: this.formBuilder.control<string | null>({value: null, disabled: true}),
        documentation: this.formBuilder.control<string | null>(null, Validators.maxLength(1000)),
        description: this.formBuilder.control<string | null>(null, Validators.maxLength(1000)),
        created: this.formBuilder.control<string | null>({value: '', disabled: true}),
        createdBy: this.formBuilder.control<string | null>({value: '', disabled: true}),
        modified: this.formBuilder.control<string | null>({value: '', disabled: true}),
        modifiedBy: this.formBuilder.control<string | null>({value: '', disabled: true}),
    });
    readonly classifications = toSignal(
        merge(of(true), this.translateService.onLangChange).pipe(
            switchMap(() => this.classificationService.getClassifications().pipe(catchError(() => of([]))))
        ),
        {initialValue: []}
    );

    @Input() titleTranslateKey!: string;
    @Input() set collection(value: CollectionModification) {
        this.form.reset({
            ...value,
            conceptSystem: value.conceptSystem ? value.conceptSystem.title : '-',
            created: value.created ? formatDateTime(new Date(value.created)) : '',
            modified: value.modified ? formatDateTime(new Date(value.modified)) : '',
        });
    }
    @Output() readonly saved = new EventEmitter<CollectionModification>();

    ngOnInit(): void {
        // Subscribed after the first collection input, so resetting the form to the loaded collection keeps its classification.
        this.form.controls.activeApi.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(val => {
            if (val) {
                this.form.controls.classificationId.setValidators([Validators.required]);
            } else {
                this.form.controls.classificationId.clearValidators();
                this.form.controls.classificationId.reset();
            }
            this.form.controls.classificationId.updateValueAndValidity();
        });
    }

    save(): void {
        if (this.form.invalid) {
            return;
        }

        const collection = this.form.value as CollectionModification;

        this.saved.emit({...collection, conceptSystem: undefined});
    }
}
