import {ComponentFixture, TestBed} from '@angular/core/testing';
import {MatCheckbox, MatCheckboxModule} from '@angular/material/checkbox';
import {MatIconModule} from '@angular/material/icon';
import {MatTooltipModule} from '@angular/material/tooltip';
import {By} from '@angular/platform-browser';
import {RouterModule} from '@angular/router';
import {TranslatePipe} from '@ngx-translate/core';
import {EntrySummary} from 'api/EntrySummary';
import {Status} from 'api/Status';
import {MockModule, MockPipe} from 'ng-mocks';
import {BehaviorSubject, firstValueFrom} from 'rxjs';
import {AuthService} from '../../auth/auth.service';
import {WatchlistService} from '../../watchlist/watchlist.service';
import {SearchResultCardComponent} from './search-result-card.component';

describe('SearchResultCardComponent', () => {
    let component: SearchResultCardComponent;
    let fixture: ComponentFixture<SearchResultCardComponent>;

    const isWatchlistItemMockSubject = new BehaviorSubject<boolean>(true);

    const watchlistServiceMock = {
        isWatchlistItem: vi.fn(() => isWatchlistItemMockSubject.asObservable()),
        add: vi.fn(),
        remove: vi.fn(),
    };

    const isAuthSubject = new BehaviorSubject(true);
    const authServiceMock = {
        isAuthenticated$: isAuthSubject.asObservable(),
    };

    const searchResultAch: EntrySummary = {
        id: 1,
        status: Status.Validated,
        deleted: false,
        isMainOffice: true,
        canBeAddedToWatchList: true,
        collection: {
            id: 1,
            code: 'COL',
            name: 'Collection',
            isObsolete: false,
        },
        terms: [
            {
                languageId: 1,
                terminus: 'Wert',
                sequence: 1,
            },
            {
                languageId: 2,
                terminus: 'Value',
                sequence: 2,
            },
        ],
    } as EntrySummary;

    const searchResultNotAch: EntrySummary = {
        id: 2,
        status: Status.InProgress,
        deleted: false,
        isMainOffice: false,
        canBeAddedToWatchList: false,
        collection: {
            id: 1,
            code: 'COL',
            name: 'Collection',
            isObsolete: false,
        },
        terms: [
            {
                languageId: 1,
                terminus: 'Wert',
                sequence: 1,
            },
            {
                languageId: 2,
                terminus: 'Value',
                sequence: 2,
            },
        ],
    } as EntrySummary;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [
                RouterModule,
                MockModule(MatIconModule),
                MockModule(MatTooltipModule),
                MockModule(MatCheckboxModule),
                SearchResultCardComponent,
                MockPipe(TranslatePipe),
            ],
            providers: [
                {provide: WatchlistService, useValue: watchlistServiceMock},
                {provide: AuthService, useValue: authServiceMock},
            ],
        }).compileComponents();
    });

    beforeEach(() => {
        fixture = TestBed.createComponent(SearchResultCardComponent);
        component = fixture.componentInstance;
        fixture.componentRef.setInput('result', searchResultAch);
        fixture.detectChanges();
    });

    afterEach(() => {
        vi.clearAllMocks();
        vi.useRealTimers();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('should mark main office ACH correctly', () => {
        expect(component.isMainOffice).toBe(true);
    });

    it('should mark entry as validated', () => {
        expect(component.isValidated).toBe(true);
    });

    it('should enable permission to add to watchlist correctly', () => {
        expect(component.canBeAddedToWatchList).toBe(true);
    });

    it('should mark other office as not ACH', () => {
        fixture.componentRef.setInput('result', searchResultNotAch);
        expect(component.isMainOffice).toBe(false);
    });

    it('should mark entry as non validated', () => {
        fixture.componentRef.setInput('result', searchResultNotAch);
        expect(component.isValidated).toBe(false);
    });

    it('should enable permission to add to watchlist correctly', () => {
        fixture.componentRef.setInput('result', searchResultNotAch);
        expect(component.canBeAddedToWatchList).toBe(false);
    });

    it('should have correct routerLinkActiveOptions', () => {
        expect(component.routerLinkActiveOptions).toEqual({
            queryParams: 'ignored',
            fragment: 'ignored',
            paths: 'subset',
            matrixParams: 'subset',
        });
    });

    it('should stop watching the watchlist state on destroy', () => {
        expect(isWatchlistItemMockSubject.observed).toBe(true);

        fixture.destroy();

        expect(isWatchlistItemMockSubject.observed).toBe(false);
    });

    it('should set authentication status', async () => {
        expect(await firstValueFrom(component.isAuthenticated$)).toBe(true);

        isAuthSubject.next(false);

        expect(await firstValueFrom(component.isAuthenticated$)).toBe(false);
    });

    it('should watch the watchlist state of the current entry', () => {
        isAuthSubject.next(true);
        isWatchlistItemMockSubject.next(true);

        fixture.componentRef.setInput('result', searchResultNotAch);

        expect(watchlistServiceMock.isWatchlistItem).toHaveBeenLastCalledWith(searchResultNotAch.id);
        expect(component.isWatchlistItem()).toBe(true);

        isWatchlistItemMockSubject.next(false);
        expect(component.isWatchlistItem()).toBe(false);
    });

    it('should not query the watchlist when not authenticated', () => {
        watchlistServiceMock.isWatchlistItem.mockClear();
        isWatchlistItemMockSubject.next(true);

        isAuthSubject.next(false);

        expect(watchlistServiceMock.isWatchlistItem).not.toHaveBeenCalled();
        expect(component.isWatchlistItem()).toBe(false);

        isAuthSubject.next(true);
    });

    it('should render the watchlist state emitted by the service', async () => {
        isAuthSubject.next(true);
        isWatchlistItemMockSubject.next(false);
        await fixture.whenStable();

        const checkbox = fixture.debugElement.query(By.css('mat-checkbox')).componentInstance as MatCheckbox;
        expect(checkbox.checked).toBe(false);

        isWatchlistItemMockSubject.next(true);
        await fixture.whenStable();

        expect(checkbox.checked).toBe(true);
    });

    it('should add to watchlist on toggle', () => {
        isWatchlistItemMockSubject.next(false);

        component.toggleWatchlistItem();

        expect(watchlistServiceMock.add).toHaveBeenCalled();
        expect(watchlistServiceMock.remove).not.toHaveBeenCalled();
    });

    it('should remove from watchlist on toggle', () => {
        isWatchlistItemMockSubject.next(true);

        component.toggleWatchlistItem();

        expect(watchlistServiceMock.add).not.toHaveBeenCalled();
        expect(watchlistServiceMock.remove).toHaveBeenCalled();
    });
});
