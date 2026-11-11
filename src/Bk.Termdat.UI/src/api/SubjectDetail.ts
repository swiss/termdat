import {DomainDetail} from './DomainDetail';

export interface SubjectDetail {
    id: number;
    // Nullable in the backend only for a missing translation; all languages are required when the entity is created.
    name: string;
    domains: DomainDetail[];
    entryCount: number;
    created: Date;
    createdBy: string;
    modified: Date;
    modifiedBy: string;
}
