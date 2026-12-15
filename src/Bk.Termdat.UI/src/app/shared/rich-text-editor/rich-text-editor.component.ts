import 'froala-editor/js/plugins/link.min.js';
import {ChangeDetectionStrategy, Component, computed, inject, input, Signal} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {ControlContainer, FormGroupDirective, ReactiveFormsModule} from '@angular/forms';
import {FroalaEditorModule} from 'angular-froala-wysiwyg';
import {catchError, of} from 'rxjs';
import {ConfigsService} from '../../config.service';

@Component({
    selector: 'td-rich-text-editor',
    imports: [ReactiveFormsModule, FroalaEditorModule],
    viewProviders: [
        {
            provide: ControlContainer,
            useExisting: FormGroupDirective,
        },
    ],
    templateUrl: './rich-text-editor.component.html',
    styleUrl: './rich-text-editor.component.scss',
    changeDetection: ChangeDetectionStrategy.OnPush,
    standalone: true,
})
export class RichTextEditorComponent {
    controlName = input.required<string>();
    heightMin = input<number>(150);

    options = computed(() => ({
        attribution: false,
        key: this.froalaKey(),

        heightMin: this.heightMin(),

        toolbarButtons: {
            moreText: {
                buttons: ['bold', 'italic', 'underline', 'insertLink'],
                buttonsVisible: 4,
            },
            moreMisc: {
                buttons: ['undo', 'redo'],
                align: 'right',
                buttonsVisible: 2,
            },
        },

        pluginsEnabled: ['link'],

        events: {
            // eslint-disable-next-line object-shorthand, @typescript-eslint/no-explicit-any
            'paste.before': function (this: any, e: ClipboardEvent) {
                const text = e.clipboardData?.getData('text/plain');

                if (!text) {
                    e.preventDefault();
                    return false;
                }

                e.preventDefault();

                this.html.insert(text.replace(/\n/g, '<br>'));

                return false;
            },
        },
    }));

    // undefined until loaded; an empty key shows the editor with the Froala license notice
    protected readonly froalaKey: Signal<string | undefined>;

    private readonly configService = inject(ConfigsService);

    constructor() {
        this.froalaKey = toSignal(this.configService.getFroalaKey().pipe(catchError(() => of(''))));
    }
}
