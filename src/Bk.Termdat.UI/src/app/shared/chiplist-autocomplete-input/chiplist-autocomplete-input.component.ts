import {COMMA, ENTER} from '@angular/cdk/keycodes';
import {AsyncPipe, NgClass} from '@angular/common';
import {ChangeDetectionStrategy, Component, DoCheck, ElementRef, Input, OnDestroy, OnInit, signal, ViewChild} from '@angular/core';
import {
    AbstractControl,
    ControlContainer,
    ControlValueAccessor,
    FormControl,
    FormControlDirective,
    NG_VALUE_ACCESSOR,
    ReactiveFormsModule,
} from '@angular/forms';
import {MatAutocomplete, MatAutocompleteSelectedEvent, MatAutocompleteTrigger, MatOption} from '@angular/material/autocomplete';
import {MatChipGrid, MatChipInput, MatChipInputEvent, MatChipRemove, MatChipRow} from '@angular/material/chips';
import {MatError, MatFormField, MatLabel} from '@angular/material/form-field';
import {MatIcon} from '@angular/material/icon';
import {MatTooltip} from '@angular/material/tooltip';
import {Subject} from 'rxjs';
import {Observable} from 'rxjs/internal/Observable';
import {map, startWith, takeUntil} from 'rxjs/operators';
import {Chip, ChipValue} from '../chiplist-autocomplete/Chip';
import {ParentErrorStateMatcher} from '../parent-error-state-matcher';

/**
 * Value of the form control behind `td-chiplist-autocomplete-input`.
 * Set chip values (ids) to preselect chips; the component then replaces them with the selected `Chip`s,
 * including the new chips the user typed (`value` undefined).
 */
export type ChiplistAutocompleteInputValue = (Chip | ChipValue)[] | null;

@Component({
    selector: 'td-chiplist-autocomplete-input',
    templateUrl: './chiplist-autocomplete-input.component.html',
    styleUrls: ['./chiplist-autocomplete-input.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    providers: [
        {
            provide: NG_VALUE_ACCESSOR,
            multi: true,
            useExisting: ChiplistAutocompleteInputComponent,
        },
    ],
    imports: [
        MatFormField,
        MatLabel,
        MatChipGrid,
        MatChipRow,
        MatTooltip,
        MatIcon,
        MatChipRemove,
        ReactiveFormsModule,
        MatAutocompleteTrigger,
        MatChipInput,
        MatAutocomplete,
        MatOption,
        NgClass,
        MatError,
        AsyncPipe,
    ],
})
export class ChiplistAutocompleteInputComponent implements OnInit, OnDestroy, DoCheck, ControlValueAccessor {
    @Input() formControl?: FormControl<ChiplistAutocompleteInputValue>;
    @Input() formControlName?: string;

    readonly autocompleteCtrl = new FormControl<string | null>('');

    get control(): AbstractControl<ChiplistAutocompleteInputValue> {
        const control = this.formControl ?? this.controlContainer.control?.get(this.formControlName!);
        if (!control) {
            throw new Error('Termdat-Chiplist-Autocomplete needs a form control. Please provide [formControl] or [formControlName].');
        }
        return control;
    }

    @Input() set chips(value: Chip[]) {
        this._chips = value;
        this.filteredChips = this.buildFilteredChips();
    }
    get chips() {
        return this._chips;
    }

    @Input() disableChipTooltips = false;
    @Input() disableAutocompleteTooltips = true;
    @Input() disableAutocompleteEllipsis = true;

    separatorKeysCodes: number[] = [ENTER, COMMA];
    readonly selectedChips = signal<Chip[]>([]);
    filteredChips: Observable<Chip[]>;

    errorStateMatcher!: ParentErrorStateMatcher;
    @ViewChild('chipList') chipList!: MatChipGrid;
    @ViewChild('autocompleteInput') autocompleteInput!: ElementRef<HTMLInputElement>;
    @ViewChild(FormControlDirective, {static: true}) private readonly formControlDirective?: FormControlDirective;

    private _chips: Chip[] = [];
    private readonly unsubscribe = new Subject<void>();

    constructor(private readonly controlContainer: ControlContainer) {
        this.filteredChips = this.buildFilteredChips();
    }

