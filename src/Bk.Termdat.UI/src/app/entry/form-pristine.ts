import {Signal} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {AbstractControl} from '@angular/forms';
import {map} from 'rxjs/operators';

/**
 * Follows `control.pristine` as a signal, also when code marks the control dirty or pristine (e.g. after saving).
 * Call it in an injection context, e.g. in a constructor.
 */
export function formPristine(control: AbstractControl): Signal<boolean> {
    return toSignal(control.events.pipe(map(() => control.pristine)), {initialValue: control.pristine});
}
