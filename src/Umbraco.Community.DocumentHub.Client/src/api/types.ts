// Shapes of the DocumentHub Management API (see Api/Models in the server project).

export type DocumentSortField = 'Name' | 'Modified';
export type DocumentSortDirection = 'Ascending' | 'Descending';

export interface DocumentCollectionResponseModel {
	alias: string;
	name: string;
	sortBy: DocumentSortField;
	sortDirection: DocumentSortDirection;
}

export interface DocumentHubConfigurationResponseModel {
	title: string;
	icon: string;
	collections: Array<DocumentCollectionResponseModel>;
}

export interface DocumentResponseModel {
	id: string;
	fileName: string;
	displayName: string;
	mimeType: string;
	size: number | null;
	created: string | null;
	modified: string | null;
	sourceUrl: string | null;
}

export interface DocumentListResponseModel {
	total: number;
	items: Array<DocumentResponseModel>;
}
