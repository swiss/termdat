import {ChangeDetectionStrategy, Component, inject} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {TranslatePipe} from '@ngx-translate/core';
import {combineLatest, EMPTY, merge, Subject} from 'rxjs';
import {catchError, filter, map, switchMap} from 'rxjs/operators';
import {AuthService} from '../../auth/auth.service';
import {ConfigsService} from '../../config.service';
import {SourceTemplatesService} from '../../entry/entry-form/source-templates/source-templates.service';
import {EntryTemplateListComponent} from './entry-template-list/entry-template-list.component';
import {SourceTemplateListComponent} from './source-template-list/source-template-list.component';

@Component({
    selector: 'td-profile',
    templateUrl: './profile.component.html',
    styleUrls: ['./profile.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [SourceTemplateListComponent, EntryTemplateListComponent, TranslatePipe],
})
export class ProfileComponent {
    private readonly authService = inject(AuthService);
    private readonly sourceTemplatesService = inject(SourceTemplatesService);
    private readonly configService = inject(ConfigsService);

    private readonly sourceTemplateReload$ = new Subject<void>();
    private readonly canManageTemplates$ = combineLatest([this.authService.isAdmin$, this.authService.isSuperUser$, this.authService.isWriter$]).pipe(
        map(([isAdmin, isSuperUser, isWriter]) => isAdmin || isSuperUser || isWriter)
    );

    readonly myAccountHref = this.configService.frontendConfig.myAccount;
    readonly userInfo = toSignal(this.authService.userInfo$.pipe(map(data => ({...data, roles: this.filterRoles(data.roles)}))));
    readonly canManageTemplates = toSignal(this.canManageTemplates$, {initialValue: false});
    readonly sourceTemplates = toSignal(
        merge(this.canManageTemplates$.pipe(filter(Boolean)), this.sourceTemplateReload$).pipe(
            switchMap(() => this.sourceTemplatesService.getSourceTemplates().pipe(catchError(() => EMPTY)))
        )
    );

    reloadSourceTemplates() {
        this.sourceTemplateReload$.next();
    }

    private filterRoles(userRoles: string[] | undefined): string[] | undefined {
        const roles = this.configService.frontendConfig.roles;
        return userRoles?.filter(r => r === roles.allow || r === roles.admin || r === roles.superUser || r === roles.writer || r === roles.superReader);
    }
}
