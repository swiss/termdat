import {ChangeDetectionStrategy, Component, DestroyRef, EventEmitter, inject, Input, OnInit, Output, signal} from '@angular/core';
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
import {catchError, debounceTime, map, startWith, switchMap, tap} from 'rxjs/operators';
import {ErrorService} from '../../../../shared/error.service';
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
    ],
})
export class ReferenceEntryComponent implements OnInit {
    private readonly activatedRoute = inject(ActivatedRoute);
    private readonly errorService = inject(ErrorService);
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
    readonly text = signal('');
    readonly entryIdError = signal('');
    languages: EntryReferenceLanguageDetail[] = [];
    REFERENCE_ENTRY_MODE = ReferenceEntryMode;
    readonly loading = signal(false);

    @Input() mode: ReferenceEntryMode = ReferenceEntryMode.Create;
    @Input({required: true}) form!: ReferenceForm;

    @Input() set entryReference(value: EntryReferenceDetail | undefined) {
        this._entryReference = value;
        this.reset();
        this.languages = value?.languages ?? [];
        this.text.set(this.getTextFromLanguages());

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

        this.translateService.onLangChange.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
            this.text.set(this.getTextFromLanguages());
            this.updateEntryIdError();
        });

        // The group also emits when setupForm replaces the entryId control; startWith covers the control set up above.
        this.form.statusChanges.pipe(startWith(null), takeUntilDestroyed(this.destroyRef)).subscribe(() => this.updateEntryIdError());

        this.entryIdControl.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
            this.text.set('');
            this.languages = [];
        });

        this.entryIdControl.valueChanges
            .pipe(
                tap(() => this.loading.set(true)),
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

                if (!entry?.languages?.length) {
                    this.text.set('');
                    this.languages = [];
                } else {
                    this.languages = entry.languages;
                    this.text.set(this.getTextFromLanguages());
                }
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
            languages: this.languages,
        } as EntryReferenceDetail;

        this.referenceCreated.emit(value);

        this.reset();
    }

    private updateEntryIdError(): void {
        const errors = this.form.controls.entryId?.errors ?? null;
        this.entryIdError.set(this.errorService.getControlError(errors, this.translateService.instant('field.entryId'), 'entry.error'));
    }

    private getTextFromLanguages(): string {
        const languageId = this.languageService.getCurrentLanguageId();
        const languageHit = this.languages.find(lang => lang.languageId === languageId);

        if (languageHit) {
            return languageHit.text;
        }

        return this.languages.length > 0 ? this.languages[0].text : '';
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
        this.text.set('');
        this.languages = [];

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
        this.updateEntryIdError();
    }
}

// Plain `+value` would turn '' and null into the entry id 0.
function toEntryId(value: number | string | null | undefined): number | undefined {
    if (value === null || value === undefined || value.toString().trim() === '') {
        return undefined;
    }
    const id = +value;
    return Number.isInteger(id) ? id : undefined;
}
