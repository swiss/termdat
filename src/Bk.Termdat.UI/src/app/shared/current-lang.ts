import {TranslateService} from '@ngx-translate/core';

// ngx-translate reports no current language until the first one has been loaded.
export const DEFAULT_LANGUAGE = 'de';

export function currentLang(translateService: TranslateService): string {
    return translateService.getCurrentLang() || DEFAULT_LANGUAGE;
}
