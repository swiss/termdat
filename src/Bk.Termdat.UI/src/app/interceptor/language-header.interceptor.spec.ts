import {TranslateService} from '@ngx-translate/core';
import {LanguageHeaderInterceptor} from './language-header.interceptor';

describe('LanguageHeaderInterceptor', () => {
    let interceptor: LanguageHeaderInterceptor;

    const translateServiceMock = {
        getCurrentLang: vi.fn(() => 'fr'),
    };

    const headerMock = {
        append: vi.fn(),
        test: '',
    };

    const requestMock = {
        clone: vi.fn(),
        headers: headerMock,
    };

    const nextMock = {
        handle: vi.fn(),
    };

    beforeEach(() => {
        headerMock.test = 'test';
        headerMock.append.mockImplementation(() => headerMock);
        requestMock.clone.mockImplementation(() => requestMock);

        interceptor = new LanguageHeaderInterceptor(translateServiceMock as unknown as TranslateService);
    });

    afterEach(() => {
        vi.clearAllMocks();
    });

    it('should intercept and add the current language', () => {
        // eslint-disable-next-line
        interceptor.intercept(requestMock as any, nextMock);
        expect(requestMock.clone).toHaveBeenCalledTimes(1);
        expect(requestMock.clone).toHaveBeenCalledWith({headers: headerMock});
        expect(nextMock.handle).toHaveBeenCalledTimes(1);
        expect(nextMock.handle).toHaveBeenCalledWith(requestMock);
        expect(headerMock.append).toHaveBeenCalledTimes(1);
        expect(headerMock.append).toHaveBeenCalledWith('Accept-Language', 'fr');
    });

    it('should intercept and add de when no current language is set', () => {
        translateServiceMock.getCurrentLang = vi.fn(() => '');

        // eslint-disable-next-line
        interceptor.intercept(requestMock as any, nextMock);
        expect(requestMock.clone).toHaveBeenCalledTimes(1);
        expect(requestMock.clone).toHaveBeenCalledWith({headers: headerMock});
        expect(nextMock.handle).toHaveBeenCalledTimes(1);
        expect(nextMock.handle).toHaveBeenCalledWith(requestMock);
        expect(headerMock.append).toHaveBeenCalledTimes(1);
        expect(headerMock.append).toHaveBeenCalledWith('Accept-Language', 'de');
    });
});
