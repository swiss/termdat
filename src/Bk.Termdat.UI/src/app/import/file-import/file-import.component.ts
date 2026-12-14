import {CdkTextareaAutosize} from '@angular/cdk/text-field';
import {ChangeDetectionStrategy, Component, computed, inject, signal} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators} from '@angular/forms';
import {MatOption} from '@angular/material/autocomplete';
import {MatButton} from '@angular/material/button';
import {MatError, MatFormField, MatLabel} from '@angular/material/form-field';
import {MatInput} from '@angular/material/input';
import {MatSelect} from '@angular/material/select';
import {Router} from '@angular/router';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObButtonDirective, ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {AdminInfoSummary} from 'api/AdminInfoSummary';
import {CollectionSummary} from 'api/CollectionSummary';
import {FileImport} from 'api/FileImport';
import {FileImportResult} from 'api/FileImportResult';
import {GlossarySummary} from 'api/GlossarySummary';
import {OfficeSummary} from 'api/OfficeSummary';
import {Reliability} from 'api/Reliability';
import {Status} from 'api/Status';
import {catchError, EMPTY, forkJoin, merge, of, switchMap} from 'rxjs';
import {CollectionService} from '../../administration/collection/collection.service';
import {GlossaryService} from '../../administration/glossary/glossary.service';
import {EntryService} from '../../entry/entry.service';
import {ExtendedSearchFiltersService} from '../../search/extended-search-filters.service';
import {toAdminInfos} from '../../shared/admin-infos';
import {AutocompleteComponent} from '../../shared/autocomplete/autocomplete.component';
import {Chip} from '../../shared/chiplist-autocomplete/Chip';
import {ChiplistAutocompleteComponent, ChiplistAutocompleteValue} from '../../shared/chiplist-autocomplete/chiplist-autocomplete.component';
import {
    ChiplistAutocompleteInputComponent,
    ChiplistAutocompleteInputValue,
} from '../../shared/chiplist-autocomplete-input/chiplist-autocomplete-input.component';
import {ControlErrorKeyPipe} from '../../shared/control-error-key.pipe';
import {FileSizePipe} from '../../shared/file-size.pipe';
import {toCodeNameLabel} from '../../shared/LabelFormat';
import {Option} from '../../shared/Option';
import {createSubjectFormArray, SubjectFormArray, toDomainIds} from '../../shared/subject-form/subject-form';
import {SubjectFormComponent} from '../../shared/subject-form/subject-form.component';
import {FileImportErrorComponent} from './file-import-error/file-import-error.component';
import {FileImportUploadComponent} from './file-import-upload/file-import-upload.component';
import {FileImportService} from './file-import.service';

export type FileImportForm = FormGroup<{
    office: FormControl<number | null>;
    collection: FormControl<number | null>;
    reliability: FormControl<Reliability | null>;
    status: FormControl<Status | null>;
    comment: FormControl<string | null>;
    glossaries: FormControl<ChiplistAutocompleteValue>;
    adminInfos: FormControl<ChiplistAutocompleteInputValue>;
    subjectDomains: SubjectFormArray;
}>;

@Component({
    selector: 'td-file-import',
    templateUrl: './file-import.component.html',
    styleUrls: ['./file-import.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [
        ControlErrorKeyPipe,
        ReactiveFormsModule,
        FileImportUploadComponent,
        AutocompleteComponent,
        MatLabel,
        MatError,
        SubjectFormComponent,
        ChiplistAutocompleteComponent,
        MatFormField,
        MatSelect,
        MatOption,
        MatInput,
        CdkTextareaAutosize,
        ChiplistAutocompleteInputComponent,
        MatButton,
        ObButtonDirective,
        FileImportErrorComponent,
        FileSizePipe,
        TranslatePipe,
    ],
})
export class FileImportComponent {
    private readonly extendedSearchFilterService = inject(ExtendedSearchFiltersService);
    private readonly translateService = inject(TranslateService);
    private readonly fileImportService = inject(FileImportService);
    private readonly entryService = inject(EntryService);
    private readonly collectionService = inject(CollectionService);
    private readonly glossaryService = inject(GlossaryService);
    private readonly notificationService = inject(ObNotificationService);
    private readonly formBuilder = inject(FormBuilder);
    private readonly router = inject(Router);
    private readonly httpApiInterceptorEvents = inject(ObHttpApiInterceptorEvents);

