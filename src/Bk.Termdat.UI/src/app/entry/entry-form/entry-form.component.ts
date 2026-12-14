import {moveItemInArray} from '@angular/cdk/drag-drop';
import {CdkTextareaAutosize} from '@angular/cdk/text-field';
import {afterNextRender, ChangeDetectionStrategy, Component, inject, Injector, Input, OnDestroy, OnInit, signal} from '@angular/core';
import {FormArray, ReactiveFormsModule} from '@angular/forms';
import {MatOption} from '@angular/material/autocomplete';
import {MatBadge} from '@angular/material/badge';
import {MatButton} from '@angular/material/button';
import {MatDialog} from '@angular/material/dialog';
import {MatAccordion, MatExpansionPanel, MatExpansionPanelActionRow, MatExpansionPanelHeader, MatExpansionPanelTitle} from '@angular/material/expansion';
import {MatError, MatFormField, MatLabel} from '@angular/material/form-field';
import {MatIcon} from '@angular/material/icon';
import {MatInput} from '@angular/material/input';
import {MatSelect} from '@angular/material/select';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObButtonDirective, ObHttpApiInterceptorEvents} from '@oblique/oblique';
import {AdminInfoSummary} from 'api/AdminInfoSummary';
import {CollectionSummary} from 'api/CollectionSummary';
import {EntryModification} from 'api/EntryModification';
import {EntryModificationDetail} from 'api/EntryModificationDetail';
import {EntryModificationExternalLink} from 'api/EntryModificationExternalLink';
import {EntryModificationLanguageDetail} from 'api/EntryModificationLanguageDetail';
import {EntryModificationReference} from 'api/EntryModificationReference';
import {GlossarySummary} from 'api/GlossarySummary';
import {LanguageSummary} from 'api/LanguageSummary';
import {OfficeSummary} from 'api/OfficeSummary';
import {PictureDetail} from 'api/PictureDetail';
import {defer, forkJoin, iif, merge, of, Subject} from 'rxjs';
import {catchError, distinctUntilChanged, first, map, switchMap, takeUntil, tap} from 'rxjs/operators';
import {CollectionService} from '../../administration/collection/collection.service';
import {GlossaryService} from '../../administration/glossary/glossary.service';
import {ExtendedSearchFiltersService} from '../../search/extended-search-filters.service';
import {toAdminInfos} from '../../shared/admin-infos';
import {AutocompleteComponent} from '../../shared/autocomplete/autocomplete.component';
import {Option as AutocompleteOption} from '../../shared/autocomplete/Option';
import {Chip} from '../../shared/chiplist-autocomplete/Chip';
import {ChiplistAutocompleteComponent} from '../../shared/chiplist-autocomplete/chiplist-autocomplete.component';
import {ChiplistAutocompleteInputComponent} from '../../shared/chiplist-autocomplete-input/chiplist-autocomplete-input.component';
import {ControlErrorKeyPipe} from '../../shared/control-error-key.pipe';
import {toCodeNameLabel} from '../../shared/LabelFormat';
import {LanguageService} from '../../shared/language.service';
import {Option} from '../../shared/Option';
import {SubjectFormArray, toDomainIds} from '../../shared/subject-form/subject-form';
import {SubjectFormComponent} from '../../shared/subject-form/subject-form.component';
import {EntryService} from '../entry.service';
import {AddLanguageDialogComponent} from './add-language-dialog/add-language-dialog.component';
import {EntryFormPictureComponent} from './entry-form-picture/entry-form-picture.component';
import {PictureForm} from './entry-form-picture/picture-form';
import {PictureChange} from './entry-form-picture/PictureChange';
import {EntryFormSynonymComponent} from './entry-form-synonym/entry-form-synonym.component';
import {SynonymMoveDirection} from './entry-form-synonym/SynonymMoveDirection';
import {EntryForm, EntryFormService, EntryHeadForm, EntryLanguageForm, EntryLanguagesFormArray, getAdminInfoIds} from './entry-form.service';
import {ExternalLinkForm} from './external-links-form/external-link-form';
import {ExternalLinksFormComponent} from './external-links-form/external-links-form.component';
import {ReferenceForm} from './references-form/reference-form';
import {ReferencesFormComponent} from './references-form/references-form.component';
import {languageDetailCompare} from './sort';
import {SourceTemplateDefaults} from './source-templates/SourceTemplateDefaults';

