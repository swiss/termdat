import {ComponentFixture, TestBed} from '@angular/core/testing';
import {ReactiveFormsModule} from '@angular/forms';
import {MatOptionModule} from '@angular/material/core';
import {MatFormFieldModule} from '@angular/material/form-field';
import {MatIconModule} from '@angular/material/icon';
import {MatSelectModule} from '@angular/material/select';
import {MatSlideToggleModule} from '@angular/material/slide-toggle';
import {RouterLink} from '@angular/router';
import {TranslatePipe} from '@ngx-translate/core';
import {ObUnsavedChangesDirective} from '@oblique/oblique';
import {MockDirectives, MockModule, MockPipe} from 'ng-mocks';
import {GlossaryFormComponent} from './glossary-form.component';

describe('GlossaryFormComponent', () => {
    let component: GlossaryFormComponent;
    let fixture: ComponentFixture<GlossaryFormComponent>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [
                ReactiveFormsModule,
                MockModule(MatIconModule),
                MockModule(MatFormFieldModule),
                MockModule(MatSlideToggleModule),
                MockModule(MatSelectModule),
                MockModule(MatOptionModule),
                GlossaryFormComponent,
                MockPipe(TranslatePipe),
                MockDirectives(RouterLink, ObUnsavedChangesDirective),
            ],
        }).compileComponents();
    });

    beforeEach(() => {
        fixture = TestBed.createComponent(GlossaryFormComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    afterEach(() => {
        vi.resetAllMocks();
    });

    it('cannot save when invalid', () => {
        vi.spyOn(component.saved, 'emit');

        component.save();

        expect(component.saved.emit).not.toHaveBeenCalled();
    });

    it('should reset form with formatted audit dates when glossary input is set', async () => {
        fixture.componentRef.setInput('glossary', {
            id: 7,
            code: 'GLOS1',
            descriptionDe: 'DE',
            descriptionFr: 'FR',
            descriptionIt: 'IT',
            descriptionRm: 'RM',
            descriptionEn: 'EN',
            description: 'Notes',
            created: new Date('2026-01-15T10:30:00.000Z'),
            createdBy: 'creator@termdat.ch',
            modified: new Date('2026-02-20T14:45:00.000Z'),
            modifiedBy: 'editor@termdat.ch',
        });
        await fixture.whenStable();

        expect(component.form.controls.code.value).toBe('GLOS1');
        expect(component.form.controls.descriptionDe.value).toBe('DE');
        expect(component.form.controls.created.value).toContain('2026');
        expect(component.form.controls.modified.value).toContain('2026');
        expect(component.form.controls.id.disabled).toBe(true);
    });

    it('should emit form value on save when valid', () => {
        const emitSpy = vi.spyOn(component.saved, 'emit');
        component.form.patchValue({
            code: 'GLOS1',
            descriptionDe: 'DE',
            descriptionFr: 'FR',
            descriptionIt: 'IT',
            descriptionRm: 'RM',
            descriptionEn: 'EN',
            description: 'Desc',
        });

        component.save();

        expect(emitSpy).toHaveBeenCalledTimes(1);
        expect(emitSpy).toHaveBeenCalledWith(
            expect.objectContaining({
                code: 'GLOS1',
                descriptionDe: 'DE',
                descriptionEn: 'EN',
            })
        );
    });
});
