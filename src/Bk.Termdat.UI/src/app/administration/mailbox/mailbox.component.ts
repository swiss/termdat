import {Component, ChangeDetectionStrategy} from '@angular/core';
import {FormBuilder, FormControl, FormGroup, ReactiveFormsModule} from '@angular/forms';
import {MatFormField, MatLabel} from '@angular/material/form-field';
import {MatInput} from '@angular/material/input';
import {TranslatePipe} from '@ngx-translate/core';
import {ConfigsService} from '../../config.service';

export type MailboxForm = FormGroup<{
    email: FormControl<string | null>;
}>;

@Component({
    selector: 'td-mailbox',
    templateUrl: './mailbox.component.html',
    styleUrls: ['./mailbox.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [ReactiveFormsModule, MatFormField, MatLabel, MatInput, TranslatePipe],
})
export class MailboxComponent {
    form: MailboxForm;

    constructor(
        private readonly formBuilder: FormBuilder,
        readonly configService: ConfigsService
    ) {
        this.form = this.formBuilder.group({
            email: this.formBuilder.control<string | null>({value: '', disabled: true}),
        });

        this.form.controls.email.setValue(configService.frontendConfig.feedbackEmail);
    }
}