@Component({
    selector: 'td-entry-form',
    templateUrl: './entry-form.component.html',
    styleUrls: ['./entry-form.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [
        ControlErrorKeyPipe,
        ReactiveFormsModule,
        MatAccordion,
        MatExpansionPanel,
        MatExpansionPanelHeader,
        MatExpansionPanelTitle,
        MatBadge,
        MatFormField,
        MatLabel,
        MatInput,
        MatError,
        AutocompleteComponent,
        MatSelect,
        MatOption,
        SubjectFormComponent,
        ChiplistAutocompleteComponent,
        CdkTextareaAutosize,
        ChiplistAutocompleteInputComponent,
        EntryFormPictureComponent,
        ReferencesFormComponent,
        ExternalLinksFormComponent,
        EntryFormSynonymComponent,
        MatExpansionPanelActionRow,
        MatButton,
        ObButtonDirective,
        MatIcon,
        TranslatePipe,
    ],
})
export class EntryFormComponent implements OnInit, OnDestroy {
    private readonly extendedSearchFilterService = inject(ExtendedSearchFiltersService);
    private readonly languageService = inject(LanguageService);
    private readonly translateService = inject(TranslateService);
    private readonly entryService = inject(EntryService);
    private readonly dialog = inject(MatDialog);
    private readonly httpInterceptorEvents = inject(ObHttpApiInterceptorEvents);
    private readonly entryFormService = inject(EntryFormService);
    private readonly collectionService = inject(CollectionService);
    private readonly glossaryService = inject(GlossaryService);
    private readonly injector = inject(Injector);

    readonly offices = signal<OfficeSummary[]>([]);
    readonly collections = signal<CollectionSummary[]>([]);
    readonly canEditCollection = signal(false);
    adminInfos: AdminInfoSummary[] = [];
    readonly relatedCollectionChips = signal<Chip[]>([]);
    lenochClassificationChips: Chip[] = [];
    readonly glossaryChips = signal<Chip[]>([]);
    readonly adminInfoChips = signal<Chip[]>([]);
    readonly states = signal<Option[]>([]);
    languages: LanguageSummary[] = [];
    readonly reliabilities = signal<Option[]>([]);
    readonly languageMap = signal<{[languageId: number]: LanguageSummary | undefined}>({});
    readonly sourceTemplateLanguageMap = signal<{[key: number]: keyof SourceTemplateDefaults}>({});
    readonly languageForms = signal<EntryLanguageForm[]>([]);
    pictureChange: PictureChange | null = null;
    pictureDeleted = false;
    headForm!: EntryHeadForm;
    pictureForm!: PictureForm;
    referencesForm!: FormArray<ReferenceForm>;
    externalLinksForm!: FormArray<ExternalLinkForm>;
    subjectDomainsForm!: SubjectFormArray;

    @Input() form!: EntryForm;
    _formEntry?: EntryModificationDetail;
    @Input() set formEntry(value: EntryModificationDetail) {
        this._formEntry = value;
        if (value && this.form) {
            this.modelToForm(value);
            this.pictureDeleted = false;
            this.pictureChange = null;
        }
    }

    readonly conceptSystemPositions = signal<AutocompleteOption[]>([]);

    private get languagesFormArray(): EntryLanguagesFormArray {
        return this.form.controls.languages!;
    }

    private get languagesForm(): EntryLanguageForm[] {
        return this.languagesFormArray.controls;
    }

    private static readonly DEFAULT_SOURCE_TEMPLATE_LANGUAGE = 'de';
    private readonly unsubscribe = new Subject<void>();
    private readonly patchControlsSubject = new Subject();

