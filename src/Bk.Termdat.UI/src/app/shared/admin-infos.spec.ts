import {toAdminInfos} from './admin-infos';
import {Chip} from './chiplist-autocomplete/Chip';

describe('toAdminInfos', () => {
    it('should map each chip to an admin info', () => {
        const result = toAdminInfos([new Chip('A1', 'A1', 1), new Chip('B2', 'B2')]);

        expect(result).toEqual([
            {id: 1, code: 'A1'},
            {id: undefined, code: 'B2'},
        ]);
    });

    it('should leave out ids that no chip replaced yet', () => {
        expect(toAdminInfos([5, new Chip('A1', 'A1', 1)])).toEqual([{id: 1, code: 'A1'}]);
    });

    it('should return an empty list for an empty control', () => {
        expect(toAdminInfos(null)).toEqual([]);
    });
});
