import {signal} from '@angular/core';
import {ComponentFixture, TestBed} from '@angular/core/testing';
import {ReactiveFormsModule} from '@angular/forms';
import {MatButtonModule} from '@angular/material/button';
import {DateAdapter, MAT_DATE_FORMATS} from '@angular/material/core';
import {MatDialog} from '@angular/material/dialog';
import {MatFormFieldModule} from '@angular/material/form-field';
import {MatIconModule} from '@angular/material/icon';
import {MatInputModule} from '@angular/material/input';
import {MatPaginatorModule} from '@angular/material/paginator';
import {MatSortModule} from '@angular/material/sort';
import {MatTableModule} from '@angular/material/table';
import {MatTooltipModule} from '@angular/material/tooltip';
import {Router} from '@angular/router';
import {TranslateService} from '@ngx-translate/core';
import {ObHttpApiInterceptorEvents, ObInputClearModule, ObNotificationService, ObUnsavedChangesService, WINDOW} from '@oblique/oblique';
import {StatisticSearchResult} from 'api/StatisticSearchResult';
import {StatisticSummary} from 'api/StatisticSummary';
import {MockComponent, MockModule} from 'ng-mocks';
import {EMPTY, of, Subject, throwError} from 'rxjs';
import {ConfirmDeleteDialogComponent} from '../../shared/confirm-delete-dialog/confirm-delete-dialog.component';
import {ErrorService} from '../../shared/error.service';
import {TD_DATE_FORMATS, TdDateAdapter} from '../../shared/td-date-adapter';
import {StatisticComponent} from './statistic.component';
import {StatisticService} from './statistic.service';