    ngOnInit(): void {
        this.headForm = this.entryFormService.setupHeadForm(this.form, this._formEntry);
        this.pictureForm = this.form.controls.picture!;
        this.referencesForm = this.headForm.controls.references;
        this.externalLinksForm = this.headForm.controls.externalLinks;
        this.subjectDomainsForm = this.headForm.controls.subjectDomains;

        merge(of({lang: null, translations: null}), this.translateService.onLangChange)
            .pipe(
                switchMap(langChangeEvent =>
                    forkJoin({
                        langChangeEvent: of(langChangeEvent),
                        collections: this.collectionService.getModificationCollections().pipe(catchError(() => of([] as CollectionSummary[]))),
                        relatedCollections: this.collectionService.getActiveCollections().pipe(catchError(() => of([] as CollectionSummary[]))),
                        offices: this.extendedSearchFilterService.getOffices().pipe(catchError(() => of([] as OfficeSummary[]))),
                        glossaries: this.glossaryService.getModificationGlossaries().pipe(catchError(() => of([] as GlossarySummary[]))),
                        states: this.extendedSearchFilterService.getStates().pipe(catchError(() => of([] as Option[]))),
                        reliabilities: this.entryService.getReliabilities().pipe(catchError(() => of([] as Option[]))),
                        languages: this.languageService.getCurrentLanguageSummaries().pipe(catchError(() => of([] as LanguageSummary[]))),
                        adminInfos: this.extendedSearchFilterService.getAdminInfos().pipe(catchError(() => of([] as AdminInfoSummary[]))),
                    })
                ),
                takeUntil(this.unsubscribe),
                tap(({collections, relatedCollections, offices, glossaries, states, reliabilities, languages, adminInfos}) => {
                    this.offices.set(offices);
                    this.states.set(states);
                    this.adminInfos = adminInfos;
                    this.lenochClassificationChips = this._formEntry?.lenochClassifications.map(lc => new Chip(lc.code, toCodeNameLabel(lc), lc.id)) ?? [];

                    if (this._formEntry?.collection.deleted) {
                        this._formEntry.collection.name += ` (${this.translateService.instant('field.deleted')})`;
                        collections.push(this._formEntry.collection);
                    }

                    // A new entry knows only the id of the default collection, without its active flag.
                    if (this._formEntry?.collection?.active === false) {
                        this._formEntry.collection.name += ` (${this.translateService.instant('field.inactive')})`;
                        collections.push(this._formEntry.collection);
                    }

                    // When updating, writers can have access to entries but not the assigned collection.
                    // In order to save, it still needs to be selectable
                    if (this._formEntry?.collection && !collections.some(c => c.id === this._formEntry?.collection.id)) {
                        if (!this.isNullOrEmpty(this._formEntry?.collection.code)) {
                            collections.push(this._formEntry.collection);
                        } else {
                            this._formEntry.collection = collections[0];
                        }
                    }
                    collections.forEach(collection => this.appendCollectionMarkers(collection));
                    relatedCollections.forEach(collection => this.appendCollectionMarkers(collection));
                    this.collections.set(collections);

                    const relatedCollectionChips = relatedCollections.map(collection => new Chip(collection.code, toCodeNameLabel(collection), collection.id));

                    this._formEntry?.relatedCollections
                        ?.filter(rc => rc.deleted || !rc.active)
                        .forEach(rc => {
                            rc.name += ` (${this.translateService.instant(rc.deleted ? 'field.deleted' : 'field.inactive')})`;
                            this.appendCollectionMarkers(rc);
                            relatedCollectionChips.push(new Chip(rc.code, toCodeNameLabel(rc), rc.id, true));
                        });
                    this.relatedCollectionChips.set(relatedCollectionChips);

                    // When updating, writers can have access to entries but not the assigned glossary.
                    // In order to save, it still needs to be selectable
                    if (this._formEntry?.glossaries) {
                        this._formEntry.glossaries.forEach(glossary => {
                            if (!glossaries.some(g => g.id === glossary.id)) {
                                glossaries.push(glossary);
                            }
                        });
                    }
                    this.glossaryChips.set(glossaries.map(glossary => new Chip(glossary.code, toCodeNameLabel(glossary), glossary.id)));
                    this.adminInfoChips.set(adminInfos.map(adminInfo => new Chip(adminInfo.code, adminInfo.code, adminInfo.id)));
                    this.reliabilities.set(reliabilities);
                    this.languages = languages;
                })
            )
            .subscribe(({langChangeEvent}) => {
                if (!langChangeEvent?.lang) {
                    // The child components must have rendered the new options and chips before they get the selected values
                    afterNextRender(() => this.patchSelections(), {injector: this.injector});
                }

                this.createLanguagesForm(this._formEntry?.languageDetails);
            });

        this.headForm.controls.collection.valueChanges
            .pipe(
                takeUntil(this.unsubscribe),
                map(value => value ?? null),
                distinctUntilChanged(),
                switchMap(collectionId =>
                    iif(
                        () => collectionId === null,
                        of([]),
                        defer(() => {
                            this.httpInterceptorEvents.deactivateSpinnerOnNextAPICalls(1);
                            return this.entryService.getConceptSystemPositions(collectionId!).pipe(
                                map(response =>
                                    response.map(item => ({
                                        id: item.id,
                                        code: '',
                                        name: item.value,
                                    }))
                                ),
                                catchError(() => of([]))
                            );
                        })
                    )
                )
            )
            .subscribe(options => {
                this.conceptSystemPositions.set(options);

                if (!options.length) {
                    this.headForm.controls.conceptSystemPosition.patchValue(null);
                    this.headForm.controls.conceptSystemPosition.disable();
                    return;
                }

                this.headForm.controls.conceptSystemPosition.enable();
                const id = this._formEntry?.conceptSystemPosition?.id;
                // The autocomplete must have rendered the new options before it gets the selected value
                afterNextRender(() => this.headForm.controls.conceptSystemPosition.setValue(id), {injector: this.injector});
            });
    }

