import {CdkTextareaAutosize} from '@angular/cdk/text-field';
import {signal} from '@angular/core';
import {ComponentFixture, TestBed} from '@angular/core/testing';
import {ReactiveFormsModule} from '@angular/forms';
import {MatFormFieldModule} from '@angular/material/form-field';
import {MatIconModule} from '@angular/material/icon';
import {By} from '@angular/platform-browser';
import {ActivatedRoute, Router, RouterLink} from '@angular/router';
import {TranslateService} from '@ngx-translate/core';
import {ObHttpApiInterceptorEvents, ObNotificationService, ObUnsavedChangesDirective} from '@oblique/oblique';
import {CollectionSummary} from 'api/CollectionSummary';
import {UserAccountDetail} from 'api/UserAccountDetail';
import {MockComponent, MockDirectives, MockModule} from 'ng-mocks';
import {of, Subject, throwError} from 'rxjs';
import {ExtendedSearchFiltersService} from '../../../search/extended-search-filters.service';
import {AutocompleteComponent} from '../../../shared/autocomplete/autocomplete.component';
import {Chip} from '../../../shared/chiplist-autocomplete/Chip';
import {ChiplistAutocompleteComponent} from '../../../shared/chiplist-autocomplete/chiplist-autocomplete.component';
import {ErrorService} from '../../../shared/error.service';
import {UserAccountService} from '../user-account.service';
import {UserAdministrationUpdateComponent} from './user-administration-update.component';

