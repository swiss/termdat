import {watchlistRoutes} from './watchlist.routes';

describe('watchlistRoutes', () => {
    it('should give every page of the clipboard list its own browser tab title', () => {
        const titles = watchlistRoutes.filter(route => route.path !== '').map(route => route.data?.title);

        expect(titles).not.toContain(undefined);
        expect(new Set(titles).size).toBe(titles.length);
    });
});
