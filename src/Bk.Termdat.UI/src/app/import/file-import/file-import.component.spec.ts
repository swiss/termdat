import {ComponentFixture, TestBed} from '@angular/core/testing';
import {ReactiveFormsModule} from '@angular/forms';
import {MatButtonModule} from '@angular/material/button';
import {MatChip} from '@angular/material/chips';
import {MatOptionModule} from '@angular/material/core';
import {MatFormFieldModule} from '@angular/material/form-field';
import {MatIconModule} from '@angular/material/icon';
import {MatInputModule} from '@angular/material/input';
import {MatSelectModule} from '@angular/material/select';
import {By} from '@angular/platform-browser';
import {Router} from '@angular/router';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {AdminInfoSummary} from 'api/AdminInfoSummary';
import {CollectionSummary} from 'api/CollectionSummary';
import {FileImportResult} from 'api/FileImportResult';
import {GlossarySummary} from 'api/GlossarySummary';
import {OfficeSummary} from 'api/OfficeSummary';
import {Status} from 'api/Status';
import {MockComponent, MockModule, MockPipe} from 'ng-mocks';
import {Subject, of, throwError} from 'rxjs';
import {CollectionService} from '../../administration/collection/collection.service';
import {GlossaryService} from '../../administration/glossary/glossary.service';
import {EntryService} from '../../entry/entry.service';
import {ExtendedSearchFiltersService} from '../../search/extended-search-filters.service';
import {AutocompleteComponent} from '../../shared/autocomplete/autocomplete.component';
import {ChiplistAutocompleteComponent} from '../../shared/chiplist-autocomplete/chiplist-autocomplete.component';
import {ChiplistAutocompleteInputComponent} from '../../shared/chiplist-autocomplete-input/chiplist-autocomplete-input.component';
import {FileSizePipe} from '../../shared/file-size.pipe';
import {Option} from '../../shared/Option';
import {createSubjectForm} from '../../shared/subject-form/subject-form';
import {SubjectFormComponent} from '../../shared/subject-form/subject-form.component';
import {FileImportErrorComponent} from './file-import-error/file-import-error.component';
import {FileImportUploadComponent} from './file-import-upload/file-import-upload.component';
import {FileImportComponent} from './file-import.component';
import {FileImportService} from './file-import.service';

