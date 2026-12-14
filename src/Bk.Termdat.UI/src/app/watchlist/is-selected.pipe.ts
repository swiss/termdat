import {Pipe, PipeTransform} from '@angular/core';

/** Pure, so the template re-checks a row only when the set of selected items is replaced. */
@Pipe({name: 'isSelected'})
export class IsSelectedPipe implements PipeTransform {
    transform<T>(item: T, selected: ReadonlySet<T>): boolean {
        return selected.has(item);
    }
}
