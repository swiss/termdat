import {HttpParams} from '@angular/common/http';
import {append, appendMany} from './http-params-util';

describe('http-params-util', () => {
    describe('append', () => {
        it('should set string, number (including 0), true boolean, and ISO Date values', () => {
            const date = new Date('2026-01-02T03:04:05.000Z');
            let params = new HttpParams();
            params = append(params, 'phrase', 'Bund');
            params = append(params, 'count', 0);
            params = append(params, 'flag', true);
            params = append(params, 'from', date);

            expect(params.get('phrase')).toBe('Bund');
            expect(params.get('count')).toBe('0');
            expect(params.get('flag')).toBe('true');
            expect(params.get('from')).toBe('2026-01-02T03:04:05.000Z');
        });

        it.each([undefined, '', false])('should skip empty or false value (%p)', value => {
            const params = append(new HttpParams(), 'key', value);

            expect(params.has('key')).toBe(false);
        });
    });

    describe('appendMany', () => {
        it('should append all values under the same parameter name', () => {
            const params = appendMany(new HttpParams(), 'ids', [1, 2, 3]);

            expect(params.getAll('ids')).toEqual(['1', '2', '3']);
        });

        it.each([undefined, []])('should leave params unchanged when ids is %p', ids => {
            const initial = new HttpParams().set('keep', '1');
            const result = appendMany(initial, 'ids', ids);

            expect(result).toBe(initial);
        });
    });
});
