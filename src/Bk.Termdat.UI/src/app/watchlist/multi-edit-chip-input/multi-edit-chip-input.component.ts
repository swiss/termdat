import {Component, EventEmitter, Input, Output, ChangeDetectionStrategy} from '@angular/core';
import {FormControl, FormGroup, ReactiveFormsModule} from '@angular/forms';
import {MatButton} from '@angular/material/button';
import {MatError, MatLabel} from '@angular/material/form-field';
import {TranslatePipe} from '@ngx-translate/core';
import {ObButtonDirective} from '@oblique/oblique';
import {AdminInfoSummary} from 'api/AdminInfoSummary';
import {Chip} from '../../shared/chiplist-autocomplete/Chip';
import {ChiplistAutocompleteInputComponent} from '../../shared/chiplist-autocomplete-input/chiplist-autocomplete-input.component';
import {ErrorService} from '../../shared/error.service';

export type MultiEditChipInputForm = FormGroup<{multiSelect: FormControl<Chip[] | null>}>;

@Component({
    selector: 'td-multi-edit-chip-input',
    templateUrl: './multi-edit-chip-input.component.html',
    styleUrls: ['./multi-edit-chip-input.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [ReactiveFormsModule, ChiplistAutocompleteInputComponent, MatLabel, MatError, MatButton, ObButtonDirective, TranslatePipe],
})
export class MultiEditChipInputComponent {
    @Input() titleTranslateKey!: string;
    @Input() typeTranslateKey!: string;
    @Input() chips!: Chip[];

    @Output() readonly addEvent = new EventEmitter<AdminInfoSummary[]>();
    @Output() readonly setEvent = new EventEmitter<AdminInfoSummary[]>();
    @Output() readonly removeEvent = new EventEmitter<AdminInfoSummary[]>();

    readonly form: MultiEditChipInputForm = new FormGroup({
        multiSelect: new FormControl<Chip[] | null>(null),
    });

    constructor(public readonly errorService: ErrorService) {}

    add() {
        this.addEvent.emit(this.selectedAdminInfos());
    }

    set() {
        this.setEvent.emit(this.selectedAdminInfos());
    }

    remove() {
        this.removeEvent.emit();
    }

    private selectedAdminInfos(): AdminInfoSummary[] {
        return (
            this.form.controls.multiSelect.value?.map(
                info =>
                    ({
                        id: info.value ?? undefined,
                        code: info.displayText,
                    }) as AdminInfoSummary
            ) ?? []
        );
    }
}