describe('FileImportComponent', () => {
    let component: FileImportComponent;
    let fixture: ComponentFixture<FileImportComponent>;

    let collections: CollectionSummary[] = [];
    let offices: OfficeSummary[] = [];
    let states: Option[] = [];
    let reliabilities: Option[] = [];
    let adminInfos: AdminInfoSummary[] = [];
    let glossaries: GlossarySummary[] = [];

    const fileImportResult: FileImportResult = {adminInfoCode: 'Test_Info'};

    const langChangeSubject = new Subject();
    const translateServiceMock = {
        onLangChange: langChangeSubject.asObservable(),
        getCurrentLang: vi.fn(() => 'de'),
        instant: vi.fn(),
    };

    const entryServiceMock = {
        getReliabilities: vi.fn(),
    };

    const collectionServiceMock = {
        getModificationCollections: vi.fn(),
    };

    const glossaryServiceMock = {
        getModificationGlossaries: vi.fn(),
    };

    const extendedSearchFiltersServiceMock = {
        getOffices: vi.fn(),
        getStates: vi.fn(),
        getAdminInfos: vi.fn(),
    };

    const fileImportServiceMock = {
        importFile: vi.fn(),
    };

    const notificationServiceMock = {
        success: vi.fn(),
    };

    const routerMock = {
        navigate: vi.fn(),
    };

    const httpInterceptorEventsMock = {
        deactivateNotificationOnNextAPICalls: vi.fn(),
    };

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [
                ReactiveFormsModule,
                MockModule(MatIconModule),
                MockModule(MatFormFieldModule),
                MockModule(MatSelectModule),
                MockModule(MatOptionModule),
                MockModule(MatButtonModule),
                MockModule(MatInputModule),
                FileImportComponent,
                MockComponent(SubjectFormComponent),
                MockComponent(FileImportErrorComponent),
                MockComponent(FileImportUploadComponent),
                MockComponent(AutocompleteComponent),
                MockComponent(ChiplistAutocompleteComponent),
                MockComponent(ChiplistAutocompleteInputComponent),
                MockComponent(MatChip),
                MockPipe(FileSizePipe),
                MockPipe(TranslatePipe, (key: string) => key),
            ],
            providers: [
                {provide: TranslateService, useValue: translateServiceMock},
                {provide: ExtendedSearchFiltersService, useValue: extendedSearchFiltersServiceMock},
                {provide: ObNotificationService, useValue: notificationServiceMock},
                {provide: EntryService, useValue: entryServiceMock},
                {provide: CollectionService, useValue: collectionServiceMock},
                {provide: GlossaryService, useValue: glossaryServiceMock},
                {provide: FileImportService, useValue: fileImportServiceMock},
                {provide: Router, useValue: routerMock},
                {provide: ObHttpApiInterceptorEvents, useValue: httpInterceptorEventsMock},
            ],
        }).compileComponents();

        collections = [{id: 1, name: 'Collection1', code: 'COL1'} as CollectionSummary, {id: 2, name: 'Collection2', code: 'COL2'} as CollectionSummary];
        offices = [
            {id: 1, name: 'Office1', code: 'OFF1'},
            {id: 2, name: 'Office2', code: 'OFF2'},
        ];
        states = [{id: 1, name: 'State1', code: 'ST1'} as Option, {id: 2, name: 'State2', code: 'ST2'} as Option];
        reliabilities = [{id: 1, name: 'Reliability1', code: 'R1'} as Option, {id: 2, name: 'Reliability2', code: 'R2'} as Option];
        adminInfos = [
            {id: 1, code: 'info1'},
            {id: 2, code: 'info2'},
        ];
        glossaries = [
            {id: 1, name: 'Glossary1', code: 'GLOS1'},
            {id: 2, name: 'Glossary2', code: 'GLOS2'},
        ];

        extendedSearchFiltersServiceMock.getOffices.mockReturnValue(of(offices));
        extendedSearchFiltersServiceMock.getStates.mockReturnValue(of(states));
        extendedSearchFiltersServiceMock.getAdminInfos.mockReturnValue(of(adminInfos));
        collectionServiceMock.getModificationCollections.mockReturnValue(of(collections));
        glossaryServiceMock.getModificationGlossaries.mockReturnValue(of(glossaries));
        entryServiceMock.getReliabilities.mockReturnValue(of(reliabilities));
        fileImportServiceMock.importFile.mockReturnValue(of(fileImportResult));

        fixture = TestBed.createComponent(FileImportComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('should load the master data and reload it on language change', () => {
        expect(component.offices()).toEqual(offices);
        expect(component.collections()).toEqual(collections);
        expect(component.states()).toEqual(states);
        expect(component.reliabilities()).toEqual(reliabilities);
        expect(component.adminInfoChips().map(chip => chip.value)).toEqual([1, 2]);
        expect(component.glossaryChips().map(chip => chip.displayText)).toEqual(['GLOS1 - Glossary1', 'GLOS2 - Glossary2']);

        const reloadedOffices = [{id: 3, name: 'Office3', code: 'OFF3'}];
        extendedSearchFiltersServiceMock.getOffices.mockReturnValue(of(reloadedOffices));
        langChangeSubject.next({});

        expect(component.offices()).toEqual(reloadedOffices);
    });

    it('should show empty lists when the master data cannot be loaded', () => {
        extendedSearchFiltersServiceMock.getOffices.mockReturnValue(throwError(() => new Error('load failed')));
        langChangeSubject.next({});

        expect(component.offices()).toEqual([]);
        expect(component.collections()).toEqual(collections);
    });

    it('should navigate back on cancel', () => {
        component.cancel();
        expect(routerMock.navigate).toHaveBeenCalled();
    });

    it('should not call service when no file is selected', () => {
        component.form.patchValue({
            office: 1,
            collection: 2,
            reliability: 3,
            status: Status.Validated,
            comment: '5',
            glossaries: [],
            adminInfos: [],
        });

        component.form.controls.subjectDomains.push(createSubjectForm(1, [2, 3], true));
        component.form.controls.subjectDomains.push(createSubjectForm(5, [6, 7], true));

        component.noFileSelected.set(true);

        expect(component.form.valid).toBe(true);

        component.import();

        expect(fileImportServiceMock.importFile).toHaveBeenCalledTimes(0);
    });

    it('should not call service when form is invalid', () => {
        component.form.patchValue({
            collection: 2,
            reliability: 3,
            status: Status.Validated,
            comment: '5',
            glossaries: [],
            adminInfos: [],
        });

        component.noFileSelected.set(false);

        expect(component.form.valid).toBe(false);

        component.import();

        expect(fileImportServiceMock.importFile).toHaveBeenCalledTimes(0);
    });

    it('should call service when a file is selected', () => {
        component.form.patchValue({
            office: 1,
            collection: 2,
            reliability: 3,
            status: Status.Validated,
            comment: '5',
            glossaries: [],
            adminInfos: [],
        });

        component.form.controls.subjectDomains.push(createSubjectForm(1, [2, 3], true));
        component.form.controls.subjectDomains.push(createSubjectForm(5, [6, 7], true));

        expect(component.form.getRawValue()).toEqual({
            office: 1,
            collection: 2,
            reliability: 3,
            status: Status.Validated,
            comment: '5',
            glossaries: [],
            adminInfos: [],
            subjectDomains: [
                {domains: [2, 3], subject: 1},
                {domains: [6, 7], subject: 5},
            ],
        });

        component.noFileSelected.set(false);

        expect(component.form.valid).toBe(true);

        component.import();

        expect(fileImportServiceMock.importFile).toHaveBeenCalledTimes(1);
    });

    it('should hide the chosen file after a successful import', async () => {
        component.form.patchValue({office: 1, collection: 2, reliability: 3, status: Status.Validated, comment: '5', glossaries: [], adminInfos: []});
        component.form.controls.subjectDomains.push(createSubjectForm(1, [2], true));
        component.importFile(new File(['content'], 'terms.tbx'));
        await fixture.whenStable();
        expect(fixture.nativeElement.textContent).toContain('terms.tbx');

        component.import();
        await fixture.whenStable();

        expect(component.noFileSelected()).toBe(true);
        expect(component.importedFile()).toBeUndefined();
        expect(fixture.nativeElement.textContent).not.toContain('terms.tbx');
    });

    it('should show the error of a header field', async () => {
        component.form.controls.office.setErrors({required: true});
        await fixture.whenStable();

        expect(fixture.debugElement.queryAll(By.css('mat-error')).map(error => error.nativeElement.textContent.trim())).toContain('entry.error.required');
    });
});
