import {CdkTextareaAutosize} from '@angular/cdk/text-field';
import {KeyValuePipe} from '@angular/common';
import {Component, EventEmitter, Input, OnDestroy, OnInit, Output, ChangeDetectionStrategy} from '@angular/core';
import {FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators} from '@angular/forms';
import {MatButton} from '@angular/material/button';
import {MatError, MatFormField, MatLabel} from '@angular/material/form-field';
import {MatIcon} from '@angular/material/icon';
import {MatInput} from '@angular/material/input';
import {MatSlideToggle} from '@angular/material/slide-toggle';
import {RouterLink} from '@angular/router';
import {TranslatePipe} from '@ngx-translate/core';
import {ObButtonDirective, ObUnsavedChangesDirective} from '@oblique/oblique';
import {LanguageModification} from 'api/LanguageModification';
import {Subject} from 'rxjs';
import {LanguageService} from '../../../shared/language.service';

export type LanguageForm = FormGroup<{
    id: FormControl<number | null>;
    isoCode: FormControl<string | null>;
    descriptionDe: FormControl<string | null>;
    descriptionFr: FormControl<string | null>;
    descriptionIt: FormControl<string | null>;
    descriptionRm: FormControl<string | null>;
    descriptionEn: FormControl<string | null>;
    isUiLanguage: FormControl<boolean | null>;
    // Starts empty until the next free index is loaded; the text input holds what the user types.
    sortIndex: FormControl<number | string | null>;
}>;

@Component({
    selector: 'td-language-form',
    templateUrl: './language-form.component.html',
    styleUrls: ['./language-form.component.scss'],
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
        CdkTextareaAutosize,
        KeyValuePipe,
        TranslatePipe,
        ObUnsavedChangesDirective,
    ],
})
export class LanguageFormComponent implements OnInit, OnDestroy {
    form: LanguageForm;

    @Input() titleTranslateKey!: string;
    @Input() set language(value: LanguageModification) {
        this.form.reset(value);
    }
    @Output() readonly saved = new EventEmitter<LanguageModification>();

    private readonly unsubscribe = new Subject<void>();

    constructor(
        private readonly formBuilder: FormBuilder,
        private readonly languageService: LanguageService
    ) {
        this.form = this.formBuilder.group({
            id: this.formBuilder.control<number | null>({value: null, disabled: true}),
            isoCode: this.formBuilder.control<string | null>('', [Validators.maxLength(2), Validators.pattern(/[A-Z]{2}/)]),
            descriptionDe: this.formBuilder.control<string | null>(''),
            descriptionFr: this.formBuilder.control<string | null>(''),
            descriptionIt: this.formBuilder.control<string | null>(''),
            descriptionRm: this.formBuilder.control<string | null>(''),
            descriptionEn: this.formBuilder.control<string | null>(''),
            isUiLanguage: this.formBuilder.control<boolean | null>(false),
            sortIndex: this.formBuilder.control<number | string | null>('', [Validators.required, Validators.min(1), Validators.pattern(/^-?(0|[1-9]\d*)?$/)]),
        });
    }

    ngOnInit(): void {
        if (this.form.controls.sortIndex.value === '') {
            this.languageService.nextSort().subscribe(data => {
                this.form.controls.sortIndex.patchValue(data);
            });
        }
    }

    ngOnDestroy(): void {
        this.unsubscribe.next();
        this.unsubscribe.complete();
    }

    isoToUppercase(event: Event) {
        const inputValue = (event.target as HTMLInputElement)?.value;
        this.form.controls.isoCode.patchValue(inputValue.toUpperCase());
    }

    save(): void {
        if (this.form.invalid) {
            return;
        }

        const language = this.form.value as LanguageModification;

        this.saved.emit(language);
    }
}
