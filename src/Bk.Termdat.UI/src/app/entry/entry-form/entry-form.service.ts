import {Injectable} from '@angular/core';
import {FormArray, FormBuilder, FormControl, FormGroup, ValidatorFn, Validators} from '@angular/forms';
import {AdminInfoSummary} from 'api/AdminInfoSummary';
import {EntryLanguageDetail} from 'api/EntryLanguageDetail';
import {EntryModificationDetail} from 'api/EntryModificationDetail';
import {EntryModificationLanguageDetail} from 'api/EntryModificationLanguageDetail';
import {Reliability} from 'api/Reliability';
import {Status} from 'api/Status';
import {atLeastOneValidator} from '../../shared/at-least-one.validator';
import {AutocompleteValue} from '../../shared/autocomplete/autocomplete.component';
import {ChiplistAutocompleteValue} from '../../shared/chiplist-autocomplete/chiplist-autocomplete.component';
import {ChiplistAutocompleteInputValue} from '../../shared/chiplist-autocomplete-input/chiplist-autocomplete-input.component';
import {dependencyValidator} from '../../shared/dependency.validator';
import {createSubjectFormArray, SubjectFormArray} from '../../shared/subject-form/subject-form';
import {createPictureForm, PictureForm} from './entry-form-picture/picture-form';
import {ExternalLinkForm} from './external-links-form/external-link-form';
import {languageEntriesValidator} from './language-entries.validator';
import {ReferenceForm} from './references-form/reference-form';

/** One synonym of a language (`td-entry-form-synonym`). `trackingId` identifies new synonyms, which have no `id` yet. */
export type EntryLanguageDetailForm = FormGroup<{
    id: FormControl<number | null>;
    trackingId: FormControl<number | null>;
    name: FormControl<string | null>;
    nameSource: FormControl<string | null>;
    terminus: FormControl<string | null>;
    terminusSource: FormControl<string | null>;
    phraseology: FormControl<string | null>;
    phraseologySource: FormControl<string | null>;
    abbreviation: FormControl<string | null>;
    abbreviationSource: FormControl<string | null>;
    definition: FormControl<string | null>;
    definitionSource: FormControl<string | null>;
    note: FormControl<string | null>;
    noteSource: FormControl<string | null>;
    context: FormControl<string | null>;
    contextSource: FormControl<string | null>;
    metadata: FormControl<string | null>;
    metadataSource: FormControl<string | null>;
    country: FormControl<string | null>;
}>;

/** The synonyms of one language. */
export type EntryLanguageForm = FormGroup<{
    languageId: FormControl<number>;
    entries: FormArray<EntryLanguageDetailForm>;
}>;

export type EntryLanguagesFormArray = FormArray<EntryLanguageForm>;

/**
 * Head data of an entry. The autocompletes (`office`, `collection`, `conceptSystemPosition`) write undefined for an unknown value.
 * `references` and `externalLinks` get their rows from `td-references-form` and `td-external-links-form`.
 */
export type EntryHeadForm = FormGroup<{
    id: FormControl<number | null>;
    status: FormControl<Status | null>;
    reliability: FormControl<Reliability | null>;
    identification: FormControl<number | null>;
    office: FormControl<AutocompleteValue>;
    collection: FormControl<AutocompleteValue>;
    comment: FormControl<string | null>;
    lenochClassifications: FormControl<ChiplistAutocompleteValue>;
    relatedCollections: FormControl<ChiplistAutocompleteValue>;
    glossaries: FormControl<ChiplistAutocompleteValue>;
    adminInfos: FormControl<ChiplistAutocompleteInputValue>;
    conceptSystemPosition: FormControl<AutocompleteValue>;
    references: FormArray<ReferenceForm>;
    externalLinks: FormArray<ExternalLinkForm>;
    subjectDomains: SubjectFormArray;
}>;

/**
 * The form `td-entry-form` edits. The pages create it empty with `createEntryForm`;
 * `EntryFormService` adds `head`, `picture` and `languages` when the entry form initializes.
 */
export type EntryForm = FormGroup<{
    head?: EntryHeadForm;
    picture?: PictureForm;
    languages?: EntryLanguagesFormArray;
}>;

export function createEntryForm(): EntryForm {
    return new FormGroup({});
}

