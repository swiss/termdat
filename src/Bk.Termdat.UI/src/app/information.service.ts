import {HttpClient} from '@angular/common/http';
import {inject, Injectable} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {ObHttpApiInterceptorEvents} from '@oblique/oblique';
import {Version} from 'api/Version';
import {catchError, defer, map, of} from 'rxjs';

@Injectable({
    providedIn: 'root',
})
export class InformationService {
    private readonly http = inject(HttpClient);
    private readonly httpInterceptorEvents = inject(ObHttpApiInterceptorEvents);

    // Without a version the footer still renders: the signal would throw the error on read.
    readonly applicationVersion = toSignal(
        defer(() => {
            this.httpInterceptorEvents.deactivateSpinnerOnNextAPICalls(1);
            return this.http.get<Version>('/api/system-information/version');
        }).pipe(
            map(version => version.applicationVersion),
            catchError(() => of(undefined))
        )
    );
}
