import {Location} from '@angular/common';
import {ChangeDetectionStrategy, Component, inject, OnInit} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {FormControl, FormGroup, ReactiveFormsModule} from '@angular/forms';
import {MatButtonModule} from '@angular/material/button';
import {MatFormFieldModule, MatLabel} from '@angular/material/form-field';
import {MatIcon} from '@angular/material/icon';
import {MatInputModule} from '@angular/material/input';
import {Router, RouterLink, RouterModule} from '@angular/router';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObButtonModule, ObNotificationService} from '@oblique/oblique';
import {MultiEditAction} from 'api/MultiEditAction';
import {catchError, EMPTY, filter, map, merge, of, switchMap} from 'rxjs';
import {EntryConceptSystemPositionUpdate} from '../../../api/EntryConceptSystemPositionUpdate';
import {EntryService} from '../../entry/entry.service';
import {AutocompleteComponent, AutocompleteValue} from '../../shared/autocomplete/autocomplete.component';
import {Option as AutocompleteOption} from '../../shared/autocomplete/Option';
import {WatchlistService} from '../watchlist.service';

@Component({
    selector: 'td-multi-edit-concept-system',
    imports: [
        TranslatePipe,
        MatButtonModule,
        ObButtonModule,
        MatLabel,
        MatFormFieldModule,
        ReactiveFormsModule,
        RouterModule,
        MatInputModule,
        MatIcon,
        RouterLink,
        AutocompleteComponent,
    ],
    templateUrl: './multi-edit-concept-system.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    styleUrl: './multi-edit-concept-system.component.scss',
})
export class MultiEditConceptSystemComponent implements OnInit {
    private readonly entryService = inject(EntryService);
    private readonly watchlistService = inject(WatchlistService);
    private readonly notificationService = inject(ObNotificationService);
    private readonly translateService = inject(TranslateService);
    private readonly router = inject(Router);
    private readonly location = inject(Location);

    readonly form = new FormGroup({
        conceptSystemPosition: new FormControl<AutocompleteValue>(null),
    });

    private readonly state = this.location.getState() as {ids?: number[]; collectionId?: number} | undefined;
    readonly idsToModify = this.state?.ids ?? [];
    readonly collectionId = this.state?.collectionId;
    private readonly hasEntriesToModify = this.idsToModify.length > 0 && !!this.collectionId;

    readonly conceptSystemPositions = toSignal(
        merge(of(true), this.translateService.onLangChange).pipe(
            filter(() => this.hasEntriesToModify),
            switchMap(() => this.entryService.getConceptSystemPositions(this.collectionId!).pipe(catchError(() => EMPTY))),
            map((response): AutocompleteOption[] =>
                response.map(item => ({
                    id: item.id,
                    code: '',
                    name: item.value,
                }))
            )
        ),
        {initialValue: []}
    );

    ngOnInit(): void {
        if (!this.hasEntriesToModify) {
            void this.router.navigate(['watchlist']);
        }
    }

    set(): void {
        this.callUpdate(MultiEditAction.Set);
    }

    remove(): void {
        this.callUpdate(MultiEditAction.Remove);
    }

    private callUpdate(action: MultiEditAction) {
        const value = this.form.controls.conceptSystemPosition.value;

        const update: EntryConceptSystemPositionUpdate = {
            ids: this.idsToModify,
            conceptSystemPositionId: value,
            action,
        };
        this.entryService.updateMultipleConceptSystemPosition(update).subscribe(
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
