import {createSubjectForm, createSubjectFormArray, toDomainIds} from './subject-form';

describe('subject form', () => {
    describe('createSubjectFormArray', () => {
        it.each([
            {required: true, errors: {required: true}},
            {required: false, errors: null},
        ])('should create an empty array that is required: $required', ({required, errors}) => {
            const formArray = createSubjectFormArray(required);

            expect(formArray.length).toEqual(0);
            expect(formArray.errors).toEqual(errors);
        });
    });

    describe('createSubjectForm', () => {
        it('should create a row with subject and domains', () => {
            const form = createSubjectForm(1, [11, 12], true);

            expect(form.getRawValue()).toEqual({subject: 1, domains: [11, 12]});
            expect(form.controls.domains.enabled).toEqual(true);
            expect(form.valid).toEqual(true);
        });

        it('should disable the domains while no subject is selected', () => {
            const form = createSubjectForm(null, [], false);

            expect(form.getRawValue()).toEqual({subject: null, domains: []});
            expect(form.controls.domains.disabled).toEqual(true);
        });

        it.each([
            {required: true, errors: {required: true}},
            {required: false, errors: null},
        ])('should require the subject when required: $required', ({required, errors}) => {
            const form = createSubjectForm(null, [], required);

            expect(form.controls.subject.errors).toEqual(errors);
        });
    });

    describe('toDomainIds', () => {
        it('should collect the domains of all rows and skip rows without domains', () => {
            const domainIds = toDomainIds([
                {subject: 1, domains: [11, 12]},
                {subject: 2, domains: null},
                {subject: 3, domains: [31]},
            ]);

            expect(domainIds).toEqual([11, 12, 31]);
        });
    });
});
