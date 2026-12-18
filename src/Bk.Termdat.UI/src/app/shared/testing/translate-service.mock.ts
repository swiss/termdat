import {signal} from '@angular/core';
import {TranslateService} from '@ngx-translate/core';
import {of, Subject} from 'rxjs';

export interface TranslateServiceMock {
    onLangChange: Subject<{lang: string}>;
    getCurrentLang: ReturnType<typeof vi.fn<() => string>>;
    get: ReturnType<typeof vi.fn>;
    stream: ReturnType<typeof vi.fn>;
    instant: ReturnType<typeof vi.fn<(key: string) => string>>;
    translate: ReturnType<typeof vi.fn>;
    asService: () => TranslateService;
}

export function createTranslateServiceMock(initialLang = 'de'): TranslateServiceMock {
    const onLangChange = new Subject<{lang: string}>();
    const mock: TranslateServiceMock = {
        onLangChange,
        getCurrentLang: vi.fn<() => string>(() => initialLang),
        get: vi.fn((key: string | string[]) => of(key)),
        stream: vi.fn((key: string | string[]) => of(key)),
        instant: vi.fn<(key: string) => string>(key => key),
        translate: vi.fn((key: string) => signal(key)),
        asService: () => mock as unknown as TranslateService,
    };
    return mock;
}
