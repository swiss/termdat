import {ComponentFixture, TestBed} from '@angular/core/testing';
import {By} from '@angular/platform-browser';
import {LangChangeEvent, TranslatePipe, TranslateService} from '@ngx-translate/core';
import {MockPipe} from 'ng-mocks';
import {Subject} from 'rxjs';
import {PictureMetadataComponent} from './picture-metadata.component';

describe('PictureMetadataComponent', () => {
    let component: PictureMetadataComponent;
    let fixture: ComponentFixture<PictureMetadataComponent>;

    const onLangChange$ = new Subject<LangChangeEvent>();
    const translateServiceMock = {
        getCurrentLang: vi.fn(() => 'de'),
        onLangChange: onLangChange$,
    };

    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [PictureMetadataComponent, MockPipe(TranslatePipe)],
            providers: [
                {
                    provide: TranslateService,
                    useValue: translateServiceMock,
                },
            ],
        }).compileComponents();
    });

    beforeEach(() => {
        translateServiceMock.getCurrentLang.mockReturnValue('de');
        fixture = TestBed.createComponent(PictureMetadataComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('should show the description of the new language after a language change', async () => {
        fixture.componentRef.setInput('picture', {descriptionDe: 'Beschreibung', descriptionFr: 'description'});
        await fixture.whenStable();
        expect(fixture.debugElement.query(By.css('dd')).nativeElement.textContent).toBe('Beschreibung');

        translateServiceMock.getCurrentLang.mockReturnValue('fr');
        onLangChange$.next({lang: 'fr'} as LangChangeEvent);
        await fixture.whenStable();

        expect(fixture.debugElement.query(By.css('dd')).nativeElement.textContent).toBe('description');
    });
});
