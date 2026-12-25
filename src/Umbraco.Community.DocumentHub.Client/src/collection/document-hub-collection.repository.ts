import { DocumentHubApi } from '../api/document-hub.api.js';
import { DOCUMENT_HUB_DOCUMENT_ENTITY_TYPE } from '../constants.js';
import { toDocumentListQuery } from './document-hub-sort.js';
import type { DocumentHubCollectionFilterModel, DocumentHubCollectionItemModel } from './types.js';
import type { UmbCollectionRepository } from '@umbraco-cms/backoffice/collection';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UmbRepositoryBase } from '@umbraco-cms/backoffice/repository';

/**
 * Loads the documents of one configured DocumentHub collection.
 * The server filters and sorts (with the collection's default as fallback) and returns the whole list;
 * paging happens here.
 */
export class DocumentHubCollectionRepository
	extends UmbRepositoryBase
	implements UmbCollectionRepository<DocumentHubCollectionItemModel, DocumentHubCollectionFilterModel>
{
	#api: DocumentHubApi;

	constructor(host: UmbControllerHost) {
		super(host);
		this.#api = new DocumentHubApi(host);
	}

	async requestCollection(filter: DocumentHubCollectionFilterModel) {
		if (!filter.collectionAlias) {
			return { data: { items: [], total: 0 } };
		}

		// The collection shows its own error state (see DocumentHubCollectionContext), so no notification.
		const { data, error } = await this.#api.getDocuments(filter.collectionAlias, toDocumentListQuery(filter), {
			disableNotifications: true,
		});
		if (!data) return { error };

		const skip = filter.skip ?? 0;
		const take = filter.take ?? data.items.length;

		const items: Array<DocumentHubCollectionItemModel> = data.items.slice(skip, skip + take).map((document) => ({
			unique: document.id,
			entityType: DOCUMENT_HUB_DOCUMENT_ENTITY_TYPE,
			name: document.displayName,
			fileName: document.fileName,
			mimeType: document.mimeType,
			size: document.size,
			created: document.created,
			modified: document.modified,
			sourceUrl: document.sourceUrl,
		}));

		return { data: { items, total: data.total } };
	}
}

export { DocumentHubCollectionRepository as api };
