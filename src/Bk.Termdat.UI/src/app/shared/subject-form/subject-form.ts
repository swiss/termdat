import {FormArray, FormControl, FormGroup, Validators} from '@angular/forms';

/** One row of `td-subject-form`: a subject id and the ids of the selected domains of that subject. */
export type SubjectForm = FormGroup<{
    subject: FormControl<number | null>;
    domains: FormControl<number[] | null>;
}>;

/** The array `td-subject-form` edits. Bind it with `[formArray]`; the component adds and removes the rows. */
export type SubjectFormArray = FormArray<SubjectForm>;

/** Raw value of one row; `subjectFormArray.getRawValue()` returns `SubjectFormValue[]`. */
export type SubjectFormValue = ReturnType<SubjectForm['getRawValue']>;

/** The domain ids of all rows, as the API expects them; a row without domains adds none. */
export function toDomainIds(rows: SubjectFormValue[]): number[] {
    return rows.flatMap(row => row.domains ?? []);
}

/**
 * Creates an empty array for `td-subject-form`.
 * Pass the same `required` as the `[required]` input of the component: when true, the array needs at least one row.
 */
export function createSubjectFormArray(required: boolean): SubjectFormArray {
    return new FormArray<SubjectForm>([], {validators: required ? [Validators.required] : []});
}

/**
 * Creates one row of `td-subject-form`. The domains control starts disabled while no subject is selected.
 * When `required` is true, the row needs a subject.
 */
export function createSubjectForm(subject: number | null, domains: number[], required: boolean): SubjectForm {
    return new FormGroup({
        subject: new FormControl<number | null>(subject, {validators: required ? [Validators.required] : []}),
        domains: new FormControl<number[] | null>({value: domains, disabled: subject === null}),
    });
}
