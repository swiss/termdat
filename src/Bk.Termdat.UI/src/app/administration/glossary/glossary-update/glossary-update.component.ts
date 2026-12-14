import {ChangeDetectionStrategy, Component, inject} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {ActivatedRoute, Router} from '@angular/router';
import {ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {GlossaryModification} from 'api/GlossaryModification';
import {EMPTY} from 'rxjs';
import {catchError, switchMap} from 'rxjs/operators';
import {ExtendedSearchFiltersService} from '../../../search/extended-search-filters.service';
import {ErrorService} from '../../../shared/error.service';
import {GlossaryFormComponent} from '../glossary-form/glossary-form.component';
import {GlossaryService} from '../glossary.service';

@Component({
    selector: 'td-glossary-update',
    templateUrl: './glossary-update.component.html',
    styleUrls: ['./glossary-update.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [GlossaryFormComponent],
})
export class GlossaryUpdateComponent {
    private readonly glossaryService = inject(GlossaryService);
    private readonly extendedSearchFilterService = inject(ExtendedSearchFiltersService);
    private readonly notificationService = inject(ObNotificationService);
    private readonly httpInterceptorEvents = inject(ObHttpApiInterceptorEvents);
    private readonly errorService = inject(ErrorService);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);

    readonly glossary = toSignal(
        this.route.paramMap.pipe(
            switchMap(params => {
                const idParam = params.get('id');
                if (!idParam) {
                    this.back();
                    return EMPTY;
                }
                this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);
                return this.glossaryService.get(+idParam).pipe(
                    catchError(error => {
                        this.errorService.handleHttpError(error, 'collection.notification.saveError');
                        this.back();
                        return EMPTY;
                    })
                );
            })
        )
    );

    save(update: GlossaryModification): void {
        const glossaryUpdate = {...this.glossary(), ...update};
        this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);
        this.glossaryService.update(glossaryUpdate).subscribe({
            next: () => {
                this.notificationService.success('glossary.notification.saveSuccess');
                this.extendedSearchFilterService.clear();
                this.back();
            },
            error: error => this.errorService.handleHttpError(error, 'glossary.notification.saveError'),
        });
    }

    private back(): void {
        void this.router.navigate(['administration', 'glossary']);
    }
}
