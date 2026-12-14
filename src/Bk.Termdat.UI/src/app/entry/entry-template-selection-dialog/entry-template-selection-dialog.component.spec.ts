import {ComponentFixture, TestBed} from '@angular/core/testing';
import {ReactiveFormsModule} from '@angular/forms';
import {MatButtonModule} from '@angular/material/button';
import {MatOptionModule} from '@angular/material/core';
import {MatDialogModule, MatDialogRef} from '@angular/material/dialog';
import {MatFormFieldModule} from '@angular/material/form-field';
import {MatIconModule} from '@angular/material/icon';
import {MatSelectModule} from '@angular/material/select';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {MockModule, MockPipe} from 'ng-mocks';
import {of, Subject} from 'rxjs';
import {EntryTemplateService} from '../../shared/entry-template/entry-template.service';
import {EntryTemplateSelectionDialogComponent} from './entry-template-selection-dialog.component';

describe('EntryTemplateSelectionDialogComponent', () => {
    let component: EntryTemplateSelectionDialogComponent;
    let fixture: ComponentFixture<EntryTemplateSelectionDialogComponent>;

    const dialogRefMock = {
        close: vi.fn(),
    };
    const langChange$ = new Subject<{lang: string}>();
    const translateServiceMock = {
        onLangChange: langChange$.asObservable(),
    };
    const entryTemplateServiceMock = {
        getEntryTemplates: vi.fn(() => of([])),
    };

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [
                ReactiveFormsModule,
                MockModule(MatDialogModule),
                MockModule(MatButtonModule),
                MockModule(MatIconModule),
                MockModule(MatFormFieldModule),
                MockModule(MatSelectModule),
                MockModule(MatOptionModule),
                EntryTemplateSelectionDialogComponent,
                MockPipe(TranslatePipe),
            ],
            providers: [
                {provide: MatDialogRef, useValue: dialogRefMock},
                {provide: TranslateService, useValue: translateServiceMock},
                {provide: EntryTemplateService, useValue: entryTemplateServiceMock},
            ],
        }).compileComponents();

        fixture = TestBed.createComponent(EntryTemplateSelectionDialogComponent);
        component = fixture.componentInstance;

        await fixture.whenStable();
    });

    afterEach(() => {
        vi.clearAllMocks();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('should initialize templates', () => {
        expect(entryTemplateServiceMock.getEntryTemplates).toHaveBeenCalledTimes(1);
    });

    it('should reload templates on language change', () => {
        langChange$.next({lang: 'fr'});

        expect(entryTemplateServiceMock.getEntryTemplates).toHaveBeenCalledTimes(2);
    });

    it('closes dialog on confirm with the selected template-id', () => {
        component.templateSelectionForm.controls.entryTemplateId.setValue(42);

        component.selectTemplate();

        expect(dialogRefMock.close).toHaveBeenCalledTimes(1);
        expect(dialogRefMock.close).toHaveBeenCalledWith(42);
    });
});
