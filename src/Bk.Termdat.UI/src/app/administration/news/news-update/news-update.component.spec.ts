import {ComponentFixture, TestBed} from '@angular/core/testing';
import {MatIconModule} from '@angular/material/icon';
import {By} from '@angular/platform-browser';
import {ActivatedRoute, convertToParamMap, ParamMap, Router} from '@angular/router';
import {TranslateService} from '@ngx-translate/core';
import {ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {NewsItemModification} from 'api/NewsItemModification';
import {MockComponent, MockModule} from 'ng-mocks';
import {Observable, of, Subject, throwError} from 'rxjs';
import {ExtendedSearchFiltersService} from '../../../search/extended-search-filters.service';
import {ErrorService} from '../../../shared/error.service';
import {NewsFormComponent} from '../news-form/news-form.component';
import {NewsService} from '../news.service';
import {NewsUpdateComponent} from './news-update.component';

const newsService = {
    get: vi.fn(),
    update: vi.fn(),
};

const router = {
    navigate: vi.fn(),
};

const notificationService = {
    success: vi.fn(),
};

const httpInterceptorEvents = {
    deactivateNotificationOnNextAPICalls: vi.fn(),
};

const extendedSearchFilterService = {
    clear: vi.fn(),
};

const errorService = {
    handleHttpError: vi.fn(),
};

const translateService = {
    getCurrentLang: vi.fn().mockReturnValue('de'),
    onLangChange: new Subject(),
    get: vi.fn((key: string) => of(key)),
    instant: vi.fn((key: string) => key),
};

describe('NewsUpdateComponent', () => {
    let component: NewsUpdateComponent;
    let fixture: ComponentFixture<NewsUpdateComponent>;

    let routeMock: {paramMap: Observable<ParamMap>};

    beforeEach(async () => {
        routeMock = {
            paramMap: of(
                convertToParamMap({
                    id: '42',
                })
            ),
        };

        await TestBed.configureTestingModule({
            imports: [NewsUpdateComponent, MockComponent(NewsFormComponent), MockModule(MatIconModule)],
            providers: [
                {provide: NewsService, useValue: newsService},
                {provide: Router, useValue: router},
                {provide: ActivatedRoute, useValue: routeMock},
                {provide: ObNotificationService, useValue: notificationService},
                {provide: ObHttpApiInterceptorEvents, useValue: httpInterceptorEvents},
                {provide: ExtendedSearchFiltersService, useValue: extendedSearchFilterService},
                {provide: ErrorService, useValue: errorService},
                {provide: TranslateService, useValue: translateService},
            ],
        }).compileComponents();
    });

    function createComponent(news$: Observable<NewsItemModification> = of({id: 42} as NewsItemModification)): void {
        newsService.get.mockReturnValue(news$);
        fixture = TestBed.createComponent(NewsUpdateComponent);
        component = fixture.componentInstance;
    }

    afterEach(() => {
        vi.resetAllMocks();
    });

    it('should create', () => {
        createComponent();
        expect(component).toBeTruthy();
    });

    it('should load news on init', async () => {
        const news = {
            id: 42,
            titleEn: 'News',
        } as NewsItemModification;

        createComponent(of(news));
        await fixture.whenStable();

        expect(newsService.get).toHaveBeenCalledWith(42);
        expect(component.newsItem()).toEqual(news);
        expect(httpInterceptorEvents.deactivateNotificationOnNextAPICalls).toHaveBeenCalledWith(1);
    });

    it('should render the form when the news item arrives after the first render', async () => {
        const newsItem$ = new Subject<NewsItemModification>();
        createComponent(newsItem$);
        await fixture.whenStable();
        expect(fixture.debugElement.query(By.directive(NewsFormComponent))).toBeNull();

        const loaded = {id: 42, titleEn: 'News'} as NewsItemModification;
        newsItem$.next(loaded);
        await fixture.whenStable();

        const form = fixture.debugElement.query(By.directive(NewsFormComponent)).componentInstance as NewsFormComponent;
        expect(form.newsItem).toEqual(loaded);
    });

    it('should navigate back when id is missing', async () => {
        routeMock.paramMap = of(convertToParamMap({}));

        createComponent();
        await fixture.whenStable();

        expect(newsService.get).not.toHaveBeenCalled();
        expect(router.navigate).toHaveBeenCalledWith(['administration', 'news']);
    });

    it('should update news successfully', () => {
        createComponent(
            of({
                id: 42,
                titleEn: 'Old title',
            } as NewsItemModification)
        );

        const update = {
            titleEn: 'New title',
        } as NewsItemModification;

        newsService.update.mockReturnValue(of(null));

        component.save(update);

        expect(newsService.update).toHaveBeenCalledWith({
            id: 42,
            titleEn: 'New title',
        });

        expect(notificationService.success).toHaveBeenCalledWith('news.notification.saveSuccess');

        expect(extendedSearchFilterService.clear).toHaveBeenCalled();

        expect(router.navigate).toHaveBeenCalledWith(['administration', 'news']);
    });

    it('should handle update error', () => {
        createComponent();

        const error = new Error('error');

        newsService.update.mockReturnValue(throwError(() => error));

        component.save({} as NewsItemModification);

        expect(errorService.handleHttpError).toHaveBeenCalledWith(error, 'news.notification.saveError');
    });

    it('should handle loading error', async () => {
        const error = new Error('error');

        createComponent(throwError(() => error));
        await fixture.whenStable();

        expect(newsService.get).toHaveBeenCalledWith(42);

        expect(errorService.handleHttpError).toHaveBeenCalledWith(error, 'news.notification.saveError');

        expect(router.navigate).toHaveBeenCalledWith(['administration', 'news']);
    });
});
