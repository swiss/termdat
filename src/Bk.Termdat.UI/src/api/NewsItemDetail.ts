export interface NewsItemDetail {
    id: number;
    isEnabled: boolean;
    validFrom: Date;
    validTo: Date;
    sortIndex: number;
    title: string;
    text: string;
    titleDe: string;
    titleFr: string;
    titleIt: string;
    titleRm: string;
    titleEn: string;
    textDe: string;
    textFr: string;
    textIt: string;
    textRm: string;
    textEn: string;
    canMoveUp: boolean;
    canMoveDown: boolean;
    created?: Date;
    createdBy?: string;
    modified?: Date;
    modifiedBy?: string;
}
