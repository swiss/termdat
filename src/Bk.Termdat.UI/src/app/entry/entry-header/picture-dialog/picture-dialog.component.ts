import {CdkScrollable} from '@angular/cdk/scrolling';
import {ChangeDetectionStrategy, Component, Inject, OnDestroy, OnInit, signal} from '@angular/core';
import {MatIconButton} from '@angular/material/button';
import {MAT_DIALOG_DATA, MatDialogClose, MatDialogContent, MatDialogRef, MatDialogTitle} from '@angular/material/dialog';
import {MatIcon} from '@angular/material/icon';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {PictureDetail} from 'api/PictureDetail';
import {from, of, Subject} from 'rxjs';
import {mergeAll, takeUntil} from 'rxjs/operators';
import {currentLang} from '../../../shared/current-lang';

@Component({
    selector: 'td-picture-dialog',
    templateUrl: './picture-dialog.component.html',
    styleUrls: ['./picture-dialog.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [MatDialogTitle, MatIconButton, MatDialogClose, MatIcon, CdkScrollable, MatDialogContent, TranslatePipe],
})
export class PictureDialogComponent implements OnInit, OnDestroy {
    readonly translatedPictureAltText = signal<string | undefined>(undefined);

    private readonly unsubscribe = new Subject<void>();

    constructor(
        protected readonly dialogRef: MatDialogRef<void>,
        @Inject(MAT_DIALOG_DATA) public data: PictureDetail,
        private readonly translateService: TranslateService
    ) {}

    ngOnInit(): void {
        from([of({}), this.translateService.onLangChange])
            .pipe(mergeAll(), takeUntil(this.unsubscribe))
            .subscribe(() => {
                const descriptionKey = `description${currentLang(this.translateService)[0].toLocaleUpperCase()}${currentLang(this.translateService).slice(1)}`;
                this.translatedPictureAltText.set(this.data[descriptionKey as keyof PictureDetail] as string);
            });
    }

    ngOnDestroy(): void {
        this.unsubscribe.next();
        this.unsubscribe.complete();
    }
}
