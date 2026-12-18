import {HttpErrorResponse} from '@angular/common/http';
import {Router} from '@angular/router';
import {TranslateService} from '@ngx-translate/core';
import {ObNotificationService} from '@oblique/oblique';
import {ErrorService} from './error.service';

describe('ErrorService', () => {
    let service: ErrorService;

    const translateServiceMock = {
        instant: vi.fn(),
    };
    const notificationServiceMock = {
        error: vi.fn(),
        warning: vi.fn(),
    };
    const consoleMock = {
        error: vi.fn(),
    };
    const routerMock = {
        navigate: vi.fn(),
    };

    beforeEach(() => {
        translateServiceMock.instant.mockImplementation(value => value);

        service = new ErrorService(
            translateServiceMock as unknown as TranslateService,
            notificationServiceMock as unknown as ObNotificationService,
            routerMock as unknown as Router,
            consoleMock as unknown as Console
        );
    });

    afterEach(() => {
        vi.resetAllMocks();
    });

    it('can handle http errors', () => {
        const errors = {
            status: 400,
            error: {
                errors: {
                    test1: 'message1',
                    test2: ['message2', 'message3'],
                },
            },
        };

        service.handleHttpError(errors as HttpErrorResponse, 'my-test-key');

        expect(notificationServiceMock.warning).toHaveBeenCalledTimes(3);
        expect(notificationServiceMock.warning).toHaveBeenCalledWith({
            message: 'message1',
            sticky: false,
            timeout: 5000,
        });
        expect(notificationServiceMock.warning).toHaveBeenCalledWith({
            message: 'message2',
            sticky: false,
            timeout: 5000,
        });
        expect(notificationServiceMock.warning).toHaveBeenCalledWith({
            message: 'message3',
            sticky: false,
            timeout: 5000,
        });
        expect(translateServiceMock.instant).not.toHaveBeenCalled();
    });

    it('can handle http errors with unknown structure', () => {
        const errors = {
            status: 400,
            error: {
                test1: 'message1',
                test2: ['message2', 'message3'],
            },
        };

        service.handleHttpError(errors as HttpErrorResponse, 'my-test-key');

        expect(notificationServiceMock.warning).toHaveBeenCalledTimes(1);
        expect(notificationServiceMock.warning).toHaveBeenCalledWith({
            message: 'my-test-key',
            sticky: false,
            timeout: 5000,
        });
        expect(translateServiceMock.instant).toHaveBeenCalledTimes(1);
        expect(translateServiceMock.instant).toHaveBeenCalledWith('my-test-key');
    });

    it('can handle http errors with null', () => {
        const errors = {
            status: 400,
            error: null,
        };

        service.handleHttpError(errors as HttpErrorResponse, 'my-test-key');

        expect(notificationServiceMock.warning).toHaveBeenCalledTimes(1);
        expect(notificationServiceMock.warning).toHaveBeenCalledWith({
            message: 'my-test-key',
            sticky: false,
            timeout: 5000,
        });
        expect(translateServiceMock.instant).toHaveBeenCalledTimes(1);
        expect(translateServiceMock.instant).toHaveBeenCalledWith('my-test-key');
    });

    it('should get control error', () => {
        expect(translateServiceMock.instant).toHaveBeenCalledTimes(0);

        expect(service.getControlError(null, 'test.label', 'test.prefix')).toEqual('');
        expect(translateServiceMock.instant).toHaveBeenCalledTimes(0);

        expect(service.getControlError({error: true, 'another-error': false}, 'test.label', 'test.prefix')).toEqual('test.prefix.error');
        expect(translateServiceMock.instant).toHaveBeenCalledTimes(1);
        expect(translateServiceMock.instant).toHaveBeenLastCalledWith('test.prefix.error', {field: 'test.label'});
    });

    it('redirects to unauthorized for errors with statusCode 403', () => {
        const httpErrorResponse = {
            status: 403,
        } as HttpErrorResponse;

        service.handleHttpError(httpErrorResponse, 'test');

        expect(routerMock.navigate).toHaveBeenCalledWith(['/unauthorized']);
        expect(notificationServiceMock.warning).toHaveBeenCalledTimes(0);
    });
});
