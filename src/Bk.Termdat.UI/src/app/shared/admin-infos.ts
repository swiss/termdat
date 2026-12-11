import {AdminInfoSummary} from 'api/AdminInfoSummary';
import {ChiplistAutocompleteInputValue} from './chiplist-autocomplete-input/chiplist-autocomplete-input.component';

/** Maps the chips of an admin info control to the API model; ids that no chip replaced yet are left out. */
export function toAdminInfos(value: ChiplistAutocompleteInputValue): AdminInfoSummary[] {
    return (
        value
            ?.filter(info => typeof info === 'object')
            .map(info => {
                return {
                    id: info.value ?? undefined,
                    code: info.displayText,
                } as AdminInfoSummary;
            }) ?? []
    );
}
