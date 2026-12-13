import { DocumentHubApi } from '../api/document-hub.api.js';
import { DOCUMENT_HUB_DEFAULT_ICON, DOCUMENT_HUB_DEFAULT_TITLE } from '../constants.js';
import { DOCUMENT_HUB_MODAL } from '../modal/document-hub-modal.token.js';
import { customElement, html, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbHeaderAppButtonElement } from '@umbraco-cms/backoffice/components';
import { umbOpenModal } from '@umbraco-cms/backoffice/modal';

/**
 * Header app button that opens the DocumentHub modal on top of the current backoffice view.
 * Title and icon come from the configuration (`Umbraco:DocumentHub`).
 */
@customElement('documenthub-header-app')
export class DocumentHubHeaderAppElement extends UmbHeaderAppButtonElement {
	@state()
	private _title = DOCUMENT_HUB_DEFAULT_TITLE;

	@state()
	private _icon = DOCUMENT_HUB_DEFAULT_ICON;

	#api = new DocumentHubApi(this);

	override connectedCallback() {
		super.connectedCallback();
		this.#loadConfiguration();
	}

	async #loadConfiguration() {
		// Failures are shown in the modal, not on every backoffice page load.
		const { data } = await this.#api.getConfiguration({ disableNotifications: true });
		if (!data) return;
		this._title = data.title || DOCUMENT_HUB_DEFAULT_TITLE;
		this._icon = data.icon || DOCUMENT_HUB_DEFAULT_ICON;
	}

	async #onClick() {
		// Rejecting (closing) the modal is the normal way out; there is no value to handle.
		await umbOpenModal(this, DOCUMENT_HUB_MODAL, { data: {} }).catch(() => undefined);
	}

	override render() {
		return html`
			<uui-button look="primary" label=${this._title} title=${this._title} compact @click=${this.#onClick}>
				<umb-icon name=${this._icon}></umb-icon>
			</uui-button>
		`;
	}

	static override styles = UmbHeaderAppButtonElement.styles;
}

export { DocumentHubHeaderAppElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'documenthub-header-app': DocumentHubHeaderAppElement;
	}
}
