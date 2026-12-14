import {ComponentFixture, TestBed} from '@angular/core/testing';
import {ReactiveFormsModule} from '@angular/forms';
import {MatInputModule} from '@angular/material/input';
import {By} from '@angular/platform-browser';
import {TranslatePipe} from '@ngx-translate/core';
import {MockComponent, MockModule, MockPipe} from 'ng-mocks';
import {ChiplistAutocompleteInputComponent} from '../../shared/chiplist-autocomplete-input/chiplist-autocomplete-input.component';
import {MultiEditChipInputComponent} from './multi-edit-chip-input.component';

describe('MultiEditChipInputComponent', () => {
    let component: MultiEditChipInputComponent;
    let fixture: ComponentFixture<MultiEditChipInputComponent>;

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            providers: [],
            imports: [
                ReactiveFormsModule,
                MockModule(MatInputModule),
                MultiEditChipInputComponent,
                MockComponent(ChiplistAutocompleteInputComponent),
                MockPipe(TranslatePipe, (key: string) => key),
            ],
        }).compileComponents();
    });

    beforeEach(() => {
        fixture = TestBed.createComponent(MultiEditChipInputComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    afterEach(() => {
        vi.clearAllMocks();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('should emit add', () => {
        vi.spyOn(component.addEvent, 'emit');
        component.form.controls.multiSelect.setValue([{value: 'test', displayText: 'test', deleted: false, tag: 'test'}]);

        component.add();

        expect(component.addEvent.emit).toHaveBeenCalledTimes(1);
        expect(component.addEvent.emit).toHaveBeenCalledWith([{code: 'test', id: 'test'}]);
    });

    it('should emit set', () => {
        vi.spyOn(component.setEvent, 'emit');
        component.form.controls.multiSelect.setValue([{value: 'test2', displayText: 'test2', deleted: false, tag: 'test2'}]);

        component.set();

        expect(component.setEvent.emit).toHaveBeenCalledTimes(1);
        expect(component.setEvent.emit).toHaveBeenCalledWith([{code: 'test2', id: 'test2'}]);
    });

    it('should emit remove', () => {
        vi.spyOn(component.removeEvent, 'emit');
        component.form.controls.multiSelect.setValue([{value: 'test3', displayText: 'test3', deleted: false, tag: 'test3'}]);

        component.remove();

        expect(component.removeEvent.emit).toHaveBeenCalledTimes(1);
        expect(component.removeEvent.emit).toHaveBeenCalledWith();
    });

    it('should show the error of the chips', async () => {
        component.form.controls.multiSelect.setErrors({required: true});
        await fixture.whenStable();

        expect(fixture.debugElement.queryAll(By.css('mat-error')).map(error => error.nativeElement.textContent.trim())).toContain('entry.error.required');
    });
});