    ngOnInit(): void {
        this.control.valueChanges.pipe(takeUntil(this.unsubscribe)).subscribe(formValues => {
            if (this.selectedChips().length === 0) {
                const validChips = formValues?.map(v => this.chips.find(Chip.findByValue(v.toString())))?.filter(c => !!c) ?? [];
                this.selectedChips.set(validChips);
            }

            // Maybe too much? Here because setting the value on the control from outside
            // doesn't update the filter without that (alternative: new Subject to update filter).
            this.autocompleteInput.nativeElement.value = '';
            this.control.setValue(this.selectedChips(), {emitEvent: false});
        });

        this.errorStateMatcher = ParentErrorStateMatcher.create(this.control);
        this.control.statusChanges.pipe(takeUntil(this.unsubscribe)).subscribe(() => this.chipList.updateErrorState());
    }

    ngOnDestroy(): void {
        this.unsubscribe.next();
        this.unsubscribe.complete();
    }

    ngDoCheck(): void {
        this.chipList?.updateErrorState();
    }

    addItem(event: MatChipInputEvent): void {
        event.chipInput?.clear();

        const chipTag = event.value?.trim() ?? '';
        if (!chipTag) {
            return;
        }

        const chip = this.chips.find(Chip.findByTag(chipTag));
        const newChip = this.selectedChips().find(Chip.findByTag(chipTag));

        if (chip) {
            this.addInputToSelectedValues(chip.value!.toString());
        } else if (!newChip) {
            this.createNewChip(chipTag);
        }
        this.autocompleteCtrl.setValue(null);
    }

    selectItem(event: MatAutocompleteSelectedEvent): void {
        const value = event.option.value;

        if (value) {
            this.addInputToSelectedValues(value.toString());
            this.autocompleteInput.nativeElement.value = '';
            this.autocompleteCtrl.setValue(null);
        }
    }

    removeItem(value: ChipValue): void {
        this.onTouched();
        this.selectedChips.update(chips => chips.filter(c => c.displayText.toString() !== value.toString()));
        this.setValue(this.selectedChips());
    }

    createNewChip(value: string) {
        if (value !== '') {
            const newChip = new Chip(value, value, undefined);
            this.selectedChips.update(chips => [...chips, newChip]);
            this.setValue(this.selectedChips());
            this.autocompleteInput.nativeElement.value = '';
        }
    }

    addInputToSelectedValues(value: string) {
        const alreadySelected = this.selectedChips().some(Chip.findByValue(value));
        const newChip = this.chips.find(Chip.findByValue(value));

        if (newChip && !alreadySelected) {
            this.selectedChips.update(chips => [...chips, newChip]);
            this.setValue(this.selectedChips());
        }

        // Patch value after updating selected chips, so the selected chips are correctly filtered out.
        this.autocompleteInput.nativeElement.value = '';
    }

    ensureOpenAutocomplete(autocomplete: MatAutocompleteTrigger) {
        if (!autocomplete.panelOpen) {
            autocomplete.openPanel();
        }
    }

    buildFilteredChips(): Observable<Chip[]> {
        return this.autocompleteCtrl.valueChanges.pipe(
            startWith(''),
            map(v => this.filterChips(v))
        );
    }

    filterChips(value?: string | null) {
        const unselectedChips = this.chips.filter(
            chip => chip.value !== null && chip.value !== undefined && !this.selectedChips().some(Chip.findByValue(chip.value))
        );

        if (!value) {
            return unselectedChips;
        }

        return unselectedChips.filter(chip => chip.displayText.toUpperCase().includes(value.toString().toUpperCase()));
    }

    setValue(chips?: Chip[]) {
        this.onChange(chips ?? []);
        this.control.setValue(chips ?? []);
    }

    // Empty functions to avoid calling them when undefined.
    // Although the events are passed to the value accessor of the form control directive,
    // we need to call them explicitly too (select all/none, onBlur, onSelectionChange).
    // Therefore we need properties to register them too.
    // If they aren't called correctly, the form control fails to update dirty/pristine/touched.
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    onChange = (_: any[]) => {
        // This is intentional
    };
    onTouched = () => {
        // This is intentional
        this.chipList.updateErrorState();
    };

    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    writeValue(obj: any): void {
        if (this.formControlDirective) {
            this.formControlDirective.valueAccessor!.writeValue(obj);
        }
    }

    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    registerOnChange(fn: any): void {
        this.onChange = fn;
        if (this.formControlDirective) {
            this.formControlDirective.valueAccessor!.registerOnChange(fn);
        }
    }

    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    registerOnTouched(fn: any): void {
        this.onTouched = () => {
            fn.call();
            this.chipList.updateErrorState();
        };

        if (this.formControlDirective) {
            this.formControlDirective.valueAccessor!.registerOnTouched(fn);
        }
    }
}
