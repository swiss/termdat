import {CdkScrollable} from '@angular/cdk/scrolling';
import {ChangeDetectionStrategy, Component, computed, inject} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {MatIconButton} from '@angular/material/button';
import {MAT_DIALOG_DATA, MatDialogClose, MatDialogContent, MatDialogRef, MatDialogTitle} from '@angular/material/dialog';
import {MatIcon} from '@angular/material/icon';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {PictureDetail} from 'api/PictureDetail';
import {map} from 'rxjs/operators';
import {currentLang} from '../../../shared/current-lang';

@Component({
    selector: 'td-picture-dialog',
    templateUrl: './picture-dialog.component.html',
    styleUrls: ['./picture-dialog.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [MatDialogTitle, MatIconButton, MatDialogClose, MatIcon, CdkScrollable, MatDialogContent, TranslatePipe],
})
export class PictureDialogComponent {
    protected readonly dialogRef = inject<MatDialogRef<void>>(MatDialogRef);
    readonly data = inject<PictureDetail>(MAT_DIALOG_DATA);
    private readonly translateService = inject(TranslateService);

    private readonly lang = toSignal(this.translateService.onLangChange.pipe(map(() => currentLang(this.translateService))), {
        initialValue: currentLang(this.translateService),
    });

    readonly translatedPictureAltText = computed(() => {
        const lang = this.lang();
        const descriptionKey = `description${lang[0].toLocaleUpperCase()}${lang.slice(1)}`;
        return this.data[descriptionKey as keyof PictureDetail] as string;
    });
}
