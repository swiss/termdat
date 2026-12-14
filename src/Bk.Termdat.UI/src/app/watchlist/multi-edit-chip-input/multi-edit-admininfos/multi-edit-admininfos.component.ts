import {ChangeDetectionStrategy, Component, inject, Input} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {TranslateService} from '@ngx-translate/core';
import {ObNotificationService} from '@oblique/oblique';
import {AdminInfoSummary} from 'api/AdminInfoSummary';
import {EntryChipFieldInputUpdate} from 'api/EntryChipFieldInputUpdate';
import {MultiEditAction} from 'api/MultiEditAction';
import {merge, of} from 'rxjs';
import {catchError, map, switchMap} from 'rxjs/operators';
import {EntryService} from '../../../entry/entry.service';
import {ExtendedSearchFiltersService} from '../../../search/extended-search-filters.service';
import {Chip} from '../../../shared/chiplist-autocomplete/Chip';
import {WatchlistService} from '../../watchlist.service';
import {MultiEditChipInputComponent} from '../multi-edit-chip-input.component';

@Component({
    selector: 'td-multi-edit-admininfos',
    templateUrl: './multi-edit-admininfos.component.html',
    styleUrls: ['./multi-edit-admininfos.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [MultiEditChipInputComponent],
})
export class MultiEditAdminInfosComponent {
    private readonly extendedSearchFilterService = inject(ExtendedSearchFiltersService);
    private readonly translateService = inject(TranslateService);
    private readonly watchlistService = inject(WatchlistService);
    private readonly entryService = inject(EntryService);
    private readonly notificationService = inject(ObNotificationService);

    @Input() ids!: number[];

    readonly adminInfoChips = toSignal(
        merge(of(true), this.translateService.onLangChange).pipe(
            switchMap(() => this.extendedSearchFilterService.getAdminInfos().pipe(catchError(() => of([])))),
            map(result => result.map(adminInfo => new Chip(adminInfo.code, adminInfo.code, adminInfo.id)))
        ),
        {initialValue: []}
    );

    add(codes: AdminInfoSummary[]): void {
        this.callUpdate(codes, MultiEditAction.Add);
    }

    set(codes: AdminInfoSummary[]): void {
        this.callUpdate(codes, MultiEditAction.Set);
    }

    remove(): void {
        this.callUpdate([], MultiEditAction.Remove);
    }

    private callUpdate(codes: AdminInfoSummary[], action: MultiEditAction) {
        const update: EntryChipFieldInputUpdate = {
            ids: this.ids,
            codes,
            action,
        };
        this.entryService.updateMultipleAdminInfos(update).subscribe(
            entries => {
                if (entries.lockInfos!.length > 0) {
                    this.watchlistService.displayUpdateInfoWarning(entries.lockInfos!, 'entry.notification.lockedEntriesNotUpdated');
                } else {
                    if (entries.dataWasChanged) {
                        this.notificationService.success(this.translateService.instant('entry.notification.editMultipleSuccess'));
                    } else {
                        this.notificationService.warning(this.translateService.instant('entry.notification.noChanges'));
                    }
                }
            },
            () => this.notificationService.error(this.translateService.instant('entry.notification.editMultipleError'))
        );
    }
}
