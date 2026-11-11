import {AdminInfoSummary} from './AdminInfoSummary';

export interface AdminInfoDetail extends AdminInfoSummary {
    // Optional in AdminInfoSummary for new admin infos; stored ones always have an id.
    id: number;
    entryCount: number;
    created: Date;
    createdBy: string;
    modified: Date;
    modifiedBy: string;
}
