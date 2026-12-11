import {Component, EventEmitter, Input, Output, ChangeDetectionStrategy} from '@angular/core';
import {FormControl, FormGroup, ReactiveFormsModule} from '@angular/forms';
import {MatButton} from '@angular/material/button';
import {MatError, MatLabel} from '@angular/material/form-field';
import {TranslatePipe} from '@ngx-translate/core';
import {ObButtonDirective} from '@oblique/oblique';
import {Chip, ChipValue} from '../../shared/chiplist-autocomplete/Chip';
import {ChiplistAutocompleteComponent, ChiplistAutocompleteValue} from '../../shared/chiplist-autocomplete/chiplist-autocomplete.component';
import {ErrorService} from '../../shared/error.service';

export type MultiEditChipForm = FormGroup<{multiSelect: FormControl<ChiplistAutocompleteValue>}>;

@Component({
    selector: 'td-multi-edit-chip',
    templateUrl: './multi-edit-chip.component.html',
    styleUrls: ['./multi-edit-chip.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [ReactiveFormsModule, ChiplistAutocompleteComponent, MatLabel, MatError, MatButton, ObButtonDirective, TranslatePipe],
})
export class MultiEditChipComponent {
    @Input() titleTranslateKey!: string;
    @Input() typeTranslateKey!: string;
    @Input() chips!: Chip[];

    @Output() readonly addEvent = new EventEmitter<ChipValue[]>();
    @Output() readonly setEvent = new EventEmitter<ChipValue[]>();
    @Output() readonly removeEvent = new EventEmitter<ChipValue[]>();

    readonly form: MultiEditChipForm = new FormGroup({
        multiSelect: new FormControl<ChiplistAutocompleteValue>(null),
    });

    constructor(public readonly errorService: ErrorService) {}

    add() {
        this.addEvent.emit(this.form.controls.multiSelect.value ?? []);
    }

    set() {
        this.setEvent.emit(this.form.controls.multiSelect.value ?? []);
    }

    remove() {
        this.removeEvent.emit(this.form.controls.multiSelect.value ?? []);
    }
}
