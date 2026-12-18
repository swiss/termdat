import {RendererFactory2} from '@angular/core';
import {AbstractControl} from '@angular/forms';
import {MatDialog} from '@angular/material/dialog';
import {TranslateService} from '@ngx-translate/core';
import {lastValueFrom, of} from 'rxjs';
import {UnsavedChangeAction} from './unsaved-change-action';
import {UnsavedChangesComponent} from './unsaved-changes.component';
import {UnsavedChangesService} from './unsaved-changes.service';

describe('UnsavedChangesService', () => {
    let service: UnsavedChangesService;
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    let register: any[] = [];
    const rendererFactoryMock = {
        createRenderer: () => rendererMock,
    };
    const rendererMock = {
        listen: vi.fn(),
    };

    const dialogMock = {
        open: vi.fn(),
    };
    const openDialogMock = {
        afterClosed: vi.fn(),
    };

    const translateServiceMock = {
        instant: vi.fn(),
    };

    const saveMock = vi.fn();
    const discardMock = vi.fn();

    const formMock = {
        valueChanges: of({}),
    } as unknown as AbstractControl;

    beforeEach(() => {
        dialogMock.open.mockReturnValue(openDialogMock);
        rendererMock.listen.mockImplementation((target: string, eventName: string, callBack: () => void) => {
            register.push([`${target}:${eventName}`, callBack]);
        });

        service = new UnsavedChangesService(
            dialogMock as unknown as MatDialog,
            translateServiceMock as unknown as TranslateService,
            rendererFactoryMock as unknown as RendererFactory2
        );

        saveMock.mockReturnValue(of(true));
    });

    afterEach(() => {
        vi.clearAllMocks();
        register = [];
    });

    it('should only bind beforeunload, as browsers block unload listeners', () => {
        expect(rendererMock.listen).toHaveBeenCalledExactlyOnceWith('window', 'beforeunload', expect.any(Function));
    });

    it('should run canUnload on watched components when beforeunload() is triggered', () => {
        const beforeunloadHandler = register[0];
        expect(beforeunloadHandler[0]).toEqual('window:beforeunload');

        const fakeComponent = {
            canUnload: vi.fn(),
            canDeactivate: vi.fn(),
        };

        service.watch('fake', fakeComponent, formMock);

        const event = {};

        beforeunloadHandler[1](event);

        expect(fakeComponent.canUnload).toHaveBeenCalledTimes(1);
    });

    it('should add returnValue to event to trigger browser dialog when canUnload returns false on any component', () => {
        const beforeunloadHandler = register[0];
        expect(beforeunloadHandler[0]).toEqual('window:beforeunload');

        const fakeComponent1 = {
            canUnload: vi.fn(),
            canDeactivate: vi.fn(),
        };
        fakeComponent1.canUnload.mockReturnValue(true);
        const fakeComponent2 = {
            canUnload: vi.fn(),
            canDeactivate: vi.fn(),
        };
        fakeComponent2.canUnload.mockReturnValue(false);
        service.watch('fake1', fakeComponent1, formMock);
        service.watch('fake2', fakeComponent2, formMock);
        translateServiceMock.instant.mockReturnValue('i18n.validation.unsavedChanges');

        const event = {};
        const returnValue = beforeunloadHandler[1](event);
        expect(returnValue).toEqual('i18n.validation.unsavedChanges');

        // @ts-ignore
        expect(event.returnValue).toEqual('i18n.validation.unsavedChanges');
    });

    it('should not add returnValue to event when canUnload returns true on all components', () => {
        const beforeunloadHandler = register[0];
        expect(beforeunloadHandler[0]).toEqual('window:beforeunload');

        const fakeComponent1 = {
            canUnload: vi.fn(),
            canDeactivate: vi.fn(),
        };
        fakeComponent1.canUnload.mockReturnValue(true);
        const fakeComponent2 = {
            canUnload: vi.fn(),
            canDeactivate: vi.fn(),
        };
        fakeComponent2.canUnload.mockReturnValue(true);
        service.watch('fake1', fakeComponent1, formMock);
        service.watch('fake2', fakeComponent2, formMock);

        const event = {};
        const returnValue = beforeunloadHandler[1](event);
        expect(returnValue).toBeNull();

        expect(fakeComponent1.canUnload).toHaveBeenCalledTimes(1);
        expect(fakeComponent2.canUnload).toHaveBeenCalledTimes(1);

        // @ts-ignore
        expect(event.returnValue).toBeUndefined();
    });

    it('should not call canUnload on unwatched components', () => {
        const fakeComponent1 = {
            canUnload: vi.fn(),
            canDeactivate: vi.fn(),
        };
        fakeComponent1.canUnload.mockReturnValue(true);
        const fakeComponent2 = {
            canUnload: vi.fn(),
            canDeactivate: vi.fn(),
        };
        fakeComponent2.canUnload.mockReturnValue(true);
        service.watch('fake1', fakeComponent1, formMock);
        service.watch('fake2', fakeComponent2, formMock);

        service.hasUnconfirmedChanges();

        expect(fakeComponent1.canUnload).toHaveBeenCalledTimes(1);
        expect(fakeComponent2.canUnload).toHaveBeenCalledTimes(1);

        service.unwatch('fake1');
        service.hasUnconfirmedChanges();

        expect(fakeComponent1.canUnload).toHaveBeenCalledTimes(1);
        expect(fakeComponent2.canUnload).toHaveBeenCalledTimes(2);

        service.watch('fake1', fakeComponent1, formMock);
        service.unwatch('fake2');
        service.hasUnconfirmedChanges();

        expect(fakeComponent1.canUnload).toHaveBeenCalledTimes(2);
        expect(fakeComponent2.canUnload).toHaveBeenCalledTimes(2);
    });

    it('should not calculated hasUnsavedChanges for components', () => {
        const fakeComponent1 = {
            canUnload: vi.fn(),
            canDeactivate: vi.fn(),
        };
        fakeComponent1.canUnload.mockReturnValue(true);
        const fakeComponent2 = {
            canUnload: vi.fn(),
            canDeactivate: vi.fn(),
        };
        fakeComponent2.canUnload.mockReturnValue(false);

        expect(service.hasUnconfirmedChanges()).toBeFalsy();
        service.watch('fake1', fakeComponent1, formMock);
        service.watch('fake2', fakeComponent2, formMock);

        expect(service.hasUnconfirmedChanges()).toBeTruthy();

        service.unwatch('fake1');
        expect(service.hasUnconfirmedChanges()).toBeTruthy();

        service.unwatch('fake2');
        expect(service.hasUnconfirmedChanges()).toBeFalsy();
    });

    it('should open dialog on createDeactivateConfirmDialog and call the save observable when dialog is confirmed with save', async () => {
        const afterClosedObservable = of(UnsavedChangeAction.SAVE);
        openDialogMock.afterClosed.mockReturnValue(afterClosedObservable);

        const observable = service.createDeactivateConfirmDialog(saveMock);
        const value = await lastValueFrom(observable);
        expect(value).toEqual(true);
        expect(dialogMock.open).toHaveBeenCalledTimes(1);
        expect(dialogMock.open).toHaveBeenCalledWith(UnsavedChangesComponent);
        expect(openDialogMock.afterClosed).toHaveBeenCalledTimes(1);
        expect(saveMock).toHaveBeenCalled();
        expect(discardMock).not.toHaveBeenCalled();
    });

    it('should open dialog on createDeactivateConfirmDialog and not call save when discard is returned on dialog close', async () => {
        const afterClosedObservable = of(UnsavedChangeAction.DISCARD);
        openDialogMock.afterClosed.mockReturnValue(afterClosedObservable);

        const observable = service.createDeactivateConfirmDialog(saveMock, discardMock);
        const value = await lastValueFrom(observable);
        expect(value).toEqual(true);
        expect(dialogMock.open).toHaveBeenCalledTimes(1);
        expect(dialogMock.open).toHaveBeenCalledWith(UnsavedChangesComponent);
        expect(openDialogMock.afterClosed).toHaveBeenCalledTimes(1);
        expect(saveMock).not.toHaveBeenCalled();
        expect(discardMock).toHaveBeenCalled();
    });

    it('should open dialog on createDeactivateConfirmDialog and return false when afterClose is not DISCARD or SAVE', async () => {
        const afterClosedObservable = of(undefined);
        openDialogMock.afterClosed.mockReturnValue(afterClosedObservable);

        const observable = service.createDeactivateConfirmDialog(saveMock, discardMock);
        const value = await lastValueFrom(observable);
        expect(value).toEqual(false);
        expect(dialogMock.open).toHaveBeenCalledTimes(1);
        expect(dialogMock.open).toHaveBeenCalledWith(UnsavedChangesComponent);
        expect(openDialogMock.afterClosed).toHaveBeenCalledTimes(1);
        expect(saveMock).not.toHaveBeenCalled();
        expect(discardMock).not.toHaveBeenCalled();
    });
});
