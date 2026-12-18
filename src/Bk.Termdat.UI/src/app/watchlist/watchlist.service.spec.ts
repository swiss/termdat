import {provideHttpClient, withInterceptorsFromDi, withXhr} from '@angular/common/http';
import {HttpTestingController, provideHttpClientTesting} from '@angular/common/http/testing';
import {TestBed} from '@angular/core/testing';
import {TranslateService} from '@ngx-translate/core';
import {ObNotificationService} from '@oblique/oblique';
import {EntryMultipleUpdateInfo} from 'api/EntryMultipleUpdateInfo';
import {firstValueFrom} from 'rxjs';
import {skip} from 'rxjs/operators';
import {LOCAL_STORAGE} from '../shared/injection.tokens';
import {WatchlistService} from './watchlist.service';

describe('WatchlistService', () => {
    let service: WatchlistService;
    let httpMock: HttpTestingController;

    const watchlistLocalStorageName = 'Watchlist';
    const selectedWatchlistItemsLocalStorageName = 'SelectedWatchlistItems';

    describe('WatchlistService.HasValues', () => {
        const localStorageMock = {
            getItem: vi.fn(() => '1,2,3'),
            setItem: vi.fn(),
            removeItem: vi.fn(),
        };

        const notificationServiceMock = {
            warning: vi.fn(),
        };

        const translateServiceMock = {
            instant: vi.fn(),
            getCurrentLang: vi.fn(() => 'de'),
        };

        beforeEach(() => {
            TestBed.configureTestingModule({
                imports: [],
                providers: [
                    {provide: LOCAL_STORAGE, useValue: localStorageMock},
                    {provide: ObNotificationService, useValue: notificationServiceMock},
                    {provide: TranslateService, useValue: translateServiceMock},
                    provideHttpClient(withXhr(), withInterceptorsFromDi()),
                    provideHttpClientTesting(),
                ],
            });

            service = TestBed.inject(WatchlistService);
            httpMock = TestBed.inject(HttpTestingController);
        });

        afterEach(() => {
            vi.clearAllMocks();
        });

        it('should get entries', () => {
            const entryIds = [1, 2, 3];

            service.getEntries(entryIds).subscribe();

            const req = httpMock.expectOne(`/api/watchlist`);
            expect(req.request.method).toBe('POST');
            expect(req.request.body).toMatchObject({entryIds});

            req.flush(['test']);
            httpMock.verify();
        });

        it('should return entries', async () => {
            const watchlist = await firstValueFrom(service.watchlist$);
            expect(watchlist).toMatchObject([1, 2, 3]);

            expect(localStorageMock.getItem).toHaveBeenCalledTimes(1);
            expect(localStorageMock.getItem).toHaveBeenCalledWith(watchlistLocalStorageName);
        });

        it.each([
            [1, true],
            [3, true],
            [4, false],
            [NaN, false],
        ])('should return if id is in watchlist', (id: number, expected: boolean) => {
            let isWatchlistItem;
            service.isWatchlistItem(id).subscribe(value => (isWatchlistItem = value));

            expect(isWatchlistItem).toBe(expected);
        });

        it.each([
            [[1], '1'],
            [[1, 2, 5], '1,2,5'],
            [[9999, 1234567890], '9999,1234567890'],
        ])('should add to watchlist', (idsToAdd: number[], expected: string) => {
            localStorageMock.getItem.mockReturnValue('');

            let emitted: number[] | undefined;
            service.watchlist$
                .pipe(skip(1)) // Skip the watchlist emitted by constructor()
                .subscribe(watchlist => {
                    emitted = watchlist;
                });

            service.add(...idsToAdd);

            expect(emitted).toBeDefined();
            idsToAdd.forEach(id => expect(emitted).toContain(id));
            expect(localStorageMock.setItem).toHaveBeenCalledTimes(1);
            expect(localStorageMock.setItem).toHaveBeenCalledWith(watchlistLocalStorageName, expected);
        });

        it.each([
            [[2], '1,2,3'],
            [[3, 4, 4], '1,2,3,4'],
        ])('should add only ids not yet in the watchlist', (idsToAdd: number[], expected: string) => {
            localStorageMock.getItem.mockReturnValue('1,2,3');

            service.add(...idsToAdd);

            expect(localStorageMock.setItem).toHaveBeenCalledWith(watchlistLocalStorageName, expected);
        });

        it.each([
            [[1], '2,3'],
            [[1, 2, 2, 5], '3'],
            [[9999, 1234567890], '1,2,3,1'],
            [[1, 2, 3], ''],
        ])('should remove from watchlist', (idsToRemove: number[], expected: string) => {
            localStorageMock.getItem.mockReturnValue('1,2,3,1, non');

            let emitted: number[] | undefined;
            service.watchlist$
                .pipe(skip(1)) // Skip the watchlist emitted by constructor()
                .subscribe(watchlist => {
                    emitted = watchlist;
                });

            service.remove(...idsToRemove);

            expect(emitted).toBeDefined();
            idsToRemove.forEach(id => expect(emitted).not.toContain(id));
            expect(localStorageMock.setItem).toHaveBeenCalledTimes(1);
            expect(localStorageMock.setItem).toHaveBeenCalledWith(watchlistLocalStorageName, expected);
            expect(localStorageMock.removeItem).toHaveBeenCalledTimes(1);
            expect(localStorageMock.removeItem).toHaveBeenCalledWith(selectedWatchlistItemsLocalStorageName);
        });

        it('should remove all items from watchlist', () => {
            let emitted: number[] | undefined;
            service.watchlist$
                .pipe(skip(1)) // Skip the watchlist emitted by constructor()
                .subscribe(watchlist => {
                    emitted = watchlist;
                });

            service.removeAll();

            expect(emitted).toEqual([]);
            expect(localStorageMock.removeItem).toHaveBeenCalledTimes(1);
            expect(localStorageMock.removeItem).toHaveBeenCalledWith(selectedWatchlistItemsLocalStorageName);
        });

        it('should save selected items to localStorage on updateSelectedItems', () => {
            const ids = [8523, 2386, 8249];
            const idsAsString = ids.join(',');

            service.updateSelectedItems(ids);

            expect(localStorageMock.setItem).toHaveBeenCalledWith(selectedWatchlistItemsLocalStorageName, idsAsString);
            expect(localStorageMock.setItem).toHaveBeenCalledTimes(1);
        });

        it('should return ids on readSelectedItems', () => {
            const ids = [8523, 2386, 8249];
            const idsAsString = ids.join(',');

            localStorageMock.getItem.mockReturnValue(idsAsString);

            const receivedIds = service.readSelectedItems();

            expect(localStorageMock.getItem).toHaveBeenCalledWith(selectedWatchlistItemsLocalStorageName);
            expect(receivedIds).toEqual(ids);
        });

        it('should return integer ids when entering decimal ids on readSelectedItems', () => {
            const decimalIds = [8523.789, 2386.123, 8249.456];
            const integerIds = [8523, 2386, 8249];
            const decimalIdsAsString = decimalIds.join(',');

            localStorageMock.getItem.mockReturnValue(decimalIdsAsString);

            const receivedIds = service.readSelectedItems();

            expect(localStorageMock.getItem).toHaveBeenCalledWith(selectedWatchlistItemsLocalStorageName);
            expect(receivedIds).toEqual(integerIds);
        });

        it('should return empty array when entering string instead of ids on readSelectedItems', () => {
            const ids = 'HALLO';
            const expected: number[] = [];

            localStorageMock.getItem.mockReturnValue(ids);

            const receivedIds = service.readSelectedItems();

            expect(localStorageMock.getItem).toHaveBeenCalledWith(selectedWatchlistItemsLocalStorageName);
            expect(receivedIds).toEqual(expected);
        });

        it('should return empty array when entering undefined instead of ids on readSelectedItems', () => {
            const ids = undefined;
            const expected: number[] = [];

            localStorageMock.getItem.mockReturnValue(ids!);

            const receivedIds = service.readSelectedItems();

            expect(localStorageMock.getItem).toHaveBeenCalledWith(selectedWatchlistItemsLocalStorageName);
            expect(receivedIds).toEqual(expected);
        });
    });

    describe('WatchlistService.HasNoValues', () => {
        const localStorageMock = {
            getItem: vi.fn(() => undefined as string | undefined),
            setItem: vi.fn(),
        };

        const notificationServiceMock = {
            warning: vi.fn(),
        };

        const translateServiceMock = {
            instant: vi.fn(),
            getCurrentLang: vi.fn(() => 'de'),
        };

        beforeEach(() => {
            TestBed.configureTestingModule({
                imports: [],
                providers: [
                    {provide: LOCAL_STORAGE, useValue: localStorageMock},
                    {provide: ObNotificationService, useValue: notificationServiceMock},
                    {provide: TranslateService, useValue: translateServiceMock},
                    provideHttpClient(withXhr(), withInterceptorsFromDi()),
                    provideHttpClientTesting(),
                ],
            });

            service = TestBed.inject(WatchlistService);
        });

        afterEach(() => {
            vi.clearAllMocks();
        });

        it('should return empty array on missing watchlist', async () => {
            const watchlist = await firstValueFrom(service.watchlist$);
            expect(watchlist).toMatchObject([]);

            expect(localStorageMock.getItem).toHaveBeenCalledTimes(1);
            expect(localStorageMock.getItem).toHaveBeenCalledWith(watchlistLocalStorageName);
        });
    });

    describe('WatchlistService.Export', () => {
        const localStorageMock = {
            getItem: vi.fn(),
            setItem: vi.fn(),
        };

        const notificationServiceMock = {
            warning: vi.fn(),
        };

        const translateServiceMock = {
            instant: vi.fn(),
            getCurrentLang: vi.fn(() => 'de'),
        };

        beforeEach(() => {
            TestBed.configureTestingModule({
                imports: [],
                providers: [
                    {provide: LOCAL_STORAGE, useValue: localStorageMock},
                    {provide: ObNotificationService, useValue: notificationServiceMock},
                    {provide: TranslateService, useValue: translateServiceMock},
                    provideHttpClient(withXhr(), withInterceptorsFromDi()),
                    provideHttpClientTesting(),
                ],
            });

            service = TestBed.inject(WatchlistService);
            httpMock = TestBed.inject(HttpTestingController);
        });

        afterEach(() => {
            httpMock.verify();
            vi.clearAllMocks();
            vi.restoreAllMocks();
        });

        it('should request pdf export', async () => {
            const result = firstValueFrom(service.createExportPdf([1, 2, 3]));

            const req = httpMock.expectOne({method: 'POST', url: '/api/watchlist/export:pdf'});
            expect(req.request.body).toEqual({entryIds: [1, 2, 3]});

            req.flush(new Blob());

            await result;
        });

        it('should request xlsx export', async () => {
            const result = firstValueFrom(service.createExportXlsx([1, 2, 3]));

            const req = httpMock.expectOne({method: 'POST', url: '/api/watchlist/export:xlsx'});
            expect(req.request.body).toEqual({entryIds: [1, 2, 3]});

            req.flush(new Blob());

            await result;
        });

        it('should export entry ids to txt', async () => {
            const download = spyOnDownload();
            translateServiceMock.instant.mockReturnValue('Eintrags-IDs_20260702.txt');

            service.createExportTxt([1, 2, 3]);

            expect(translateServiceMock.instant).toHaveBeenCalledTimes(1);
            expect(translateServiceMock.instant).toHaveBeenCalledWith(
                'watchList.exportEntryIdsTxtFilename',
                expect.objectContaining({date: expect.stringMatching(/^\d{8}$/)})
            );
            expect(download.count()).toBe(1);
            expect(download.fileName()).toBe('Eintrags-IDs_20260702.txt');
            expect(await download.content()).toBe('1,2,3');
        });
    });

    describe('WatchlistService.DisplayUpdateInfoWarning', () => {
        const localStorageMock = {
            getItem: vi.fn(() => '1,2,3'),
        };

        const notificationServiceMock = {
            warning: vi.fn(),
        };

        const translateServiceMock = {
            instant: vi.fn(),
            getCurrentLang: vi.fn(() => 'de'),
        };

        beforeEach(() => {
            TestBed.configureTestingModule({
                imports: [],
                providers: [
                    {provide: LOCAL_STORAGE, useValue: localStorageMock},
                    {provide: ObNotificationService, useValue: notificationServiceMock},
                    {provide: TranslateService, useValue: translateServiceMock},
                    provideHttpClient(withXhr(), withInterceptorsFromDi()),
                    provideHttpClientTesting(),
                ],
            });

            service = TestBed.inject(WatchlistService);
            httpMock = TestBed.inject(HttpTestingController);
        });

        afterEach(() => {
            vi.clearAllMocks();
        });

        it('should show warning for locked entries', () => {
            const infos: EntryMultipleUpdateInfo[] = [
                {
                    lockedEntryId: 7,
                    lockedBy: 'test_user',
                },
                {
                    lockedEntryId: 42,
                    lockedBy: 'test_user',
                },
            ];
            const lockedEntriesMessage = 'test-locked-entries-message';
            translateServiceMock.instant.mockReturnValue(lockedEntriesMessage);

            service.displayUpdateInfoWarning(infos, 'some-key');

            expect(notificationServiceMock.warning).toHaveBeenCalledTimes(1);
            expect(notificationServiceMock.warning).toHaveBeenCalledWith({
                message: `${lockedEntriesMessage}\n\n7: test_user;\n42: test_user;`,
                timeout: 15000,
            });
        });

        it('should show warning for not-soft-deleted entries', () => {
            const infos: EntryMultipleUpdateInfo[] = [
                {
                    notSoftDeletedEntryId: 12,
                },
            ];
            const notSoftDeletedEntriesMessage = 'test-not-soft-deleted-entries-message';
            translateServiceMock.instant.mockReturnValue(notSoftDeletedEntriesMessage);

            service.displayUpdateInfoWarning(infos, 'some-key', 'some-other-key');

            expect(notificationServiceMock.warning).toHaveBeenCalledTimes(1);
            expect(notificationServiceMock.warning).toHaveBeenCalledWith({
                message: `${notSoftDeletedEntriesMessage}\n\n12;`,
                timeout: 15000,
            });
        });

        it('should show warning for locked entries and not-soft-deleted entries', () => {
            const infos: EntryMultipleUpdateInfo[] = [
                {
                    lockedEntryId: 42,
                    lockedBy: 'test-user',
                },
                {
                    notSoftDeletedEntryId: 12,
                },
            ];
            translateServiceMock.instant.mockReturnValue('some-text');

            service.displayUpdateInfoWarning(infos, 'some-key', 'some-other-key');

            expect(notificationServiceMock.warning).toHaveBeenCalledTimes(2);
        });

        it('should not show warning when not-soft-deleted-message is missing', () => {
            const infos: EntryMultipleUpdateInfo[] = [
                {
                    notSoftDeletedEntryId: 12,
                },
            ];
            const notSoftDeletedEntriesMessage = 'test-not-soft-deleted-entries-message';
            translateServiceMock.instant.mockReturnValue(notSoftDeletedEntriesMessage);

            service.displayUpdateInfoWarning(infos, 'some-key');

            expect(notificationServiceMock.warning).not.toHaveBeenCalled();
        });
    });
});

// ES module exports cannot be spied on in Vitest, so the download is captured where it reaches the DOM.
function spyOnDownload() {
    const createObjectURL = vi.spyOn(URL, 'createObjectURL');
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
    return {
        count: () => click.mock.calls.length,
        fileName: () => (click.mock.contexts[0] as HTMLAnchorElement).download,
        content: () => (createObjectURL.mock.calls[0][0] as Blob).text(),
    };
}
