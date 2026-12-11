import {FormControl, FormGroup} from '@angular/forms';
import {ExternalLinkType} from 'api/ExternalLinkType';

/** One external link of an entry (`td-external-link-entry`). */
export type ExternalLinkForm = FormGroup<{
    id: FormControl<number | null | undefined>;
    type: FormControl<ExternalLinkType | null>;
    url: FormControl<string | null | undefined>;
}>;
