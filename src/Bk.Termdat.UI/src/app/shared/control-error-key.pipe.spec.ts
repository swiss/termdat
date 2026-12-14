import {ControlErrorKeyPipe} from './control-error-key.pipe';

describe('ControlErrorKeyPipe', () => {
    const pipe = new ControlErrorKeyPipe();

    it.each([
        {errors: null, expected: ''},
        {errors: undefined, expected: ''},
        {errors: {}, expected: ''},
        {errors: {required: true}, expected: 'entry.error.required'},
        {errors: {pattern: {}, required: true}, expected: 'entry.error.pattern'},
    ])('should return $expected for $errors', ({errors, expected}) => {
        expect(pipe.transform(errors, 'entry.error')).toEqual(expected);
    });
});