    private readonly masterData = toSignal(
        merge(of(null), this.translateService.onLangChange).pipe(
            switchMap(() =>
                forkJoin({
                    collections: this.collectionService.getModificationCollections().pipe(catchError(() => of([] as CollectionSummary[]))),
                    offices: this.extendedSearchFilterService.getOffices().pipe(catchError(() => of([] as OfficeSummary[]))),
                    states: this.extendedSearchFilterService.getStates().pipe(catchError(() => of([] as Option[]))),
                    reliabilities: this.entryService.getReliabilities().pipe(catchError(() => of([] as Option[]))),
                    adminInfos: this.extendedSearchFilterService.getAdminInfos().pipe(catchError(() => of([] as AdminInfoSummary[]))),
                    glossaries: this.glossaryService.getModificationGlossaries().pipe(catchError(() => of([] as GlossarySummary[]))),
                })
            )
        )
    );
    readonly offices = computed(() => this.masterData()?.offices ?? []);
    readonly collections = computed(() => this.masterData()?.collections ?? []);
    readonly adminInfoChips = computed(() => (this.masterData()?.adminInfos ?? []).map(adminInfo => new Chip(adminInfo.code, adminInfo.code, adminInfo.id)));
    readonly glossaryChips = computed(() =>
        (this.masterData()?.glossaries ?? []).map(glossary => new Chip(glossary.code, toCodeNameLabel(glossary), glossary.id))
    );
    readonly states = computed(() => this.masterData()?.states ?? []);
    readonly reliabilities = computed(() => this.masterData()?.reliabilities ?? []);
    readonly noFileSelected = signal(true);
    readonly importedFile = signal<File | undefined>(undefined);
    importResult!: FileImportResult;
    readonly displayErrors = signal(false);
    readonly errorList = signal<string[] | undefined>(undefined);

    readonly form: FileImportForm = this.formBuilder.group({
        office: this.formBuilder.control<number | null>(null, Validators.required),
        collection: this.formBuilder.control<number | null>(null, Validators.required),
        reliability: this.formBuilder.control<Reliability | null>(null, Validators.required),
        status: this.formBuilder.control<Status | null>(null, Validators.required),
        comment: this.formBuilder.control<string | null>('', Validators.maxLength(1000)),
        glossaries: this.formBuilder.control<ChiplistAutocompleteValue>([]),
        adminInfos: this.formBuilder.control<ChiplistAutocompleteInputValue>([]),
        subjectDomains: createSubjectFormArray(true),
    });
    readonly subjectDomainsForm: SubjectFormArray = this.form.controls.subjectDomains;

    importFile(file: File): void {
        this.displayErrors.set(false);
        this.importedFile.set(file);
        this.noFileSelected.set(false);
    }

    import(): void {
        this.httpApiInterceptorEvents.deactivateNotificationOnNextAPICalls(1);
        if (this.form.valid && !this.noFileSelected()) {
            this.fileImportService
                .importFile(this.getFormValues())
                .pipe(
                    catchError(error => {
                        this.errorList.set(Object.values<string>(error.error?.errors).flat());
                        this.displayErrors.set(true);
                        return EMPTY;
                    })
                )
                .subscribe(data => {
                    this.importResult = data;

                    this.noFileSelected.set(true);
                    this.importedFile.set(undefined);
                    this.notificationService.success({
                        message: this.translateService.instant('file.import.success', {adminInfo: data.adminInfoCode}),
                        timeout: 15000,
                    });
                });
        } else {
            this.form.markAllAsTouched();
        }
    }

    cancel(): void {
        void this.router.navigate(['search']);
    }

    private getFormValues(): FileImport {
        const importData = this.form.getRawValue();

        return {
            entryOffice: importData.office,
            entryCollection: importData.collection,
            reliability: importData.reliability,
            status: importData.status,
            comment: importData.comment,

            subjectIds: importData.subjectDomains.map(sub => sub.subject),
            domainIds: toDomainIds(importData.subjectDomains),
            glossaryIds: importData.glossaries,
            adminInfos: toAdminInfos(importData.adminInfos),

            file: this.importedFile(),
        } as FileImport;
    }
}
