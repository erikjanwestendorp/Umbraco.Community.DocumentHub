import { DOCUMENT_HUB_HEADER_APP_ALIAS } from '../constants.js';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'headerApp',
		alias: DOCUMENT_HUB_HEADER_APP_ALIAS,
		name: 'DocumentHub Header App',
		element: () => import('./document-hub-header-app.element.js'),
		weight: 850,
	},
];
