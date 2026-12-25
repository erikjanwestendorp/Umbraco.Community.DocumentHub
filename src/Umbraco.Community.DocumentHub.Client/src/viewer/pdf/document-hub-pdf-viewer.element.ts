import { downloadDocument, getContentErrorTerm } from '../document-content.js';
import type { DocumentHubDocument, DocumentHubDocumentContent, DocumentHubViewerElement } from '../types.js';
import { hasPdfSignature } from './pdf-signature.js';
import { css, customElement, html, property, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';

type ViewState = 'loading' | 'inline' | 'unavailable' | 'error';

/**
 * Shows PDFs inline with the browser's own PDF viewer. The PDF is downloaded through the authenticated
 * DocumentHub API and shown from a local blob URL, so the viewer never talks to the source and no
 * security header is bypassed. Without a built-in PDF viewer, only a download is offered.
 */
@customElement('documenthub-pdf-viewer')
export class DocumentHubPdfViewerElement extends UmbLitElement implements DocumentHubViewerElement {
	@property({ attribute: false })
	document?: DocumentHubDocument;

	@property({ attribute: false })
	content?: DocumentHubDocumentContent;

	@state()
	private _errorTerm = 'documentHub_contentError';

	@state()
	private _state: ViewState = 'loading';

	@state()
	private _url?: string;

	#loadId = 0;

	protected override updated(changed: Map<PropertyKey, unknown>) {
		if (changed.has('content')) this.#load();
	}

	override disconnectedCallback() {
		super.disconnectedCallback();
		this.#revoke();
	}

	async #load() {
		const loadId = ++this.#loadId;
		this.#revoke();
		this._state = 'loading';
		if (!this.content) return;

		if (navigator.pdfViewerEnabled === false) {
			this._state = 'unavailable';
			return;
		}

		try {
			const blob = await this.content.getBlob();
			// Only real PDFs are handed to the browser's PDF viewer.
			if (!(await hasPdfSignature(blob))) throw new Error('Not a PDF.');
			if (loadId !== this.#loadId) return;
			this._url = URL.createObjectURL(new Blob([blob], { type: 'application/pdf' }));
			this._state = 'inline';
		} catch (error) {
			if (loadId !== this.#loadId) return;
			this._errorTerm = getContentErrorTerm(error);
			this._state = 'error';
		}
	}

	#revoke() {
		if (this._url) URL.revokeObjectURL(this._url);
		this._url = undefined;
	}

	async #onDownload() {
		if (this.content && this.document) await downloadDocument(this.content, this.document).catch(() => undefined);
	}

	#renderDownload(message: string) {
		return html`
			<div class="fallback">
				<p>${message}</p>
				<uui-button look="primary" label=${this.localize.term('documentHub_download')} @click=${this.#onDownload}></uui-button>
			</div>
		`;
	}

	override render() {
		switch (this._state) {
			case 'loading':
				return html`<uui-loader></uui-loader>`;
			case 'error':
				return html`<p role="alert">${this.localize.term(this._errorTerm)}</p>`;
			case 'unavailable':
				return this.#renderDownload(this.localize.term('documentHub_pdfUnavailable'));
			case 'inline':
				// The content of <object> is shown by browsers that cannot display the PDF.
				return html`
					<object type="application/pdf" data=${this._url ?? ''} title=${this.document?.displayName ?? ''}>
						${this.#renderDownload(this.localize.term('documentHub_pdfUnavailable'))}
					</object>
				`;
		}
	}

	static override styles = [
		css`
			:host {
				display: block;
			}

			object {
				display: block;
				width: 100%;
				height: calc(100vh - 220px);
				min-height: 400px;
				border: 0;
			}

			.fallback {
				display: flex;
				flex-direction: column;
				align-items: center;
				gap: var(--uui-size-space-3);
				text-align: center;
			}
		`,
	];
}

export { DocumentHubPdfViewerElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'documenthub-pdf-viewer': DocumentHubPdfViewerElement;
	}
}
