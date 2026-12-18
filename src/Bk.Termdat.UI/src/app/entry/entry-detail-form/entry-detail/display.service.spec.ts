import {DisplayMode} from '../../../shared/DisplayMode';
import {DisplayService} from './display.service';

describe('DisplayService', () => {
    let service: DisplayService;

    const localStorageMock = {
        getItem: vi.fn(),
        setItem: vi.fn(),
    };

    beforeEach(() => {
        service = new DisplayService(localStorageMock as unknown as Storage);
    });

    afterEach(() => {
        vi.clearAllMocks();
    });

    it('should set display mode to storage', () => {
        const testValue = DisplayMode.Minimal;
        service.setDisplayMode(testValue);

        expect(localStorageMock.setItem).toHaveBeenCalledTimes(1);
        expect(localStorageMock.setItem).toHaveBeenCalledWith('DisplayMode', testValue);
    });

    it('should get display mode from storage', () => {
        localStorageMock.getItem.mockReturnValueOnce('context');
        const result = service.getDisplayMode();

        expect(result).toBeTruthy();
        expect(localStorageMock.getItem).toHaveBeenCalledTimes(1);
        expect(result).toEqual(DisplayMode.Context);
    });

    it('should return a default value, when no value is stored', () => {
        localStorageMock.getItem.mockReturnValueOnce('');
        const result = service.getDisplayMode();

        expect(result).toBeTruthy();
        expect(localStorageMock.getItem).toHaveBeenCalledTimes(1);
        expect(result).toEqual(DisplayMode.Complete);
    });
});
