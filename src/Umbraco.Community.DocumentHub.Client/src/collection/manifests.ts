import {
	DOCUMENT_HUB_COLLECTION_ALIAS,
	DOCUMENT_HUB_COLLECTION_REPOSITORY_ALIAS,
	DOCUMENT_HUB_COLLECTION_TEXT_FILTER_ALIAS,
	DOCUMENT_HUB_COLLECTION_VIEW_ALIAS,
} from '../constants.js';
import { UMB_COLLECTION_ALIAS_CONDITION } from '@umbraco-cms/backoffice/collection';

// One native collection serves every configured DocumentHub collection: the modal passes the
// configured collection alias as filter, so each collection reuses the same repository and view.
export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'repository',
		alias: DOCUMENT_HUB_COLLECTION_REPOSITORY_ALIAS,
		name: 'DocumentHub Collection Repository',
		api: () => import('./document-hub-collection.repository.js'),
	},
	{
		type: 'collection',
		alias: DOCUMENT_HUB_COLLECTION_ALIAS,
		name: 'DocumentHub Collection',
		element: () => import('./document-hub-collection.element.js'),
		api: () => import('./document-hub-collection.context.js'),
		meta: {
			repositoryAlias: DOCUMENT_HUB_COLLECTION_REPOSITORY_ALIAS,
			noItemsLabel: '#documentHub_noDocuments',
		},
	},
	{
		// The native filter field; filtering on name or file name happens on the server.
		type: 'collectionTextFilter',
		kind: 'default',
		alias: DOCUMENT_HUB_COLLECTION_TEXT_FILTER_ALIAS,
		name: 'DocumentHub Collection Text Filter',
		conditions: [
			{
				alias: UMB_COLLECTION_ALIAS_CONDITION,
				match: DOCUMENT_HUB_COLLECTION_ALIAS,
			},
		],
	},
	{
		type: 'collectionView',
		alias: DOCUMENT_HUB_COLLECTION_VIEW_ALIAS,
		name: 'DocumentHub Collection List View',
		element: () => import('./document-hub-collection-view.element.js'),
		weight: 100,
		meta: {
			label: '#documentHub_listView',
			icon: 'icon-list',
			pathName: 'list',
		},
		conditions: [
			{
				alias: UMB_COLLECTION_ALIAS_CONDITION,
				match: DOCUMENT_HUB_COLLECTION_ALIAS,
			},
		],
	},
];
