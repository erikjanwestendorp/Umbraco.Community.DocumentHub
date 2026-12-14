// Pure viewer resolution, without backoffice imports, so it can be unit tested.

export interface DocumentViewerMatchInfo {
	alias: string;
	weight?: number;
	meta: {
		mimeTypes?: Array<string>;
		fileExtensions?: Array<string>;
	};
}

/** How well a viewer matches; higher wins. */
export enum DocumentViewerMatch {
	None = 0,
	FileExtension = 1,
	MimeTypeWildcard = 2,
	MimeTypeExact = 3,
}

export function normalizeMimeType(mimeType: string | null | undefined): string {
	return (mimeType ?? '').split(';')[0].trim().toLowerCase();
}

export function getFileExtension(fileName: string | null | undefined): string {
	const name = (fileName ?? '').trim().toLowerCase();
	const index = name.lastIndexOf('.');
	// No extension, or a dot file such as ".env".
	if (index <= 0 || index === name.length - 1) return '';
	return name.substring(index);
}

function normalizeExtension(extension: string): string {
	const value = extension.trim().toLowerCase();
	if (!value) return '';
	return value.startsWith('.') ? value : `.${value}`;
}

export function getDocumentViewerMatch(
	viewer: DocumentViewerMatchInfo,
	document: { mimeType: string; fileName: string },
): DocumentViewerMatch {
	const mimeType = normalizeMimeType(document.mimeType);
	const viewerMimeTypes = (viewer.meta.mimeTypes ?? []).map(normalizeMimeType).filter((x) => x);

	if (mimeType && viewerMimeTypes.includes(mimeType)) return DocumentViewerMatch.MimeTypeExact;

	const mimeGroup = mimeType.split('/')[0];
	if (mimeGroup && mimeType.includes('/') && viewerMimeTypes.includes(`${mimeGroup}/*`)) {
		return DocumentViewerMatch.MimeTypeWildcard;
	}

	const extension = getFileExtension(document.fileName);
	const viewerExtensions = (viewer.meta.fileExtensions ?? []).map(normalizeExtension).filter((x) => x);
	if (extension && viewerExtensions.includes(extension)) return DocumentViewerMatch.FileExtension;

	return DocumentViewerMatch.None;
}

/**
 * Picks the viewer for a document. Precedence, in order:
 * 1. the best match: exact MIME type, then MIME type wildcard (e.g. `text/*`), then file extension;
 * 2. the highest weight;
 * 3. the alias, ordinal ascending, so the result never depends on registration order.
 * Returns undefined when no viewer matches.
 */
export function resolveDocumentViewer<T extends DocumentViewerMatchInfo>(
	viewers: ReadonlyArray<T>,
	document: { mimeType: string; fileName: string },
): T | undefined {
	let best: { viewer: T; match: DocumentViewerMatch } | undefined;

	for (const viewer of viewers) {
		const match = getDocumentViewerMatch(viewer, document);
		if (match === DocumentViewerMatch.None) continue;
		if (!best || compare(viewer, match, best.viewer, best.match) < 0) {
			best = { viewer, match };
		}
	}

	return best?.viewer;
}

/** Negative when a ranks before b. */
function compare(
	a: DocumentViewerMatchInfo,
	aMatch: DocumentViewerMatch,
	b: DocumentViewerMatchInfo,
	bMatch: DocumentViewerMatch,
): number {
	if (aMatch !== bMatch) return bMatch - aMatch;
	const aWeight = a.weight ?? 0;
	const bWeight = b.weight ?? 0;
	if (aWeight !== bWeight) return bWeight - aWeight;
	return a.alias < b.alias ? -1 : a.alias > b.alias ? 1 : 0;
}
