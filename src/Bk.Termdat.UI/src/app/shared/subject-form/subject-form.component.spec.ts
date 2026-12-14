import {provideHttpClient, withInterceptorsFromDi, withXhr} from '@angular/common/http';
import {provideHttpClientTesting} from '@angular/common/http/testing';
import {signal} from '@angular/core';
import {ComponentFixture, TestBed} from '@angular/core/testing';
import {ReactiveFormsModule} from '@angular/forms';
import {MatIconModule} from '@angular/material/icon';
import {MatTooltipModule} from '@angular/material/tooltip';
import {By} from '@angular/platform-browser';
import {TranslateService} from '@ngx-translate/core';
import {MockComponent, MockModule} from 'ng-mocks';
import {of, Subject} from 'rxjs';
import {SubjectSummary} from '../../../api/SubjectSummary';
import {TermdatClassificationService} from '../../administration/termdat-classification/termdat-classification.service';
import {SubjectEntryComponent} from './subject-entry/subject-entry.component';
import {createSubjectForm, createSubjectFormArray, SubjectFormArray} from './subject-form';
import {SubjectFormComponent} from './subject-form.component';

describe('SubjectFormComponent', () => {
    let component: SubjectFormComponent;
    let fixture: ComponentFixture<SubjectFormComponent>;

    const onLangChangeSubject = new Subject();
    const translateServiceMock = {
        translate: vi.fn((key: string) => signal(key)),
        getCurrentLang: vi.fn(() => 'de'),
        onLangChange: onLangChangeSubject.asObservable(),
    };

    const termdatClassificationServiceMock = {
        getSubjects: vi.fn(),
    };

    let formArray: SubjectFormArray;

    let subjects: SubjectSummary[];

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [MockModule(MatTooltipModule), MockModule(MatIconModule), ReactiveFormsModule, SubjectFormComponent, MockComponent(SubjectEntryComponent)],
            providers: [
                {provide: TranslateService, useValue: translateServiceMock},
                {provide: TermdatClassificationService, useValue: termdatClassificationServiceMock},
                provideHttpClient(withXhr(), withInterceptorsFromDi()),
                provideHttpClientTesting(),
            ],
        }).compileComponents();

        subjects = [
            {
                id: 1,
                name: 'name1',
                domains: [
                    {id: 11, name: 'name11', subjectId: 1},
                    {id: 12, name: 'name12', subjectId: 1},
                ],
            },
            {
                id: 2,
                name: 'name2',
                domains: [
                    {id: 21, name: 'name21', subjectId: 2},
                    {id: 22, name: 'name22', subjectId: 2},
                    {id: 23, name: 'name23', subjectId: 2},
                ],
            },
        ];

        termdatClassificationServiceMock.getSubjects.mockReturnValue(of(subjects));

        formArray = createSubjectFormArray(false);

        fixture = TestBed.createComponent(SubjectFormComponent);
        component = fixture.componentInstance;
        fixture.componentRef.setInput('formArray', formArray);

        fixture.detectChanges();
        await fixture.whenStable();
    });

    const renderedEntries = () => fixture.debugElement.queryAll(By.css('td-subject-entry'));

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    describe('empty subjects', () => {
        it('should set new subject on empty init', () => {
            expect(renderedEntries().length).toEqual(1);
            expect(component.formArray.length).toEqual(1);
            expect(component.formArray.dirty).toEqual(false);
            expect(component.formArray.touched).toEqual(false);
        });
    });

    describe('provieded subjects', () => {
        beforeEach(async () => {
            fixture = TestBed.createComponent(SubjectFormComponent);
            component = fixture.componentInstance;
            fixture.componentRef.setInput('formArray', formArray);
            fixture.componentRef.setInput('entrySubjects', subjects);

            fixture.detectChanges();
            await fixture.whenStable();
        });

        it('should set subject on init', () => {
            expect(component.formArray.length).toEqual(2);
            expect(renderedEntries().length).toEqual(2);
        });

        it('should remove subject', () => {
            component.removeSubject(0);

            expect(component.formArray.length).toEqual(1);
            expect(component.formArray.dirty).toEqual(true);
            expect(component.formArray.touched).toEqual(true);
        });

        it('should add subject', () => {
            component.addSubject();

            expect(component.formArray.length).toEqual(3);
            expect(component.formArray.dirty).toEqual(true);
            expect(component.formArray.touched).toEqual(true);
        });

        it('should render the rows when the parent changes the form array', async () => {
            formArray.removeAt(0);
            await fixture.whenStable();
            expect(renderedEntries().length).toEqual(1);

            formArray.clear();
            await fixture.whenStable();
            expect(renderedEntries().length).toEqual(0);
        });

        it('should render the rows of a new form array', async () => {
            const newFormArray = createSubjectFormArray(false);
            newFormArray.push(createSubjectForm(1, [], true));
            fixture.componentRef.setInput('formArray', newFormArray);
            await fixture.whenStable();

            expect(renderedEntries().length).toEqual(1);
        });
    });
});
