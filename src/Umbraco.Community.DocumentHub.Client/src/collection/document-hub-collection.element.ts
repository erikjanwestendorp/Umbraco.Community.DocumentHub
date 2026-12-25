import type { DocumentHubCollectionContext } from './document-hub-collection.context.js';
import type { DocumentHubCollectionFilterModel } from './types.js';
import { customElement, html, state } from '@umbraco-cms/backoffice/external/lit';
import { UMB_COLLECTION_CONTEXT, UmbCollectionDefaultElement } from '@umbraco-cms/backoffice/collection';

/**
 * The native default collection, with an error state when the document source fails and its own empty state
 * when a text filter matches nothing.
 */
@customElement('documenthub-collection')
export class DocumentHubCollectionElement extends UmbCollectionDefaultElement {
	@state()
	private _loadFailed = false;

	@state()
	private _filtered = false;

	#context?: DocumentHubCollectionContext;

	constructor() {
		super();
		this.consumeContext(UMB_COLLECTION_CONTEXT, (context) => {
			this.#context = context as unknown as DocumentHubCollectionContext | undefined;
			this.observe(this.#context?.loadFailed, (failed) => (this._loadFailed = failed ?? false), '_observeLoadFailed');
			this.observe(
				this.#context?.filter,
				(filter) => (this._filtered = !!(filter as DocumentHubCollectionFilterModel | undefined)?.filter?.trim()),
				'_observeTextFilter',
			);
		});
	}

	#onRetry() {
		this.#context?.loadCollection();
	}

	protected override _renderEmptyState() {
		if (!this._loadFailed) {
			if (!this._filtered) return super._renderEmptyState();
			return html`
				<div id="empty-state" class="uui-text">
					<h4>${this.localize.term('documentHub_noMatchingDocuments')}</h4>
				</div>
			`;
		}

		return html`
			<div id="empty-state" class="uui-text" role="alert">
				<h4>${this.localize.term('documentHub_collectionErrorTitle')}</h4>
				<p>${this.localize.term('documentHub_collectionErrorDescription')}</p>
				<uui-button
					look="secondary"
					label=${this.localize.term('documentHub_retry')}
					@click=${this.#onRetry}></uui-button>
			</div>
		`;
	}
}

export { DocumentHubCollectionElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'documenthub-collection': DocumentHubCollectionElement;
	}
}
