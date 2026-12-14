import { DOCUMENT_HUB_DOCUMENT_MODAL_ALIAS } from '../constants.js';
import type { DocumentHubDocument } from '../viewer/types.js';
import { UmbModalToken } from '@umbraco-cms/backoffice/modal';

export interface DocumentHubDocumentModalData {
	document: DocumentHubDocument;
}

export type DocumentHubDocumentModalValue = never;

export const DOCUMENT_HUB_DOCUMENT_MODAL = new UmbModalToken<
	DocumentHubDocumentModalData,
	DocumentHubDocumentModalValue
>(DOCUMENT_HUB_DOCUMENT_MODAL_ALIAS, {
	modal: {
		type: 'sidebar',
		size: 'large',
	},
});
