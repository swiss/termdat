import {DebugElement} from '@angular/core';
import {ComponentFixture, TestBed} from '@angular/core/testing';
import {By} from '@angular/platform-browser';
import {ActivatedRoute, Router} from '@angular/router';
import {ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {CollectionModification} from 'api/CollectionModification';
import {MockComponent} from 'ng-mocks';
import {of, Subject, throwError} from 'rxjs';
import {ExtendedSearchFiltersService} from '../../../search/extended-search-filters.service';
import {ErrorService} from '../../../shared/error.service';
import {CollectionFormComponent} from '../collection-form/collection-form.component';
import {CollectionService} from '../collection.service';
import {CollectionUpdateComponent} from './collection-update.component';

describe('CollectionUpdateComponent', () => {
    let component: CollectionUpdateComponent;
    let fixture: ComponentFixture<CollectionUpdateComponent>;

    const collectionServiceMock = {
        get: vi.fn(),
        update: vi.fn(),
    };
    const extendedSearchFiltersServiceMock = {
        clear: vi.fn(),
    };
    const httpApiInterceptorEventsMock = {
        deactivateNotificationOnNextAPICalls: vi.fn(),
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

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [CollectionUpdateComponent, MockComponent(CollectionFormComponent)],
            providers: [
                {provide: CollectionService, useValue: collectionServiceMock},
                {provide: ExtendedSearchFiltersService, useValue: extendedSearchFiltersServiceMock},
                {provide: ObNotificationService, useValue: notificationServiceMock},
                {provide: ObHttpApiInterceptorEvents, useValue: httpApiInterceptorEventsMock},
                {provide: ErrorService, useValue: errorServiceMock},
                {provide: Router, useValue: routerMock},
                {provide: ActivatedRoute, useValue: routeMock},
            ],
        }).compileComponents();

        collectionServiceMock.update.mockReturnValue(of({}));
        collectionServiceMock.get.mockReturnValue(of({}));
        paramMock.get.mockReturnValue(1);
    });

    beforeEach(() => {
        fixture = TestBed.createComponent(CollectionUpdateComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    afterEach(() => {
        vi.resetAllMocks();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('should update on save', () => {
        const element: DebugElement = fixture.debugElement;
        const form = element.query(By.directive(CollectionFormComponent)).componentInstance;
        form.saved.emit({});

        expect(httpApiInterceptorEventsMock.deactivateNotificationOnNextAPICalls).toHaveBeenCalledTimes(2);
        expect(collectionServiceMock.update).toHaveBeenCalledTimes(1);
        expect(extendedSearchFiltersServiceMock.clear).toHaveBeenCalledTimes(1);
        expect(notificationServiceMock.success).toHaveBeenCalledTimes(1);
        expect(routerMock.navigate).toHaveBeenCalledTimes(1);
        expect(errorServiceMock.handleHttpError).not.toHaveBeenCalled();
    });

    it('should handle error on save', () => {
        collectionServiceMock.update.mockReturnValue(throwError(() => ({})));

        const element: DebugElement = fixture.debugElement;
        const form = element.query(By.directive(CollectionFormComponent)).componentInstance;
        form.saved.emit({});

        expect(httpApiInterceptorEventsMock.deactivateNotificationOnNextAPICalls).toHaveBeenCalledTimes(2);
        expect(collectionServiceMock.update).toHaveBeenCalledTimes(1);
        expect(extendedSearchFiltersServiceMock.clear).not.toHaveBeenCalledTimes(1);
        expect(notificationServiceMock.success).not.toHaveBeenCalled();
        expect(routerMock.navigate).not.toHaveBeenCalledTimes(1);
        expect(errorServiceMock.handleHttpError).toHaveBeenCalledTimes(1);
    });

    it('should go back when the collection cannot be loaded', async () => {
        vi.clearAllMocks();
        collectionServiceMock.get.mockReturnValue(throwError(() => ({})));
        fixture = TestBed.createComponent(CollectionUpdateComponent);
        await fixture.whenStable();

        expect(errorServiceMock.handleHttpError).toHaveBeenCalledTimes(1);
        expect(routerMock.navigate).toHaveBeenCalledWith(['administration', 'collection']);
        expect(fixture.debugElement.query(By.directive(CollectionFormComponent))).toBeNull();
    });

    it('should render the form when the collection arrives after the first render', async () => {
        const collection$ = new Subject<CollectionModification>();
        collectionServiceMock.get.mockReturnValue(collection$);
        fixture = TestBed.createComponent(CollectionUpdateComponent);
        await fixture.whenStable();
        expect(fixture.debugElement.query(By.directive(CollectionFormComponent))).toBeNull();

        const loaded = {id: 1} as CollectionModification;
        collection$.next(loaded);
        await fixture.whenStable();

        const form = fixture.debugElement.query(By.directive(CollectionFormComponent)).componentInstance as CollectionFormComponent;
        expect(form.collection).toEqual(loaded);
    });
});
