import {ChangeDetectionStrategy, Component, computed, inject} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {TranslatePipe} from '@ngx-translate/core';
import {ConfigsService} from '../../config.service';
import {AuthService} from '../auth.service';

@Component({
    selector: 'td-unauthorized',
    templateUrl: './unauthorized.component.html',
    styleUrls: ['./unauthorized.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [TranslatePipe],
})
export class UnauthorizedComponent {
    private readonly authService = inject(AuthService);
    private readonly configService = inject(ConfigsService);

    private readonly roles = toSignal(this.authService.roles$);
    readonly showRequestAccessLink = computed(() => this.roles()?.length === 0);
    readonly requestAccessLink = this.configService.frontendConfig.requestAccessLink + encodeURIComponent(this.configService.frontendConfig.appUrl);
}
