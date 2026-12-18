import {Role} from '../auth/Role';
import {RoleGuard} from '../auth/role.guard';
import {adminRoutes} from './administration.routes';

describe('adminRoutes', () => {
    it('should protect every administration route with RoleGuard and Role.Admin', () => {
        expect(adminRoutes.length).toBeGreaterThan(0);

        for (const route of adminRoutes) {
            expect(route.canActivate, route.path).toContain(RoleGuard);
            expect(route.data?.roles, route.path).toEqual([Role.Admin]);
        }
    });

    it('should assign a non-empty title key to every administration route', () => {
        const titles = adminRoutes.map(route => route.data?.title);

        expect(titles.every(title => typeof title === 'string' && title.length > 0)).toBe(true);
    });
});
