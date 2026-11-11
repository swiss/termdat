export interface NewsItemModification {
    id?: number;
    isEnabled: boolean;
    validFrom: Date;
    validTo: Date;
    sortIndex?: number;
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
    created?: Date;
    createdBy?: string;
    modified?: Date;
    modifiedBy?: string;
}
