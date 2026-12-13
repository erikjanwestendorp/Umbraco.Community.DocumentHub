export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'localization',
		alias: 'Umbraco.Community.DocumentHub.Localization.En',
		name: 'DocumentHub English',
		weight: -100,
		meta: { culture: 'en' },
		js: () => import('./en.js'),
	},
	{
		type: 'localization',
		alias: 'Umbraco.Community.DocumentHub.Localization.Nl',
		name: 'DocumentHub Dutch',
		weight: -100,
		meta: { culture: 'nl' },
		js: () => import('./nl.js'),
	},
];
