import {HttpClient} from '@angular/common/http';
import {Injectable, signal} from '@angular/core';
import {ObHttpApiInterceptorEvents, ObIBanner} from '@oblique/oblique';
import {FroalaConfig} from 'api/FroalaConfig';
import {map, Observable, shareReplay, tap} from 'rxjs';

export interface FrontendConfig {
    banner: string;
    isProduction: boolean;
    requestAccessLink: string;
    myAccount: string;
    appUrl: string;
    roles: {
        allow: string;
        admin: string;
        writer: string;
        superUser: string;
        superReader: string;
    };
    defaultOfficeId: number;
    defaultCollectionId: number;
    feedbackEmail: string;
    analytics: {
        enabled: boolean;
        trackerUrl: string;
        containerUrl: string;
    };
}

// SMELL: module-level state outside DI. provideObliqueConfiguration takes the banner before the configuration is loaded,
// so it gets this signal, which ConfigsService sets during app initialization.
export const frontendBanner = signal<ObIBanner | undefined>(undefined);

@Injectable({providedIn: 'root'})
export class ConfigsService {
    frontendConfig!: FrontendConfig;
    private froalaKey$: Observable<string> | null = null;

    constructor(
        private readonly http: HttpClient,
        private readonly httpInterceptorEvents: ObHttpApiInterceptorEvents
    ) {}

    loadFrontendConfig(): Observable<FrontendConfig> {
        this.httpInterceptorEvents.deactivateSpinnerOnNextAPICalls(1);

        return this.http.get<FrontendConfig>('/api/configs/frontend').pipe(
            tap(c => {
                frontendBanner.set({text: c.banner});
                this.frontendConfig = c;
            })
        );
    }

    getFroalaKey(): Observable<string> {
        if (this.froalaKey$ === null) {
            this.froalaKey$ = this.http.get<FroalaConfig>('/api/configs/froala').pipe(
                map(c => c.key),
                shareReplay(1)
            );
        }
        return this.froalaKey$;
    }
}
