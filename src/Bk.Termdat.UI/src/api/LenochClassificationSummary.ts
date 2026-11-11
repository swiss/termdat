export interface LenochClassificationSummary {
    id: number;
    code: string;
    // Nullable in the backend only for a missing translation; all languages are required when the entity is created.
    name: string;
}
