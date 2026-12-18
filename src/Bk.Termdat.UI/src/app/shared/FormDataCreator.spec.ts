import {createFormData} from './FormDataCreator';

describe('createFormData', () => {
    it('should serialize primitives, dates, files, and nested objects while skipping nullish values', () => {
        const date = new Date('2026-06-15T10:30:00.000Z');
        const file = new File(['content'], 'sample.tbx', {type: 'application/xml'});

        const formData = createFormData({
            name: 'test',
            count: 42,
            active: false,
            empty: null,
            missing: undefined,
            created: date,
            file,
            nested: {
                officeId: 1,
                ids: [10, 20],
            },
        });

        expect(formData.get('name')).toBe('test');
        expect(formData.get('count')).toBe('42');
        expect(formData.get('active')).toBe('false');
        expect(formData.has('empty')).toBe(false);
        expect(formData.has('missing')).toBe(false);
        expect(formData.get('created')).toBe('2026-06-15T10:30:00.000Z');
        expect(formData.get('file')).toBe(file);
        expect(formData.get('nested[officeId]')).toBe('1');
        expect(formData.get('nested[ids][0]')).toBe('10');
        expect(formData.get('nested[ids][1]')).toBe('20');
    });
});
