import { DOCUMENT_HUB_DOCUMENT_MODAL } from '../document-modal/document-hub-document-modal.token.js';
import type { DocumentHubDocument } from '../viewer/types.js';
import { css, customElement, html, nothing, property } from '@umbraco-cms/backoffice/external/lit';
import type { UmbTableColumn, UmbTableItem } from '@umbraco-cms/backoffice/components';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { umbOpenModal } from '@umbraco-cms/backoffice/modal';

/** Name column of the document list: opens the document in the document modal. */
@customElement('documenthub-name-cell')
export class DocumentHubNameCellElement extends UmbLitElement {
	// Set by umb-table (see UmbTableColumnLayoutElement).
	column?: UmbTableColumn;
	item?: UmbTableItem;

	@property({ attribute: false })
	value?: DocumentHubDocument;

	async #onOpen() {
		if (!this.value) return;
		// Closing the document modal is the normal way out; there is no value to handle.
		await umbOpenModal(this, DOCUMENT_HUB_DOCUMENT_MODAL, { data: { document: this.value } }).catch(() => undefined);
	}

	override render() {
		if (!this.value) return nothing;
		return html`<uui-button
			look="default"
			compact
			label=${this.value.displayName}
			@click=${this.#onOpen}>${this.value.displayName}</uui-button>`;
	}

	static override styles = [
		css`
			uui-button {
				--uui-button-font-weight: 700;
				text-align: left;
			}
		`,
	];
}

export { DocumentHubNameCellElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'documenthub-name-cell': DocumentHubNameCellElement;
	}
}