/** Admin infos are preselected by id; `td-chiplist-autocomplete-input` replaces the ids by its chips. */
export function getAdminInfoIds(entry?: EntryModificationDetail): number[] {
    return entry?.adminInfos?.flatMap(adminInfo => (adminInfo.id === undefined ? [] : [adminInfo.id])) ?? [];
}

/** Maps the chips of an admin info control to the API model; ids that no chip replaced yet are left out. */
export function toAdminInfos(value: ChiplistAutocompleteInputValue): AdminInfoSummary[] {
    return (
        value
            ?.filter(info => typeof info === 'object')
            .map(info => {
                return {
                    id: info.value ?? undefined,
                    code: info.displayText,
                } as AdminInfoSummary;
            }) ?? []
    );
}

@Injectable({
    providedIn: 'root',
})
export class EntryFormService {
    private trackingIdCounter = 0;

    constructor(private readonly formBuilder: FormBuilder) {}

    createLanguageDetailFormGroup(languageDetail?: EntryModificationLanguageDetail): EntryLanguageDetailForm {
        const {id, name, terminus, phraseology, abbreviation, definition, note, context, metadata, country} = this.createControls(languageDetail);
        const {nameSource, terminusSource, phraseologySource, abbreviationSource, definitionSource, noteSource, contextSource, metadataSource} =
            this.createSourceControls(languageDetail);
        const trackingId = this.formBuilder.control<number | null>(this.trackingIdCounter++);

        return this.formBuilder.group(
            {
                id,
                trackingId,
                name,
                nameSource,
                terminus,
                terminusSource,
                phraseology,
                phraseologySource,
                abbreviation,
                abbreviationSource,
                definition,
                definitionSource,
                note,
                noteSource,
                context,
                contextSource,
                metadata,
                metadataSource,
                country,
            },
            {
                validators: [
                    atLeastOneValidator(Validators.required, ['name', 'terminus', 'phraseology', 'abbreviation']) as ValidatorFn,
                    dependencyValidator(Validators.required, nameSource, name),
                    dependencyValidator(Validators.required, terminusSource, terminus),
                    dependencyValidator(Validators.required, phraseologySource, phraseology),
                    dependencyValidator(Validators.required, abbreviationSource, abbreviation),
                    dependencyValidator(Validators.required, definitionSource, definition),
                    dependencyValidator(Validators.required, noteSource, note),
                    dependencyValidator(Validators.required, contextSource, context),
                    dependencyValidator(Validators.required, metadataSource, metadata),
                ],
            }
        );
    }

    /** Adds the head and an empty picture group to the form and returns the head. */
    setupHeadForm(form: EntryForm, formEntry?: EntryModificationDetail): EntryHeadForm {
        const lenochClassifications = formEntry?.lenochClassifications?.map(lc => lc.id) ?? [];
        const relatedCollections = formEntry?.relatedCollections?.map(col => col.id) ?? [];
        const glossaries = formEntry?.glossaries?.map(glossary => glossary.id) ?? [];

        const head = this.formBuilder.group({
            id: this.formBuilder.control<number | null>({value: formEntry?.id ?? null, disabled: true}),
            status: this.formBuilder.control<Status | null>(formEntry?.status ?? null, {validators: [Validators.required]}),
            reliability: this.formBuilder.control<Reliability | null>(formEntry?.reliability ?? null, {validators: [Validators.required]}),
            identification: this.formBuilder.control<number | null>(formEntry?.identification ?? null),
            office: this.formBuilder.control<AutocompleteValue>(formEntry?.office?.id ?? null, {validators: [Validators.required]}),
            collection: this.formBuilder.control<AutocompleteValue>(formEntry?.collection?.id ?? null, {validators: [Validators.required]}),
            comment: this.formBuilder.control<string | null>(formEntry?.comment ?? null),
            lenochClassifications: this.formBuilder.control<ChiplistAutocompleteValue>(lenochClassifications),
            relatedCollections: this.formBuilder.control<ChiplistAutocompleteValue>(relatedCollections),
            glossaries: this.formBuilder.control<ChiplistAutocompleteValue>(glossaries),
            adminInfos: this.formBuilder.control<ChiplistAutocompleteInputValue>(getAdminInfoIds(formEntry)),
            conceptSystemPosition: this.formBuilder.control<AutocompleteValue>({value: formEntry?.conceptSystemPosition?.id ?? null, disabled: true}),
            references: this.formBuilder.array<ReferenceForm>([]),
            externalLinks: this.formBuilder.array<ExternalLinkForm>([]),
            subjectDomains: createSubjectFormArray(true),
        });

        form.setControl('head', head);
        form.setControl('picture', createPictureForm());
        return head;
    }

