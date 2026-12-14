import {ChangeDetectionStrategy, Component, EventEmitter, inject, Input, Output} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {FormsModule, ReactiveFormsModule} from '@angular/forms';
import {MatOption} from '@angular/material/autocomplete';
import {MatIconButton} from '@angular/material/button';
import {MatError, MatFormField} from '@angular/material/form-field';
import {MatIcon} from '@angular/material/icon';
import {MatInput, MatLabel} from '@angular/material/input';
import {MatSelect} from '@angular/material/select';
import {MatTooltip} from '@angular/material/tooltip';
import {ActivatedRoute} from '@angular/router';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObButtonDirective, ObExternalLinkModule} from '@oblique/oblique';
import {ExternalLinkDetail} from 'api/ExternalLinkDetail';
import {ExternalLinkType} from 'api/ExternalLinkType';
import {EMPTY, merge, of} from 'rxjs';
import {catchError, switchMap} from 'rxjs/operators';
import {ErrorService} from '../../../../shared/error.service';
import {EntryService} from '../../../entry.service';
import {ExternalLinkForm} from '../external-link-form';
import {ExternalLinkMode} from './ExternalLinkMode';

@Component({
    selector: 'td-external-link-entry',
    imports: [
        FormsModule,
        MatError,
        MatFormField,
        MatIcon,
        MatIconButton,
        MatInput,
        MatLabel,
        MatOption,
        MatSelect,
        MatTooltip,
        ObButtonDirective,
        ObExternalLinkModule,
        ReactiveFormsModule,
        TranslatePipe,
    ],
    templateUrl: './external-link-entry.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    styleUrl: './external-link-entry.component.scss',
})
export class ExternalLinkEntryComponent {
    readonly activatedRoute = inject(ActivatedRoute);
    readonly errorService = inject(ErrorService);
    private readonly translateService = inject(TranslateService);
    private readonly entryService = inject(EntryService);

    readonly externalLinkTypes = toSignal(
        merge(of(true), this.translateService.onLangChange).pipe(switchMap(() => this.entryService.getExternalLinkTypes().pipe(catchError(() => EMPTY)))),
        {initialValue: []}
    );
    EXTERNAL_LINK_MODE = ExternalLinkMode;

    @Input() mode: ExternalLinkMode = ExternalLinkMode.Create;
    @Input() form!: ExternalLinkForm;
    @Input() externalLink?: ExternalLinkDetail;

    @Output() readonly externalLinkRemoved = new EventEmitter<void>();
    @Output() readonly externalLinkCreated = new EventEmitter<ExternalLinkDetail>();

    remove(): void {
        this.externalLinkRemoved.emit();
    }

    create(): void {
        this.form.markAllAsTouched();

        const value = {
            ...this.form.value,
        } as ExternalLinkDetail;

        this.externalLinkCreated.emit(value);

        this.form.reset({type: ExternalLinkType.None, url: null}, {emitEvent: false});
    }
}
