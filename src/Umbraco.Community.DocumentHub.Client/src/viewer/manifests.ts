import type { ManifestDocumentHubViewer } from './types.js';

export const DOCUMENT_HUB_TEXT_VIEWER_ALIAS = 'Umbraco.Community.DocumentHub.Viewer.Text';

export const manifests: Array<ManifestDocumentHubViewer> = [
	{
		type: 'documentHubViewer',
		alias: DOCUMENT_HUB_TEXT_VIEWER_ALIAS,
		name: 'DocumentHub Plain Text Viewer',
		element: () => import('./text/document-hub-text-viewer.element.js'),
		// Low weight: other viewers for the same file type win.
		weight: -100,
		meta: {
			mimeTypes: ['text/*'],
			fileExtensions: ['.txt'],
		},
	},
];
