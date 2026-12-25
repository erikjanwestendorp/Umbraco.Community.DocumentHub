import type { UmbLocalizationDictionary } from '@umbraco-cms/backoffice/localization-api';

export default {
	documentHub: {
		columnName: 'Name',
		columnFileName: 'File name',
		columnSize: 'Size',
		columnModified: 'Modified',
		listView: 'List',
		noDocuments: 'There are no documents in this collection',
		noMatchingDocuments: 'No documents match the filter',
		noCollectionsTitle: 'No collections configured',
		noCollectionsDescription: 'Add collections under Umbraco:DocumentHub in the configuration of this site.',
		loadErrorTitle: 'The documentation could not be loaded',
		loadErrorDescription: 'Try again. If the problem persists, check the configuration and the logs of this site.',
		collectionErrorTitle: 'The documents could not be loaded',
		collectionErrorDescription: 'The source of this collection is not available. Try again, or check the logs of this site.',
		openSource: 'Open source',
		download: 'Download',
		noViewerTitle: 'This file type cannot be shown here',
		noViewerDescription: 'Download the document to open it on your computer.',
		contentError: 'The document could not be loaded. Try again later.',
		tooLarge: 'This document is too large to show here.',
		fileTooLarge: 'This document is larger than the maximum file size of this collection.',
		linkNotFound: 'The linked document is not available in this collection.',
		pdfUnavailable: 'This browser cannot show PDF files here.',
		retry: 'Try again',
	},
} satisfies UmbLocalizationDictionary;
