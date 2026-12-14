import {Reliability} from 'api/Reliability';
import {Status} from 'api/Status';

export interface EntryHeaderModification {
    ids: number[];
    status: Status | null;
    reliability: Reliability | null;
    officeId: number | null;
    collectionId: number | null;
    subjectIds?: (number | null)[];
    domainIds?: number[];
    replaceSubjects?: boolean;
}
