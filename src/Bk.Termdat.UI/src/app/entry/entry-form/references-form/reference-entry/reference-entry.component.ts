import {ChangeDetectionStrategy, Component, computed, DestroyRef, EventEmitter, inject, Input, OnInit, Output, signal} from '@angular/core';
import {takeUntilDestroyed, toSignal} from '@angular/core/rxjs-interop';
import {FormBuilder, ReactiveFormsModule, Validators} from '@angular/forms';
import {MatOption} from '@angular/material/autocomplete';
import {MatIconButton} from '@angular/material/button';
import {MatError, MatFormField, MatLabel} from '@angular/material/form-field';
import {MatIcon} from '@angular/material/icon';
import {MatInput} from '@angular/material/input';
import {MatSelect} from '@angular/material/select';
import {MatTooltip} from '@angular/material/tooltip';
import {ActivatedRoute, RouterLink} from '@angular/router';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObButtonDirective, ObHttpApiInterceptorEvents} from '@oblique/oblique';
import {EntryReferenceDetail} from 'api/EntryReferenceDetail';
import {EntryReferenceLanguageDetail} from 'api/EntryReferenceLanguageDetail';
import {ReferenceType} from 'api/ReferenceType';
import {EMPTY, merge, of} from 'rxjs';
import {catchError, debounceTime, map, switchMap, tap} from 'rxjs/operators';
import {ControlErrorKeyPipe} from '../../../../shared/control-error-key.pipe';
import {LanguageService} from '../../../../shared/language.service';
import {EntryService} from '../../../entry.service';
import {ReferenceForm} from '../reference-form';
import {ReferenceEntryMode} from './ReferenceEntryMode';

@Component({
    selector: 'td-reference-entry',
    templateUrl: './reference-entry.component.html',
    styleUrls: ['./reference-entry.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [
        ReactiveFormsModule,
        MatFormField,
        MatLabel,
        MatSelect,
        MatOption,
        MatInput,
        MatError,
        RouterLink,
        MatIcon,
        MatIconButton,
        ObButtonDirective,
        MatTooltip,
        TranslatePipe,
        ControlErrorKeyPipe,
    ],
})
export class ReferenceEntryComponent implements OnInit {
    private readonly activatedRoute = inject(ActivatedRoute);
    private readonly formBuilder = inject(FormBuilder);
    private readonly translateService = inject(TranslateService);
    private readonly entryService = inject(EntryService);
    private readonly languageService = inject(LanguageService);
    private readonly httpApiInterceptorEvents = inject(ObHttpApiInterceptorEvents);
    private readonly destroyRef = inject(DestroyRef);

    readonly referenceTypes = toSignal(
        merge(of(true), this.translateService.onLangChange).pipe(switchMap(() => this.entryService.getReferenceTypes().pipe(catchError(() => EMPTY)))),
        {initialValue: []}
    );
    readonly queryParams = toSignal(this.activatedRoute.queryParams);
    readonly languages = signal<EntryReferenceLanguageDetail[]>([]);
    // The language summaries are loaded again after each language change.
    private readonly currentLanguageId = toSignal(this.languageService.languageSummaries$.pipe(map(() => this.languageService.getCurrentLanguageId())), {
        initialValue: 0,
    });
    readonly text = computed(() => textInLanguage(this.languages(), this.currentLanguageId()));
    REFERENCE_ENTRY_MODE = ReferenceEntryMode;
    readonly loading = signal(false);

    @Input() mode: ReferenceEntryMode = ReferenceEntryMode.Create;
    @Input({required: true}) form!: ReferenceForm;

    @Input() set entryReference(value: EntryReferenceDetail | undefined) {
        this._entryReference = value;
        this.reset();
        this.languages.set(value?.languages ?? []);

        if (this.form) {
            this.setupForm(value);
        }
    }

    @Output() readonly referenceRemoved = new EventEmitter<void>();
    @Output() readonly referenceCreated = new EventEmitter<EntryReferenceDetail>();

    private _entryReference?: EntryReferenceDetail;

    /** `setupForm` adds the control before anything reads it. */
    private get entryIdControl() {
        return this.form.controls.entryId!;
    }

    ngOnInit(): void {
        this.setupForm(this._entryReference);

        this.entryIdControl.valueChanges
            .pipe(
                tap(() => {
                    this.languages.set([]);
                    this.loading.set(true);
                }),
                debounceTime(300),
                switchMap(value => {
                    const id = toEntryId(value);

                    if (id === undefined) {
                        return of({entry: null, error: undefined});
                    }

                    this.httpApiInterceptorEvents.deactivateOnNextAPICalls(1);

                    return this.entryService.getReferenceEntry(id).pipe(
                        map(result => {
                            return {entry: result, error: false};
                        }),
                        catchError(() => {
                            return of({entry: null, error: true});
                        })
                    );
                }),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe(({entry, error}) => {
                this.loading.set(false);
                if (error === true) {
                    this.entryIdControl.setErrors({unknownEntryId: true});
                    // mat-error only shows if control is touched
                    this.entryIdControl.markAsTouched();
                } else if (error === false) {
                    this.entryIdControl.setErrors(null);
                }

                this.languages.set(entry?.languages ?? []);
            });
    }

    remove(): void {
        this.referenceRemoved.emit();
    }

    create(): void {
        this.form.markAllAsTouched();

        if (!this.form.valid || !this.form.value.entryId) {
            return;
        }

        const value = {
            ...this.form.value,
            languages: this.languages(),
        } as EntryReferenceDetail;

        this.referenceCreated.emit(value);

        this.reset();
    }

    private setupForm(reference?: EntryReferenceDetail): void {
        if (!this.form) {
            return;
        }

        this.form.setControl(
            'type',
            this.formBuilder.control(reference?.type ?? ReferenceType.None, {
                validators: [Validators.required],
            })
        );

        this.form.setControl(
            'entryId',
            this.formBuilder.control<number | string | null | undefined>(reference?.entryId, {
                validators: [Validators.required, Validators.pattern(/[0-9]+/)],
                updateOn: 'change',
            })
        );

        this.form.setControl('id', this.formBuilder.control(reference?.id));
    }

    private reset(): void {
        this.languages.set([]);

        if (!this.form) {
            return;
        }

        this.form.reset(
            {
                type: ReferenceType.None,
                entryId: null,
            },
            {
                emitEvent: false,
            }
        );
    }
}

function textInLanguage(languages: EntryReferenceLanguageDetail[], languageId: number): string {
    return (languages.find(language => language.languageId === languageId) ?? languages[0])?.text ?? '';
}

// Plain `+value` would turn '' and null into the entry id 0.
function toEntryId(value: number | string | null | undefined): number | undefined {
    if (value === null || value === undefined || value.toString().trim() === '') {
        return undefined;
    }
    const id = +value;
    return Number.isInteger(id) ? id : undefined;
}
