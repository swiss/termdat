import {Location} from '@angular/common';
import {ChangeDetectionStrategy, Component, computed, OnDestroy, OnInit, signal} from '@angular/core';
import {AbstractControl, FormBuilder, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators} from '@angular/forms';
import {MatButton} from '@angular/material/button';
import {MatCheckboxModule} from '@angular/material/checkbox';
import {MatError, MatFormField, MatLabel} from '@angular/material/form-field';
import {MatIcon} from '@angular/material/icon';
import {MatOption, MatSelect} from '@angular/material/select';
import {Router, RouterLink} from '@angular/router';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObButtonDirective, ObHttpApiInterceptorEvents, ObNotificationService, ObUnsavedChangesDirective} from '@oblique/oblique';
import {EntryContentMove} from 'api/EntryContentMove';
import {LanguageSummary} from 'api/LanguageSummary';
import {Subject, takeUntil, tap} from 'rxjs';
import {EntryService} from '../../entry/entry.service';
import {ErrorService} from '../../shared/error.service';
import {LanguageService} from '../../shared/language.service';
import {SelectAllComponent} from '../../shared/select-all/select-all.component';
import {WatchlistService} from '../watchlist.service';

export type MultiMoveContentForm = FormGroup<{
    language: FormControl<number[] | null>;
    sourceField: FormControl<string | null>;
    destinationField: FormControl<string | null>;
    forAllSynonyms: FormControl<boolean | null>;
}>;

@Component({
    selector: 'td-multi-move-content',
    imports: [
        MatButton,
        ObButtonDirective,
        MatIcon,
        RouterLink,
        ReactiveFormsModule,
        MatFormField,
        MatLabel,
        MatSelect,
        SelectAllComponent,
        MatOption,
        MatError,
        TranslatePipe,
        MatCheckboxModule,
        ObUnsavedChangesDirective,
    ],
    templateUrl: './multi-move-content.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    styleUrl: './multi-move-content.component.scss',
})
export class MultiMoveContentComponent implements OnInit, OnDestroy {
    readonly form: MultiMoveContentForm;
    readonly languageControl: FormControl<number[] | null>;
    readonly languageOptions = signal<LanguageSummary[]>([]);
    readonly languageOptionValues = computed(() => this.languageOptions().map(languageOption => languageOption.id));
    languageOptionDefaultValues: number[] = [];
    ids: number[] = [];

    private readonly unsubscribe = new Subject<void>();
    constructor(
        private readonly formBuilder: FormBuilder,
        private readonly languageService: LanguageService,
        private readonly watchlistService: WatchlistService,
        private readonly location: Location,
        private readonly router: Router,
        private readonly translateService: TranslateService,
        private readonly notificationService: ObNotificationService,
        private readonly httpInterceptorEvents: ObHttpApiInterceptorEvents,
        private readonly entryService: EntryService,
        public readonly errorService: ErrorService
    ) {
        this.form = this.formBuilder.group(
            {
                language: new FormControl<number[] | null>(null, {validators: [Validators.required]}),
                sourceField: new FormControl<string | null>('', {validators: [Validators.required]}),
                destinationField: new FormControl<string | null>('', {validators: [Validators.required]}),
                forAllSynonyms: new FormControl<boolean | null>(true, {validators: [Validators.required]}),
            },
            {validators: this.sourceDestinationDifferentValidator}
        );
        this.languageControl = this.form.controls.language;
    }

    ngOnInit(): void {
        const state = this.location.getState() as {ids: number[]};
        this.ids = state?.ids ?? [];

        if (this.ids.length === 0) {
            void this.router.navigate(['watchlist']);
        }
        this.languageService.languageSummaries$
            .pipe(
                tap(languageOptions => {
                    this.languageOptions.set(languageOptions);
                    this.languageOptionDefaultValues = languageOptions
                        .filter(l => ['DE', 'FR', 'IT', 'EN', 'RM'].includes(l.isoCode.toUpperCase()))
                        .map(lo => lo.id);
                    this.form.controls.language.setValue(this.languageOptionDefaultValues);
                }),
                takeUntil(this.unsubscribe)
            )
            .subscribe();
    }

    ngOnDestroy(): void {
        this.unsubscribe.next();
        this.unsubscribe.complete();
    }

    save(): void {
        this.form.markAllAsTouched();
        if (!this.form.valid) {
            return;
        }
        this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);

        const formEntry = this.getFormEntry();
        this.entryService.moveContent(formEntry).subscribe(
            entries => {
                if (entries.lockInfos!.length > 0) {
                    this.watchlistService.displayUpdateInfoWarning(entries.lockInfos!, 'entry.notification.lockedEntriesNotUpdated');
                }
                if (entries.dataWasChanged) {
                    this.notificationService.success('entry.notification.editMultipleSuccess');
                    if (entries.nonAffectedEntryIds.length > 0) {
                        this.displayNonAffectedWarning(entries.nonAffectedEntryIds, 'watchlist.moveContent.nonAffectedEntries');
                    }
                } else {
                    this.notificationService.warning(this.translateService.instant('entry.notification.noChanges'));
                }
            },
            () => this.notificationService.error('entry.notification.editMultipleError')
        );
    }

    displayNonAffectedWarning(entryIds: number[], lockedMessage: string): void {
        if (entryIds.length > 0) {
            const lockedMessageText = this.translateService.instant(lockedMessage);
            this.notificationService.warning({
                message: `${lockedMessageText}\n${entryIds.join(', ')}`,
                timeout: 15000,
            });
        }
    }

    getFormEntry(): EntryContentMove {
        const formValues = this.form.getRawValue();

        // save only calls this for a valid form, so the required controls are set.
        return {
            ids: this.ids,
            sourceField: formValues.sourceField ?? '',
            destinationField: formValues.destinationField ?? '',
            languageIds: formValues.language ?? [],
            forAllSynonyms: formValues.forAllSynonyms ?? true,
        };
    }

    sourceDestinationDifferentValidator(group: AbstractControl): ValidationErrors | null {
        const source = group.get('sourceField')?.value;
        const destination = group.get('destinationField')?.value;

        if (source && destination && source === destination) {
            return {sameField: true};
        }

        return null;
    }
}