describe('UserAdministrationUpdateComponent', () => {
    let component: UserAdministrationUpdateComponent;
    let fixture: ComponentFixture<UserAdministrationUpdateComponent>;

    const langChangeSubject = new Subject();
    const translateServiceMock = {
        translate: vi.fn((key: string) => signal(key)),
        onLangChange: langChangeSubject.asObservable(),
        getCurrentLang: vi.fn(() => 'de'),
        instant: vi.fn(),
    };
    const userAccountServiceMock = {
        get: vi.fn(),
        update: vi.fn(),
    };
    const extendedSearchFiltersServiceMock = {
        getCollections: vi.fn(),
        getGlossaries: vi.fn(),
    };
    const httpApiInterceptorEventsMock = {
        deactivateNotificationOnNextAPICalls: vi.fn(),
    };
    const errorServiceMock = {
        handleHttpError: vi.fn(),
    };
    const notificationServiceMock = {
        success: vi.fn(),
        error: vi.fn(),
    };
    const routerMock = {
        navigate: vi.fn(),
        paramMap: vi.fn(),
    };
    const paramMock = {get: vi.fn()};
    const routeMock = {
        paramMap: of(paramMock),
    };
    const collections = [{id: 1, name: 'Collection1', code: 'COL1'} as CollectionSummary, {id: 2, name: 'Collection2', code: 'COL2'} as CollectionSummary];
    const glossaries = [
        {id: 1, name: 'Glossary1', code: 'GLO1'},
        {id: 2, name: 'Glossary2', code: 'GLO2'},
    ];
    const userAccountDetailWriter: UserAccountDetail = {
        id: 1,
        email: '',
        firstName: 'Herbert',
        lastName: 'Herrmann',
        hasFullAccess: true,
        isWriter: true,
        isSuperReader: false,
        lastAction: undefined,
        role: 'Writer',
        glossaries: [{code: 'g1', id: 1, name: 'glossary one'}],
        collections: [{id: 1, code: 'c1', name: 'collection one'} as CollectionSummary],
        hasRole: false,
    };

    const userAccountDetailSuperReader: UserAccountDetail = {
        id: 1,
        email: '',
        firstName: 'Herbert',
        lastName: 'Herrmann',
        hasFullAccess: true,
        isWriter: false,
        isSuperReader: true,
        lastAction: undefined,
        role: 'SuperReader',
        glossaries: [{code: 'g1', id: 1, name: 'glossary one'}],
        collections: [{id: 1, code: 'c1', name: 'collection one'} as CollectionSummary],
        hasRole: false,
    };

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [
                ReactiveFormsModule,
                MockModule(MatFormFieldModule),
                MockModule(MatIconModule),
                UserAdministrationUpdateComponent,
                MockComponent(ChiplistAutocompleteComponent),
                MockComponent(AutocompleteComponent),
                MockDirectives(RouterLink, ObUnsavedChangesDirective, CdkTextareaAutosize),
            ],
            providers: [
                {provide: UserAccountService, useValue: userAccountServiceMock},
                {provide: ExtendedSearchFiltersService, useValue: extendedSearchFiltersServiceMock},
                {provide: ObNotificationService, useValue: notificationServiceMock},
                {provide: ObHttpApiInterceptorEvents, useValue: httpApiInterceptorEventsMock},
                {provide: ErrorService, useValue: errorServiceMock},
                {provide: Router, useValue: routerMock},
                {provide: ActivatedRoute, useValue: routeMock},
                {provide: TranslateService, useValue: translateServiceMock},
            ],
        }).compileComponents();
        userAccountServiceMock.get.mockReturnValue(of(userAccountDetailWriter));
        extendedSearchFiltersServiceMock.getCollections.mockReturnValue(of(collections));
        extendedSearchFiltersServiceMock.getGlossaries.mockReturnValue(of(glossaries));
        userAccountServiceMock.update.mockReturnValue(of({}));
        paramMock.get.mockReturnValue(1);

        fixture = TestBed.createComponent(UserAdministrationUpdateComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
        vi.clearAllMocks();

        await fixture.whenStable();
    });

    afterEach(() => {
        vi.resetAllMocks();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('should fill the form with the loaded account and the ids of its collections and glossaries', () => {
        expect(component.form.getRawValue()).toEqual({
            id: 1,
            firstName: 'Herbert',
            lastName: 'Herrmann',
            email: '',
            role: 'Writer',
            lastAction: null,
            collections: [1],
            glossaries: [1],
            information: null,
        });
    });

    it('should pass chips loaded after the first render to the chiplists', async () => {
        const reloadedCollections$ = new Subject<CollectionSummary[]>();
        extendedSearchFiltersServiceMock.getCollections.mockReturnValue(reloadedCollections$);
        extendedSearchFiltersServiceMock.getGlossaries.mockReturnValue(of(glossaries));
        userAccountServiceMock.get.mockReturnValue(of(userAccountDetailWriter));

        langChangeSubject.next({});
        reloadedCollections$.next([collections[1]]);
        reloadedCollections$.complete();
        await fixture.whenStable();

        const [collectionChiplist, glossaryChiplist] = fixture.debugElement
            .queryAll(By.directive(ChiplistAutocompleteComponent))
            .map(debugElement => debugElement.componentInstance as ChiplistAutocompleteComponent);
        expect(collectionChiplist.chips).toEqual([Chip.fromOption(collections[1])]);
        expect(glossaryChiplist.chips).toEqual(glossaries.map(Chip.fromOption));
    });

    it('should update on save', () => {
        component.save();

        expect(httpApiInterceptorEventsMock.deactivateNotificationOnNextAPICalls).toHaveBeenCalledTimes(1);
        expect(errorServiceMock.handleHttpError).not.toHaveBeenCalled();
        expect(notificationServiceMock.success).toHaveBeenCalledTimes(1);
        expect(routerMock.navigate).toHaveBeenCalledTimes(1);
    });

    it('should handle error on save', () => {
        userAccountServiceMock.update.mockReturnValue(throwError(() => ({})));

        component.save();

        expect(httpApiInterceptorEventsMock.deactivateNotificationOnNextAPICalls).toHaveBeenCalledTimes(1);
        expect(errorServiceMock.handleHttpError).toHaveBeenCalledTimes(1);
        expect(notificationServiceMock.success).not.toHaveBeenCalled();
        expect(routerMock.navigate).not.toHaveBeenCalled();
    });

    it('cannot save when form invalid', async () => {
        component.form.controls.collections.patchValue(null);

        component.save();

        expect(notificationServiceMock.success).toHaveBeenCalledTimes(0);
        expect(component.form.invalid).toBe(true);
        expect(component.form.controls.collections.invalid).toBe(true);
    });

    it('should disable field glossaries for non-writer users', async () => {
        userAccountServiceMock.get.mockReturnValue(of(userAccountDetailSuperReader));

        component.ngOnInit();

        expect(component.form.controls.glossaries.disabled).toBe(true);
    });

    it('should enable field glossaries for writer users', async () => {
        userAccountServiceMock.get.mockReturnValue(of(userAccountDetailWriter));

        component.ngOnInit();

        expect(component.form.controls.glossaries.disabled).toBe(false);
    });
});