    ngOnDestroy(): void {
        this.unsubscribe.next();
        this.unsubscribe.complete();
        this.patchControlsSubject.complete();
    }

    openAddLanguageDialog(): void {
        const existingLanguages = this.languagesForm.map(group => {
            return group.controls.languageId.value;
        });

        const possibleLanguages = this.languages.filter(language => !existingLanguages.some(el => el === language.id));

        const dialogRef = this.dialog.open(AddLanguageDialogComponent, {
            data: possibleLanguages,
        });

        dialogRef
            .afterClosed()
            .pipe(first())
            .subscribe((result?: LanguageSummary[]) => {
                if (!result) {
                    return;
                }

                const forms = this.languagesFormArray;

                result.forEach((language: LanguageSummary) => {
                    forms.push(this.entryFormService.createEmptyLanguageFormGroup(language.id, true));
                });

                forms.markAsTouched();
                forms.markAsDirty();
                this.languageForms.set([...this.languagesForm]);
            });
    }

    createEntryLanguage(translationFormIndex: number) {
        const formArray = this.languagesForm[translationFormIndex].controls.entries;

        const group = this.entryFormService.createLanguageDetailFormGroup();
        formArray.push(group);

        formArray.markAsDirty();
        formArray.markAsTouched();
    }

    deleteEntryLanguage(translationFormIndex: number, entryLanguageIndex: number) {
        const formArray = this.languagesForm[translationFormIndex].controls.entries;
        formArray.removeAt(entryLanguageIndex);

        formArray.markAsDirty();
        formArray.markAsTouched();

        if (formArray.length === 0) {
            const languageId = this.languagesForm[translationFormIndex].controls.languageId.value;

            if (this.languageMap()[languageId]?.isUiLanguage) {
                return;
            }

            this.languagesFormArray.removeAt(translationFormIndex);
            this.languageForms.set([...this.languagesForm]);
        }
    }

