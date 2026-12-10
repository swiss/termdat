/* eslint-disable @typescript-eslint/no-unsafe-function-type */
import {FormControl, ValidatorFn} from '@angular/forms';
import {dependencyValidator} from './dependency.validator';

describe('dependencyValidator', () => {
    // The validator's function name becomes part of the error key.
    const validator = Object.defineProperty(vi.fn(), 'name', {value: 'testValidator'});
    let dependency: Function;
    const sourceControl = {
        hasError: vi.fn(),
        errors: {} as object | null,
        setErrors: vi.fn(),
        value: 'test',
    };
    const requiredControl = {
        hasError: vi.fn(),
        errors: {} as object | null,
        setErrors: vi.fn(),
    };

    beforeEach(() => {
        sourceControl.errors = {};
        sourceControl.value = 'test';

        requiredControl.errors = {};

        validator.mockReturnValue(null);

        dependency = dependencyValidator(validator as ValidatorFn, sourceControl as unknown as FormControl, requiredControl as unknown as FormControl);
    });

    afterEach(() => {
        vi.resetAllMocks();
    });

    it('should return null when sourceControl has no value', () => {
        sourceControl.value = '';

        dependency = dependencyValidator(validator as ValidatorFn, sourceControl as unknown as FormControl, requiredControl as unknown as FormControl);

        expect(dependency()).toBeNull();
    });

    it('should return null when given source control validates successfully', () => {
        expect(dependency()).toBeNull();
    });

    it('should clear dependency error in control when given source control validates successfully and has dependency error', () => {
        sourceControl.hasError.mockReturnValueOnce(true);
        sourceControl.errors = {
            'dependency.testValidator': true,
            otherError: true,
            anotherError: {},
        };

        const result = dependency();
        expect(result).toBeNull();
        expect(validator).toHaveBeenCalledTimes(1);
        expect(validator).toHaveBeenCalledWith(requiredControl);

        expect(sourceControl.hasError).toHaveBeenCalledTimes(1);
        expect(sourceControl.hasError).toHaveBeenCalledWith('dependency.testValidator');
        expect(sourceControl.setErrors).toHaveBeenCalledWith({otherError: true, anotherError: {}});
    });

    it('should only clear dependency error from source control', () => {
        sourceControl.hasError.mockReturnValue(true);
        sourceControl.errors = {
            'dependency.testValidator': true,
            otherError: true,
            anotherError: {},
        };

        dependency();
        expect(sourceControl.setErrors).toHaveBeenLastCalledWith({otherError: true, anotherError: {}});

        sourceControl.errors = {'dependency.testValidator': true};

        dependency();
        expect(sourceControl.setErrors).toHaveBeenLastCalledWith(null);
    });

    it('should set dependency error when validator fails for sourceControl and return dependency error', () => {
        validator.mockReturnValue({test: true});
        sourceControl.errors = {
            otherError: true,
            anotherError: {},
        };

        const result = dependency();
        expect(result).toEqual({
            'dependency.testValidator': true,
        });
        expect(validator).toHaveBeenCalledTimes(1);
        expect(validator).toHaveBeenCalledWith(requiredControl);

        expect(sourceControl.setErrors).toHaveBeenCalledWith({otherError: true, anotherError: {}, 'dependency.testValidator': true});
    });
});
