import {AsyncPipe} from '@angular/common';
import {signal} from '@angular/core';
import {ComponentFixture, TestBed} from '@angular/core/testing';
import {MatButtonModule} from '@angular/material/button';
import {DateAdapter} from '@angular/material/core';
import {MatIconModule} from '@angular/material/icon';
import {MatTooltipModule} from '@angular/material/tooltip';
import {ActivatedRoute, Router, RouterModule} from '@angular/router';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {
    ObButtonDirective,
    ObDocumentMetaService,
    ObExternalLinkDirective,
    ObMasterLayoutComponent,
    ObMasterLayoutConfig,
    ObNotificationService,
    ObOutlineDirective,
} from '@oblique/oblique';
import {LanguageSummary} from 'api/LanguageSummary';
import {MockComponent, MockDirective, MockModule, MockPipe, MockService, ngMocks} from 'ng-mocks';
import {BehaviorSubject, firstValueFrom, Subject} from 'rxjs';
import {AppComponent} from './app.component';
import {AuthService} from './auth/auth.service';
import {Role} from './auth/Role';
import {UserInfo} from './auth/UserInfo';
import {ConfigsService} from './config.service';
import {InformationService} from './information.service';
import {EasterEggService} from './shared/easter-egg-dialog/easter-egg.service';
import {WINDOW} from './shared/injection.tokens';
import {LanguageService} from './shared/language.service';
import {UnsavedChangesService} from './shared/unsaved-changes/unsaved-changes.service';

