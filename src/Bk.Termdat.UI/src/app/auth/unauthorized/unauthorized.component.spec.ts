import {ComponentFixture, TestBed} from '@angular/core/testing';
import {TranslatePipe} from '@ngx-translate/core';
import {MockPipe} from 'ng-mocks';
import {BehaviorSubject, Observable, Subject} from 'rxjs';
import {ConfigsService} from '../../config.service';
import {AuthService} from '../auth.service';
import {Role} from '../Role';
import {UnauthorizedComponent} from './unauthorized.component';

describe('UnauthorizedComponent', () => {
    let component: UnauthorizedComponent;
    let fixture: ComponentFixture<UnauthorizedComponent>;

    const rolesSubject = new BehaviorSubject<Role[]>([]);
    const authServiceMock: {roles$: Observable<Role[]>} = {
        roles$: rolesSubject.asObservable(),
    };

    const configServiceMock = {
        frontendConfig: {
            requestAccessLink: 'http://some.link',
            appUrl: '',
        },
    };

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [UnauthorizedComponent, MockPipe(TranslatePipe)],
            providers: [
                {provide: AuthService, useValue: authServiceMock},
                {provide: ConfigsService, useValue: configServiceMock},
            ],
        }).compileComponents();
    });

    function createComponent(roles: Role[]): void {
        authServiceMock.roles$ = rolesSubject.asObservable();
        rolesSubject.next(roles);
        fixture = TestBed.createComponent(UnauthorizedComponent);
        component = fixture.componentInstance;
    }

    it('should create', () => {
        createComponent([]);
        expect(component).toBeTruthy();
    });

    it('should show access request url with empty roles', async () => {
        createComponent([]);
        await fixture.whenStable();

        expect(component.showRequestAccessLink()).toBe(true);
        expect(fixture.nativeElement.querySelector('a')?.getAttribute('href')).toBe('http://some.link');
    });

    it('should hide access request url with roles', async () => {
        createComponent([Role.SuperUser]);
        await fixture.whenStable();

        expect(component.showRequestAccessLink()).toBe(false);
        expect(fixture.nativeElement.querySelector('a')).toBeNull();
    });

    it('should show access request url once the roles turn out to be empty', async () => {
        const roles$ = new Subject<Role[]>();
        authServiceMock.roles$ = roles$;
        fixture = TestBed.createComponent(UnauthorizedComponent);
        await fixture.whenStable();
        expect(fixture.nativeElement.querySelector('a')).toBeNull();

        roles$.next([]);
        await fixture.whenStable();

        expect(fixture.nativeElement.querySelector('a')).not.toBeNull();
    });
});
