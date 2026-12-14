import {ComponentFixture, TestBed} from '@angular/core/testing';
import {FormArray, FormBuilder, ReactiveFormsModule, Validators} from '@angular/forms';
import {By} from '@angular/platform-browser';
import {provideTranslateService} from '@ngx-translate/core';
import {ExternalLinkDetail} from 'api/ExternalLinkDetail';
import {ExternalLinkType} from 'api/ExternalLinkType';
import {MockComponent} from 'ng-mocks';
import {ExternalLinkEntryComponent} from './external-link-entry/external-link-entry.component';
import {ExternalLinkMode} from './external-link-entry/ExternalLinkMode';
import {ExternalLinksFormComponent} from './external-links-form.component';

describe('ExternalLinksFormComponent', () => {
    let component: ExternalLinksFormComponent;
    let fixture: ComponentFixture<ExternalLinksFormComponent>;

    let formArray: FormArray;
    let formBuilder: FormBuilder;
    let externalLinks: ExternalLinkDetail[];

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [ExternalLinksFormComponent, ReactiveFormsModule, MockComponent(ExternalLinkEntryComponent)],
            providers: [provideTranslateService()],
        }).compileComponents();

        formBuilder = TestBed.inject(FormBuilder);
        formArray = formBuilder.array([]);
        externalLinks = [
            {
                id: 1,
                url: 'https://example.com',
                type: ExternalLinkType.Fedlex,
            },
        ];

        fixture = TestBed.createComponent(ExternalLinksFormComponent);
        component = fixture.componentInstance;
        fixture.componentRef.setInput('formArray', formArray);

        fixture.detectChanges();
        await fixture.whenStable();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('should setup correctly', () => {
        expect(component.createForm).toBeDefined();
        expect(component.createForm.pristine).toEqual(true);
        expect(component.createForm.touched).toEqual(false);

        expect(component.formArray.length).toEqual(0);
        expect(component.formArray.pristine).toEqual(true);
        expect(component.formArray.touched).toEqual(false);
    });

    describe('empty external links', () => {
        it('should add external link when externalLinkCreated is emitted', () => {
            const externalLinkEntryCreate = fixture.debugElement.query(By.directive(ExternalLinkEntryComponent));
            const externalLinkEntryCreateComponent = externalLinkEntryCreate.componentInstance as ExternalLinkEntryComponent;
            expect(externalLinkEntryCreateComponent.mode).toEqual(ExternalLinkMode.Create);
            expect(externalLinkEntryCreateComponent.form).toEqual(component.createForm);

            externalLinkEntryCreate.triggerEventHandler('externalLinkCreated', externalLinks[0]);

            expect(component._externalLinks).toEqual([externalLinks[0]]);
            expect(component.formArray.length).toEqual(1);
            expect(component.formArray.dirty).toEqual(true);
            expect(component.formArray.touched).toEqual(true);
        });
    });

    describe('provided external links', () => {
        beforeEach(async () => {
            fixture.componentRef.setInput('externalLinks', externalLinks);

            fixture.detectChanges();
            await fixture.whenStable();
        });

        it('should setup correctly with external links', () => {
            expect(component.createForm).toBeDefined();
            expect(component.createForm.pristine).toEqual(true);
            expect(component.createForm.touched).toEqual(false);

            expect(component.formArray.length).toEqual(1);
            expect(component.formArray.pristine).toEqual(true);
            expect(component.formArray.touched).toEqual(false);
        });
    });

    it('should mark the summary invalid when code touches an invalid array', async () => {
        const summary = fixture.debugElement.query(By.css('summary')).nativeElement as HTMLElement;
        formArray.push(formBuilder.group({url: formBuilder.control<string | null>(null, Validators.required)}));
        await fixture.whenStable();
        expect(summary.classList).not.toContain('invalid');

        formArray.markAllAsTouched();
        await fixture.whenStable();
        expect(summary.classList).toContain('invalid');
    });
});
