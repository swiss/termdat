import {ChangeDetectionStrategy, Component, inject} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {ActivatedRoute, Router} from '@angular/router';
import {ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {LanguageModification} from 'api/LanguageModification';
import {EMPTY} from 'rxjs';
import {catchError, switchMap} from 'rxjs/operators';
import {ErrorService} from '../../../shared/error.service';
import {LanguageService} from '../../../shared/language.service';
import {LanguageFormComponent} from '../language-form/language-form.component';

@Component({
    selector: 'td-language-update',
    templateUrl: './language-update.component.html',
    styleUrls: ['./language-update.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [LanguageFormComponent],
})
export class LanguageUpdateComponent {
    private readonly languageService = inject(LanguageService);
    private readonly notificationService = inject(ObNotificationService);
    private readonly errorService = inject(ErrorService);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);
    private readonly httpInterceptorEvents = inject(ObHttpApiInterceptorEvents);

    readonly language = toSignal(
        this.route.paramMap.pipe(
            switchMap(params => {
                const idParam = params.get('id');
                if (!idParam) {
                    this.back();
                    return EMPTY;
                }
                this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);
                return this.languageService.get(+idParam).pipe(
                    catchError(error => {
                        this.errorService.handleHttpError(error, 'collection.notification.saveError');
                        this.back();
                        return EMPTY;
                    })
                );
            })
        )
    );

    save(update: LanguageModification): void {
        this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);
        const languageUpdate = {...this.language(), ...update};
        this.languageService.update(languageUpdate).subscribe({
            next: () => {
                this.notificationService.success('administration.language.notification.saveSuccess');
                this.languageService.updateLanguageSummaries();
                this.back();
            },
            error: error => this.errorService.handleHttpError(error, 'administration.language.notification.saveError'),
        });
    }

    private back(): void {
        void this.router.navigate(['administration', 'language']);
    }
}
