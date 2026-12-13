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

/** The DocumentHub collection (from configuration) to load, passed through `<umb-collection .filter>`. */
export interface DocumentHubCollectionFilterModel extends UmbCollectionFilterModel {
	collectionAlias?: string;
}
