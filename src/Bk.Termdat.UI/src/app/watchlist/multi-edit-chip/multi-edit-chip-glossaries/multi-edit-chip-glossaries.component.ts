import {ChangeDetectionStrategy, Component, inject, Input} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {TranslateService} from '@ngx-translate/core';
import {ObNotificationService} from '@oblique/oblique';
import {EntryChipFieldUpdate} from 'api/EntryChipFieldUpdate';
import {MultiEditAction} from 'api/MultiEditAction';
import {merge, of} from 'rxjs';
import {catchError, map, switchMap} from 'rxjs/operators';
import {GlossaryService} from '../../../administration/glossary/glossary.service';
import {EntryService} from '../../../entry/entry.service';
import {Chip, ChipValue} from '../../../shared/chiplist-autocomplete/Chip';
import {WatchlistService} from '../../watchlist.service';
import {MultiEditChipComponent} from '../multi-edit-chip.component';

@Component({
    selector: 'td-multi-edit-chip-glossaries',
    templateUrl: './multi-edit-chip-glossaries.component.html',
    styleUrls: ['./multi-edit-chip-glossaries.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [MultiEditChipComponent],
})
export class MultiEditChipGlossariesComponent {
    private readonly glossaryService = inject(GlossaryService);
    private readonly translateService = inject(TranslateService);
    private readonly watchlistService = inject(WatchlistService);
    private readonly entryService = inject(EntryService);
    private readonly notificationService = inject(ObNotificationService);

    @Input() ids!: number[];

    readonly glossaryChips = toSignal(
        merge(of(true), this.translateService.onLangChange).pipe(
            switchMap(() => this.glossaryService.getModificationGlossaries().pipe(catchError(() => of([])))),
            map(result => result.map(Chip.fromOption))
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
        this.entryService.updateMultipleGlossaries(update).subscribe(
            updatedEntries => {
                if (updatedEntries.lockInfos!.length > 0) {
                    this.watchlistService.displayUpdateInfoWarning(updatedEntries.lockInfos!, 'entry.notification.lockedEntriesNotUpdated');
                } else {
                    if (updatedEntries.dataWasChanged) {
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
