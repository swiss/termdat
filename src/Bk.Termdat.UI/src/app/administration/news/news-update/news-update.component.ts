import {ChangeDetectionStrategy, Component, inject} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {ActivatedRoute, Router} from '@angular/router';
import {ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {NewsItemModification} from 'api/NewsItemModification';
import {EMPTY} from 'rxjs';
import {catchError, switchMap} from 'rxjs/operators';
import {ExtendedSearchFiltersService} from '../../../search/extended-search-filters.service';
import {ErrorService} from '../../../shared/error.service';
import {NewsFormComponent} from '../news-form/news-form.component';
import {NewsService} from '../news.service';

@Component({
    selector: 'td-news-update',
    imports: [NewsFormComponent],
    templateUrl: './news-update.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    styleUrl: './news-update.component.scss',
})
export class NewsUpdateComponent {
    private readonly newsService = inject(NewsService);
    private readonly extendedSearchFilterService = inject(ExtendedSearchFiltersService);
    private readonly notificationService = inject(ObNotificationService);
    private readonly httpInterceptorEvents = inject(ObHttpApiInterceptorEvents);
    private readonly errorService = inject(ErrorService);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);

    readonly newsItem = toSignal(
        this.route.paramMap.pipe(
            switchMap(params => {
                const idParam = params.get('id');
                if (!idParam) {
                    this.back();
                    return EMPTY;
                }
                this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);
                return this.newsService.get(+idParam).pipe(
                    catchError(error => {
                        this.errorService.handleHttpError(error, 'news.notification.saveError');
                        this.back();
                        return EMPTY;
                    })
                );
            })
        )
    );

    save(update: NewsItemModification): void {
        const newsItemUpdate = {...this.newsItem(), ...update};
        this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);
        this.newsService.update(newsItemUpdate).subscribe({
            next: () => {
                this.notificationService.success('news.notification.saveSuccess');
                this.extendedSearchFilterService.clear();
                this.back();
            },
            error: error => this.errorService.handleHttpError(error, 'news.notification.saveError'),
        });
    }

    private back(): void {
        void this.router.navigate(['administration', 'news']);
    }
}
