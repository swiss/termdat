import {readdirSync, readFileSync} from 'node:fs';
import {join} from 'node:path';

describe('Translation keys', () => {
    const appDirectory = join('src', 'app');
    const i18nDirectory = join('src', 'assets', 'i18n');
    const appFiles = readdirSync(appDirectory, {recursive: true, encoding: 'utf8'});
    const templateKeys = [
        ...new Set(
            appFiles
                .filter(file => file.endsWith('.html'))
                // A literal right after another pipe's colon is that pipe's argument, e.g. the key prefix of controlErrorKey.
                .flatMap(file =>
                    [...readFileSync(join(appDirectory, file), 'utf8').matchAll(/(?<!\|\s*\w+\s*:\s*)'([\w.-]+)'\s*\|\s*translate\b/g)].map(match => match[1])
                )
        ),
    ];
    // The router shows these as the browser tab title.
    const routeTitleKeys = [
        ...new Set(
            appFiles
                .filter(file => file.endsWith('.routes.ts'))
                .flatMap(file => [...readFileSync(join(appDirectory, file), 'utf8').matchAll(/\btitle:\s*'([\w.-]+)'/g)].map(match => match[1]))
        ),
    ];
    // The oblique-*.json files only complete Oblique's own translations.
    const translationFiles = readdirSync(i18nDirectory).filter(file => file.endsWith('.json') && !file.startsWith('oblique-'));
    const readTranslations = (file: string) => JSON.parse(readFileSync(join(i18nDirectory, file), 'utf8')) as Record<string, string>;

    it('should find the keys the templates and route titles translate', () => {
        expect(templateKeys).toContain('common.clear');
        expect(routeTitleKeys).toContain('navigation.administration.collections');
        expect(translationFiles).toContain('de.json');
    });

    it.each(translationFiles)('should translate every key of the templates in %s', file => {
        const translations = readTranslations(file);

        expect(templateKeys.filter(key => !(key in translations))).toEqual([]);
    });

    it.each(translationFiles)('should translate every route title in %s', file => {
        const translations = readTranslations(file);

        expect(routeTitleKeys.filter(key => !(key in translations))).toEqual([]);
    });
});
