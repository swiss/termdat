import {ChangeDetectionStrategy, Component, computed, inject, input} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {RouterLink} from '@angular/router';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {EntryReferenceDetail} from 'api/EntryReferenceDetail';
import {EntryReferenceSummary} from 'api/EntryReferenceSummary';
import {map} from 'rxjs/operators';
import {currentLang} from '../../../shared/current-lang';
import {LanguageService} from '../../../shared/language.service';

@Component({
    selector: 'td-referenced-by-list',
    templateUrl: './referenced-by-list.component.html',
    styleUrls: ['./referenced-by-list.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink, TranslatePipe],
})
export class ReferencedByListComponent {
    private readonly translateService = inject(TranslateService);
    private readonly languageService = inject(LanguageService);

    readonly references = input<EntryReferenceDetail[] | null | undefined>([]);

    private readonly lang = toSignal(this.translateService.onLangChange.pipe(map(() => currentLang(this.translateService))), {
        initialValue: currentLang(this.translateService),
        // Each change counts, also to the fallback language: the first loaded language usually equals it, and only then are its translations available.
        equal: () => false,
    });

    readonly displayReferences = computed(() => {
        // The texts and their order follow the current language.
        this.lang();
        return this.createDisplayReferences(this.references());
    });

    private createDisplayReferences(references: EntryReferenceDetail[] | null | undefined): EntryReferenceSummary[] {
        if (!references?.length) {
            return [];
        }

        const currentLangId = this.languageService.getCurrentLanguageId();

        const referenceMap: {[key: number]: EntryReferenceSummary} = {};
        references.forEach(reference => {
            const languageHit = reference.languages.find(lang => lang.languageId === currentLangId);

            if (languageHit) {
                referenceMap[reference.entryId] = {
                    type: reference.type,
                    entryId: reference.entryId,
                    text: languageHit.text,
                } as EntryReferenceSummary;
            }
        });

        const mappedReferences = Object.values(referenceMap);

        mappedReferences.sort((a, b) => {
            return a.text.localeCompare(b.text, currentLang(this.translateService), {sensitivity: 'accent'});
        });

        return mappedReferences;
    }
}
