import {Injector, runInInjectionContext} from '@angular/core';
import {TestBed} from '@angular/core/testing';
import {FormControl, FormGroup} from '@angular/forms';
import {formPristine} from './form-pristine';

describe('formPristine', () => {
    let form: FormGroup<{name: FormControl<string | null>}>;

    beforeEach(() => {
        form = new FormGroup({name: new FormControl<string | null>(null)});
    });

    function createPristine() {
        return runInInjectionContext(TestBed.inject(Injector), () => formPristine(form));
    }

    it('should start with the current state', () => {
        form.markAsDirty();

        expect(createPristine()()).toBe(false);
    });

    it('should follow a child that is marked dirty', () => {
        const pristine = createPristine();

        form.controls.name.markAsDirty();

        expect(pristine()).toBe(false);
    });

    it('should follow the form when code marks it pristine', () => {
        const pristine = createPristine();
        form.markAsDirty();

        form.markAsPristine();

        expect(pristine()).toBe(true);
    });
});
