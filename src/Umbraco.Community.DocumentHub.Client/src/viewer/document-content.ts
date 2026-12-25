import { DocumentHubApi } from '../api/document-hub.api.js';
import type { DocumentHubDocument, DocumentHubDocumentContent } from './types.js';
import { DocumentHubContentError } from './content-error.js';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';

export { DocumentHubContentError, getContentErrorTerm } from './content-error.js';

/** Downloads the content of one document at most once, however many times it is asked for. */
export class DocumentHubDocumentContentLoader implements DocumentHubDocumentContent {
	#api: DocumentHubApi;
	#document: DocumentHubDocument;
	#blob?: Promise<Blob>;

	constructor(host: UmbControllerHost, document: DocumentHubDocument) {
		this.#api = new DocumentHubApi(host);
		this.#document = document;
	}

	getBlob(): Promise<Blob> {
		this.#blob ??= this.#load();
		return this.#blob;
	}

	async getText(): Promise<string> {
		const blob = await this.getBlob();
		return blob.text();
	}

	async #load(): Promise<Blob> {
		const { data, error } = await this.#api.getContent(this.#document.collectionAlias, this.#document.id, {
			disableNotifications: true,
		});
		if (error || !(data instanceof Blob)) {
			// Allow a retry after a failure.
			this.#blob = undefined;
			const status = (error as { status?: unknown } | undefined)?.status;
			throw new DocumentHubContentError(
				'The document content could not be loaded.',
				typeof status === 'number' ? status : undefined,
			);
		}
		return data;
	}
}

/** Saves the document under its own file name. */
export async function downloadDocument(content: DocumentHubDocumentContent, document: DocumentHubDocument) {
	const blob = await content.getBlob();
	const url = URL.createObjectURL(blob);
	try {
		const anchor = window.document.createElement('a');
		anchor.href = url;
		anchor.download = document.fileName;
		anchor.rel = 'noopener';
		anchor.click();
	} finally {
		// Give the browser a moment to start the download before releasing the blob.
		setTimeout(() => URL.revokeObjectURL(url), 1000);
	}
}
