import type { DocumentHubDocument } from '../viewer/types.js';
import { DOCUMENT_HUB_SORT_COLUMNS, getSortFieldOfColumn, isDocumentSortField } from './document-hub-sort.js';
import type { DocumentHubCollectionFilterModel, DocumentHubCollectionItemModel } from './types.js';
import './document-hub-name-cell.element.js';
import { css, customElement, html, state } from '@umbraco-cms/backoffice/external/lit';
import { UMB_COLLECTION_CONTEXT } from '@umbraco-cms/backoffice/collection';
import type {
	UmbTableColumn,
	UmbTableConfig,
	UmbTableElement,
	UmbTableItem,
	UmbTableOrderedEvent,
} from '@umbraco-cms/backoffice/components';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { formatBytes } from '@umbraco-cms/backoffice/utils';

/**
 * Lists the documents of the current DocumentHub collection. Used for every collection.
 * Every column header sorts; the sort order lives in the collection filter, so it is remembered with it.
 */
@customElement('documenthub-collection-view')
export class DocumentHubCollectionViewElement extends UmbLitElement {
	@state()
	private _tableItems: Array<UmbTableItem> = [];

	@state()
	private _orderingColumn = '';

	@state()
	private _orderingDesc = false;

	#tableConfig: UmbTableConfig = { allowSelection: false };

	#collectionContext?: typeof UMB_COLLECTION_CONTEXT.TYPE;

	#tableColumns: Array<UmbTableColumn> = [];

	#collectionAlias?: string;

	constructor() {
		super();
		this.#tableColumns = [
			{
				name: this.localize.term('documentHub_columnName'),
				alias: DOCUMENT_HUB_SORT_COLUMNS.Name,
				elementName: 'documenthub-name-cell',
				allowSorting: true,
			},
			{ name: this.localize.term('documentHub_columnFileName'), alias: DOCUMENT_HUB_SORT_COLUMNS.FileName, allowSorting: true },
			{
				name: this.localize.term('documentHub_columnSize'),
				alias: DOCUMENT_HUB_SORT_COLUMNS.Size,
				align: 'right',
				allowSorting: true,
			},
			{ name: this.localize.term('documentHub_columnModified'), alias: DOCUMENT_HUB_SORT_COLUMNS.Modified, allowSorting: true },
		];

		this.consumeContext(UMB_COLLECTION_CONTEXT, (context) => {
			this.#collectionContext = context;
			this.#collectionAlias = (context?.getFilter() as DocumentHubCollectionFilterModel | undefined)?.collectionAlias;
			this.observe(
				context?.filter,
				(filter) => {
					const { orderBy, orderDirection } = (filter ?? {}) as DocumentHubCollectionFilterModel;
					this._orderingColumn = isDocumentSortField(orderBy) ? DOCUMENT_HUB_SORT_COLUMNS[orderBy] : '';
					this._orderingDesc = orderDirection === 'Descending';
				},
				'_observeDocumentHubOrdering',
			);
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

	#onOrdered(event: UmbTableOrderedEvent) {
		const table = event.target as UmbTableElement;
		const orderBy = getSortFieldOfColumn(table.orderingColumn);
		if (!orderBy) return;
		this.#collectionContext?.setFilter({
			orderBy,
			orderDirection: table.orderingDesc ? 'Descending' : 'Ascending',
		} as Partial<DocumentHubCollectionFilterModel>);
	}

	#getIcon(item: DocumentHubCollectionItemModel) {
		if (item.mimeType.startsWith('text/')) return 'icon-article';
		return 'icon-document';
	}

	override render() {
		return html`
			<umb-table
				.config=${this.#tableConfig}
				.columns=${this.#tableColumns}
				.items=${this._tableItems}
				.orderingColumn=${this._orderingColumn}
				.orderingDesc=${this._orderingDesc}
				@ordered=${this.#onOrdered}></umb-table>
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
