import {ChangeDetectionStrategy, Component, inject, OnDestroy, ViewChild} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {MatButton} from '@angular/material/button';
import {ActivatedRoute, Router, RouterLink} from '@angular/router';
import {TranslatePipe} from '@ngx-translate/core';
import {ObAlertComponent, ObButtonDirective, ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {EntryModificationDetail} from 'api/EntryModificationDetail';
import {EMPTY, of, throwError} from 'rxjs';
import {Observable} from 'rxjs/internal/Observable';
import {catchError, distinctUntilChanged, filter, map, switchMap, tap} from 'rxjs/operators';
import {EntryTemplateService} from '../../shared/entry-template/entry-template.service';
import {ErrorService} from '../../shared/error.service';
import {FocusRemoverDirective} from '../../shared/focus-remover.directive';
import {CanComponentDeactivate} from '../../shared/unsaved-changes/CanComponentDeactivate';
import {UnsavedChangesService} from '../../shared/unsaved-changes/unsaved-changes.service';
import {EntryFormComponent} from '../entry-form/entry-form.component';
import {createEntryForm, EntryForm} from '../entry-form/entry-form.service';
import {formPristine} from '../form-pristine';

@Component({
    selector: 'td-entry-template-update',
    templateUrl: './entry-template-update.component.html',
    styleUrls: ['./entry-template-update.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [MatButton, ObButtonDirective, FocusRemoverDirective, RouterLink, ObAlertComponent, EntryFormComponent, TranslatePipe],
})
export class EntryTemplateUpdateComponent implements OnDestroy, CanComponentDeactivate {
    private readonly activatedRoute = inject(ActivatedRoute);
    private readonly notificationService = inject(ObNotificationService);
    private readonly httpInterceptorEvents = inject(ObHttpApiInterceptorEvents);
    private readonly errorService = inject(ErrorService);
    private readonly unsavedChangesService = inject(UnsavedChangesService);
    private readonly router = inject(Router);
    private readonly entryTemplateService = inject(EntryTemplateService);

    readonly form: EntryForm = createEntryForm();
    readonly pristine = formPristine(this.form);
    readonly queryParams = toSignal(this.activatedRoute.queryParams);
    readonly entry = toSignal(
        this.activatedRoute.paramMap.pipe(
            map(params => +(params.get('id') ?? 0) || 0),
            distinctUntilChanged(),
            filter(id => id > 0),
            switchMap(id =>
                this.entryTemplateService.getTemplateById(id).pipe(
                    map(template => toEditedTemplate(template, id)),
                    // The signal would rethrow a failed load on every read; the HTTP interceptor already reports it.
                    catchError(() => EMPTY)
                )
            )
        )
    );

    @ViewChild(EntryFormComponent) entryFormComponent!: EntryFormComponent;

    private static readonly ID = 'entry-template-update';

    constructor() {
        this.unsavedChangesService.watch(EntryTemplateUpdateComponent.ID, this, this.form);
    }

    ngOnDestroy(): void {
        this.unsavedChangesService.unwatch(EntryTemplateUpdateComponent.ID);
    }

    save(): void {
        this.saveInternal().subscribe();
    }

    canUnload(): boolean {
        return !this.form.dirty;
    }

    canDeactivate(): Observable<boolean> {
        return this.form.dirty ? this.unsavedChangesService.createDeactivateConfirmDialog(() => this.saveInternal()) : of(true);
    }

    private saveInternal(): Observable<boolean> {
        return this.saveEntry().pipe(
            switchMap(() => {
                this.form.markAsPristine();
                void this.router.navigate(['/user'], {
                    queryParams: this.router.currentNavigation()?.extras.queryParams ?? {},
                });

                return of(true);
            }),
            catchError(() => of(false))
        );
    }

    private saveEntry(): Observable<void> {
        this.form.markAllAsTouched();
        this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);

        const entry = this.entryFormComponent.getFormEntry();

        if (entry.subjectIds?.length === 1 && entry.subjectIds[0] === null) {
            entry.subjectIds = [];
        }

        return this.entryTemplateService.update(entry).pipe(
            tap(() => {
                this.notificationService.success({
                    message: 'entry.notification.createSuccess',
                });
            }),
            catchError(error => {
                this.errorService.handleHttpError(error, 'entry.notification.createError');
                return throwError(() => error);
            })
        );
    }
}

function toEditedTemplate(template: EntryModificationDetail, templateId: number): EntryModificationDetail {
    return {
        ...template,
        id: templateId,
        concurrencyToken: undefined,
        lenochClassifications: [],
        languageDetails: template.languageDetails ?? [],
        references: template.references ?? [],
    };
}
