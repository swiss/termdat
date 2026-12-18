import {HttpHeaders, HttpResponse} from '@angular/common/http';
import {downloadFile, downloadTxtFile} from './download.helper';

describe('download.helper', () => {
    let clickSpy: ReturnType<typeof vi.fn<() => void>>;
    let createdAnchor: HTMLAnchorElement | undefined;

    beforeEach(() => {
        clickSpy = vi.fn<() => void>();
        createdAnchor = undefined;
        const originalCreateElement = document.createElement.bind(document);
        vi.spyOn(document, 'createElement').mockImplementation((tagName: string) => {
            const element = originalCreateElement(tagName);
            if (tagName === 'a') {
                createdAnchor = element as HTMLAnchorElement;
                element.click = clickSpy;
            }
            return element;
        });
        vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:test-url');
    });

    afterEach(() => {
        vi.restoreAllMocks();
    });

    it('should decode RFC 5987 UTF-8 filename from content-disposition header', () => {
        const response = new HttpResponse({
            body: new Blob(['hello'], {type: 'application/pdf'}),
            headers: new HttpHeaders({'content-disposition': "attachment; filename*=UTF-8''%C3%9Cbersicht%202026.pdf; size=5"}),
        });

        downloadFile(response, 'fallback.pdf');

        expect(createdAnchor?.download).toBe('Übersicht 2026.pdf');
        expect(createdAnchor?.href).toBe('blob:test-url');
        expect(clickSpy).toHaveBeenCalledTimes(1);
        expect(document.body.contains(createdAnchor!)).toBe(false);
    });

    it('should use fallback filename when content-disposition header is absent', () => {
        const response = new HttpResponse({
            body: new Blob(['data'], {type: 'application/octet-stream'}),
            headers: new HttpHeaders(),
        });

        downloadFile(response, 'export.xlsx');

        expect(createdAnchor?.download).toBe('export.xlsx');
        expect(clickSpy).toHaveBeenCalledTimes(1);
    });

    it('should download plain text content with given filename', () => {
        downloadTxtFile('line1\nline2', 'notes.txt');

        expect(createdAnchor?.download).toBe('notes.txt');
        expect(clickSpy).toHaveBeenCalledTimes(1);
        expect(document.body.contains(createdAnchor!)).toBe(false);
    });
});
