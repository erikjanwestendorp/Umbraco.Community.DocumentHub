import type { UmbLocalizationDictionary } from '@umbraco-cms/backoffice/localization-api';

export default {
	documentHub: {
		columnName: 'Naam',
		columnFileName: 'Bestandsnaam',
		columnSize: 'Grootte',
		columnModified: 'Gewijzigd',
		listView: 'Lijst',
		noDocuments: 'Er staan geen documenten in deze collectie',
		noMatchingDocuments: 'Geen documenten gevonden voor dit filter',
		noCollectionsTitle: 'Geen collecties geconfigureerd',
		noCollectionsDescription: 'Voeg collecties toe onder Umbraco:DocumentHub in de configuratie van deze site.',
		loadErrorTitle: 'De documentatie kon niet worden geladen',
		loadErrorDescription: 'Probeer het opnieuw. Blijft het probleem bestaan, controleer dan de configuratie en de logs van deze site.',
		collectionErrorTitle: 'De documenten konden niet worden geladen',
		collectionErrorDescription: 'De bron van deze collectie is niet beschikbaar. Probeer het opnieuw of controleer de logs van deze site.',
		openSource: 'Bron openen',
		download: 'Downloaden',
		noViewerTitle: 'Dit bestandstype kan hier niet worden getoond',
		noViewerDescription: 'Download het document om het op je computer te openen.',
		contentError: 'Het document kon niet worden geladen. Probeer het later opnieuw.',
		fileTooLarge: 'Dit document is groter dan de maximale bestandsgrootte van deze collectie.',
		tooLarge: 'Dit document is te groot om hier te tonen.',
		linkNotFound: 'Het gelinkte document is niet beschikbaar in deze collectie.',
		pdfUnavailable: 'Deze browser kan hier geen PDF-bestanden tonen.',
		retry: 'Opnieuw proberen',
	},
} satisfies UmbLocalizationDictionary;
