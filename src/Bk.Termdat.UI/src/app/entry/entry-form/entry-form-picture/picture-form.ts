import {FormControl, FormGroup} from '@angular/forms';

/**
 * Picture metadata of an entry. It starts empty; `td-entry-form-picture` adds the controls when it initializes.
 * `image` tells whether the entry has a picture.
 */
export type PictureForm = FormGroup<{
    sourceDe?: FormControl<string | null | undefined>;
    descriptionDe?: FormControl<string | null | undefined>;
    sourceFr?: FormControl<string | null | undefined>;
    descriptionFr?: FormControl<string | null | undefined>;
    sourceEn?: FormControl<string | null | undefined>;
    descriptionEn?: FormControl<string | null | undefined>;
    sourceIt?: FormControl<string | null | undefined>;
    descriptionIt?: FormControl<string | null | undefined>;
    sourceRm?: FormControl<string | null | undefined>;
    descriptionRm?: FormControl<string | null | undefined>;
    image?: FormControl<boolean | null>;
}>;

export function createPictureForm(): PictureForm {
    return new FormGroup({});
}
