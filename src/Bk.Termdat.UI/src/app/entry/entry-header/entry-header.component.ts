import {Clipboard} from '@angular/cdk/clipboard';
import {DatePipe, NgClass} from '@angular/common';
import {ChangeDetectionStrategy, Component, Inject, Input, OnDestroy, OnInit, signal} from '@angular/core';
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
import {combineLatest, from, of, Subject} from 'rxjs';
import {map, mergeAll, takeUntil} from 'rxjs/operators';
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
    imports: [MatIconButton, ObButtonDirective, MatTooltip, MatIcon, NgClass, PictureMetadataComponent, ReferencedByListComponent, TranslatePipe, DatePipe],
})
export class EntryHeaderComponent implements OnInit, OnDestroy {
    @Input() set entryDetail(entry: EntryDetail | undefined) {
        this.entry.set(entry);
        this.updatedEntryDetail.next();
    }

    readonly entry = signal<EntryDetail | undefined>(undefined);
    readonly translatedPictureAltText = signal<string | undefined>(undefined);
    readonly isValidated = signal<boolean | undefined>(undefined);
    readonly statusName = signal<string | undefined>(undefined);
    readonly reliabilityName = signal<string | undefined>(undefined);
    readonly isMainOffice = signal<boolean | undefined>(undefined);
    readonly emailLink = signal('');

    readonly isAdmin = signal(false);
    readonly canSeeActiveApi = signal(false);

    protected readonly ExternalLinkType = ExternalLinkType;

    private readonly updatedEntryDetail = new Subject<void>();
    private readonly unsubscribe = new Subject<void>();

    constructor(
        private readonly dialog: MatDialog,
        private readonly translateService: TranslateService,
        private readonly notificationService: ObNotificationService,
        private readonly clipboard: Clipboard,
        private readonly authService: AuthService,
        private readonly configService: ConfigsService,
        @Inject(WINDOW) private readonly window: Window
    ) {}

    ngOnInit(): void {
        from([of({}), this.translateService.onLangChange, this.updatedEntryDetail.asObservable()])
            .pipe(mergeAll(), takeUntil(this.unsubscribe))
            .subscribe(() => {
                const entry = this.entry();
                if (!entry) {
                    return;
                }

                if (entry.picture) {
                    const descriptionKey = `description${currentLang(this.translateService)[0].toLocaleUpperCase()}${currentLang(this.translateService).slice(1)}`;
                    this.translatedPictureAltText.set(
                        (entry.picture[descriptionKey as keyof PictureDetail] as string) ?? this.translateService.instant('entry.picture.descriptionNotSet')
                    );
                }

                this.isValidated.set(entry.status === Status.Validated);

                const status = entry.status ?? Status.InProgress;
                this.statusName.set(Status[status]);

                const reliability = entry.reliability ?? Reliability.FirstDraft;
                this.reliabilityName.set(Reliability[reliability]);

                this.isMainOffice.set(entry.isMainOffice);
                this.emailLink.set(this.generateEmailLink());
            });

        this.authService.isAdmin$.subscribe(isAdmin => {
            this.isAdmin.set(isAdmin);
        });

        combineLatest([this.authService.isAdmin$, this.authService.isSuperUser$, this.authService.isWriter$])
            .pipe(
                map(([isAdmin, isSuperUser, isWriter]) => isAdmin || isSuperUser || isWriter),
                takeUntil(this.unsubscribe)
            )
            .subscribe(canSeeActiveApi => {
                this.canSeeActiveApi.set(canSeeActiveApi);
            });
    }

    ngOnDestroy(): void {
        this.updatedEntryDetail.complete();
        this.unsubscribe.next();
        this.unsubscribe.complete();
    }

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

    private generateEmailLink(): string {
        const entry = this.entry();
        if (!entry) {
            return '';
        }

        const entryUrl = encodeURI(`${this.window.location.origin}/entry/${entry.id}`);

        // '%0D' entspricht einer New-Line. \n wird nicht korrekt per encodeURI encodiert, daher hier hart codiert
        const emailBody = `${encodeURI(this.translateService.instant('feedback.body'))}%0D%0D${entryUrl}`;
        const subject = encodeURI(this.translateService.instant('feedback.subject', {entryId: entry.id}));

        return `mailto:${this.configService.frontendConfig.feedbackEmail}?subject=${subject}&body=${emailBody}`;
    }
}