    setupLanguagesForm(form: EntryForm, formGroups: EntryLanguageForm[]): void {
        const formArray = this.formBuilder.array(formGroups, {
            validators: [Validators.minLength(1), languageEntriesValidator(1) as ValidatorFn],
        });

        form.setControl('languages', formArray);
    }

    createEmptyLanguageFormGroup(languageId: number, addEntryForm = false): EntryLanguageForm {
        const controls = addEntryForm ? [this.createLanguageDetailFormGroup()] : [];

        return this.formBuilder.group({
            languageId: this.formBuilder.nonNullable.control(languageId),
            entries: this.formBuilder.array(controls),
        });
    }

    createLanguageFormGroup(languageId: number, languageDetails: EntryModificationLanguageDetail[]): EntryLanguageForm {
        const controls = languageDetails.map(detail => this.createLanguageDetailFormGroup(detail));

        return this.formBuilder.group({
            languageId: this.formBuilder.nonNullable.control(languageId),
            entries: this.formBuilder.array(controls),
        });
    }

    /** Maps the synonyms of all languages to the API model; `sequence` is the position within the language. */
    toLanguageDetails(languages: ReturnType<EntryLanguagesFormArray['getRawValue']>): EntryLanguageDetail[] {
        return languages.flatMap(({entries, languageId}) => {
            return entries.map((entry, i) => {
                return {
                    id: entry.id,
                    languageId,
                    sequence: i + 1,
                    name: entry.name,
                    nameSource: entry.nameSource,
                    terminus: entry.terminus,
                    terminusSource: entry.terminusSource,
                    phraseology: entry.phraseology,
                    phraseologySource: entry.phraseologySource,
                    abbreviation: entry.abbreviation,
                    abbreviationSource: entry.abbreviationSource,
                    definition: entry.definition,
                    definitionSource: entry.definitionSource,
                    note: entry.note,
                    noteSource: entry.noteSource,
                    context: entry.context,
                    contextSource: entry.contextSource,
                    metadata: entry.metadata,
                    metadataSource: entry.metadataSource,
                    country: entry.country,
                } as EntryLanguageDetail;
            });
        });
    }

    private createSourceControls(languageDetail: EntryModificationLanguageDetail | undefined) {
        const nameSource = this.formBuilder.control(languageDetail?.nameSource ?? null);
        const terminusSource = this.formBuilder.control(languageDetail?.terminusSource ?? null);
        const phraseologySource = this.formBuilder.control(languageDetail?.phraseologySource ?? null);
        const abbreviationSource = this.formBuilder.control(languageDetail?.abbreviationSource ?? null);
        const definitionSource = this.formBuilder.control(languageDetail?.definitionSource ?? null);
        const noteSource = this.formBuilder.control(languageDetail?.noteSource ?? null);
        const contextSource = this.formBuilder.control(languageDetail?.contextSource ?? null);
        const metadataSource = this.formBuilder.control(languageDetail?.metadataSource ?? null);
        return {
            nameSource,
            terminusSource,
            phraseologySource,
            abbreviationSource,
            definitionSource,
            noteSource,
            contextSource,
            metadataSource,
        };
    }

    private createControls(languageDetail: EntryModificationLanguageDetail | undefined) {
        const id = this.formBuilder.control({value: languageDetail?.id ?? null, disabled: true});
        const name = this.formBuilder.control(languageDetail?.name ?? null);
        const terminus = this.formBuilder.control(languageDetail?.terminus ?? null);
        const phraseology = this.formBuilder.control(languageDetail?.phraseology ?? null);
        const abbreviation = this.formBuilder.control(languageDetail?.abbreviation ?? null);
        const definition = this.formBuilder.control(languageDetail?.definition ?? null);
        const note = this.formBuilder.control(languageDetail?.note ?? null);
        const context = this.formBuilder.control(languageDetail?.context ?? null);
        const metadata = this.formBuilder.control(languageDetail?.metadata ?? null);
        const country = this.formBuilder.control(languageDetail?.country ?? null);
        return {id, name, terminus, phraseology, abbreviation, definition, note, context, metadata, country};
    }
}
