import {ChangeDetectionStrategy, Component, inject} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {ActivatedRoute, Router} from '@angular/router';
import {ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {AdminInfoModification} from 'api/AdminInfoModification';
import {EMPTY} from 'rxjs';
import {catchError, switchMap} from 'rxjs/operators';
import {ExtendedSearchFiltersService} from '../../../search/extended-search-filters.service';
import {ErrorService} from '../../../shared/error.service';
import {AdminInfoFormComponent} from '../admin-info-form/admin-info-form.component';
import {AdminInfoService} from '../admin-info.service';

@Component({
    selector: 'td-admin-info-update',
    templateUrl: './admin-info-update.component.html',
    styleUrls: ['./admin-info-update.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [AdminInfoFormComponent],
})
export class AdminInfoUpdateComponent {
    private readonly adminInfoService = inject(AdminInfoService);
    private readonly notificationService = inject(ObNotificationService);
    private readonly router = inject(Router);
    private readonly errorService = inject(ErrorService);
    private readonly route = inject(ActivatedRoute);
    private readonly extendedSearchFilterService = inject(ExtendedSearchFiltersService);
    private readonly httpInterceptorEvents = inject(ObHttpApiInterceptorEvents);

    readonly adminInfo = toSignal(
        this.route.paramMap.pipe(
            switchMap(params => {
                const idParam = params.get('id');
                if (!idParam) {
                    this.back();
                    return EMPTY;
                }
                this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);
                return this.adminInfoService.get(+idParam).pipe(
                    catchError(error => {
                        this.errorService.handleHttpError(error, 'collection.notification.saveError');
                        this.back();
                        return EMPTY;
                    })
                );
            })
        )
    );

    save(update: AdminInfoModification): void {
        const adminInfoUpdate = {...this.adminInfo(), ...update};
        this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);
        this.adminInfoService.update(adminInfoUpdate).subscribe({
            next: () => {
                this.notificationService.success('adminInfo.notification.saveSuccess');
                this.extendedSearchFilterService.clear();
                this.back();
            },
            error: error => this.errorService.handleHttpError(error, 'adminInfo.notification.saveError'),
        });
    }

    private back(): void {
        void this.router.navigate(['administration', 'adminInfo']);
    }
}
