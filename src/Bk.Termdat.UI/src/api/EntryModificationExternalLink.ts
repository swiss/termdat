import {ExternalLinkType} from 'api/ExternalLinkType';

export interface EntryModificationExternalLink {
    id?: number;
    url: string;
    type: ExternalLinkType;
}
