import {ActivatedRouteSnapshot, RouterStateSnapshot} from '@angular/router';
import {CanLockedComponentDeactivate} from './CanLockedComponentDeactivate';
import {EntryLockedGuard} from './entry-locked.guard';

describe('EntryLockedGuard', () => {
    let guard: EntryLockedGuard;

    beforeEach(() => {
        guard = new EntryLockedGuard();
    });

    it('should call canDeactivate on component', () => {
        const component = {
            canLockedDeactivate: vi.fn().mockReturnValue(true),
            canLockedUnload: vi.fn(),
        } as CanLockedComponentDeactivate;

        const canDeactivate = guard.canDeactivate(component, {} as ActivatedRouteSnapshot, {} as RouterStateSnapshot, undefined);

        expect(component.canLockedDeactivate).toHaveBeenCalledTimes(1);
        expect(component.canLockedUnload).toHaveBeenCalledTimes(0);

        expect(canDeactivate).toBe(true);
    });

    it('should do nothing when component is not yet lazy loaded', () => {
        const component = null;

        const canDeactivate = guard.canDeactivate(
            component as unknown as CanLockedComponentDeactivate,
            {} as ActivatedRouteSnapshot,
            {} as RouterStateSnapshot,
            undefined
        );

        expect(canDeactivate).toBe(true);
    });
});
