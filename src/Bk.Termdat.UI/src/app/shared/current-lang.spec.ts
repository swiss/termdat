import {TranslateService} from '@ngx-translate/core';
import {currentLang, DEFAULT_LANGUAGE} from './current-lang';

describe('currentLang', () => {
    it.each([
        {loaded: 'fr', expected: 'fr'},
        {loaded: undefined, expected: DEFAULT_LANGUAGE},
        {loaded: '', expected: DEFAULT_LANGUAGE},
    ])('should return $expected when the current language is $loaded', ({loaded, expected}) => {
        const translateService = {getCurrentLang: () => loaded} as unknown as TranslateService;

        expect(currentLang(translateService)).toBe(expected);
    });
});