    sortEntryLanguage(translationFormIndex: number, entryLanguageIndex: number, direction: SynonymMoveDirection) {
        const formArray = this.languagesForm[translationFormIndex].controls.entries;
        const newEntryLanguageIndex = direction === SynonymMoveDirection.Up ? entryLanguageIndex - 1 : entryLanguageIndex + 1;

        if ((entryLanguageIndex === 0 && newEntryLanguageIndex === 1) || (entryLanguageIndex === 1 && newEntryLanguageIndex === 0)) {
            const [first, second] = formArray.controls;
            second.controls.definition.setValue(first.controls.definition.value);
            first.controls.definition.reset(null);

            second.controls.definitionSource.setValue(first.controls.definitionSource.value);
            first.controls.definitionSource.reset(null);
        }

        moveItemInArray(formArray.controls, entryLanguageIndex, newEntryLanguageIndex);

        formArray.markAsDirty();
        formArray.markAsTouched();
    }

    getFormEntry(): EntryModification {
        const head = this.headForm.getRawValue();
        const languageDetails = this.entryFormService.toLanguageDetails(this.languagesFormArray.getRawValue());

        let entry = {
            id: head.id,
            status: head.status,
            reliability: head.reliability,
            identification: head.identification,
            comment: head.comment,
            // The autocompletes write undefined for an unknown value
            officeId: head.office ?? null,
            collectionId: head.collection ?? null,
            lenochClassificationIds: head.lenochClassifications,
            subjectIds: head.subjectDomains.map(sub => sub.subject),
            domainIds: toDomainIds(head.subjectDomains),
            relatedCollectionIds: head.relatedCollections,
            glossaryIds: head.glossaries,
            adminInfos: toAdminInfos(head.adminInfos),
            conceptSystemPositionId: head.conceptSystemPosition ?? null,
            languageDetails,
            concurrencyToken: this._formEntry?.concurrencyToken,
            references: head.references.map(ref => {
                return {
                    id: ref.id ?? undefined,
                    entryId: ref.entryId,
                    type: ref.type,
                } as EntryModificationReference;
            }),
            externalLinks: head.externalLinks.map(ref => {
                return {
                    id: ref.id ?? undefined,
                    url: ref.url,
                    type: ref.type,
                } as EntryModificationExternalLink;
            }),
        } as EntryModification;

        if (head.id) {
            const {picture, image} = this.getHead();
            entry = {
                ...entry,
                picture,
                image,
                pictureDeleted: this.pictureDeleted,
            };
        }

        return entry;
    }

    getValidationNotifications(): string[] {
        if (this.form.valid) {
            return [];
        }

        const validationErrors: string[] = [];
        if (this.headForm.invalid || this.languagesForm.some(y => y.invalid) || this.languagesFormArray.errors) {
            validationErrors.push(this.translateService.instant('entry.notification.invalidHeadOrLanguage'));
        }

        return validationErrors;
    }

    pictureChanged($event: PictureChange | null) {
        this.pictureChange = $event;
        this.pictureDeleted = $event === null;
    }

    private static getSourceTemplateCode(language: LanguageSummary): keyof SourceTemplateDefaults {
        if (!language?.isUiLanguage) {
            return EntryFormComponent.DEFAULT_SOURCE_TEMPLATE_LANGUAGE;
        }

        return (language.isoCode || EntryFormComponent.DEFAULT_SOURCE_TEMPLATE_LANGUAGE).toLowerCase() as keyof SourceTemplateDefaults;
    }

    private getHead() {
        const picture = this.pictureForm.value as PictureDetail;
        picture.descriptionDe = picture.descriptionDe || undefined;
        picture.descriptionEn = picture.descriptionEn || undefined;
        picture.descriptionFr = picture.descriptionFr || undefined;
        picture.descriptionIt = picture.descriptionIt || undefined;
        picture.descriptionRm = picture.descriptionRm || undefined;
        picture.sourceDe = picture.sourceDe || undefined;
        picture.sourceEn = picture.sourceEn || undefined;
        picture.sourceFr = picture.sourceFr || undefined;
        picture.sourceIt = picture.sourceIt || undefined;
        picture.sourceRm = picture.sourceRm || undefined;

        const image = this.pictureChange ? this.pictureChange.file : undefined;
        return {picture, image};
    }

