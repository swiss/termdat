import {IsSelectedPipe} from './is-selected.pipe';

describe('IsSelectedPipe', () => {
    const pipe = new IsSelectedPipe();
    const selectedItem = {id: 1};

    it.each([
        {description: 'the selected item', item: selectedItem, expected: true},
        {description: 'an equal but different item', item: {id: 1}, expected: false},
    ])('should return $expected for $description', ({item, expected}) => {
        expect(pipe.transform(item, new Set([selectedItem]))).toBe(expected);
    });
});
