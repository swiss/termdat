import {TranslateService} from '@ngx-translate/core';
import {Subject} from 'rxjs';
import {TermdatPaginatorIntl} from './termdat-paginator-intl';

describe('TermdatPaginatorIntl', () => {
    let paginatorIntl: TermdatPaginatorIntl;
    let translation$: Subject<Record<string, string>>;
    let translateServiceMock: {stream: ReturnType<typeof vi.fn>};

    beforeEach(() => {
        translation$ = new Subject<Record<string, string>>();
        translateServiceMock = {
            stream: vi.fn().mockReturnValue(translation$.asObservable()),
        };

        paginatorIntl = new TermdatPaginatorIntl(translateServiceMock as unknown as TranslateService);
    });

    it('should update labels and emit changes when translations stream emits', () => {
        const changesSpy = vi.fn();
        paginatorIntl.changes.subscribe(changesSpy);

        translation$.next({
            'pagination.entriesPerPage': 'Einträge pro Seite',
            'pagination.of': 'von',
            'pagination.total': 'Einträgen',
        });

        expect(paginatorIntl.itemsPerPageLabel).toBe('Einträge pro Seite');
        expect(paginatorIntl.getRangeLabel(0, 25, 100)).toBe('1 - 25 von 100 Einträgen');
        expect(changesSpy).toHaveBeenCalledTimes(1);
    });

    it.each([
        [0, 25, 0, '0 - 0 of 0 total'],
        [0, 25, -5, '0 - 0 of 0 total'],
        [0, 25, 10, '1 - 10 of 10 total'],
        [1, 25, 60, '26 - 50 of 60 total'],
        [2, 25, 60, '51 - 60 of 60 total'],
        [3, 25, 60, '76 - 100 of 60 total'],
    ])('should format range label for page=%i size=%i length=%i', (pageIndex, pageSize, length, expected) => {
        translation$.next({
            'pagination.entriesPerPage': 'Items',
            'pagination.of': 'of',
            'pagination.total': 'total',
        });

        expect(paginatorIntl.getRangeLabel(pageIndex, pageSize, length)).toBe(expected);
    });

    it('should unsubscribe from translation stream on destroy', () => {
        expect(translation$.observed).toBe(true);

        paginatorIntl.ngOnDestroy();

        expect(translation$.observed).toBe(false);
    });
});
