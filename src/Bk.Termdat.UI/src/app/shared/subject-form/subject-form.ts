import {FormArray, FormControl, FormGroup, Validators} from '@angular/forms';

export type SubjectForm = FormGroup<{
    subject: FormControl<number | null>;
    domains: FormControl<number[] | null>;
}>;

/** The array `td-subject-form` edits. Bind it with `[formArray]`; the component adds and removes the rows. */
export type SubjectFormArray = FormArray<SubjectForm>;

export type SubjectFormValue = ReturnType<SubjectForm['getRawValue']>;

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

export function createSubjectForm(subject: number | null, domains: number[], required: boolean): SubjectForm {
    return new FormGroup({
        subject: new FormControl<number | null>(subject, {validators: required ? [Validators.required] : []}),
        domains: new FormControl<number[] | null>({value: domains, disabled: subject === null}),
    });
}
