import { DocumentHubApi } from '../../api/document-hub.api.js';
import { DOCUMENT_HUB_DOCUMENT_MODAL } from '../../document-modal/document-hub-document-modal.token.js';
import { downloadDocument, getContentErrorTerm } from '../document-content.js';
import type { DocumentHubDocument, DocumentHubDocumentContent, DocumentHubViewerElement } from '../types.js';
import { MARKDOWN_MAX_LENGTH, renderMarkdown } from './render-markdown.js';
import { css, customElement, html, nothing, property, query, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { umbOpenModal } from '@umbraco-cms/backoffice/modal';

type ViewState = 'loading' | 'ready' | 'too-large' | 'error';

/**
 * Renders Markdown documents as sanitized HTML (see renderMarkdown for the link and image rules).
 * Relative links open the linked document of the same collection in another document modal;
 * relative images are loaded through the authenticated DocumentHub API.
 */
@customElement('documenthub-markdown-viewer')
export class DocumentHubMarkdownViewerElement extends UmbLitElement implements DocumentHubViewerElement {
	@property({ attribute: false })
	document?: DocumentHubDocument;

	@property({ attribute: false })
	content?: DocumentHubDocumentContent;

	@state()
	private _errorTerm = 'documentHub_contentError';

	@state()
	private _state: ViewState = 'loading';

	@state()
	private _linkError = false;

	@query('#markdown')
	private _container?: HTMLElement;

	#api = new DocumentHubApi(this);
	#fragment?: DocumentFragment;
	#objectUrls: Array<string> = [];
	#loadId = 0;

	protected override updated(changed: Map<PropertyKey, unknown>) {
		if (changed.has('content') || changed.has('document')) {
			this.#load();
			return;
		}
		if (this.#fragment && this._container) {
			this._container.replaceChildren(this.#fragment);
			this.#fragment = undefined;
		}
	}

	override disconnectedCallback() {
		super.disconnectedCallback();
		this.#revokeObjectUrls();
	}

	async #load() {
		const loadId = ++this.#loadId;
		this.#revokeObjectUrls();
		this._state = 'loading';
		this._linkError = false;
		if (!this.content || !this.document) return;

		try {
			const blob = await this.content.getBlob();
			if (loadId !== this.#loadId) return;
			if (blob.size > MARKDOWN_MAX_LENGTH) {
				this._state = 'too-large';
				return;
			}

			const { fragment, documentImages } = renderMarkdown(await blob.text(), this.document.id);
			if (loadId !== this.#loadId) return;
			this.#fragment = fragment;
			this._state = 'ready';
			for (const image of documentImages) this.#loadImage(image.element, image.id, loadId);
		} catch (error) {
			if (loadId !== this.#loadId) return;
			this._errorTerm = getContentErrorTerm(error);
			this._state = 'error';
		}
	}

	async #loadImage(element: HTMLImageElement, id: string, loadId: number) {
		if (!this.document) return;
		const { data } = await this.#api.getContent(this.document.collectionAlias, id, { disableNotifications: true });
		if (loadId !== this.#loadId) return;

		if (data instanceof Blob && data.type.startsWith('image/')) {
			const url = URL.createObjectURL(data);
			this.#objectUrls.push(url);
			element.src = url;
			return;
		}

		// Not available in this collection (for example because its extension is not allowed): show the alt text.
		const span = element.ownerDocument.createElement('span');
		span.className = 'unsupported-image';
		span.textContent = element.alt;
		element.replaceWith(span);
	}

	#revokeObjectUrls() {
		this.#objectUrls.forEach((url) => URL.revokeObjectURL(url));
		this.#objectUrls = [];
	}

	#onKeyDown(event: KeyboardEvent) {
		if (event.key !== 'Enter') return;
		const anchor = (event.target as HTMLElement | null)?.closest('a');
		if (anchor && !anchor.hasAttribute('href')) this.#activate(event, anchor);
	}

	#onClick(event: MouseEvent) {
		const anchor = (event.target as HTMLElement | null)?.closest('a');
		if (anchor) this.#activate(event, anchor);
	}

	async #activate(event: Event, anchor: HTMLAnchorElement) {
		if (anchor.dataset.anchor) {
			event.preventDefault();
			const target = this._container?.querySelector(`[id="${CSS.escape(anchor.dataset.anchor)}"]`);
			target?.scrollIntoView({ behavior: 'smooth', block: 'start' });
			return;
		}

		if (anchor.dataset.documentId) {
			event.preventDefault();
			await this.#openDocument(anchor.dataset.documentId);
		}
	}

	async #openDocument(id: string) {
		if (!this.document) return;
		this._linkError = false;

		const { data } = await this.#api.getDocuments(this.document.collectionAlias, {}, { disableNotifications: true });
		const target = data?.items.find((item) => item.id === id) ?? data?.items.find((item) => item.id.toLowerCase() === id.toLowerCase());
		if (!target) {
			this._linkError = true;
			return;
		}

		const document: DocumentHubDocument = {
			collectionAlias: this.document.collectionAlias,
			id: target.id,
			fileName: target.fileName,
			displayName: target.displayName,
			mimeType: target.mimeType,
			size: target.size,
			created: target.created,
			modified: target.modified,
			sourceUrl: target.sourceUrl,
		};
		await umbOpenModal(this, DOCUMENT_HUB_DOCUMENT_MODAL, { data: { document } }).catch(() => undefined);
	}

	async #onDownload() {
		if (this.content && this.document) await downloadDocument(this.content, this.document).catch(() => undefined);
	}

	override render() {
		switch (this._state) {
			case 'loading':
				return html`<uui-loader></uui-loader>`;
			case 'error':
				return html`<p role="alert">${this.localize.term(this._errorTerm)}</p>`;
			case 'too-large':
				return html`
					<p>${this.localize.term('documentHub_tooLarge')}</p>
					<uui-button look="primary" label=${this.localize.term('documentHub_download')} @click=${this.#onDownload}></uui-button>
				`;
			case 'ready':
				return html`
					${this._linkError
						? html`<uui-tag color="warning" role="alert">${this.localize.term('documentHub_linkNotFound')}</uui-tag>`
						: nothing}
					<div id="markdown" @click=${this.#onClick} @keydown=${this.#onKeyDown}></div>
				`;
		}
	}

	static override styles = [
		css`
			:host {
				display: block;
				line-height: 1.6;
				overflow-wrap: anywhere;
			}

			uui-tag {
				margin-bottom: var(--uui-size-space-4);
			}

			#markdown > :first-child {
				margin-top: 0;
			}

			h1, h2, h3, h4, h5, h6 {
				line-height: 1.3;
				margin: 1.5em 0 0.5em;
				scroll-margin-top: var(--uui-size-space-4);
			}

			h1 {
				font-size: var(--uui-type-h3-size);
			}

			h2 {
				font-size: var(--uui-type-h4-size);
				border-bottom: 1px solid var(--uui-color-border);
				padding-bottom: 0.3em;
			}

			h3 {
				font-size: var(--uui-type-h5-size);
			}

			a {
				color: var(--uui-color-interactive);
				cursor: pointer;
				text-decoration: underline;
			}

			a:hover {
				color: var(--uui-color-interactive-emphasis);
			}

			code {
				font-family: var(--uui-font-monospace, monospace);
				font-size: 0.9em;
				background: var(--uui-color-surface-alt);
				border-radius: var(--uui-border-radius);
				padding: 0.1em 0.3em;
			}

			pre {
				background: var(--uui-color-surface-alt);
				border-radius: var(--uui-border-radius);
				padding: var(--uui-size-space-4);
				overflow-x: auto;
			}

			pre code {
				background: none;
				padding: 0;
			}

			blockquote {
				margin: 1em 0;
				padding: 0 1em;
				color: var(--uui-color-text-alt);
				border-left: 4px solid var(--uui-color-border);
			}

			table {
				border-collapse: collapse;
				margin: 1em 0;
				display: block;
				overflow-x: auto;
			}

			th, td {
				border: 1px solid var(--uui-color-border);
				padding: var(--uui-size-space-2) var(--uui-size-space-4);
				text-align: left;
			}

			th {
				background: var(--uui-color-surface-alt);
			}

			img {
				max-width: 100%;
			}

			hr {
				border: 0;
				border-top: 1px solid var(--uui-color-border);
			}

			.unsupported-image {
				font-style: italic;
				color: var(--uui-color-text-alt);
			}
		`,
	];
}

export { DocumentHubMarkdownViewerElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'documenthub-markdown-viewer': DocumentHubMarkdownViewerElement;
	}
}
