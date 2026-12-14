import { DOCUMENT_HUB_DOCUMENT_MODAL_ALIAS } from '../constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'modal',
		alias: DOCUMENT_HUB_DOCUMENT_MODAL_ALIAS,
		name: 'DocumentHub Document Modal',
		element: () => import('./document-hub-document-modal.element.js'),
	},
];
