import {ChangeDetectionStrategy, Component, DestroyRef, inject, Input, OnInit} from '@angular/core';
import {takeUntilDestroyed, toSignal} from '@angular/core/rxjs-interop';
import {ReactiveFormsModule} from '@angular/forms';
import {MatIconButton} from '@angular/material/button';
import {MatIcon} from '@angular/material/icon';
import {MatTooltip} from '@angular/material/tooltip';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObButtonDirective} from '@oblique/oblique';
import {DomainSummary} from 'api/DomainSummary';
import {SubjectSummary} from 'api/SubjectSummary';
import {EMPTY, merge, of, ReplaySubject} from 'rxjs';
import {catchError, map, shareReplay, startWith, switchMap, take} from 'rxjs/operators';
import {TermdatClassificationService} from '../../administration/termdat-classification/termdat-classification.service';
import {currentLang} from '../current-lang';
import {SubjectEntryComponent} from './subject-entry/subject-entry.component';
import {createSubjectForm, SubjectForm, SubjectFormArray} from './subject-form';

@Component({
    selector: 'td-subject-form',
    templateUrl: './subject-form.component.html',
    styleUrls: ['./subject-form.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [SubjectEntryComponent, ReactiveFormsModule, MatIconButton, ObButtonDirective, MatTooltip, MatIcon, TranslatePipe],
})
export class SubjectFormComponent implements OnInit {
    private readonly termdatClassificationService = inject(TermdatClassificationService);
    private readonly translateService = inject(TranslateService);
    private readonly destroyRef = inject(DestroyRef);

    private _formArray!: SubjectFormArray;
    private readonly formArrayChanges$ = new ReplaySubject<SubjectFormArray>(1);
    private readonly subjects$ = merge(of(null), this.translateService.onLangChange).pipe(
        switchMap(() => this.termdatClassificationService.getSubjects().pipe(catchError(() => EMPTY))),
        map(subjects => subjects.sort((a, b) => a.name.localeCompare(b.name, currentLang(this.translateService), {sensitivity: 'accent'}))),
        shareReplay({bufferSize: 1, refCount: true})
    );

    readonly subjects = toSignal(this.subjects$, {initialValue: []});
    // The rows follow the form array: adding or removing a control emits valueChanges,
    // also when the parent changes the array from code.
    readonly controls = toSignal(
        this.formArrayChanges$.pipe(
            switchMap(formArray =>
                formArray.valueChanges.pipe(
                    startWith(null),
                    map(() => [...formArray.controls])
                )
            )
        ),
        {initialValue: [], equal: haveSameElements}
    );

    /** Create it with `createSubjectFormArray`; the component fills it from `entrySubjects` and `entryDomains`. */
    @Input({required: true}) set formArray(formArray: SubjectFormArray) {
        this._formArray = formArray;
        this.formArrayChanges$.next(formArray);
    }
    get formArray(): SubjectFormArray {
        return this._formArray;
    }
    @Input() entryDomains: DomainSummary[] = [];
    @Input() entrySubjects: SubjectSummary[] = [];
    @Input() required: boolean = true;

    ngOnInit(): void {
        // The rows need the entrySubjects input and the loaded subjects.
        this.subjects$.pipe(take(1), takeUntilDestroyed(this.destroyRef)).subscribe(() => this.setupForm(this.entrySubjects));
    }

    addSubject() {
        this.addEmptySubject();
        this.markForm();
    }

    removeSubject(index: number) {
        this.formArray.removeAt(index);
        this.markForm();
    }

    private setupForm(subjects?: SubjectSummary[]): void {
        if (!subjects?.length || !this.formArray) {
            this.addEmptySubject();
            return;
        }

        this.formArray.clear();
        subjects.forEach(s => {
            const entryDomains: DomainSummary[] = this.entryDomains.filter(d => d.subjectId === s.id) ?? [];
            this.formArray.push(
                createSubjectForm(
                    s.id,
                    entryDomains.map(d => d.id),
                    this.required
                )
            );
        });
    }

    private addEmptySubject() {
        this.formArray.push(createSubjectForm(null, [], this.required));
    }

    private markForm(): void {
        this.formArray.markAsDirty();
        this.formArray.markAsTouched();
    }
}

function haveSameElements(a: readonly SubjectForm[], b: readonly SubjectForm[]): boolean {
    return a.length === b.length && a.every((control, index) => control === b[index]);
}
