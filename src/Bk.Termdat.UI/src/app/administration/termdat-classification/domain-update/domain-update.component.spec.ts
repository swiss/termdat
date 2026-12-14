import {AsyncPipe} from '@angular/common';
import {ComponentFixture, TestBed} from '@angular/core/testing';
import {By} from '@angular/platform-browser';
import {ActivatedRoute, Router} from '@angular/router';
import {ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {MockComponent} from 'ng-mocks';
import {BehaviorSubject, of, throwError} from 'rxjs';
import {ExtendedSearchFiltersService} from '../../../search/extended-search-filters.service';
import {ErrorService} from '../../../shared/error.service';
import {TermdatClassificationSubjectFormComponent} from '../subject-form/subject-form.component';
import {TermdatClassificationService} from '../termdat-classification.service';
import {TermdatClassificationDomainUpdateComponent} from './domain-update.component';

describe('TermdatClassificationDomainUpdateComponent', () => {
    let component: TermdatClassificationDomainUpdateComponent;
    let fixture: ComponentFixture<TermdatClassificationDomainUpdateComponent>;

    const classificationServiceMock = {
        getSubject: vi.fn(),
        updateDomain: vi.fn(),
    };
    const extendedSearchFiltersServiceMock = {
        clear: vi.fn(),
    };
    const notificationServiceMock = {
        success: vi.fn(),
    };
    const httpInterceptorEventsMock = {
        deactivateNotificationOnNextAPICalls: vi.fn(),
    };
    const errorServiceMock = {
        handleHttpError: vi.fn(),
    };
    const routerMock = {
        navigate: vi.fn(),
    };

    const paramMock = {get: vi.fn()};
    const param$ = new BehaviorSubject(paramMock);
    const routeMock = {
        paramMap: param$.asObservable(),
    };

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [TermdatClassificationDomainUpdateComponent, MockComponent(TermdatClassificationSubjectFormComponent), AsyncPipe],
            providers: [
                {provide: TermdatClassificationService, useValue: classificationServiceMock},
                {provide: ExtendedSearchFiltersService, useValue: extendedSearchFiltersServiceMock},
                {provide: ObNotificationService, useValue: notificationServiceMock},
                {provide: ObHttpApiInterceptorEvents, useValue: httpInterceptorEventsMock},
                {provide: ErrorService, useValue: errorServiceMock},
                {provide: Router, useValue: routerMock},
                {provide: ActivatedRoute, useValue: routeMock},
            ],
        }).compileComponents();

        classificationServiceMock.getSubject.mockReturnValue(of({domains: []}));
        classificationServiceMock.updateDomain.mockReturnValue(of({}));
        paramMock.get.mockReturnValue(11);

        fixture = TestBed.createComponent(TermdatClassificationDomainUpdateComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();

        await fixture.whenStable();
    });

    afterEach(() => {
        vi.resetAllMocks();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('should navigate back when no id-param provided', () => {
        vi.clearAllMocks();

        paramMock.get.mockReturnValue(null);
        param$.next(paramMock);

        expect(httpInterceptorEventsMock.deactivateNotificationOnNextAPICalls).not.toHaveBeenCalled();
        expect(classificationServiceMock.getSubject).not.toHaveBeenCalled();
        expect(errorServiceMock.handleHttpError).not.toHaveBeenCalled();
        expect(routerMock.navigate).toHaveBeenCalledTimes(1);
    });

    it('should load subject', () => {
        expect(httpInterceptorEventsMock.deactivateNotificationOnNextAPICalls).toHaveBeenCalledTimes(1);
        expect(classificationServiceMock.getSubject).toHaveBeenCalledTimes(1);
        expect(errorServiceMock.handleHttpError).not.toHaveBeenCalled();
        expect(routerMock.navigate).not.toHaveBeenCalled();
    });

    it('should handle error on load-error', async () => {
        vi.clearAllMocks();

        classificationServiceMock.getSubject.mockReturnValue(throwError(() => ({})));

        fixture = TestBed.createComponent(TermdatClassificationDomainUpdateComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();

        await fixture.whenStable();

        expect(httpInterceptorEventsMock.deactivateNotificationOnNextAPICalls).toHaveBeenCalled();
        expect(classificationServiceMock.getSubject).toHaveBeenCalledTimes(1);
        expect(errorServiceMock.handleHttpError).toHaveBeenCalledTimes(1);
        expect(routerMock.navigate).toHaveBeenCalled();
    });

    it('should navigate back on cancel', () => {
        const form = fixture.debugElement.query(By.directive(TermdatClassificationSubjectFormComponent)).componentInstance;
        form.canceled.emit();

        expect(routerMock.navigate).toHaveBeenCalledTimes(1);
    });

    it('should update on save', () => {
        vi.clearAllMocks();
        const form = fixture.debugElement.query(By.directive(TermdatClassificationSubjectFormComponent)).componentInstance;

        form.saved.emit({domains: [{}]});

        expect(httpInterceptorEventsMock.deactivateNotificationOnNextAPICalls).toHaveBeenCalledTimes(1);
        expect(classificationServiceMock.updateDomain).toHaveBeenCalledTimes(1);
        expect(errorServiceMock.handleHttpError).not.toHaveBeenCalled();
        expect(notificationServiceMock.success).toHaveBeenCalledTimes(1);
        expect(extendedSearchFiltersServiceMock.clear).toHaveBeenCalledTimes(1);
        expect(routerMock.navigate).toHaveBeenCalledTimes(1);
    });

    it('should not update when no domains', () => {
        vi.clearAllMocks();
        const form = fixture.debugElement.query(By.directive(TermdatClassificationSubjectFormComponent)).componentInstance;

        form.saved.emit({domains: []});

        expect(httpInterceptorEventsMock.deactivateNotificationOnNextAPICalls).not.toHaveBeenCalled();
        expect(classificationServiceMock.updateDomain).not.toHaveBeenCalled();
        expect(routerMock.navigate).not.toHaveBeenCalled();
    });

    it('should not update when more than one domain', () => {
        vi.clearAllMocks();
        const form = fixture.debugElement.query(By.directive(TermdatClassificationSubjectFormComponent)).componentInstance;

        form.saved.emit({domains: [{}, {}]});

        expect(httpInterceptorEventsMock.deactivateNotificationOnNextAPICalls).not.toHaveBeenCalled();
        expect(classificationServiceMock.updateDomain).not.toHaveBeenCalled();
        expect(routerMock.navigate).not.toHaveBeenCalled();
    });

    it('should handle error on save-error', () => {
        vi.clearAllMocks();
        classificationServiceMock.updateDomain.mockReturnValue(throwError(() => ({})));
        const form = fixture.debugElement.query(By.directive(TermdatClassificationSubjectFormComponent)).componentInstance;

        form.saved.emit({domains: [{}]});

        expect(httpInterceptorEventsMock.deactivateNotificationOnNextAPICalls).toHaveBeenCalledTimes(1);
        expect(classificationServiceMock.updateDomain).toHaveBeenCalledTimes(1);
        expect(errorServiceMock.handleHttpError).toHaveBeenCalledTimes(1);
        expect(notificationServiceMock.success).not.toHaveBeenCalled();
        expect(extendedSearchFiltersServiceMock.clear).not.toHaveBeenCalled();
        expect(routerMock.navigate).not.toHaveBeenCalled();
    });

    it('should navigate back', () => {
        component.back();

        expect(routerMock.navigate).toHaveBeenCalledTimes(1);
    });
});
