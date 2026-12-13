import type { UmbLocalizationDictionary } from '@umbraco-cms/backoffice/localization-api';

export default {
	documentHub: {
		columnName: 'Name',
		columnFileName: 'File name',
		columnSize: 'Size',
		columnModified: 'Modified',
		listView: 'List',
		noDocuments: 'There are no documents in this collection',
		noCollectionsTitle: 'No collections configured',
		noCollectionsDescription: 'Add collections under Umbraco:DocumentHub in the configuration of this site.',
		loadErrorTitle: 'The documentation could not be loaded',
		loadErrorDescription: 'Try again. If the problem persists, check the configuration and the logs of this site.',
		collectionErrorTitle: 'The documents could not be loaded',
		collectionErrorDescription: 'The source of this collection is not available. Try again, or check the logs of this site.',
		retry: 'Try again',
	},
} satisfies UmbLocalizationDictionary;
