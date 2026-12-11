import {AbstractControl, FormArray, FormGroup, ValidationErrors} from '@angular/forms';

export function languageEntriesValidator(min = 1) {
    return (formArray: FormArray<FormGroup<{entries: FormArray<AbstractControl>}>>): ValidationErrors | null => {
        const controls = formArray?.controls;

        if (!controls?.every(group => !!group.controls?.entries)) {
            throw new Error('Provided FormArray does not match expected structure');
        }

        const languagesWithEntries = controls.map(group => group.controls.entries.length > 0).reduce((prev, next) => (next ? ++prev : prev), 0);

        return languagesWithEntries >= min ? null : {language: true};
    };
}
