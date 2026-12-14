import {Clipboard} from '@angular/cdk/clipboard';
import {DatePipe} from '@angular/common';
import {ChangeDetectionStrategy, Component, computed, inject, Input, signal} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {MatIconButton} from '@angular/material/button';
import {MatDialog} from '@angular/material/dialog';
import {MatIcon} from '@angular/material/icon';
import {MatTooltip} from '@angular/material/tooltip';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObButtonDirective, ObNotificationService} from '@oblique/oblique';
import {EntryDetail} from 'api/EntryDetail';
import {ExternalLinkType} from 'api/ExternalLinkType';
import {PictureDetail} from 'api/PictureDetail';
import {Reliability} from 'api/Reliability';
import {Status} from 'api/Status';
import {combineLatest} from 'rxjs';
import {map} from 'rxjs/operators';
import {AuthService} from '../../auth/auth.service';
import {ConfigsService} from '../../config.service';
import {currentLang} from '../../shared/current-lang';
import {WINDOW} from '../../shared/injection.tokens';
import {PictureDialogComponent} from './picture-dialog/picture-dialog.component';
import {PictureMetadataComponent} from './picture-metadata/picture-metadata.component';
import {ReferencedByListComponent} from './referenced-by-list/referenced-by-list.component';

@Component({
    selector: 'td-entry-header',
    templateUrl: './entry-header.component.html',
    styleUrls: ['./entry-header.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [MatIconButton, ObButtonDirective, MatTooltip, MatIcon, PictureMetadataComponent, ReferencedByListComponent, TranslatePipe, DatePipe],
})
export class EntryHeaderComponent {
    private readonly dialog = inject(MatDialog);
    private readonly translateService = inject(TranslateService);
    private readonly notificationService = inject(ObNotificationService);
    private readonly clipboard = inject(Clipboard);
    private readonly authService = inject(AuthService);
    private readonly configService = inject(ConfigsService);
    private readonly window = inject(WINDOW);

    @Input() set entryDetail(entry: EntryDetail | undefined) {
        this.entry.set(entry);
    }

    readonly entry = signal<EntryDetail | undefined>(undefined);

    private readonly lang = toSignal(this.translateService.onLangChange.pipe(map(() => currentLang(this.translateService))), {
        initialValue: currentLang(this.translateService),
        // Each change counts, also to the fallback language: the first loaded language usually equals it, and only then are its translations available.
        equal: () => false,
    });

    readonly translatedPictureAltText = computed(() => {
        const picture = this.entry()?.picture;
        if (!picture) {
            return undefined;
        }

        const lang = this.lang();
        const descriptionKey = `description${lang[0].toLocaleUpperCase()}${lang.slice(1)}`;
        return (picture[descriptionKey as keyof PictureDetail] as string) ?? this.translateService.instant('entry.picture.descriptionNotSet');
    });
    readonly isValidated = computed(() => this.entry()?.status === Status.Validated);
    readonly statusName = computed(() => Status[this.entry()?.status ?? Status.InProgress]);
    readonly reliabilityName = computed(() => Reliability[this.entry()?.reliability ?? Reliability.FirstDraft]);
    readonly isMainOffice = computed(() => this.entry()?.isMainOffice);
    readonly emailLink = computed(() => {
        const entry = this.entry();
        if (!entry) {
            return '';
        }
        // Rebuilds the translated subject and body when the language changes.
        this.lang();

        const entryUrl = encodeURI(`${this.window.location.origin}/entry/${entry.id}`);

        // '%0D' entspricht einer New-Line. \n wird nicht korrekt per encodeURI encodiert, daher hier hart codiert
        const emailBody = `${encodeURI(this.translateService.instant('feedback.body'))}%0D%0D${entryUrl}`;
        const subject = encodeURI(this.translateService.instant('feedback.subject', {entryId: entry.id}));

        return `mailto:${this.configService.frontendConfig.feedbackEmail}?subject=${subject}&body=${emailBody}`;
    });

    readonly isAdmin = toSignal(this.authService.isAdmin$, {initialValue: false});
    readonly canSeeActiveApi = toSignal(
        combineLatest([this.authService.isAdmin$, this.authService.isSuperUser$, this.authService.isWriter$]).pipe(
            map(([isAdmin, isSuperUser, isWriter]) => isAdmin || isSuperUser || isWriter)
        ),
        {initialValue: false}
    );

    protected readonly ExternalLinkType = ExternalLinkType;

    openPicture(): void {
        this.dialog.open(PictureDialogComponent, {
            data: this.entry()?.picture,
            disableClose: false,
            minWidth: '36vw',
            width: 'auto',
            maxWidth: '90vw',
        });
    }

    copyAsEntryUri(): void {
        const entry = this.entry();
        if (!entry) {
            return;
        }

        const link = [this.window.location.origin, 'entry', entry.id].join('/');
        if (this.clipboard.copy(link)) {
            this.notificationService.success('common.copySuccess');
        }
    }

    copyToClipboard(value: string): void {
        if (this.clipboard.copy(value)) {
            this.notificationService.success('common.copyToClipboardSuccess');
        }
    }
}
