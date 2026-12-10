import {provideCheckNoChangesConfig} from '@angular/core';
import {TestBed} from '@angular/core/testing';

// Without zone.js a view only re-renders when it was marked (signal write, template event, async pipe, input change).
// The exhaustive check also re-checks OnPush views that were not refreshed and throws NG0100 when one of them changed unmarked.
beforeEach(() => TestBed.configureTestingModule({providers: [provideCheckNoChangesConfig({exhaustive: true})]}));

// jsdom implements neither URL.createObjectURL, Element.scrollIntoView, ResizeObserver nor document.domain (which Froala reads on load).
// The setup file runs once per test file in the same window, so every stub must be redefinable.
Object.defineProperty(window.URL, 'createObjectURL', {configurable: true, writable: true, value: () => 'fakeUrl'});
Object.defineProperty(window.URL, 'revokeObjectURL', {configurable: true, writable: true, value: () => {}});
Object.defineProperty(window.HTMLElement.prototype, 'scrollIntoView', {configurable: true, writable: true, value: () => {}});
Object.defineProperty(window.Document.prototype, 'domain', {configurable: true, get: () => window.location.hostname});
window.ResizeObserver ??= class {
    observe(): void {}
    unobserve(): void {}
    disconnect(): void {}
};
