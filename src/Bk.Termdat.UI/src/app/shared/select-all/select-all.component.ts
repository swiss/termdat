import {ChangeDetectionStrategy, Component, Input, OnDestroy, OnInit, signal, ViewChild} from '@angular/core';
import {AbstractControl} from '@angular/forms';
import {MatCheckbox} from '@angular/material/checkbox';
import {Subject} from 'rxjs';
import {takeUntil} from 'rxjs/operators';

@Component({
    selector: 'td-select-all',
    templateUrl: './select-all.component.html',
    styleUrls: ['./select-all.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [MatCheckbox],
})
export class SelectAllComponent<T = unknown> implements OnInit, OnDestroy {
    /** The control of a multiple select; "select all" sets it to `values`, "select none" to `[]`. */
    @Input() selectControl!: AbstractControl<T[] | null>;
    @Input() values: T[] = [];

    readonly isChecked = signal(false);
    readonly isIndeterminate = signal(false);

    @ViewChild(MatCheckbox) checkbox!: MatCheckbox;

    private readonly unsubscribe = new Subject<void>();

    ngOnInit(): void {
        this.calculateState();

        this.selectControl.valueChanges.pipe(takeUntil(this.unsubscribe)).subscribe(() => {
            this.calculateState();
        });
    }

    ngOnDestroy(): void {
        this.unsubscribe.next();
        this.unsubscribe.complete();
    }

    toggleSelectionFromClick($event: MouseEvent) {
        $event.stopPropagation();
        $event.preventDefault();

        if (!this.checkbox.checked) {
            this.selectControl.setValue(this.values);
        } else {
            this.selectControl.setValue([]);
        }
    }

    private calculateState() {
        this.isChecked.set(!!(this.selectControl.value && this.values.length && this.selectControl.value.length === this.values.length));
        this.isIndeterminate.set(
            !!(this.selectControl.value && this.values.length && this.selectControl.value.length && this.selectControl.value.length < this.values.length)
        );
    }
}
