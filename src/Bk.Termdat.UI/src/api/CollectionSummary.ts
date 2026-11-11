export interface CollectionSummary {
    id: number;
    code: string;
    // Nullable in the backend only for a missing translation; all languages are required when the entity is created.
    name: string;
    classification?: string;
    isObsolete: boolean;
    deleted: boolean;
    active: boolean;
    activeApi: boolean;
    exportLindas: boolean;
}
