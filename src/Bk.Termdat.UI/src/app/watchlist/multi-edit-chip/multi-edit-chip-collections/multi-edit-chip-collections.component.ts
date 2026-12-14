import {ChangeDetectionStrategy, Component, inject, Input} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {TranslateService} from '@ngx-translate/core';
import {ObNotificationService} from '@oblique/oblique';
import {EntryChipFieldUpdate} from 'api/EntryChipFieldUpdate';
import {MultiEditAction} from 'api/MultiEditAction';
import {merge, of} from 'rxjs';
import {catchError, map, switchMap} from 'rxjs/operators';
import {CollectionService} from '../../../administration/collection/collection.service';
import {EntryService} from '../../../entry/entry.service';
import {Chip, ChipValue} from '../../../shared/chiplist-autocomplete/Chip';
import {toCodeNameLabel} from '../../../shared/LabelFormat';
import {WatchlistService} from '../../watchlist.service';
import {MultiEditChipComponent} from '../multi-edit-chip.component';

@Component({
    selector: 'td-multi-edit-chip-collections',
    templateUrl: './multi-edit-chip-collections.component.html',
    styleUrls: ['./multi-edit-chip-collections.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [MultiEditChipComponent],
})
export class MultiEditChipCollectionsComponent {
    private readonly collectionService = inject(CollectionService);
    private readonly translateService = inject(TranslateService);
    private readonly watchlistService = inject(WatchlistService);
    private readonly entryService = inject(EntryService);
    private readonly notificationService = inject(ObNotificationService);

    @Input() ids!: number[];

    readonly collectionChips = toSignal(
        merge(of(true), this.translateService.onLangChange).pipe(
            switchMap(() => this.collectionService.getModificationCollections().pipe(catchError(() => of([])))),
            map(result => result.map(collection => new Chip(collection.code, toCodeNameLabel(collection), collection.id)))
        ),
        {initialValue: []}
    );

    add(codes: ChipValue[]) {
        this.callUpdate(
            codes.map(y => String(y)),
            MultiEditAction.Add
        );
    }

    set(codes: ChipValue[]) {
        this.callUpdate(
            codes.map(y => String(y)),
            MultiEditAction.Set
        );
    }

    remove() {
        this.callUpdate([], MultiEditAction.Remove);
    }

    private callUpdate(codes: string[], action: MultiEditAction): void {
        const update: EntryChipFieldUpdate = {
            ids: this.ids,
            codes,
            action,
        };
        this.entryService.updateMultipleRelatedCollections(update).subscribe(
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
