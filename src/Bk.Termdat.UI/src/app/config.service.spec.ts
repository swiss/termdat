import {provideHttpClient, withInterceptorsFromDi} from '@angular/common/http';
import {HttpTestingController, provideHttpClientTesting} from '@angular/common/http/testing';
import {TestBed} from '@angular/core/testing';
import {ObHttpApiInterceptorEvents} from '@oblique/oblique';
import {ConfigsService, frontendBanner, FrontendConfig} from './config.service';

describe('ConfigsService', () => {
    let service: ConfigsService;
    let httpMock: HttpTestingController;
    let deactivateSpinnerSpy: ReturnType<typeof vi.fn>;

    beforeEach(() => {
        deactivateSpinnerSpy = vi.fn();
        TestBed.configureTestingModule({
            providers: [
                provideHttpClient(withInterceptorsFromDi()),
                provideHttpClientTesting(),
                {provide: ObHttpApiInterceptorEvents, useValue: {deactivateSpinnerOnNextAPICalls: deactivateSpinnerSpy}},
            ],
        });
        service = TestBed.inject(ConfigsService);
        httpMock = TestBed.inject(HttpTestingController);
    });

    afterEach(() => {
        httpMock.verify();
        frontendBanner.set(undefined);
    });

    it('should load frontend config, deactivate spinner, and update frontendBanner signal', () => {
        const config: FrontendConfig = {
            banner: 'TEST',
            isProduction: false,
            requestAccessLink: 'https://access',
            myAccount: 'https://account',
            appUrl: 'https://termdat',
            roles: {allow: 'allow', admin: 'admin', writer: 'writer', superUser: 'superUser', superReader: 'superReader'},
            defaultOfficeId: 1,
            defaultCollectionId: 2,
            feedbackEmail: 'feedback@termdat.ch',
            analytics: {enabled: false, trackerUrl: '', containerUrl: ''},
        };

        let received: FrontendConfig | undefined;
        service.loadFrontendConfig().subscribe(result => (received = result));

        expect(deactivateSpinnerSpy).toHaveBeenCalledWith(1);
        const req = httpMock.expectOne('/api/configs/frontend');
        expect(req.request.method).toBe('GET');
        req.flush(config);

        expect(received).toEqual(config);
        expect(service.frontendConfig).toEqual(config);
        expect(frontendBanner()).toEqual({text: 'TEST'});
    });

    it('should get the froala key from the froala config endpoint', () => {
        let key: string | undefined;
        service.getFroalaKey().subscribe(result => (key = result));

        const req = httpMock.expectOne('/api/configs/froala');
        expect(req.request.method).toBe('GET');
        req.flush({key: 'froala-key'});

        expect(key).toBe('froala-key');
    });

    it('should request the froala key only once', () => {
        const keys: string[] = [];
        service.getFroalaKey().subscribe(result => keys.push(result));
        httpMock.expectOne('/api/configs/froala').flush({key: 'froala-key'});

        service.getFroalaKey().subscribe(result => keys.push(result));

        httpMock.expectNone('/api/configs/froala');
        expect(keys).toStrictEqual(['froala-key', 'froala-key']);
    });
});
