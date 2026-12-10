import {ChangeDetectionStrategy, Component, Input, Signal} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {PictureDetail} from 'api/PictureDetail';
import {map} from 'rxjs/operators';
import {currentLang} from '../../../shared/current-lang';

@Component({
    selector: 'td-picture-metadata',
    templateUrl: './picture-metadata.component.html',
    styleUrls: ['./picture-metadata.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [TranslatePipe],
})
export class PictureMetadataComponent {
    @Input() picture?: PictureDetail;

    readonly currentLang: Signal<string>;

    constructor(translateService: TranslateService) {
        this.currentLang = toSignal(translateService.onLangChange.pipe(map(() => currentLang(translateService))), {
            initialValue: currentLang(translateService),
        });
    }
}
