import {RoleGuard} from '../auth/role.guard';
import {UnsavedChangesAndEntryLockedGuard} from '../shared/unsaved-changes/unsaved-changes-and-entry-locked.guard';
import {UnsavedChangesGuard} from '../shared/unsaved-changes/unsaved-changes.guard';
import {entryRoutes} from './entry.routes';

describe('entryRoutes', () => {
    it.each(['create', ':id/copy', ':id/template', ':id/template-update'])('should protect %s with RoleGuard and UnsavedChangesGuard', path => {
        const route = entryRoutes.find(r => r.path === path);

        expect(route?.canActivate).toContain(RoleGuard);
        expect(route?.canDeactivate).toContain(UnsavedChangesGuard);
    });

    it('should protect :id/update with RoleGuard and UnsavedChangesAndEntryLockedGuard', () => {
        const route = entryRoutes.find(r => r.path === ':id/update');

        expect(route?.canActivate).toContain(RoleGuard);
        expect(route?.canDeactivate).toContain(UnsavedChangesAndEntryLockedGuard);
    });

    it.each([':id', ''])('should leave read-only entry detail route %p publicly accessible', path => {
        const route = entryRoutes.find(r => r.path === path);

        expect(route?.canActivate).toBeUndefined();
    });
});
