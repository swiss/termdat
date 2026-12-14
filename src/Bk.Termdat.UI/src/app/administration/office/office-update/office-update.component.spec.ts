import {ComponentFixture, TestBed} from '@angular/core/testing';
import {By} from '@angular/platform-browser';
import {ActivatedRoute, Router} from '@angular/router';
import {ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {OfficeModification} from 'api/OfficeModification';
import {MockComponent} from 'ng-mocks';
import {of, Subject, throwError} from 'rxjs';
import {ExtendedSearchFiltersService} from '../../../search/extended-search-filters.service';
import {ErrorService} from '../../../shared/error.service';
import {OfficeFormComponent} from '../office-form/office-form.component';
import {OfficeService} from '../office.service';
import {OfficeUpdateComponent} from './office-update.component';

describe('OfficeUpdateComponent', () => {
    let component: OfficeUpdateComponent;
    let fixture: ComponentFixture<OfficeUpdateComponent>;

    const officeServiceMock = {
        get: vi.fn(),
        update: vi.fn(),
    };
    const errorServiceMock = {
        handleHttpError: vi.fn(),
    };
    const notificationServiceMock = {
        success: vi.fn(),
    };
    const routerMock = {
        navigate: vi.fn(),
        paramMap: vi.fn(),
    };
    const paramMock = {get: vi.fn()};
    const routeMock = {
        paramMap: of(paramMock),
    };
    const extendedSearchFiltersServiceMock = {
        clear: vi.fn(),
    };
    const httpApiInterceptorEventsMock = {
        deactivateNotificationOnNextAPICalls: vi.fn(),
    };

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [OfficeUpdateComponent, MockComponent(OfficeFormComponent)],
            providers: [
                {provide: ObNotificationService, useValue: notificationServiceMock},
                {provide: Router, useValue: routerMock},
                {provide: ErrorService, useValue: errorServiceMock},
                {provide: ActivatedRoute, useValue: routeMock},
                {provide: OfficeService, useValue: officeServiceMock},
                {provide: ExtendedSearchFiltersService, useValue: extendedSearchFiltersServiceMock},
                {provide: ObHttpApiInterceptorEvents, useValue: httpApiInterceptorEventsMock},
            ],
        }).compileComponents();

        officeServiceMock.get.mockReturnValue(of({}));
        officeServiceMock.update.mockReturnValue(of({}));
        paramMock.get.mockReturnValue(1);
    });

    beforeEach(() => {
        fixture = TestBed.createComponent(OfficeUpdateComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    afterEach(() => {
        vi.clearAllMocks();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });
    it('should update on save', () => {
        const form = fixture.debugElement.query(By.directive(OfficeFormComponent)).componentInstance;
        form.saved.emit({});

        expect(officeServiceMock.update).toHaveBeenCalledTimes(1);
        expect(httpApiInterceptorEventsMock.deactivateNotificationOnNextAPICalls).toHaveBeenCalledTimes(2);
        expect(extendedSearchFiltersServiceMock.clear).toHaveBeenCalledTimes(1);
        expect(notificationServiceMock.success).toHaveBeenCalledTimes(1);
        expect(routerMock.navigate).toHaveBeenCalledTimes(1);
        expect(errorServiceMock.handleHttpError).not.toHaveBeenCalled();
    });

    it('should handle error on update', () => {
        officeServiceMock.update.mockReturnValue(throwError(() => ({})));

        const form = fixture.debugElement.query(By.directive(OfficeFormComponent)).componentInstance;
        form.saved.emit({});

        expect(httpApiInterceptorEventsMock.deactivateNotificationOnNextAPICalls).toHaveBeenCalledTimes(2);
        expect(officeServiceMock.update).toHaveBeenCalledTimes(1);
        expect(notificationServiceMock.success).not.toHaveBeenCalled();
        expect(routerMock.navigate).not.toHaveBeenCalledTimes(1);
        expect(errorServiceMock.handleHttpError).toHaveBeenCalledTimes(1);
    });

    it('should go back when the office cannot be loaded', async () => {
        vi.clearAllMocks();
        officeServiceMock.get.mockReturnValue(throwError(() => ({})));
        fixture = TestBed.createComponent(OfficeUpdateComponent);
        await fixture.whenStable();

        expect(errorServiceMock.handleHttpError).toHaveBeenCalledTimes(1);
        expect(routerMock.navigate).toHaveBeenCalledWith(['administration', 'office']);
        expect(fixture.debugElement.query(By.directive(OfficeFormComponent))).toBeNull();
    });

    it('should render the form when the office arrives after the first render', async () => {
        const office$ = new Subject<OfficeModification>();
        officeServiceMock.get.mockReturnValue(office$);
        fixture = TestBed.createComponent(OfficeUpdateComponent);
        await fixture.whenStable();
        expect(fixture.debugElement.query(By.directive(OfficeFormComponent))).toBeNull();

        const loaded = {id: 1} as OfficeModification;
        office$.next(loaded);
        await fixture.whenStable();

        const form = fixture.debugElement.query(By.directive(OfficeFormComponent)).componentInstance as OfficeFormComponent;
        expect(form.office).toEqual(loaded);
    });
});
