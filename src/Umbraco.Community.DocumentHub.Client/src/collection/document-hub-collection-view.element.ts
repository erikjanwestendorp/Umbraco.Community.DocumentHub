import type { DocumentHubDocument } from '../viewer/types.js';
import type { DocumentHubCollectionFilterModel, DocumentHubCollectionItemModel } from './types.js';
import './document-hub-name-cell.element.js';
import { css, customElement, html, state } from '@umbraco-cms/backoffice/external/lit';
import { UMB_COLLECTION_CONTEXT } from '@umbraco-cms/backoffice/collection';
import type { UmbTableColumn, UmbTableConfig, UmbTableItem } from '@umbraco-cms/backoffice/components';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { formatBytes } from '@umbraco-cms/backoffice/utils';

/** Lists the documents of the current DocumentHub collection. Used for every collection. */
@customElement('documenthub-collection-view')
export class DocumentHubCollectionViewElement extends UmbLitElement {
	@state()
	private _tableItems: Array<UmbTableItem> = [];

	#tableConfig: UmbTableConfig = { allowSelection: false };

	#tableColumns: Array<UmbTableColumn> = [];

	#collectionAlias?: string;

	constructor() {
		super();
		this.#tableColumns = [
			{ name: this.localize.term('documentHub_columnName'), alias: 'name', elementName: 'documenthub-name-cell' },
			{ name: this.localize.term('documentHub_columnFileName'), alias: 'fileName' },
			{ name: this.localize.term('documentHub_columnSize'), alias: 'size', align: 'right' },
			{ name: this.localize.term('documentHub_columnModified'), alias: 'modified' },
		];

		this.consumeContext(UMB_COLLECTION_CONTEXT, (context) => {
			this.#collectionAlias = (context?.getFilter() as DocumentHubCollectionFilterModel | undefined)?.collectionAlias;
			this.observe(
				context?.items,
				(items) => this.#createTableItems((items ?? []) as Array<DocumentHubCollectionItemModel>),
				'_observeDocumentHubItems',
			);
		});
	}

	#createTableItems(items: Array<DocumentHubCollectionItemModel>) {
		this._tableItems = items.map((item) => ({
			id: item.unique,
			icon: this.#getIcon(item),
			data: [
				{ columnAlias: 'name', value: this.#toDocument(item) },
				{ columnAlias: 'fileName', value: item.fileName },
				{ columnAlias: 'size', value: item.size === null ? '' : formatBytes(item.size) },
				{
					columnAlias: 'modified',
					value: item.modified
						? this.localize.date(item.modified, { dateStyle: 'medium', timeStyle: 'short' })
						: '',
				},
			],
		}));
	}

	#toDocument(item: DocumentHubCollectionItemModel): DocumentHubDocument | undefined {
		if (!this.#collectionAlias) return undefined;
		return {
			collectionAlias: this.#collectionAlias,
			id: item.unique,
			fileName: item.fileName,
			displayName: item.name,
			mimeType: item.mimeType,
			size: item.size,
			created: item.created,
			modified: item.modified,
			sourceUrl: item.sourceUrl,
		};
	}

	#getIcon(item: DocumentHubCollectionItemModel) {
		if (item.mimeType.startsWith('text/')) return 'icon-article';
		return 'icon-document';
	}

	override render() {
		return html`
			<umb-table .config=${this.#tableConfig} .columns=${this.#tableColumns} .items=${this._tableItems}></umb-table>
		`;
	}

	static override styles = [
		css`
			:host {
				display: block;
			}
		`,
	];
}

export { DocumentHubCollectionViewElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'documenthub-collection-view': DocumentHubCollectionViewElement;
	}
}
