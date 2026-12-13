import type { DocumentHubCollectionFilterModel, DocumentHubCollectionItemModel } from './types.js';
import { UmbDefaultCollectionContext } from '@umbraco-cms/backoffice/collection';
import { UmbBooleanState } from '@umbraco-cms/backoffice/observable-api';

/**
 * The default collection context ignores failed requests, which would show "no documents" when a source fails.
 * This context remembers whether the last request failed, so the collection can show an error state instead.
 */
export class DocumentHubCollectionContext extends UmbDefaultCollectionContext<
	DocumentHubCollectionItemModel,
	DocumentHubCollectionFilterModel
> {
	#loadFailed = new UmbBooleanState(false);
	readonly loadFailed = this.#loadFailed.asObservable();

	#latestRequestId = 0;

	protected override async _requestCollection() {
		await this._init;
		if (!this._configured) this._configure();
		if (!this._repository) throw new Error('DocumentHub collection repository is missing.');

		const requestId = ++this.#latestRequestId;
		this._loading.setValue(true);
		try {
			const { data, error } = await this._repository.requestCollection(this.getFilter());
			if (requestId !== this.#latestRequestId) return;

			this.#loadFailed.setValue(!!error || !data);
			this._setCollectionData(data ?? { items: [], total: 0 });
		} finally {
			if (requestId === this.#latestRequestId) this._loading.setValue(false);
		}
	}
}

export { DocumentHubCollectionContext as api };