describe('StatisticComponent', () => {
    let component: StatisticComponent;
    let fixture: ComponentFixture<StatisticComponent>;

    const langChangeSubject = new Subject();
    const translateServiceMock = {
        translate: vi.fn((key: string) => signal(key)),
        instant: vi.fn((key: string) => key),
        onLangChange: langChangeSubject.asObservable(),
        getCurrentLang: vi.fn(() => 'de'),
    };
    const errorServiceMock = {
        handleHttpError: vi.fn(() => throwError(() => ({error: {}}))),
    };
    const httpInterceptorEventsMock = {
        deactivateNotificationOnNextAPICalls: vi.fn(),
    };
    const dialogRefMock = {
        afterClosed: vi.fn(),
    };
    const dialogMock = {
        open: vi.fn(() => dialogRefMock),
    };
    const notificationServiceMock = {
        warning: vi.fn(),
        success: vi.fn(),
    };

    let statisticSummaries: StatisticSummary[] = [];

    let searchResult: StatisticSearchResult;

    const statisticServiceMock = {
        getStatisticsBySearchQuery: vi.fn(),
        delete: vi.fn(),
        deleteSelection: vi.fn(),
    };

    const routerMock = {
        navigate: vi.fn(),
    };

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [
                MockModule(MatPaginatorModule),
                MockModule(MatFormFieldModule),
                MockModule(MatTableModule),
                MockModule(MatInputModule),
                MockModule(MatSortModule),
                MockModule(MatTooltipModule),
                MockModule(MatButtonModule),
                MockModule(MatIconModule),
                MockModule(ObInputClearModule),
                ReactiveFormsModule,
                StatisticComponent,
                MockComponent(ConfirmDeleteDialogComponent),
            ],
            providers: [
                {provide: WINDOW, useValue: window},
                {provide: DateAdapter, useClass: TdDateAdapter},
                {provide: MAT_DATE_FORMATS, useValue: TD_DATE_FORMATS},
                {provide: TranslateService, useValue: translateServiceMock},
                {provide: StatisticService, useValue: statisticServiceMock},
                {provide: ErrorService, useValue: errorServiceMock},
                {provide: MatDialog, useValue: dialogMock},
                {provide: ObNotificationService, useValue: notificationServiceMock},
                {provide: ObHttpApiInterceptorEvents, useValue: httpInterceptorEventsMock},
                {provide: Router, useValue: routerMock},
            ],
        }).compileComponents();

        statisticSummaries = [
            {
                id: 10000,
                searchText: 'SearchText1',
                numberOfSearches: 53,
                languages: 'DE, FR, EN',
                searchFields: 'AB, Na, Md',
                dateLastSearch: new Date(),
            },
            {
                id: 20000,
                searchText: 'SearchText2',
                numberOfSearches: 15,
                languages: 'DE, FR, EN, IT',
                searchFields: 'AB, Na, Md, PH, VE',
                dateLastSearch: new Date(),
            },
        ];

        searchResult = {
            statistics: statisticSummaries,
            totalCount: 2,
        };

        statisticServiceMock.getStatisticsBySearchQuery.mockReturnValue(of(searchResult));
        dialogRefMock.afterClosed.mockReturnValue(of({}));

        fixture = TestBed.createComponent(StatisticComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
        await fixture.whenStable();
    });

    afterEach(() => {
        vi.clearAllMocks();
        vi.restoreAllMocks();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('should set paginator and sort', () => {
        expect(component.pagination()).toBeDefined();
        expect(component.sort).toBeDefined();
    });

    it('should load statistics on init', () => {
        expect(statisticServiceMock.getStatisticsBySearchQuery).toHaveBeenCalledTimes(1);
        expect(component.dataSource.data).toEqual(statisticSummaries);
    });

    it('should load statistics only once on init when the response arrives after the first render', async () => {
        const response = new Subject<StatisticSearchResult>();
        statisticServiceMock.getStatisticsBySearchQuery.mockClear();
        statisticServiceMock.getStatisticsBySearchQuery.mockReturnValue(response);
        const delayedFixture = TestBed.createComponent(StatisticComponent);
        delayedFixture.detectChanges();
        await delayedFixture.whenStable();

        response.next(searchResult);
        await delayedFixture.whenStable();

        expect(statisticServiceMock.getStatisticsBySearchQuery).toHaveBeenCalledTimes(1);
        expect(delayedFixture.componentInstance.dataSource.data).toEqual(statisticSummaries);
    });

    it('should reload statistics only once when the start date changes', async () => {
        const response = new Subject<StatisticSearchResult>();
        statisticServiceMock.getStatisticsBySearchQuery.mockClear();
        statisticServiceMock.getStatisticsBySearchQuery.mockReturnValue(response);
        const startDate = new Date(new Date().setMonth(new Date().getMonth() - 1));

        component.formGroup.controls.fromDate.setValue(startDate);
        response.next(searchResult);
        await fixture.whenStable();

        expect(statisticServiceMock.getStatisticsBySearchQuery).toHaveBeenCalledTimes(1);
        expect(statisticServiceMock.getStatisticsBySearchQuery).toHaveBeenCalledWith(expect.anything(), '', null, startDate, expect.any(Date));
    });

    it('should reload statistics only once when the filter is cleared', () => {
        component.formGroup.controls.filterText.setValue('test');
        statisticServiceMock.getStatisticsBySearchQuery.mockClear();

        component.clearFilter();

        expect(statisticServiceMock.getStatisticsBySearchQuery).toHaveBeenCalledTimes(1);
        expect(statisticServiceMock.getStatisticsBySearchQuery).toHaveBeenCalledWith(expect.anything(), '', '', expect.any(Date), expect.any(Date));
    });

    it('should reload statistics on language change', () => {
        component.dataSource.data = [];

        langChangeSubject.next(true);

        expect(statisticServiceMock.getStatisticsBySearchQuery).toHaveBeenCalledTimes(2);
        expect(component.dataSource.data).toEqual(statisticSummaries);
    });

    it('should render the search result after a reload', async () => {
        statisticServiceMock.getStatisticsBySearchQuery.mockReturnValue(of({statistics: statisticSummaries, totalCount: 42}));

        langChangeSubject.next(true);
        await fixture.whenStable();

        expect(component.searchResult()?.totalCount).toBe(42);
        expect(component.dateFilterChanged()).toBe(true);
        expect(fixture.nativeElement.querySelector('.header .buttons button')).not.toBeNull();
    });

    it('should call statistic service when searching', () => {
        expect(component.dataSource.filteredData.length).toBe(2);

        component.search();

        expect(statisticServiceMock.getStatisticsBySearchQuery).toHaveBeenCalledTimes(2);
    });

    it('should display confirm dialog on delete', () => {
        dialogRefMock.afterClosed.mockReturnValue(EMPTY);

        component.delete({
            id: 100,
            searchText: 'test',
            numberOfSearches: 33,
            languages: 'DE, FR',
            searchFields: 'AB, CD',
            dateLastSearch: new Date(),
        });

        expect(dialogMock.open).toHaveBeenCalled();
        expect(dialogRefMock.afterClosed).toHaveBeenCalled();
        expect(notificationServiceMock.warning).not.toHaveBeenCalled();
    });

    it('should not delete statistic if confirmation is declined', () => {
        dialogRefMock.afterClosed.mockReturnValue(of(undefined));

        component.delete({
            id: 100,
            searchText: 'test',
            numberOfSearches: 33,
            languages: 'DE, FR',
            searchFields: 'AB, CD',
            dateLastSearch: new Date(),
        });

        expect(dialogMock.open).toHaveBeenCalled();
        expect(dialogRefMock.afterClosed).toHaveBeenCalled();
        expect(notificationServiceMock.warning).not.toHaveBeenCalled();
        expect(httpInterceptorEventsMock.deactivateNotificationOnNextAPICalls).not.toHaveBeenCalled();
        expect(statisticServiceMock.delete).not.toHaveBeenCalled();
        expect(errorServiceMock.handleHttpError).not.toHaveBeenCalled();
    });

    it('should delete statistic if confirmed', () => {
        vi.clearAllMocks();

        dialogRefMock.afterClosed.mockReturnValue(of(true));
        statisticServiceMock.delete.mockReturnValue(of({}));

        component.delete({
            id: 100,
            searchText: 'test',
            numberOfSearches: 33,
            languages: 'DE, FR',
            searchFields: 'AB, CD',
            dateLastSearch: new Date(),
        });

        expect(notificationServiceMock.warning).not.toHaveBeenCalled();
        expect(dialogMock.open).toHaveBeenCalled();
        expect(dialogRefMock.afterClosed).toHaveBeenCalled();
        expect(statisticServiceMock.delete).toHaveBeenCalledTimes(1);
        expect(statisticServiceMock.delete).toHaveBeenCalledWith(100);
        expect(errorServiceMock.handleHttpError).not.toHaveBeenCalled();
        expect(statisticServiceMock.getStatisticsBySearchQuery).toHaveBeenCalled();
        expect(statisticServiceMock.getStatisticsBySearchQuery).toHaveBeenCalledTimes(1);
        expect(component.dataSource.data).toBe(statisticSummaries);
    });

    it('should display confirm dialog on bulk delete', () => {
        dialogRefMock.afterClosed.mockReturnValue(EMPTY);

        component.bulkDelete();

        expect(dialogMock.open).toHaveBeenCalled();
        expect(dialogRefMock.afterClosed).toHaveBeenCalled();
        expect(notificationServiceMock.warning).not.toHaveBeenCalled();
    });

    it('should let the user leave without confirmation after changing the filter', async () => {
        const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false);
        const filterInput: HTMLInputElement = fixture.nativeElement.querySelector('input[formcontrolname="filterText"]');

        filterInput.value = 'test';
        filterInput.dispatchEvent(new Event('input'));
        await fixture.whenStable();

        expect(component.formGroup.dirty).toBe(true);
        expect(TestBed.inject(ObUnsavedChangesService).canDeactivate()).toBe(true);
        expect(confirmSpy).not.toHaveBeenCalled();
    });
});
