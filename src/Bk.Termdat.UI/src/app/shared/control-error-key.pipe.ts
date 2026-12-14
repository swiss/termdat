import {Pipe, PipeTransform} from '@angular/core';
import {ValidationErrors} from '@angular/forms';

export function controlErrorKey(errors: ValidationErrors | null | undefined, keyPrefix: string): string {
    const firstError = errors ? Object.keys(errors)[0] : undefined;
    return firstError ? `${keyPrefix}.${firstError}` : '';
}

/** Pure, so templates pass the key on to the translate pipe, which follows language changes. */
@Pipe({name: 'controlErrorKey'})
export class ControlErrorKeyPipe implements PipeTransform {
    transform(errors: ValidationErrors | null | undefined, keyPrefix: string): string {
        return controlErrorKey(errors, keyPrefix);
    }
}
