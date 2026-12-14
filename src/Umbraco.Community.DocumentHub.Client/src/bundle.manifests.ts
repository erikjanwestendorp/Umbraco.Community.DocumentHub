import { manifests as collectionManifests } from './collection/manifests.js';
import { manifests as documentModalManifests } from './document-modal/manifests.js';
import { manifests as headerAppManifests } from './header-app/manifests.js';
import { manifests as localizationManifests } from './localization/manifests.js';
import { manifests as modalManifests } from './modal/manifests.js';
import { manifests as viewerManifests } from './viewer/manifests.js';

// Collects all backoffice manifests of DocumentHub. Loaded through the bundle in public/umbraco-package.json.
export const manifests: Array<UmbExtensionManifest> = [
	...headerAppManifests,
	...modalManifests,
	...documentModalManifests,
	...collectionManifests,
	...viewerManifests,
	...localizationManifests,
];
