import { getContentErrorTerm } from '../document-content.js';
import type { DocumentHubDocument, DocumentHubDocumentContent, DocumentHubViewerElement } from '../types.js';
import { css, customElement, html, property, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';

/**
 * Shows text documents as plain, preformatted text. Lit renders the text as text, never as HTML.
 * Registered for `text/*`, so a more specific viewer (such as Markdown) takes precedence.
 */
@customElement('documenthub-text-viewer')
export class DocumentHubTextViewerElement extends UmbLitElement implements DocumentHubViewerElement {
	@property({ attribute: false })
	document?: DocumentHubDocument;

	@property({ attribute: false })
	content?: DocumentHubDocumentContent;

	@state()
	private _text?: string;

	@state()
	private _errorTerm?: string;

	protected override updated(changed: Map<PropertyKey, unknown>) {
		if (changed.has('content')) this.#load();
	}

	async #load() {
		this._text = undefined;
		this._errorTerm = undefined;
		if (!this.content) return;
		try {
			this._text = await this.content.getText();
		} catch (error) {
			this._errorTerm = getContentErrorTerm(error);
		}
	}

	override render() {
		if (this._errorTerm) return html`<p role="alert">${this.localize.term(this._errorTerm)}</p>`;
		if (this._text === undefined) return html`<uui-loader></uui-loader>`;
		return html`<pre>${this._text}</pre>`;
	}

	static override styles = [
		css`
			:host {
				display: block;
			}

			pre {
				margin: 0;
				white-space: pre-wrap;
				word-break: break-word;
				font-family: var(--uui-font-monospace, monospace);
				font-size: var(--uui-type-small-size);
			}
		`,
	];
}

export { DocumentHubTextViewerElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'documenthub-text-viewer': DocumentHubTextViewerElement;
	}
}
