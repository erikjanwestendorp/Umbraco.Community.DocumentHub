import type { ManifestDocumentHubViewer } from './types.js';

export const DOCUMENT_HUB_TEXT_VIEWER_ALIAS = 'Umbraco.Community.DocumentHub.Viewer.Text';
export const DOCUMENT_HUB_MARKDOWN_VIEWER_ALIAS = 'Umbraco.Community.DocumentHub.Viewer.Markdown';
export const DOCUMENT_HUB_PDF_VIEWER_ALIAS = 'Umbraco.Community.DocumentHub.Viewer.Pdf';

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
	{
		type: 'documentHubViewer',
		alias: DOCUMENT_HUB_MARKDOWN_VIEWER_ALIAS,
		name: 'DocumentHub Markdown Viewer',
		element: () => import('./markdown/document-hub-markdown-viewer.element.js'),
		meta: {
			mimeTypes: ['text/markdown', 'text/x-markdown'],
			fileExtensions: ['.md', '.markdown'],
		},
	},
	{
		type: 'documentHubViewer',
		alias: DOCUMENT_HUB_PDF_VIEWER_ALIAS,
		name: 'DocumentHub PDF Viewer',
		element: () => import('./pdf/document-hub-pdf-viewer.element.js'),
		meta: {
			mimeTypes: ['application/pdf'],
			fileExtensions: ['.pdf'],
		},
	},
];
