import { DocumentHubApi } from '../api/document-hub.api.js';
import type { DocumentCollectionResponseModel, DocumentHubConfigurationResponseModel } from '../api/types.js';
import type { DocumentHubCollectionFilterModel } from '../collection/types.js';
import { DOCUMENT_HUB_COLLECTION_ALIAS, DOCUMENT_HUB_DEFAULT_ICON, DOCUMENT_HUB_DEFAULT_TITLE } from '../constants.js';
import type { DocumentHubModalData, DocumentHubModalValue } from './document-hub-modal.token.js';
import { css, customElement, html, nothing, repeat, state } from '@umbraco-cms/backoffice/external/lit';
import type { UmbCollectionConfiguration } from '@umbraco-cms/backoffice/collection';
import { UmbModalBaseElement } from '@umbraco-cms/backoffice/modal';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';

type LoadState = 'loading' | 'error' | 'ready';

/**
 * The DocumentHub overlay: one tab per configured collection, each rendered by the same native collection.
 */
@customElement('documenthub-modal')
export class DocumentHubModalElement extends UmbModalBaseElement<DocumentHubModalData, DocumentHubModalValue> {
	@state()
	private _state: LoadState = 'loading';

	@state()
	private _configuration?: DocumentHubConfigurationResponseModel;

	@state()
	private _activeCollectionAlias?: string;

	#api = new DocumentHubApi(this);

	// <umb-collection> reloads when it gets a new config or filter object, so each collection keeps one of each.
	#collectionInputs = new Map<string, { config: UmbCollectionConfiguration; filter: DocumentHubCollectionFilterModel }>();

	override connectedCallback() {
		super.connectedCallback();
		this.#loadConfiguration();
	}

	async #loadConfiguration() {
		this._state = 'loading';
		// This modal shows its own error state, so the generic notification is not needed.
		const { data } = await this.#api.getConfiguration({ disableNotifications: true });
		if (!data) {
			this._state = 'error';
			return;
		}

		this._configuration = data;
		this.#collectionInputs.clear();
		const stillExists = data.collections.some((c) => c.alias === this._activeCollectionAlias);
		this._activeCollectionAlias = stillExists ? this._activeCollectionAlias : data.collections[0]?.alias;
		this._state = 'ready';
	}

	#onClose() {
		this._rejectModal();
	}

	override render() {
		const title = this._configuration?.title || DOCUMENT_HUB_DEFAULT_TITLE;
		return html`
			<umb-body-layout>
				<div id="header" slot="header">
					<umb-icon name=${this._configuration?.icon || DOCUMENT_HUB_DEFAULT_ICON}></umb-icon>
					<h3>${title}</h3>
				</div>
				${this.#renderNavigation()} ${this.#renderBody()}
				<uui-button
					slot="actions"
					label=${this.localize.term('general_close')}
					@click=${this.#onClose}></uui-button>
			</umb-body-layout>
		`;
	}

	#renderNavigation() {
		const collections = this._configuration?.collections ?? [];
		if (this._state !== 'ready' || collections.length < 2) return nothing;

		return html`
			<uui-tab-group slot="navigation">
				${repeat(
					collections,
					(collection) => collection.alias,
					(collection) => html`
						<uui-tab
							label=${collection.name}
							.active=${collection.alias === this._activeCollectionAlias}
							@click=${() => (this._activeCollectionAlias = collection.alias)}>
							${collection.name}
						</uui-tab>
					`,
				)}
			</uui-tab-group>
		`;
	}

	#renderBody() {
		switch (this._state) {
			case 'loading':
				return html`<div id="state"><uui-loader></uui-loader></div>`;
			case 'error':
				return html`
					<div id="state" role="alert">
						<h4>${this.localize.term('documentHub_loadErrorTitle')}</h4>
						<p>${this.localize.term('documentHub_loadErrorDescription')}</p>
						<uui-button
							look="secondary"
							label=${this.localize.term('documentHub_retry')}
							@click=${this.#loadConfiguration}></uui-button>
					</div>
				`;
			case 'ready': {
				const collection = this._configuration?.collections.find((c) => c.alias === this._activeCollectionAlias);
				if (!collection) {
					return html`
						<div id="state">
							<h4>${this.localize.term('documentHub_noCollectionsTitle')}</h4>
							<p>${this.localize.term('documentHub_noCollectionsDescription')}</p>
						</div>
					`;
				}
				return this.#renderCollection(collection);
			}
		}
	}

	#renderCollection(collection: DocumentCollectionResponseModel) {
		// One element per collection alias, so switching tabs never mixes the state of two collections.
		return repeat(
			[collection],
			(c) => c.alias,
			(c) => {
				const inputs = this.#getCollectionInputs(c);
				return html`
					<umb-collection
						alias=${DOCUMENT_HUB_COLLECTION_ALIAS}
						.config=${inputs.config}
						.filter=${inputs.filter}></umb-collection>
				`;
			},
		);
	}

	#getCollectionInputs(collection: DocumentCollectionResponseModel) {
		let inputs = this.#collectionInputs.get(collection.alias);
		if (!inputs) {
			inputs = {
				config: {
					pageSize: 50,
					orderBy: collection.sortBy,
					orderDirection: collection.sortDirection,
					hideItemActions: true,
					hideCollectionActions: true,
				},
				filter: { collectionAlias: collection.alias },
			};
			this.#collectionInputs.set(collection.alias, inputs);
		}
		return inputs;
	}

	static override styles = [
		UmbTextStyles,
		css`
			#header {
				display: flex;
				align-items: center;
				gap: var(--uui-size-space-3);
				min-width: 0;
			}

			#header h3 {
				margin: 0;
				font-size: var(--uui-type-h5-size);
				overflow: hidden;
				text-overflow: ellipsis;
				white-space: nowrap;
			}

			#state {
				display: flex;
				flex-direction: column;
				align-items: center;
				justify-content: center;
				text-align: center;
				min-height: 200px;
				gap: var(--uui-size-space-3);
			}

			umb-collection {
				display: block;
				height: 100%;
			}
		`,
	];
}

export { DocumentHubModalElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'documenthub-modal': DocumentHubModalElement;
	}
}
