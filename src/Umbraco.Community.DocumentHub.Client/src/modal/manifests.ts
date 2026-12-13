import { DOCUMENT_HUB_MODAL_ALIAS } from '../constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'modal',
		alias: DOCUMENT_HUB_MODAL_ALIAS,
		name: 'DocumentHub Modal',
		element: () => import('./document-hub-modal.element.js'),
	},
];