describe('AppComponent', () => {
    let component: AppComponent;
    let fixture: ComponentFixture<AppComponent>;

    const languageTranslations: LanguageSummary[] = [
        {
            id: 1,
            name: 'Deutsch',
            sortIndex: 1,
        } as LanguageSummary,
        {
            id: 2,
            name: 'Englisch',
            sortIndex: 2,
        } as LanguageSummary,
    ];

    // Like TranslateService.onLangChange, it does not replay a language change made before subscribing.
    const langChangeSubject = new Subject<{lang: string}>();
    const translateServiceMock = {
        getCurrentLang: vi.fn(),
        onLangChange: langChangeSubject.asObservable(),
    };

    const languageServiceMock = {
        init: vi.fn(),
        getLanguageName: vi.fn(),
        getLanguageTranslations: vi.fn(),
        isLangActive: vi.fn(),
        changeLang: vi.fn(),
    };
    const routerMock = {
        navigate: vi.fn(),
    };
    const queryParamsSubject = new BehaviorSubject({});
    const routeMock = {
        queryParams: queryParamsSubject.asObservable(),
    };
    const notificationServiceMock = {
        info: vi.fn(),
    };
    const informationServiceMock = {
        loadApplicationVersion: vi.fn(),
        applicationVersion: signal<string | undefined>(undefined),
    };
    const windowMock = {
        setTimeout: vi.fn().mockImplementation(fn => fn()),
        open: vi.fn(),
    };
    const userInfo$Subject = new BehaviorSubject<UserInfo>({name: 'fancy name'});
    const checkAuthSubject = new BehaviorSubject(true);
    const isAuthenticatedSubject = new BehaviorSubject(false);
    const rolesSubject = new BehaviorSubject<Role[]>([]);
    const isAdminSubject = new BehaviorSubject(false);
    const isSuperUserSubject = new BehaviorSubject(false);
    const authServiceMock = {
        userInfo$: userInfo$Subject.asObservable(),
        checkAuth: () => checkAuthSubject.asObservable(),
        roles$: rolesSubject.asObservable(),
        isAuthenticated$: isAuthenticatedSubject.asObservable(),
        isAdmin$: isAdminSubject.asObservable(),
        isSuperUser$: isSuperUserSubject.asObservable(),
    };

    const unsavedChangesServiceMock = {
        shouldConfirmUnload: vi.fn(),
    };
    const obMasterLayoutConfigMock = {
        layout: {},
        header: {},
        footer: {},
    };

    const configServiceMock = {
        frontendConfig: {
            analytics: {},
        },
    };

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [AppComponent],
            providers: [
                {provide: UnsavedChangesService, useValue: unsavedChangesServiceMock},
                {provide: LanguageService, useValue: languageServiceMock},
                {provide: TranslateService, useValue: translateServiceMock},
                {provide: EasterEggService, useValue: {init: vi.fn()}},
                {provide: AuthService, useValue: authServiceMock},
                {provide: ActivatedRoute, useValue: routeMock},
                {provide: Router, useValue: routerMock},
                {provide: ObNotificationService, useValue: notificationServiceMock},
                {provide: ObMasterLayoutConfig, useValue: obMasterLayoutConfigMock},
                {provide: ObDocumentMetaService, useValue: MockService(ObDocumentMetaService)},
                {provide: DateAdapter<Date>, useValue: MockService(DateAdapter<Date>)},
                {provide: ConfigsService, useValue: configServiceMock},
                {provide: InformationService, useValue: informationServiceMock},
                {provide: WINDOW, useValue: windowMock},
            ],
        })
            // Render only the template of AppComponent: replace its standalone imports with mocks.
            .overrideComponent(AppComponent, {
                set: {
                    imports: [
                        AsyncPipe,
                        MockModule(RouterModule),
                        MockComponent(ObMasterLayoutComponent),
                        MockDirective(ObOutlineDirective),
                        MockDirective(ObButtonDirective),
                        MockDirective(ObExternalLinkDirective),
                        MockModule(MatButtonModule),
                        MockModule(MatIconModule),
                        MockModule(MatTooltipModule),
                        MockPipe(TranslatePipe),
                    ],
                },
            })
            .compileComponents();

        languageServiceMock.getLanguageName.mockImplementation(
            languageId => languageTranslations.find(languageTranslation => languageTranslation.id === languageId)?.name
        );
        languageServiceMock.getLanguageTranslations.mockReturnValue(languageTranslations);

        fixture = TestBed.createComponent(AppComponent);
        component = fixture.componentInstance;

        await fixture.whenStable();
    });

    afterEach(() => {
        vi.clearAllMocks();
        translateServiceMock.getCurrentLang.mockReset();
        document.head.querySelectorAll('script[src]').forEach(script => script.remove());
        delete (windowMock as {_mtm?: object[]})._mtm;
        configServiceMock.frontendConfig.analytics = {};
    });

    it('should create the app', () => {
        expect(component).toBeTruthy();
        expect(languageServiceMock.init).toHaveBeenCalled();
    });

    it('should have userName$ observable', async () => {
        expect(await firstValueFrom(component.userName$)).toBe('fancy name');

        userInfo$Subject.next({name: 'no fancy name'});
        expect(await firstValueFrom(component.userName$)).toBe('no fancy name');
        userInfo$Subject.next({});
        expect(await firstValueFrom(component.userName$)).toBe('');
    });

    it.each([{isAuthenticated: true}, {isAuthenticated: false}])(`should set isAuthenticated`, async ({isAuthenticated}) => {
        isAuthenticatedSubject.next(isAuthenticated);

        component.ngOnInit();
        fixture.detectChanges();

        await fixture.whenStable();

        expect(component.isAuthenticated()).toBe(isAuthenticated);
    });

    it('should navigate to unauthorized when authenticated with no roles', async () => {
        routerMock.navigate.mockClear();

        isAuthenticatedSubject.next(true);
        isAdminSubject.next(true);
        rolesSubject.next([]);
        component.ngOnInit();
        fixture.detectChanges();

        await fixture.whenStable();

        expect(routerMock.navigate).toHaveBeenCalledWith(['/unauthorized']);
    });

    it('should load admin role navigation', async () => {
        component.navigation.set([]);
        isAdminSubject.next(true);
        isAuthenticatedSubject.next(true);
        rolesSubject.next([Role.Admin]);
        component.ngOnInit();
        fixture.detectChanges();

        await fixture.whenStable();

        expect(component.navigation().length).toBe(5);
    });

    it('should load any role navigation', async () => {
        component.navigation.set([]);
        isAdminSubject.next(false);
        isAuthenticatedSubject.next(true);
        rolesSubject.next([Role.Admin]);
        component.ngOnInit();
        fixture.detectChanges();

        await fixture.whenStable();

        expect(component.navigation().length).toBe(1);
    });

    it(`should show logout info when reason=logout`, () => {
        queryParamsSubject.next({reason: 'logout'});
        notificationServiceMock.info.mockReset();
        routerMock.navigate.mockReset();

        component.ngOnInit();

        expect(notificationServiceMock.info).toHaveBeenCalledTimes(1);
        expect(notificationServiceMock.info).toHaveBeenCalledWith({message: 'application.loggedOut', timeout: 7000});
        expect(routerMock.navigate).toHaveBeenCalledTimes(1);
        expect(routerMock.navigate).toHaveBeenCalledWith([], {relativeTo: routeMock, queryParams: {reason: null}, queryParamsHandling: 'merge'});
    });

    it('should change current language', async () => {
        langChangeSubject.next({lang: 'en'});
        await fixture.whenStable();

        expect(component.currentLanguage()).toBe('en');
    });

    it('should link footer and help to the language set before the app started', async () => {
        // Oblique sets the language during app initialization, before AppComponent subscribes to onLangChange.
        translateServiceMock.getCurrentLang.mockReturnValue('fr');
        fixture = TestBed.createComponent(AppComponent);
        component = fixture.componentInstance;
        await fixture.whenStable();

        // ObExternalLinkDirective takes href as an input, so the link is read from the directive.
        const footerLinks = ngMocks.findAll(fixture, 'a.footer-item').map(link => ngMocks.input(link, 'href'));
        component.showHelp();

        expect(footerLinks).toEqual([
            'https://www.admin.ch/fr/conditions-utilisation',
            'https://www.bk.admin.ch/fr/impressum-2',
            'https://www.bk.admin.ch/fr/accessibilite',
            'https://www.bk.admin.ch/fr/termdat-banque-de-donnees-terminologiques-de-ladministration-federale',
        ]);
        expect(windowMock.open).toHaveBeenCalledWith('https://www.bk.admin.ch/fr/termdat-aide', '_blank');
    });

    it('should open help in new tab/window', async () => {
        langChangeSubject.next({lang: 'fr'});
        await fixture.whenStable();

        component.showHelp();

        expect(windowMock.open).toHaveBeenCalledTimes(1);
        expect(windowMock.open).toHaveBeenCalledWith('https://www.bk.admin.ch/fr/termdat-aide', '_blank');
    });

    it('should load application version', () => {
        fixture.detectChanges();

        expect(informationServiceMock.loadApplicationVersion).toHaveBeenCalledTimes(1);
    });

    it('should load the Matomo Tag Manager container without an inline script', () => {
        const containerUrl = 'https://analytics.example.ch/js/container_test.js';
        configServiceMock.frontendConfig.analytics = {enabled: true, containerUrl};

        component.ngOnInit();

        const containerScript = document.head.querySelector<HTMLScriptElement>(`script[src="${containerUrl}"]`);
        expect(containerScript?.async).toBe(true);
        expect(document.head.querySelectorAll('script:not([src])')).toHaveLength(0);
        expect((windowMock as {_mtm?: object[]})._mtm).toEqual([{'mtm.startTime': expect.any(Number), event: 'mtm.Start'}]);
    });
});
