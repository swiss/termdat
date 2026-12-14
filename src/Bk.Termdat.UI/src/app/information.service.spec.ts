import {provideHttpClient, withInterceptorsFromDi, withXhr} from '@angular/common/http';
import {HttpTestingController, provideHttpClientTesting} from '@angular/common/http/testing';
import {TestBed} from '@angular/core/testing';
import {ObHttpApiInterceptorEvents} from '@oblique/oblique';
import {InformationService} from './information.service';

describe('InformationService', () => {
    let service: InformationService;
    let httpMock: HttpTestingController;

    const httpApiInterceptorEventsMock = {
        deactivateSpinnerOnNextAPICalls: vi.fn(),
    };

    beforeEach(() => {
        TestBed.configureTestingModule({
            providers: [
                {provide: ObHttpApiInterceptorEvents, useValue: httpApiInterceptorEventsMock},
                provideHttpClient(withXhr(), withInterceptorsFromDi()),
                provideHttpClientTesting(),
            ],
        });
        service = TestBed.inject(InformationService);
        httpMock = TestBed.inject(HttpTestingController);
    });

    afterEach(() => {
        httpMock.verify();
        vi.clearAllMocks();
    });

    it('should load the application version once without a spinner', () => {
        expect(service.applicationVersion()).toBeUndefined();

        httpMock.expectOne('/api/system-information/version').flush({applicationVersion: '1.2.3'});

        expect(service.applicationVersion()).toEqual('1.2.3');
        expect(service.applicationVersion()).toEqual('1.2.3');
        expect(httpApiInterceptorEventsMock.deactivateSpinnerOnNextAPICalls).toHaveBeenCalledExactlyOnceWith(1);
    });

    it('should have no version when it cannot be loaded', () => {
        httpMock.expectOne('/api/system-information/version').flush(null, {status: 500, statusText: 'Server Error'});

        expect(service.applicationVersion()).toBeUndefined();
    });
});
