import {Location} from '@angular/common';
import {ChangeDetectionStrategy, Component, computed, inject, OnInit, ViewChild} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {FormControl, FormGroup, ReactiveFormsModule} from '@angular/forms';
import {MatOption} from '@angular/material/autocomplete';
import {MatButton} from '@angular/material/button';
import {MatError, MatFormField, MatLabel} from '@angular/material/form-field';
import {MatIcon} from '@angular/material/icon';
import {MatRadioButton, MatRadioGroup} from '@angular/material/radio';
import {MatSelect} from '@angular/material/select';
import {Router, RouterLink} from '@angular/router';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObButtonDirective, ObHttpApiInterceptorEvents, ObNotificationService, ObUnsavedChangesDirective} from '@oblique/oblique';
import {CollectionSummary} from 'api/CollectionSummary';
import {EntryHeaderModification} from 'api/EntryHeaderModification';
import {OfficeSummary} from 'api/OfficeSummary';
import {Reliability} from 'api/Reliability';
import {Status} from 'api/Status';
import {forkJoin, merge, of} from 'rxjs';
import {catchError, switchMap} from 'rxjs/operators';
import {CollectionService} from '../../administration/collection/collection.service';
import {EntryService} from '../../entry/entry.service';
import {ExtendedSearchFiltersService} from '../../search/extended-search-filters.service';
import {AutocompleteComponent, AutocompleteValue} from '../../shared/autocomplete/autocomplete.component';
import {ErrorService} from '../../shared/error.service';
import {Option} from '../../shared/Option';
import {createSubjectFormArray, SubjectFormArray, toDomainIds} from '../../shared/subject-form/subject-form';
import {SubjectFormComponent} from '../../shared/subject-form/subject-form.component';
import {WatchlistService} from '../watchlist.service';

/** Every field is optional: an empty field leaves that header field of the selected entries unchanged. */
export type MultipleHeaderForm = FormGroup<{
    office: FormControl<AutocompleteValue>;
    collection: FormControl<AutocompleteValue>;
    reliability: FormControl<Reliability | null>;
    state: FormControl<Status | null>;
    subjectDomains: SubjectFormArray;
    replaceSubjects: FormControl<boolean | null>;
}>;

@Component({
    selector: 'td-watchlist-update-multiple-header',
    templateUrl: './watchlist-update-multiple-header.component.html',
    styleUrls: ['./watchlist-update-multiple-header.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [
        MatButton,
        ObButtonDirective,
        MatIcon,
        RouterLink,
        ReactiveFormsModule,
        AutocompleteComponent,
        MatLabel,
        MatError,
        MatFormField,
        MatSelect,
        MatOption,
        TranslatePipe,
        ObUnsavedChangesDirective,
        SubjectFormComponent,
        MatRadioGroup,
        MatRadioButton,
    ],
})
export class WatchlistUpdateMultipleHeaderComponent implements OnInit {
    private readonly httpInterceptorEvents = inject(ObHttpApiInterceptorEvents);
    private readonly translateService = inject(TranslateService);
    private readonly router = inject(Router);
    private readonly extendedSearchFilterService = inject(ExtendedSearchFiltersService);
    private readonly entryService = inject(EntryService);
    private readonly watchlistService = inject(WatchlistService);
    private readonly collectionService = inject(CollectionService);
    private readonly notificationService = inject(ObNotificationService);
    readonly errorService = inject(ErrorService);
    private readonly location = inject(Location);

    @ViewChild(SubjectFormComponent) subjectForm!: SubjectFormComponent;

    private readonly options = toSignal(
        merge(of(true), this.translateService.onLangChange).pipe(
            switchMap(() =>
                forkJoin({
                    collections: this.collectionService.getModificationCollections().pipe(catchError(() => of([]))),
                    offices: this.extendedSearchFilterService.getOffices().pipe(catchError(() => of([]))),
                    states: this.extendedSearchFilterService.getStates().pipe(catchError(() => of([]))),
                    reliabilities: this.entryService.getReliabilities().pipe(catchError(() => of([]))),
                })
            )
        )
    );
    readonly offices = computed<OfficeSummary[]>(() => this.options()?.offices ?? []);
    readonly collections = computed<CollectionSummary[]>(() => this.options()?.collections ?? []);
    readonly reliabilities = computed<Option[]>(() => this.options()?.reliabilities ?? []);
    readonly states = computed<Option[]>(() => this.options()?.states ?? []);

    readonly form: MultipleHeaderForm = new FormGroup({
        office: new FormControl<AutocompleteValue>(null),
        collection: new FormControl<AutocompleteValue>(null),
        reliability: new FormControl<Reliability | null>(null),
        state: new FormControl<Status | null>(null),
        subjectDomains: createSubjectFormArray(false),
        replaceSubjects: new FormControl<boolean | null>(false),
    });

    private idsToModify: number[] = [];

    ngOnInit(): void {
        const state = this.location.getState() as {ids: number[]};
        this.idsToModify = state?.ids ?? [];
        if (this.idsToModify.length === 0) {
            void this.router.navigate(['watchlist']);
        }
    }

    save(): void {
        this.form.markAllAsTouched();

        if (!this.form.valid) {
            this.notificationService.error(this.translateService.instant('entry.notification.editMultipleError'));
        } else {
            this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);

            const formEntry = this.getFormEntry();

            this.entryService.updateMandatoryHeaderFields(formEntry).subscribe(
                entries => {
                    if (entries.lockInfos!.length > 0) {
                        this.watchlistService.displayUpdateInfoWarning(entries.lockInfos!, 'entry.notification.lockedEntriesNotUpdated');
                    } else {
                        if (entries.dataWasChanged) {
                            this.notificationService.success(this.translateService.instant('entry.notification.editMultipleSuccess'));
                        } else {
                            this.notificationService.warning(this.translateService.instant('entry.notification.noChanges'));
                        }
                    }

                    void this.router.navigate(['watchlist']);
                },
                () => this.notificationService.error(this.translateService.instant('entry.notification.editMultipleError'))
            );
        }
    }

    getFormEntry(): EntryHeaderModification {
        const formValues = this.form.getRawValue();

        return {
            ids: this.idsToModify,
            status: formValues.state,
            reliability: formValues.reliability,
            officeId: formValues.office ?? null,
            collectionId: formValues.collection ?? null,
            replaceSubjects: formValues.replaceSubjects ?? false,
            subjectIds: formValues.subjectDomains.map(sub => sub.subject),
            domainIds: toDomainIds(formValues.subjectDomains),
        };
    }
}
