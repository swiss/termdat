import {Location} from '@angular/common';
import {ChangeDetectionStrategy, Component, inject, OnDestroy, ViewChild} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {MatButton} from '@angular/material/button';
import {ActivatedRoute, Router} from '@angular/router';
import {TranslatePipe} from '@ngx-translate/core';
import {ObAlertComponent, ObButtonDirective, ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {EntryLanguageDetail} from 'api/EntryLanguageDetail';
import {EntryModificationDetail} from 'api/EntryModificationDetail';
import {EntryReferenceDetail} from 'api/EntryReferenceDetail';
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
import {EntryService} from '../entry.service';
import {formPristine} from '../form-pristine';

@Component({
    selector: 'td-entry-template',
    templateUrl: './entry-template.component.html',
    styleUrls: ['./entry-template.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [MatButton, ObButtonDirective, FocusRemoverDirective, ObAlertComponent, EntryFormComponent, TranslatePipe],
})
export class EntryTemplateComponent implements OnDestroy, CanComponentDeactivate {
    readonly activatedRoute = inject(ActivatedRoute);
    private readonly entryService = inject(EntryService);
    private readonly notificationService = inject(ObNotificationService);
    private readonly httpInterceptorEvents = inject(ObHttpApiInterceptorEvents);
    private readonly errorService = inject(ErrorService);
    private readonly unsavedChangesService = inject(UnsavedChangesService);
    private readonly router = inject(Router);
    private readonly entryTemplateService = inject(EntryTemplateService);
    private readonly location = inject(Location);

    readonly form: EntryForm = createEntryForm();
    readonly pristine = formPristine(this.form);
    readonly entry = toSignal(
        this.activatedRoute.paramMap.pipe(
            map(params => +(params.get('id') ?? 0) || 0),
            distinctUntilChanged(),
            filter(id => id > 0),
            switchMap(id =>
                this.entryTemplateService.getTemplateById(id).pipe(
                    // The signal would rethrow a failed load on every read; the HTTP interceptor already reports it.
                    catchError(() => EMPTY)
                )
            ),
            map(template => toNewEntry(template))
        )
    );

    @ViewChild(EntryFormComponent) entryFormComponent!: EntryFormComponent;

    private static readonly ID = 'entry-template';

    constructor() {
        this.unsavedChangesService.watch(EntryTemplateComponent.ID, this, this.form);
    }

    ngOnDestroy(): void {
        this.unsavedChangesService.unwatch(EntryTemplateComponent.ID);
    }

    save(): void {
        this.saveInternal().subscribe();
    }

    canUnload(): boolean {
        return !this.form.dirty;
    }

    back(): void {
        this.location.back();
    }

    canDeactivate(): Observable<boolean> {
        return this.form.dirty ? this.unsavedChangesService.createDeactivateConfirmDialog(() => this.saveInternal()) : of(true);
    }

    private saveInternal(): Observable<boolean> {
        return this.saveEntry().pipe(
            switchMap(savedEntry => {
                this.form.markAsPristine();
                void this.router.navigate(['/search/entry', savedEntry.id, 'update'], {
                    queryParams: this.router.currentNavigation()?.extras.queryParams ?? {},
                });

                return of(true);
            }),
            catchError(() => of(false))
        );
    }

    private saveEntry(): Observable<EntryModificationDetail> {
        this.form.markAllAsTouched();

        if (!this.form.valid) {
            const validationNotifications = this.entryFormComponent.getValidationNotifications();
            if (validationNotifications.length) {
                this.notificationService.warning({message: validationNotifications.pop()});
            }

            return throwError(() => this.form.errors);
        }

        this.httpInterceptorEvents.deactivateNotificationOnNextAPICalls(1);

        const entry = this.entryFormComponent.getFormEntry();

        return this.entryService.create(entry).pipe(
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

function toNewEntry(template: EntryModificationDetail): EntryModificationDetail {
    return {
        ...template,
        id: undefined,
        concurrencyToken: undefined,
        lenochClassifications: [],
        languageDetails:
            template.languageDetails?.map((details: EntryLanguageDetail) => {
                details.id = undefined;
                return details;
            }) ?? [],
        references:
            template.references?.map((refs: EntryReferenceDetail) => {
                refs.id = undefined;
                return refs;
            }) ?? [],
    };
}
