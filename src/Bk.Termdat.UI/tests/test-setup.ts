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
