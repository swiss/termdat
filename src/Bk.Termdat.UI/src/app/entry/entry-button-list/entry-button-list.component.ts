import {ChangeDetectionStrategy, Component, computed, EventEmitter, inject, Input, Output, signal} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {MatButton} from '@angular/material/button';
import {MatDialog} from '@angular/material/dialog';
import {ActivatedRoute, RouterLink} from '@angular/router';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObButtonDirective, ObNotificationService} from '@oblique/oblique';
import {EntryDetail} from 'api/EntryDetail';
import {combineLatest} from 'rxjs';
import {filter, switchMap} from 'rxjs/operators';
import {AuthService} from '../../auth/auth.service';
import {ConfirmDeleteDialogComponent} from '../../shared/confirm-delete-dialog/confirm-delete-dialog.component';
import {FocusRemoverDirective} from '../../shared/focus-remover.directive';
import {EntryService} from '../entry.service';

@Component({
    selector: 'td-entry-button-list',
    templateUrl: './entry-button-list.component.html',
    styleUrls: ['./entry-button-list.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [MatButton, ObButtonDirective, FocusRemoverDirective, RouterLink, TranslatePipe],
})
export class EntryButtonListComponent {
    private readonly activatedRoute = inject(ActivatedRoute);
    private readonly authService = inject(AuthService);
    private readonly entryService = inject(EntryService);
    private readonly dialog = inject(MatDialog);
    private readonly notificationService = inject(ObNotificationService);
    private readonly translateService = inject(TranslateService);

    readonly queryParams = toSignal(this.activatedRoute.queryParams);
    private readonly roles = toSignal(this.authService.roles$, {initialValue: []});
    private readonly userRights = toSignal(
        combineLatest([this.authService.isAdmin$, this.authService.isSuperUser$, this.authService.isWriter$, this.authService.userAccountDetail$])
    );

    readonly canCreateAndDeleteAndUpdate = computed(() => this.roles().length > 0);
    readonly isAdmin = computed(() => this.userRights()?.[0] ?? false);
    readonly canCreate = computed(() => {
        const rights = this.userRights();
        if (!rights) {
            return false;
        }
        const [isAdmin, isSuperUser, isWriter, userAccount] = rights;
        return (userAccount.collections.length > 0 && isWriter) || isSuperUser || isAdmin;
    });
    readonly entry = signal<EntryDetail | undefined>(undefined);

    @Input() set currentEntry(value: EntryDetail | undefined) {
        this.entry.set(value);
    }
    get currentEntry(): EntryDetail | undefined {
        return this.entry();
    }

    /** Emits a copy of the entry after a delete, restore or unlock changed it; bind it with `[(currentEntry)]`. */
    @Output() readonly currentEntryChange = new EventEmitter<EntryDetail>();

    softDeleteEntry(id: number) {
        this.dialog
            .open(ConfirmDeleteDialogComponent, {
                data: {
                    title: 'entry.delete.title',
                    text: 'entry.delete.text',
                    textValue: {id},
                    confirm: 'entry.delete.confirm',
                },
            })
            .afterClosed()
            .pipe(
                filter(data => !!data),
                switchMap(() => this.entryService.delete(id))
            )
            .subscribe(
                infos => {
                    if (infos.length) {
                        if (infos[0].lockedEntryId) {
                            this.notificationService.warning({
                                message: this.translateService.instant('entry.error.delete.failedLocked', {email: infos[0].lockedBy}),
                                timeout: 15000,
                            });
                        }
                    } else {
                        this.notificationService.success({
                            title: 'search.result.deleted.successTitle',
                            message: 'search.result.deleted.successMessage',
                        });

                        if (this.isAdmin()) {
                            this.updateEntry({deleted: true});
                        }
                    }
                },
                () => this.notificationService.error(this.translateService.instant('entry.error.delete.failed'))
            );
    }

    hardDeleteEntry(id: number) {
        this.dialog
            .open(ConfirmDeleteDialogComponent, {
                data: {
                    title: 'entry.hardDelete.title',
                    text: 'entry.hardDelete.text',
                    textValue: {id},
                    confirm: 'entry.hardDelete.confirm',
                },
            })
            .afterClosed()
            .pipe(
                filter(data => !!data),
                switchMap(() => this.entryService.delete(id, false))
            )
            .subscribe(
                infos => {
                    if (infos.length) {
                        if (infos[0].lockedEntryId) {
                            this.notificationService.warning({
                                message: this.translateService.instant('entry.error.delete.failedLocked', {email: infos[0].lockedBy}),
                                timeout: 15000,
                            });
                        } else if (infos[0].notSoftDeletedEntryId) {
                            this.notificationService.warning({
                                message: this.translateService.instant('entry.error.delete.failedNotSoftDeleted'),
                                timeout: 15000,
                            });
                        }
                    } else {
                        this.notificationService.success({
                            title: 'search.result.deleted.successTitle',
                            message: 'entry.hardDelete.successMessage',
                        });
                    }
                },
                () => this.notificationService.error(this.translateService.instant('entry.error.delete.failed'))
            );
    }

    restoreEntry(id: number): void {
        this.entryService.restore(id).subscribe(restoredEntry => {
            this.notificationService.success({
                title: 'entry.restore.successTitle',
                message: 'entry.restore.successMessage',
            });

            this.updateEntry({deleted: restoredEntry.deleted, modified: restoredEntry.modified});
        });
    }

    unlock(id: number) {
        this.entryService.unlock(id).subscribe(() => {
            this.notificationService.success({
                title: 'entry.unlock.successTitle',
                message: 'entry.unlock.successMessage',
            });

            this.updateEntry({locked: undefined});
        });
    }

    // Replaces the entry instead of changing it in place, so OnPush views that show it render the change.
    private updateEntry(changes: Partial<EntryDetail>): void {
        const entry = this.entry();
        if (!entry) {
            return;
        }

        const updatedEntry = {...entry, ...changes};
        this.entry.set(updatedEntry);
        this.currentEntryChange.emit(updatedEntry);
    }
}
