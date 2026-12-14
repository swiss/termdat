import {ChangeDetectionStrategy, Component, inject, Injector, Input, OnInit, Signal, signal} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {FormArray} from '@angular/forms';
import {TranslatePipe} from '@ngx-translate/core';
import {EntryReferenceDetail} from 'api/EntryReferenceDetail';
import {merge} from 'rxjs';
import {map} from 'rxjs/operators';
import {ReferenceEntryComponent} from './reference-entry/reference-entry.component';
import {ReferenceEntryMode} from './reference-entry/ReferenceEntryMode';
import {createReferenceForm, ReferenceForm} from './reference-form';

@Component({
    selector: 'td-references-form',
    templateUrl: './references-form.component.html',
    styleUrls: ['./references-form.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [ReferenceEntryComponent, TranslatePipe],
})
export class ReferencesFormComponent implements OnInit {
    private readonly injector = inject(Injector);

    REFERENCE_ENTRY_MODE = ReferenceEntryMode;

    @Input() formArray!: FormArray<ReferenceForm>;
    readonly createForm = createReferenceForm();
    /**
     * No bound control shows the state of the array itself, so the summary follows the events of the array and of the create form.
     * It is set up in ngOnInit, once the parent has bound the array.
     */
    showInvalid: Signal<boolean> = signal(false);

    public _references: EntryReferenceDetail[] = [];

    @Input() set references(value: EntryReferenceDetail[]) {
        this._references = value;
        this.setupForm(value);
    }

    ngOnInit(): void {
        this.setupForm(this._references);
        this.showInvalid = toSignal(merge(this.formArray.events, this.createForm.events).pipe(map(() => this.isShownInvalid())), {
            initialValue: this.isShownInvalid(),
            injector: this.injector,
        });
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

    private isShownInvalid(): boolean {
        return (this.formArray.touched && this.formArray.invalid) || (this.createForm.touched && this.createForm.invalid);
    }

    private markForm(): void {
        this.formArray.markAsDirty();
        this.formArray.markAsTouched();
    }
}
