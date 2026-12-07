import {Component, ChangeDetectionStrategy} from '@angular/core';
import {ComponentFixture, TestBed} from '@angular/core/testing';
import {ReactiveFormsModule, FormControl, FormGroup} from '@angular/forms';
import {FroalaEditorDirective} from 'angular-froala-wysiwyg';
import {Subject} from 'rxjs';
import {ConfigsService} from '../../config.service';
import {RichTextEditorComponent} from './rich-text-editor.component';

@Component({
    standalone: true,
    imports: [ReactiveFormsModule, RichTextEditorComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `
        <form [formGroup]="form">
            <td-rich-text-editor [controlName]="'text'" />
        </form>
    `,
})
class TestHostComponent {
    form = new FormGroup({
        text: new FormControl(''),
    });
}

describe('RichTextEditorComponent', () => {
    let fixture: ComponentFixture<TestHostComponent>;
    let froalaKey$: Subject<string>;

    const editorOptions = (): Record<string, unknown> | undefined => {
        const editor = fixture.debugElement.query(el => el.injector.get(FroalaEditorDirective, null) !== null);
        return editor?.injector.get(RichTextEditorComponent).options();
    };

    beforeEach(async () => {
        froalaKey$ = new Subject<string>();

        await TestBed.configureTestingModule({
            imports: [TestHostComponent],
            providers: [
                {
                    provide: ConfigsService,
                    useValue: {getFroalaKey: () => froalaKey$},
                },
            ],
        }).compileComponents();

        fixture = TestBed.createComponent(TestHostComponent);
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(fixture.componentInstance).toBeTruthy();
    });

    it('should not render the editor before the froala key is loaded', () => {
        expect(editorOptions()).toBeUndefined();
    });

    it('should render the editor with the loaded froala key', async () => {
        froalaKey$.next('test-key');
        await fixture.whenStable();

        expect(editorOptions()?.key).toBe('test-key');
    });

    it('should render the editor without key if the froala key cannot be loaded', async () => {
        froalaKey$.error(new Error('forbidden'));
        await fixture.whenStable();

        expect(editorOptions()?.key).toBe('');
    });
});
