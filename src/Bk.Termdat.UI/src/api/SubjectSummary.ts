import {DomainSummary} from 'api/DomainSummary';

export interface SubjectSummary {
    id: number;
    // Nullable in the backend only for a missing translation; all languages are required when the entity is created.
    name: string;
    domains: DomainSummary[];
}
