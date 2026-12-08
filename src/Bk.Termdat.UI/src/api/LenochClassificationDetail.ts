export interface LenochClassificationDetail {
    id: number;
    // Nullable in the backend only for a missing translation; all languages are required when the entity is created.
    name: string;
    code: string;
    entryCount: number;
    subject?: string;
    domain?: string;
}
