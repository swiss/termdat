import {NgClass} from '@angular/common';
import {Component, Input, OnInit, ChangeDetectionStrategy} from '@angular/core';
import {FormArray} from '@angular/forms';
import {TranslatePipe} from '@ngx-translate/core';
import {EntryReferenceDetail} from 'api/EntryReferenceDetail';
import {ReferenceEntryComponent} from './reference-entry/reference-entry.component';
import {ReferenceEntryMode} from './reference-entry/ReferenceEntryMode';
import {createReferenceForm, ReferenceForm} from './reference-form';

@Component({
    selector: 'td-references-form',
    templateUrl: './references-form.component.html',
    styleUrls: ['./references-form.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [NgClass, ReferenceEntryComponent, TranslatePipe],
})
export class ReferencesFormComponent implements OnInit {
    REFERENCE_ENTRY_MODE = ReferenceEntryMode;

    @Input() formArray!: FormArray<ReferenceForm>;
    readonly createForm = createReferenceForm();

    public _references: EntryReferenceDetail[] = [];

    @Input() set references(value: EntryReferenceDetail[]) {
        this._references = value;
        this.setupForm(value);
    }

    ngOnInit(): void {
        this.setupForm(this._references);
    }

    onRemoved(referenceIndex: number) {
        this.formArray.removeAt(referenceIndex);
        this._references.splice(referenceIndex, 1);
        this.markForm();
    }

    onCreated(reference: EntryReferenceDetail) {
        this._references.push(reference);
        this.formArray.push(createReferenceForm());
        this.markForm();
    }

    private setupForm(references?: EntryReferenceDetail[]): void {
        if (!references?.length || !this.formArray) {
            return;
        }

        this.formArray.clear();
        references.forEach(() => this.formArray.push(createReferenceForm()));
    }

    private markForm(): void {
        this.formArray.markAsDirty();
        this.formArray.markAsTouched();
    }
}
