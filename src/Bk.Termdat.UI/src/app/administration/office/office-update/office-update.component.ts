import {ChangeDetectionStrategy, Component, inject} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {ActivatedRoute, Router} from '@angular/router';
import {ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {EMPTY} from 'rxjs';
import {catchError, switchMap} from 'rxjs/operators';
import {OfficeModification} from '../../../../api/OfficeModification';
import {ExtendedSearchFiltersService} from '../../../search/extended-search-filters.service';
import {ErrorService} from '../../../shared/error.service';
import {OfficeFormComponent} from '../office-form/office-form.component';
import {OfficeService} from '../office.service';

@Component({
    selector: 'td-office-update',
    templateUrl: './office-update.component.html',
    styleUrls: ['./office-update.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [OfficeFormComponent],
})
export class OfficeUpdateComponent {
    private readonly officeService = inject(OfficeService);
    private readonly notificationService = inject(ObNotificationService);
    private readonly router = inject(Router);
    private readonly errorService = inject(ErrorService);
    private readonly route = inject(ActivatedRoute);
    private readonly extendedSearchFilterService = inject(ExtendedSearchFiltersService);
    private readonly httpInterceptorEvents = inject(ObHttpApiInterceptorEvents);

    readonly office = toSignal(
        this.route.paramMap.pipe(
            switchMap(params => {
                const idParam = params.get('id');
                if (!idParam) {
                    this.back();
                    return EMPTY;
                }
                this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);
                return this.officeService.get(+idParam).pipe(
                    catchError(error => {
                        this.errorService.handleHttpError(error, 'collection.notification.saveError');
                        this.back();
                        return EMPTY;
                    })
                );
            })
        )
    );

    save(update: OfficeModification): void {
        const officeUpdate = {...this.office(), ...update};
        this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);
        this.officeService.update(officeUpdate).subscribe({
            next: () => {
                this.notificationService.success('office.notification.saveSuccess');
                this.extendedSearchFilterService.clear();
                this.back();
            },
            error: error => this.errorService.handleHttpError(error, 'office.notification.saveError'),
        });
    }

    private back(): void {
        void this.router.navigate(['administration', 'office']);
    }
}
