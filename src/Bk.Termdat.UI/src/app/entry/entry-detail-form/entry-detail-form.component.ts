import {ChangeDetectionStrategy, Component, computed, inject, linkedSignal, OnInit, signal, WritableSignal} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {FormBuilder, FormControl, FormGroup, ReactiveFormsModule} from '@angular/forms';
import {MatOption} from '@angular/material/autocomplete';
import {MatCheckbox} from '@angular/material/checkbox';
import {MatFormField, MatLabel} from '@angular/material/form-field';
import {MatSelect, MatSelectChange} from '@angular/material/select';
import {ActivatedRoute, ParamMap} from '@angular/router';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObAlertComponent} from '@oblique/oblique';
import {EntryDetail} from 'api/EntryDetail';
import {merge, of} from 'rxjs';
import {catchError, distinctUntilChanged, filter, switchMap} from 'rxjs/operators';
import {AuthService} from '../../auth/auth.service';
import {SearchService} from '../../search/search.service';
import {DisplayMode} from '../../shared/DisplayMode';
import {EntryButtonListComponent} from '../entry-button-list/entry-button-list.component';
import {EntryHeaderComponent} from '../entry-header/entry-header.component';
import {EntryService} from '../entry.service';
import {DisplayService} from './entry-detail/display.service';
import {EntryDetailComponent} from './entry-detail/entry-detail.component';

@Component({
    selector: 'td-entry-detail-form',
    templateUrl: './entry-detail-form.component.html',
    styleUrls: ['./entry-detail-form.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [
        ReactiveFormsModule,
        MatCheckbox,
        MatFormField,
        MatLabel,
        MatSelect,
        MatOption,
        EntryButtonListComponent,
        ObAlertComponent,
        EntryHeaderComponent,
        EntryDetailComponent,
        TranslatePipe,
    ],
})
export class EntryDetailFormComponent implements OnInit {
    private readonly formBuilder = inject(FormBuilder);
    private readonly entryService = inject(EntryService);
    private readonly authService = inject(AuthService);
    private readonly activatedRoute = inject(ActivatedRoute);
    private readonly translateService = inject(TranslateService);
    private readonly searchService = inject(SearchService);
    private readonly displayService = inject(DisplayService);

    private readonly loadedEntry = toSignal(
        merge(
            this.activatedRoute.paramMap.pipe(
                switchMap((params: ParamMap) => {
                    const value = params.get('id') ?? '0';
                    const id = parseInt(value, 10);
                    return of(isNaN(id) ? 0 : id);
                }),
                distinctUntilChanged()
            ),
            this.translateService.onLangChange.pipe(switchMap(() => of(this.currentEntry()?.id ?? 0))),
            // This observable is used to reload the current entry, since filters for languages could have changed when search button is pressed
            // Reason: Angular does not re-emit on paramMap if the parameter has not changed on .navigate()
            this.entryService.entrySelected$.pipe(filter((id: number) => this.currentEntry()?.id === id))
        ).pipe(
            filter((id: number) => id > 0),
            switchMap((id: number) => {
                const sourceLanguages = this.searchService.getSourceLanguages();
                const targetLanguages = this.searchService.getTargetLanguages();
                return this.entryService.get(id, sourceLanguages, targetLanguages).pipe(
                    catchError(() => {
                        return of(undefined);
                    })
                );
            })
        )
    );
    private readonly roles = toSignal(this.authService.roles$, {initialValue: []});

    // Writable, because the button list replaces the entry after a delete, restore or unlock.
    readonly currentEntry: WritableSignal<EntryDetail | undefined> = linkedSignal(() => this.loadedEntry());
    readonly canCreateAndDeleteAndUpdate = computed(() => this.roles().length > 0);
    readonly lockedMinutes = computed(() => {
        const locked = this.currentEntry()?.locked;
        if (!locked) {
            return 0;
        }
        const minutes = Math.round((Date.now() - locked.getTime()) / 1000 / 60);
        return Math.max(minutes, 1);
    });
    readonly hideHeadData = signal(false);

    readonly currentDisplay = signal<DisplayMode>(DisplayMode.Complete);

    readonly form: FormGroup<{displayOptions: FormControl<DisplayMode | null>}> = this.formBuilder.group({
        displayOptions: this.formBuilder.control<DisplayMode | null>(null),
    });

    DisplayMode = DisplayMode;

    ngOnInit(): void {
        this.setCurrentDisplay();
    }

    changeDisplayMode(event: MatSelectChange): void {
        this.changeDisplay(event.value);
    }

    private setCurrentDisplay() {
        this.currentDisplay.set(this.displayService.getDisplayMode());
        this.form.controls.displayOptions.patchValue(this.currentDisplay());
    }

    private changeDisplay(view: DisplayMode) {
        // write to local storage
        this.displayService.setDisplayMode(view);
        this.currentDisplay.set(view);
    }
}
