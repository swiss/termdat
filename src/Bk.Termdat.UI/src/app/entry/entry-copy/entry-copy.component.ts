import {ChangeDetectionStrategy, Component, inject, OnDestroy, ViewChild} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {MatButton} from '@angular/material/button';
import {ActivatedRoute, Router, RouterLink} from '@angular/router';
import {TranslatePipe} from '@ngx-translate/core';
import {ObAlertComponent, ObButtonDirective, ObHttpApiInterceptorEvents, ObNotificationService} from '@oblique/oblique';
import {EntryLanguageDetail} from 'api/EntryLanguageDetail';
import {EntryModificationDetail} from 'api/EntryModificationDetail';
import {EntryReferenceDetail} from 'api/EntryReferenceDetail';
import {EMPTY, of, throwError} from 'rxjs';
import {Observable} from 'rxjs/internal/Observable';
import {catchError, distinctUntilChanged, filter, map, switchMap, tap} from 'rxjs/operators';
import {ErrorService} from '../../shared/error.service';
import {FocusRemoverDirective} from '../../shared/focus-remover.directive';
import {CanComponentDeactivate} from '../../shared/unsaved-changes/CanComponentDeactivate';
import {UnsavedChangesService} from '../../shared/unsaved-changes/unsaved-changes.service';
import {EntryFormComponent} from '../entry-form/entry-form.component';
import {createEntryForm, EntryForm} from '../entry-form/entry-form.service';
import {EntryService} from '../entry.service';
import {formPristine} from '../form-pristine';

@Component({
    selector: 'td-entry-copy',
    templateUrl: './entry-copy.component.html',
    styleUrls: ['./entry-copy.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [MatButton, ObButtonDirective, FocusRemoverDirective, RouterLink, ObAlertComponent, EntryFormComponent, TranslatePipe],
})
export class EntryCopyComponent implements OnDestroy, CanComponentDeactivate {
    private readonly activatedRoute = inject(ActivatedRoute);
    private readonly entryService = inject(EntryService);
    private readonly notificationService = inject(ObNotificationService);
    private readonly httpInterceptorEvents = inject(ObHttpApiInterceptorEvents);
    private readonly errorService = inject(ErrorService);
    private readonly unsavedChangesService = inject(UnsavedChangesService);
    private readonly router = inject(Router);

    readonly form: EntryForm = createEntryForm();
    readonly pristine = formPristine(this.form);
    readonly queryParams = toSignal(this.activatedRoute.queryParams);
    private readonly routeId$ = this.activatedRoute.paramMap.pipe(map(params => +(params.get('id') ?? 0) || 0));
    readonly originalId = toSignal(this.routeId$, {initialValue: 0});
    readonly entry = toSignal(
        this.routeId$.pipe(
            distinctUntilChanged(),
            filter(id => id > 0),
            switchMap(id =>
                this.entryService.getModification(id).pipe(
                    // The signal would rethrow a failed load on every read; the HTTP interceptor already reports it.
                    catchError(() => EMPTY)
                )
            ),
            map(entry => toCopy(entry))
        )
    );

    @ViewChild(EntryFormComponent) entryFormComponent!: EntryFormComponent;

    private static readonly ID = 'entry-copy';

    constructor() {
        this.unsavedChangesService.watch(EntryCopyComponent.ID, this, this.form);
    }

    ngOnDestroy(): void {
        this.unsavedChangesService.unwatch(EntryCopyComponent.ID);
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
                    message: 'entry.notification.copySuccess',
                });
            }),
            catchError(error => {
                this.errorService.handleHttpError(error, 'entry.notification.copyError');

                return throwError(() => error);
            })
        );
    }
}

function toCopy(entry: EntryModificationDetail): EntryModificationDetail {
    return {
        ...entry,
        id: undefined,
        concurrencyToken: undefined,
        lenochClassifications: [],
        languageDetails:
            entry.languageDetails?.map((details: EntryLanguageDetail) => {
                details.id = undefined;
                return details;
            }) ?? [],
        references:
            entry.references?.map((refs: EntryReferenceDetail) => {
                refs.id = undefined;
                return refs;
            }) ?? [],
    };
}
