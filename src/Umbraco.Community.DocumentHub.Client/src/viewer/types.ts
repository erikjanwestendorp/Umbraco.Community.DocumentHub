import type { ManifestElement } from '@umbraco-cms/backoffice/extension-api';

/** A document as viewers and the document modal see it. */
export interface DocumentHubDocument {
	collectionAlias: string;
	id: string;
	fileName: string;
	displayName: string;
	mimeType: string;
	size: number | null;
	created: string | null;
	modified: string | null;
	/** Only absolute http(s) links; null when the source has none. */
	sourceUrl: string | null;
}

/**
 * Gives a viewer the content of its document. Content is downloaded once, through the authenticated
 * DocumentHub API; viewers never get source credentials or source URLs to fetch from.
 */
export interface DocumentHubDocumentContent {
	getBlob(): Promise<Blob>;
	getText(): Promise<string>;
}

/** The contract for the element of a `documentHubViewer` extension. */
export interface DocumentHubViewerElement extends HTMLElement {
	document?: DocumentHubDocument;
	content?: DocumentHubDocumentContent;
}

export interface MetaDocumentHubViewer {
	/** MIME types this viewer shows, e.g. `application/pdf`, or a group wildcard such as `text/*`. */
	mimeTypes?: Array<string>;
	/** File extensions this viewer shows, e.g. `.md`. Used when no MIME type matches. */
	fileExtensions?: Array<string>;
}

export interface ManifestDocumentHubViewer extends ManifestElement<DocumentHubViewerElement> {
	type: 'documentHubViewer';
	meta: MetaDocumentHubViewer;
}

declare global {
	interface UmbExtensionManifestMap {
		DocumentHubViewer: ManifestDocumentHubViewer;
	}
}
