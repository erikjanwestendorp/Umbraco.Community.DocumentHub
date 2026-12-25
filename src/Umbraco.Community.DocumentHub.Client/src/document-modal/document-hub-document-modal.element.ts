import { downloadDocument, getContentErrorTerm, DocumentHubDocumentContentLoader } from '../viewer/document-content.js';
import { getSafeSourceUrl } from '../viewer/safe-source-url.js';
import { resolveDocumentViewer } from '../viewer/resolve-document-viewer.js';
import type { DocumentHubViewerElement, ManifestDocumentHubViewer } from '../viewer/types.js';
import type { DocumentHubDocumentModalData, DocumentHubDocumentModalValue } from './document-hub-document-modal.token.js';
import { css, customElement, html, nothing, state } from '@umbraco-cms/backoffice/external/lit';
import { createExtensionElement } from '@umbraco-cms/backoffice/extension-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UmbModalBaseElement } from '@umbraco-cms/backoffice/modal';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';

/**
 * Shows one document with the viewer that matches it, on top of the DocumentHub modal.
 * Closing it returns to the DocumentHub modal, which keeps its collection, page and view.
 */
@customElement('documenthub-document-modal')
export class DocumentHubDocumentModalElement extends UmbModalBaseElement<
	DocumentHubDocumentModalData,
	DocumentHubDocumentModalValue
> {
	@state()
	private _viewerElement?: DocumentHubViewerElement;

	@state()
	private _viewerResolved = false;

	@state()
	private _downloading = false;

	@state()
	private _downloadError?: string;

	#content?: DocumentHubDocumentContentLoader;
	#viewerAlias?: string;

	override connectedCallback() {
		super.connectedCallback();
		const document = this.data?.document;
		if (!document) return;

		this.#content = new DocumentHubDocumentContentLoader(this, document);
		this.observe(
			umbExtensionsRegistry.byType('documentHubViewer'),
			(viewers) => this.#resolveViewer(viewers as Array<ManifestDocumentHubViewer>),
			'_observeDocumentHubViewers',
		);
	}

	async #resolveViewer(viewers: Array<ManifestDocumentHubViewer>) {
		const document = this.data?.document;
		if (!document) return;

		const manifest = resolveDocumentViewer(viewers, document);
		if (manifest?.alias === this.#viewerAlias && this._viewerResolved) return;
		this.#viewerAlias = manifest?.alias;

		if (!manifest) {
			this._viewerElement = undefined;
			this._viewerResolved = true;
			return;
		}

		const element = await createExtensionElement(manifest);
		// Another viewer may have been registered while this one was loading.
		if (this.#viewerAlias !== manifest.alias) return;

		if (element) {
			element.document = document;
			element.content = this.#content;
		}
		this._viewerElement = element;
		this._viewerResolved = true;
	}

	async #onDownload() {
		const document = this.data?.document;
		if (!document || !this.#content) return;
		this._downloading = true;
		this._downloadError = undefined;
		try {
			await downloadDocument(this.#content, document);
		} catch (error) {
			this._downloadError = getContentErrorTerm(error);
		} finally {
			this._downloading = false;
		}
	}

	#onClose() {
		this._rejectModal();
	}

	override render() {
		const document = this.data?.document;
		if (!document) return nothing;
		const sourceUrl = getSafeSourceUrl(document.sourceUrl);

		return html`
			<umb-body-layout>
				<div id="header" slot="header">
					<h3 title=${document.displayName}>${document.displayName}</h3>
					<span id="file-name">${document.fileName}</span>
				</div>
				${this.#renderViewer()}
				${this._downloadError
					? html`<span slot="footer-info" role="alert">${this.localize.term(this._downloadError)}</span>`
					: nothing}
				${sourceUrl
					? html`<uui-button
							slot="actions"
							look="secondary"
							href=${sourceUrl}
							target="_blank"
							label=${this.localize.term('documentHub_openSource')}></uui-button>`
					: nothing}
				${this._viewerElement
					? html`<uui-button
							slot="actions"
							look="secondary"
							label=${this.localize.term('documentHub_download')}
							.state=${this._downloading ? 'waiting' : undefined}
							@click=${this.#onDownload}></uui-button>`
					: nothing}
				<uui-button slot="actions" label=${this.localize.term('general_close')} @click=${this.#onClose}></uui-button>
			</umb-body-layout>
		`;
	}

	#renderViewer() {
		if (!this._viewerResolved) return html`<div class="state"><uui-loader></uui-loader></div>`;
		if (this._viewerElement) return html`<uui-box>${this._viewerElement}</uui-box>`;

		return html`
			<div class="state">
				<h4>${this.localize.term('documentHub_noViewerTitle')}</h4>
				<p>${this.localize.term('documentHub_noViewerDescription')}</p>
				<uui-button
					look="primary"
					label=${this.localize.term('documentHub_download')}
					.state=${this._downloading ? 'waiting' : undefined}
					@click=${this.#onDownload}></uui-button>
			</div>
		`;
	}

	static override styles = [
		UmbTextStyles,
		css`
			#header {
				display: flex;
				align-items: baseline;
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

			#file-name {
				color: var(--uui-color-text-alt);
				font-size: var(--uui-type-small-size);
				white-space: nowrap;
			}

			.state {
				display: flex;
				flex-direction: column;
				align-items: center;
				justify-content: center;
				text-align: center;
				min-height: 200px;
				gap: var(--uui-size-space-3);
			}
		`,
	];
}

export { DocumentHubDocumentModalElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'documenthub-document-modal': DocumentHubDocumentModalElement;
	}
}
