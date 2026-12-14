import {ComponentFixture, TestBed} from '@angular/core/testing';
import {FormControl, ReactiveFormsModule, Validators} from '@angular/forms';
import {MatButton, MatButtonModule} from '@angular/material/button';
import {By} from '@angular/platform-browser';
import {ActivatedRoute, convertToParamMap, Router, RouterLink, RouterModule} from '@angular/router';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObAlertComponent, ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {CollectionSummary} from 'api/CollectionSummary';
import {EntryModificationDetail} from 'api/EntryModificationDetail';
import {Reliability} from 'api/Reliability';
import {Status} from 'api/Status';
import {MockComponent, MockModule, MockPipe} from 'ng-mocks';
import {firstValueFrom, of, Subject, throwError} from 'rxjs';
import {ErrorService} from '../../shared/error.service';
import {UnsavedChangesService} from '../../shared/unsaved-changes/unsaved-changes.service';
import {EntryFormComponent} from '../entry-form/entry-form.component';
import {EntryService} from '../entry.service';
import {EntryCopyComponent} from './entry-copy.component';

describe('EntryCopyComponent', () => {
    let component: EntryCopyComponent;
    let fixture: ComponentFixture<EntryCopyComponent>;

    const entryServiceMock = {
        create: vi.fn(),
        getModification: vi.fn(),
    };
    const notificationServiceMock = {
        error: vi.fn(),
        success: vi.fn(),
        warning: vi.fn(),
    };
    const errorServiceMock = {
        handleHttpError: vi.fn(),
    };
    const unsavedChangesServiceMock = {
        watch: vi.fn(),
        unwatch: vi.fn(),
        createDeactivateConfirmDialog: vi.fn(),
    };
    const httpInterceptorEventsMock = {
        deactivateNotificationOnNextAPICalls: vi.fn(),
    };
    let entry: EntryModificationDetail;
    const paramMapSubject = new Subject();
    const activatedRouteMock = {
        paramMap: paramMapSubject.asObservable(),
        queryParams: of({s: 'Bund'}),
    };

    const langChangeSubject = new Subject();
    const translateServiceMock = {
        onLangChange: langChangeSubject.asObservable(),
    };
    const formComponent = {
        getFormEntry: vi.fn(),
        getValidationNotifications: vi.fn(),
    };
    const routerMock = {
        navigate: vi.fn(),
        getCurrentNavigation: vi.fn(),
        currentNavigation: vi.fn(() => ({extras: {queryParams: {}}})),
    };

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [
                MockModule(MatButtonModule),
                ReactiveFormsModule,
                RouterModule,
                EntryCopyComponent,
                MockComponent(EntryFormComponent),
                MockComponent(ObAlertComponent),
                MockPipe(TranslatePipe),
            ],
            providers: [
                {provide: EntryService, useValue: entryServiceMock},
                {provide: ObNotificationService, useValue: notificationServiceMock},
                {provide: ObHttpApiInterceptorEvents, useValue: httpInterceptorEventsMock},
                {provide: ErrorService, useValue: errorServiceMock},
                {provide: UnsavedChangesService, useValue: unsavedChangesServiceMock},
                {provide: ActivatedRoute, useValue: activatedRouteMock},
                {provide: Router, useValue: routerMock},
                {provide: TranslateService, useValue: translateServiceMock},
            ],
        }).compileComponents();

        entry = {
            id: 1,
            status: Status.Validated,
            collection: {
                id: 10,
                code: 'VAC1',
                name: 'Value added collection',
            } as CollectionSummary,
            office: {id: 1, name: 'Office1', code: 'OFF1'},
            lenochClassifications: [{id: 1, name: 'Domain1', code: 'DO1'}],
            relatedCollections: [{id: 2, name: 'Collection2', code: 'COL2'} as CollectionSummary],
            glossaries: [{id: 2, name: 'Collection2', code: 'COL2'}],
            conceptSystemPosition: {id: 2, value: 'ConceptSystemPosition2'},
            reliability: Reliability.Tentative,
            references: [],
            languageDetails: [
                {
                    id: 100,
                    abbreviation: 'short',
                    definition: 'def',
                    languageId: 1,
                    name: 'Search Detail',
                    phraseology: 'phraseology',
                    sequence: 0,
                    terminus: 'term',
                },
            ],
        };

        entryServiceMock.create.mockReturnValue(of(entry));
        formComponent.getFormEntry.mockReturnValue(entry);
        formComponent.getValidationNotifications.mockReturnValue(['test']);
        entryServiceMock.getModification.mockReturnValue(of(entry));

        fixture = TestBed.createComponent(EntryCopyComponent);
        component = fixture.componentInstance;

        fixture.detectChanges();
        paramMapSubject.next(convertToParamMap({id: '1'}));
        // Render the loaded entry first, so the view query does not replace the fake form component afterwards.
        await fixture.whenStable();
        component.entryFormComponent = formComponent as unknown as EntryFormComponent;
    });

    afterEach(() => {
        vi.resetAllMocks();
    });

    it('should watch for unsaved changes', () => {
        expect(unsavedChangesServiceMock.watch).toHaveBeenCalledWith('entry-copy', component, component.form);
    });

    it('should keep the query params on the close link', () => {
        const closeLink = fixture.debugElement.query(By.directive(RouterLink)).injector.get(RouterLink);

        expect(closeLink.queryParams).toEqual({s: 'Bund'});
    });

    it('should stop watch for unsaved changes on destroy', () => {
        component.ngOnDestroy();

        expect(unsavedChangesServiceMock.unwatch).toHaveBeenCalledWith('entry-copy');
    });

    it('returns true on canUnload when no change has been made', () => {
        expect(component.canUnload()).toEqual(true);
    });

    it('returns false on canUnload when changes have been made', () => {
        component.form.markAsDirty();

        expect(component.canUnload()).toEqual(false);
    });

    it('returns true on canDeactivate when no change has been made', async () => {
        const canDeactivate = await firstValueFrom(component.canDeactivate());
        expect(canDeactivate).toEqual(true);
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('can save a copied entry', async () => {
        await fixture.whenStable();

        component.save();

        expect(entryServiceMock.create).toHaveBeenCalledTimes(1);
        expect(routerMock.navigate).toHaveBeenCalledTimes(1);
        expect(routerMock.navigate).toHaveBeenCalledWith(['/search/entry', 1, 'update'], {queryParams: {}});
    });

    it('cannot save when invalid', async () => {
        await fixture.whenStable();

        component.form.addControl('test', new FormControl('', Validators.required));

        component.save();

        expect(entryServiceMock.create).not.toHaveBeenCalled();
        expect(notificationServiceMock.warning).toHaveBeenCalledTimes(1);
        expect(notificationServiceMock.warning).toHaveBeenCalledWith({message: 'test'});
    });

    it('loads entry on init and when id changes', () => {
        const expectedEntry = {...entry, id: undefined, concurrencyToken: undefined, lenochClassifications: []};
        expect(component.entry()).toEqual(expectedEntry);
        expect(entryServiceMock.getModification).toHaveBeenCalledTimes(1);
        expect(entryServiceMock.getModification).toHaveBeenCalledWith(1);

        paramMapSubject.next(convertToParamMap({id: 5}));
        expect(entryServiceMock.getModification).toHaveBeenCalledTimes(2);
        expect(entryServiceMock.getModification).toHaveBeenCalledWith(5);

        paramMapSubject.next(convertToParamMap({id: -5}));
        expect(entryServiceMock.getModification).toHaveBeenCalledTimes(2);

        paramMapSubject.next(convertToParamMap({id: 'abc'}));
        expect(entryServiceMock.getModification).toHaveBeenCalledTimes(2);
    });

    it('disables save button when form is pristine', async () => {
        await fixture.whenStable();

        expect(component.form.dirty).toBeFalsy();
        let saveButton = fixture.debugElement.query(By.css('.buttons-bar > button'));
        expect(saveButton.injector.get(MatButton).disabled).toBe(true);
        expect(saveButton).toBeTruthy();
        expect(component.form.pristine).toEqual(true);

        component.form.markAsDirty();
        fixture.detectChanges();
        await fixture.whenStable();

        saveButton = fixture.debugElement.query(By.css('.buttons-bar > button'));
        expect(saveButton.injector.get(MatButton).disabled).toBe(false);
        expect(component.form.pristine).toEqual(false);
        expect(saveButton).toBeTruthy();
    });

    it('should keep the loaded entry when loading another entry fails', () => {
        entryServiceMock.getModification.mockReturnValue(throwError(() => new Error('load failed')));

        paramMapSubject.next(convertToParamMap({id: 5}));

        expect(component.entry()).toEqual({...entry, id: undefined, concurrencyToken: undefined, lenochClassifications: []});
    });
});
