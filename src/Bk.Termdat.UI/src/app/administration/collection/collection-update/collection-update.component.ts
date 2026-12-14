import {ChangeDetectionStrategy, Component, inject} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {ActivatedRoute, Router} from '@angular/router';
import {ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {CollectionModification} from 'api/CollectionModification';
import {EMPTY} from 'rxjs';
import {catchError, switchMap} from 'rxjs/operators';
import {ExtendedSearchFiltersService} from '../../../search/extended-search-filters.service';
import {ErrorService} from '../../../shared/error.service';
import {CollectionFormComponent} from '../collection-form/collection-form.component';
import {CollectionService} from '../collection.service';

@Component({
    selector: 'td-collection-update',
    templateUrl: './collection-update.component.html',
    styleUrls: ['./collection-update.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [CollectionFormComponent],
})
export class CollectionUpdateComponent {
    private readonly collectionService = inject(CollectionService);
    private readonly extendedSearchFilterService = inject(ExtendedSearchFiltersService);
    private readonly notificationService = inject(ObNotificationService);
    private readonly httpInterceptorEvents = inject(ObHttpApiInterceptorEvents);
    private readonly errorService = inject(ErrorService);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);

    readonly collection = toSignal(
        this.route.paramMap.pipe(
            switchMap(params => {
                const idParam = params.get('id');
                if (!idParam) {
                    this.back();
                    return EMPTY;
                }
                this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);
                return this.collectionService.get(+idParam).pipe(
                    catchError(error => {
                        this.errorService.handleHttpError(error, 'collection.notification.saveError');
                        this.back();
                        return EMPTY;
                    })
                );
            })
        )
    );

    save(update: CollectionModification): void {
        const collectionUpdate = {...this.collection(), ...update};
        this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);
        this.collectionService.update(collectionUpdate).subscribe({
            next: () => {
                this.notificationService.success('collection.notification.saveSuccess');
                this.extendedSearchFilterService.clear();
                this.back();
            },
            error: error => this.errorService.handleHttpError(error, 'collection.notification.saveError'),
        });
    }

    private back(): void {
        void this.router.navigate(['administration', 'collection']);
    }
}
