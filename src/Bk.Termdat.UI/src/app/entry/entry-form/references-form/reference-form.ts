import {FormControl, FormGroup} from '@angular/forms';
import {ReferenceType} from 'api/ReferenceType';

/**
 * One reference to another entry. It starts empty; `td-reference-entry` adds the controls.
 * `entryId` is validated with a pattern and parsed, so it also accepts text.
 */
export type ReferenceForm = FormGroup<{
    id?: FormControl<number | null | undefined>;
    type?: FormControl<ReferenceType | null>;
    entryId?: FormControl<number | string | null | undefined>;
}>;

export function createReferenceForm(): ReferenceForm {
    return new FormGroup({});
}