    private modelToForm(entry: EntryModificationDetail) {
        if (!this.form) {
            return;
        }

        this.headForm?.patchValue({
            id: entry.id,
            status: entry.status,
            reliability: entry.reliability,
            identification: entry.identification,
            office: entry.office.id,
            collection: entry.collection.id,
            comment: entry.comment ?? null,
            lenochClassifications: entry.lenochClassifications?.map(lc => lc.id) ?? [],
            relatedCollections: entry.relatedCollections?.map(col => col.id) ?? [],
            glossaries: entry.glossaries?.map(glossary => glossary.id) ?? [],
            adminInfos: getAdminInfoIds(entry),
            conceptSystemPosition: entry.conceptSystemPosition?.id,
        });

        this.canEditCollection.set(entry.id === undefined || !!entry.canEditCollection);
        this.createLanguagesForm(entry.languageDetails);
    }

    private createLanguagesForm(details?: EntryModificationLanguageDetail[]): void {
        const formGroups: EntryLanguageForm[] = [];
        const groupedDetails: {[id: number]: EntryModificationLanguageDetail[]} = {};

        details?.sort(languageDetailCompare).forEach(detail => {
            if (groupedDetails[detail.languageId]) {
                groupedDetails[detail.languageId].push(detail);
            } else {
                groupedDetails[detail.languageId] = [detail];
            }
        });

        const existingLanguageControls = this.form.controls.languages?.controls ?? [];
        const languageMap = {...this.languageMap()};
        const sourceTemplateLanguageMap = {...this.sourceTemplateLanguageMap()};

        this.languages.forEach(language => {
            languageMap[language.id] = language;
            sourceTemplateLanguageMap[language.id] = EntryFormComponent.getSourceTemplateCode(language);

            const hasGroupedEntry = !!groupedDetails[language.id];
            const existingFormGroup = existingLanguageControls.filter(formGroup => formGroup.controls.languageId.value === language.id) ?? [];
            if (existingFormGroup.length > 0) {
                if (hasGroupedEntry) {
                    formGroups.push(this.entryFormService.createLanguageFormGroup(language.id, groupedDetails[language.id]));
                } else {
                    formGroups.push(existingFormGroup[0]);
                }
            } else if (hasGroupedEntry) {
                formGroups.push(this.entryFormService.createLanguageFormGroup(language.id, groupedDetails[language.id]));
            } else if (language.isUiLanguage) {
                formGroups.push(this.entryFormService.createEmptyLanguageFormGroup(language.id));
            }
        });

        this.languageMap.set(languageMap);
        this.sourceTemplateLanguageMap.set(sourceTemplateLanguageMap);
        this.entryFormService.setupLanguagesForm(this.form, formGroups);
        this.languageForms.set([...this.languagesForm]);
    }

    private patchSelections(): void {
        this.headForm.controls.office.setValue(this._formEntry?.office?.id ?? null);
        this.headForm.controls.collection.setValue(this._formEntry?.collection?.id ?? null);
        this.headForm.controls.lenochClassifications.setValue(this._formEntry?.lenochClassifications?.map(lc => lc.id) ?? []);
        this.headForm.controls.relatedCollections.setValue(this._formEntry?.relatedCollections?.map(col => col.id) ?? []);
        this.headForm.controls.glossaries.setValue(this._formEntry?.glossaries?.map(glossary => glossary.id) ?? []);
        this.headForm.controls.adminInfos.setValue(getAdminInfoIds(this._formEntry));
    }

    private isNullOrEmpty(value: string | number | undefined | null): boolean {
        return value === undefined || value === null || value.toString().trim() === '';
    }

    private appendCollectionMarkers(collection: CollectionSummary): void {
        collection.name += collection.exportLindas ? ' (LINDAS)' : '';
        collection.name += collection.activeApi ? ` (${this.translateService.instant('administration.collection.field.activeApi')})` : '';
    }
}
