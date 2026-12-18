import {ElementRef} from '@angular/core';
import {FocusRemoverDirective} from './focus-remover.directive';

describe('FocusRemoverDirective', () => {
    it('should blur the host element on click', () => {
        const blur = vi.fn();
        const directive = new FocusRemoverDirective({nativeElement: {blur}} as ElementRef);

        directive.onClick();

        expect(blur).toHaveBeenCalledTimes(1);
    });
});
