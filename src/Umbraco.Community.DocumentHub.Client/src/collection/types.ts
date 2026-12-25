import type { UmbCollectionFilterModel, UmbCollectionItemModel } from '@umbraco-cms/backoffice/collection';

/** A document as an item of the native Umbraco collection. */
export interface DocumentHubCollectionItemModel extends UmbCollectionItemModel {
	name: string;
	fileName: string;
	mimeType: string;
	size: number | null;
	created: string | null;
	modified: string | null;
	sourceUrl: string | null;
}

/**
 * The filter of the native collection. `collectionAlias` (the configured DocumentHub collection) is passed through
 * `<umb-collection .filter>`; `filter` is the text filter; `orderBy`/`orderDirection` hold a DocumentSortField and
 * DocumentSortDirection, starting at the collection's configured default.
 */
export interface DocumentHubCollectionFilterModel extends UmbCollectionFilterModel {
	collectionAlias?: string;
	orderBy?: string;
	orderDirection?: string;
}
