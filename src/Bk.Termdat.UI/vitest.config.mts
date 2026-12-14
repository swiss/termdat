import {defineConfig} from 'vitest/config';

// Run every spec file in its own module registry and DOM, as Jest did; the Angular builder defaults to a shared one.
export default defineConfig({
    test: {
        isolate: true,
    },
});
