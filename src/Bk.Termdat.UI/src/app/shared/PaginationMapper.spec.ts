import {createDefaultPagination, mapToPagination, mapToPagingParameters} from './PaginationMapper';
import {mapToSortString} from './SortMapper';

describe('PaginationMapper and SortMapper', () => {
    it('should create default 0-based pagination with pageSize 25', () => {
        expect(createDefaultPagination()).toEqual({pageSize: 25, pageIndex: 0});
    });

    it('should convert 0-based Pagination to 1-based PagingParameters', () => {
        expect(mapToPagingParameters({pageIndex: 0, pageSize: 50})).toEqual({pageIndex: 1, pageSize: 50});
        expect(mapToPagingParameters({pageIndex: 3, pageSize: 25})).toEqual({pageIndex: 4, pageSize: 25});
    });

    it('should map MatPaginator PageEvent to Pagination', () => {
        expect(mapToPagination({pageIndex: 2, pageSize: 100, length: 500})).toEqual({pageIndex: 2, pageSize: 100});
    });

    it.each([
        [{active: 'name', direction: 'asc' as const}, 'name'],
        [{active: 'name', direction: 'desc' as const}, '-name'],
        [{active: '', direction: 'asc' as const}, ''],
    ])('should format sort %j as %p', (sort, expected) => {
        expect(mapToSortString(sort)).toBe(expected);
    });
});
