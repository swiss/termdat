import {TestBed} from '@angular/core/testing';
import {ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree} from '@angular/router';
import {firstValueFrom, Observable, ReplaySubject, tap} from 'rxjs';
import {Mock} from 'vitest';
import {CONSOLE} from '../shared/injection.tokens';
import {AuthService} from './auth.service';
import {Role} from './Role';
import {RoleGuard} from './role.guard';

describe('RoleGuard', () => {
    let guard: RoleGuard;

    const routerMock = {
        createUrlTree: vi.fn(),
    };

    let authCompletedSubject: ReplaySubject<boolean>;
    let authServiceMock: {
        isAuthenticated: Mock;
        roles: Mock;
        authCompleted$: Observable<boolean>;
        login: Mock;
    };

    const routeMock = {} as ActivatedRouteSnapshot;
    const routeWithAdminRoleMock = {data: {roles: [Role.Admin]}} as unknown as ActivatedRouteSnapshot;
    const stateMock = {} as RouterStateSnapshot;
    const urlTree = {};
    const consoleMock = {
        error: vi.fn(),
    };

    beforeEach(() => {
        authCompletedSubject = new ReplaySubject<boolean>(1);
        authServiceMock = {
            isAuthenticated: vi.fn().mockReturnValue(false),
            roles: vi.fn().mockReturnValue([]),
            authCompleted$: authCompletedSubject.asObservable(),
            login: vi.fn(),
        };

        TestBed.configureTestingModule({
            providers: [
                {provide: Router, useValue: routerMock},
                {provide: AuthService, useValue: authServiceMock},
                {provide: CONSOLE, useValue: consoleMock},
            ],
        });
        guard = TestBed.inject(RoleGuard);
        routerMock.createUrlTree.mockReturnValue(urlTree);
    });

    afterEach(() => {
        vi.clearAllMocks();
    });

    it('should be created', () => {
        expect(guard).toBeTruthy();
    });

    it('waits for auth completion before evaluating roles', async () => {
        authServiceMock.isAuthenticated.mockReturnValue(true);
        authServiceMock.roles.mockReturnValue([Role.Admin]);

        const result = guard.canActivate(routeMock, stateMock) as Observable<boolean>;
        let emitted = false;

        const valuePromise = firstValueFrom(result.pipe(tap(() => (emitted = true))));

        expect(emitted).toBe(false);
        authCompletedSubject.next(true);

        const value = await valuePromise;
        expect(value).toBe(true);
        expect(routerMock.createUrlTree).not.toHaveBeenCalled();
    });

    it('redirects to login when user is not authenticated', async () => {
        // isAuthenticated returns false by default
        authCompletedSubject.next(true);

        const result = guard.canActivate(routeMock, stateMock) as Observable<boolean>;

        const value = await firstValueFrom(result);
        expect(value).toBe(false);
        expect(authServiceMock.login).toHaveBeenCalledTimes(1);
        expect(routerMock.createUrlTree).not.toHaveBeenCalled();
    });

    it('reroutes to unauthorized if authenticated user doesnt have any role', async () => {
        authServiceMock.isAuthenticated.mockReturnValue(true);
        authCompletedSubject.next(true);

        const result = guard.canActivate(routeMock, stateMock) as Observable<UrlTree>;

        const value = await firstValueFrom(result);
        expect(value).toBe(urlTree);
        expect(routerMock.createUrlTree).toHaveBeenCalledWith(['/unauthorized']);
        expect(consoleMock.error).toHaveBeenCalledTimes(1);
        expect(consoleMock.error).toHaveBeenCalledWith('User does not have any valid role configuration.');
        expect(authServiceMock.login).not.toHaveBeenCalled();
    });

    it('doesnt reroute if user is admin', async () => {
        authServiceMock.isAuthenticated.mockReturnValue(true);
        authServiceMock.roles.mockReturnValue([Role.Admin]);
        authCompletedSubject.next(true);

        const result = guard.canActivate(routeMock, stateMock) as Observable<boolean>;

        const value = await firstValueFrom(result);
        expect(value).toBe(true);
        expect(routerMock.createUrlTree).toHaveBeenCalledTimes(0);
    });

    it('doesnt reroute if user is super user', async () => {
        authServiceMock.isAuthenticated.mockReturnValue(true);
        authServiceMock.roles.mockReturnValue([Role.SuperUser]);
        authCompletedSubject.next(true);

        const result = guard.canActivate(routeMock, stateMock) as Observable<boolean>;
        const value = await firstValueFrom(result);
        expect(value).toBe(true);
        expect(routerMock.createUrlTree).toHaveBeenCalledTimes(0);
    });

    it('doesnt reroute if user is writer', async () => {
        authServiceMock.isAuthenticated.mockReturnValue(true);
        authServiceMock.roles.mockReturnValue([Role.Writer]);
        authCompletedSubject.next(true);

        const result = guard.canActivate(routeMock, stateMock) as Observable<boolean>;

        const value = await firstValueFrom(result);
        expect(value).toBe(true);
        expect(routerMock.createUrlTree).toHaveBeenCalledTimes(0);
    });

    it('reroutes to unauthorized if authenticated user does not have required route role', async () => {
        authServiceMock.isAuthenticated.mockReturnValue(true);
        authServiceMock.roles.mockReturnValue([Role.Writer]);
        authCompletedSubject.next(true);

        const result = guard.canActivate(routeWithAdminRoleMock, stateMock) as Observable<UrlTree>;

        const value = await firstValueFrom(result);
        expect(value).toBe(urlTree);
        expect(routerMock.createUrlTree).toHaveBeenCalledWith(['/unauthorized']);
        expect(authServiceMock.login).not.toHaveBeenCalled();
    });
});
