import {TranslateService} from '@ngx-translate/core';
import {currentLang, defaultLanguage} from './current-lang';

describe('currentLang', () => {
    it.each([
        {loaded: 'fr', expected: 'fr'},
        {loaded: undefined, expected: defaultLanguage},
        {loaded: '', expected: defaultLanguage},
    ])('should return $expected when the current language is $loaded', ({loaded, expected}) => {
        const translateService = {getCurrentLang: () => loaded} as unknown as TranslateService;

        expect(currentLang(translateService)).toBe(expected);
    });
});
