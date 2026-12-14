import {HttpEvent, HttpHandler, HttpInterceptor, HttpRequest} from '@angular/common/http';
import {Injectable} from '@angular/core';
import {TranslateService} from '@ngx-translate/core';
import {Observable} from 'rxjs';
import {currentLang} from '../shared/current-lang';

@Injectable()
export class LanguageHeaderInterceptor implements HttpInterceptor {
    constructor(private readonly translateService: TranslateService) {}

    intercept(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
        request = request.clone({headers: request.headers.append('Accept-Language', currentLang(this.translateService))});
        return next.handle(request);
    }
}
