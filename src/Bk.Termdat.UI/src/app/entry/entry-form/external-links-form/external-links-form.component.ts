import {ChangeDetectionStrategy, Component, inject, Injector, Input, OnInit, Signal, signal} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {FormArray, FormBuilder, ReactiveFormsModule, Validators} from '@angular/forms';
import {TranslatePipe} from '@ngx-translate/core';
import {ExternalLinkDetail} from 'api/ExternalLinkDetail';
import {ExternalLinkType} from 'api/ExternalLinkType';
import {merge} from 'rxjs';
import {map} from 'rxjs/operators';
import {ExternalLinkEntryComponent} from './external-link-entry/external-link-entry.component';
import {ExternalLinkMode} from './external-link-entry/ExternalLinkMode';
import {ExternalLinkForm} from './external-link-form';

@Component({
    selector: 'td-external-links-form',
    imports: [ReactiveFormsModule, TranslatePipe, ExternalLinkEntryComponent],
    templateUrl: './external-links-form.component.html',
    changeDetection: ChangeDetectionStrategy.OnPush,
    styleUrl: './external-links-form.component.scss',
})
export class ExternalLinksFormComponent implements OnInit {
    private readonly formBuilder = inject(FormBuilder);
    private readonly injector = inject(Injector);

    EXTERNAL_LINK_MODE = ExternalLinkMode;

    @Input() formArray!: FormArray<ExternalLinkForm>;
    readonly createForm: ExternalLinkForm = this.formBuilder.group({
        id: this.formBuilder.control<number | null | undefined>(null),
        type: this.formBuilder.control<ExternalLinkType | null>(ExternalLinkType.None, [Validators.required]),
        url: this.formBuilder.control<string | null | undefined>(null, [Validators.required]),
    });
    /**
     * No bound control shows the state of the array itself, so the summary follows the events of the array and of the create form.
     * It is set up in ngOnInit, once the parent has bound the array.
     */
    showInvalid: Signal<boolean> = signal(false);

    public _externalLinks: ExternalLinkDetail[] = [];

    @Input() set externalLinks(value: ExternalLinkDetail[]) {
        this._externalLinks = value;
        this.setupForm(value);
    }

    ngOnInit(): void {
        this.setupForm(this._externalLinks);
        this.showInvalid = toSignal(merge(this.formArray.events, this.createForm.events).pipe(map(() => this.isShownInvalid())), {
            initialValue: this.isShownInvalid(),
            injector: this.injector,
        });
    }

    onRemoved(externalLinkIndex: number) {
        this.formArray.removeAt(externalLinkIndex);
        this._externalLinks.splice(externalLinkIndex, 1);
        this.markForm();
    }

    onCreated(externalLinkDetail: ExternalLinkDetail) {
        this._externalLinks.push(externalLinkDetail);
        this.formArray.push(this.buildLinkGroup(externalLinkDetail));
        this.markForm();
    }

    private buildLinkGroup(externalLink: ExternalLinkDetail): ExternalLinkForm {
        return this.formBuilder.group({
            id: this.formBuilder.control(externalLink.id),
            type: this.formBuilder.control(externalLink.type ?? ExternalLinkType.None, [Validators.required]),
            url: this.formBuilder.control(externalLink.url, [Validators.required]),
        });
    }

    private setupForm(externalLinks?: ExternalLinkDetail[]): void {
        if (!externalLinks?.length || !this.formArray) {
            return;
        }

        this.formArray.clear();
        externalLinks.forEach(link => this.formArray.push(this.buildLinkGroup(link)));
    }

    private isShownInvalid(): boolean {
        return (this.formArray.touched && this.formArray.invalid) || (this.createForm.touched && this.createForm.invalid);
    }

    private markForm(): void {
        this.formArray.markAsDirty();
        this.formArray.markAsTouched();
    }
}
