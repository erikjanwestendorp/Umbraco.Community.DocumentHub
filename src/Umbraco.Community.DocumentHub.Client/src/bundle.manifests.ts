import { manifests as collectionManifests } from './collection/manifests.js';
import { manifests as headerAppManifests } from './header-app/manifests.js';
import { manifests as localizationManifests } from './localization/manifests.js';
import { manifests as modalManifests } from './modal/manifests.js';

// Collects all backoffice manifests of DocumentHub. Loaded through the bundle in public/umbraco-package.json.
export const manifests: Array<UmbExtensionManifest> = [
	...headerAppManifests,
	...modalManifests,
	...collectionManifests,
	...localizationManifests,
];
