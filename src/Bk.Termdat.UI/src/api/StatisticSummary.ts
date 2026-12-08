export interface StatisticSummary {
    // Nullable in the backend for summaries built before saving; returned statistics always have an id.
    id: number;
    searchText: string;
    numberOfSearches: number;
    languages: string;
    searchFields: string;
    dateLastSearch: Date;
}
