// Pure URL rules for the Markdown viewer, without backoffice imports, so they can be unit tested.

export type MarkdownLink =
	| { kind: 'external'; url: string; newWindow: boolean }
	| { kind: 'anchor'; id: string }
	| { kind: 'document'; id: string }
	| { kind: 'unsupported' };

export type MarkdownImage =
	| { kind: 'external'; url: string }
	| { kind: 'document'; id: string }
	| { kind: 'unsupported' };

const SCHEME = /^[a-z][a-z0-9+.-]*:/i;
const SAFE_DATA_IMAGE = /^data:image\/(png|jpe?g|gif|webp);base64,[a-z0-9+/=\s]+$/i;

/**
 * Resolves a relative link (`../other.md`, `./images/a.png`) against the id of the current document.
 * Returns undefined when the link leaves the collection root or is not a plain relative path.
 * Document ids are paths relative to the collection root, separated by `/`.
 */
export function resolveRelativeDocumentId(currentDocumentId: string, href: string): string | undefined {
	let path = href.trim();
	if (!path || SCHEME.test(path) || path.startsWith('//') || path.includes('\\')) return undefined;

	// Drop query and fragment: a document id has neither.
	path = path.split('#')[0].split('?')[0];
	if (!path) return undefined;

	try {
		path = decodeURIComponent(path);
	} catch {
		return undefined;
	}

	// "/a.md" is relative to the collection root, anything else to the folder of the current document.
	const segments = path.startsWith('/') ? [] : currentDocumentId.split('/').slice(0, -1);

	for (const segment of path.split('/')) {
		if (segment === '' || segment === '.') continue;
		if (segment === '..') {
			if (segments.length === 0) return undefined;
			segments.pop();
			continue;
		}
		segments.push(segment);
	}

	return segments.length ? segments.join('/') : undefined;
}

export function classifyMarkdownLink(href: string | null | undefined, currentDocumentId: string): MarkdownLink {
	const value = (href ?? '').trim();
	if (!value) return { kind: 'unsupported' };

	if (value.startsWith('#')) {
		const id = safeDecode(value.substring(1));
		return id ? { kind: 'anchor', id } : { kind: 'unsupported' };
	}

	if (SCHEME.test(value) || value.startsWith('//')) {
		try {
			const url = new URL(value);
			if (url.protocol === 'http:' || url.protocol === 'https:') return { kind: 'external', url: url.href, newWindow: true };
			if (url.protocol === 'mailto:') return { kind: 'external', url: url.href, newWindow: false };
		} catch {
			// Not a valid URL.
		}
		return { kind: 'unsupported' };
	}

	const id = resolveRelativeDocumentId(currentDocumentId, value);
	return id ? { kind: 'document', id } : { kind: 'unsupported' };
}

export function classifyMarkdownImage(src: string | null | undefined, currentDocumentId: string): MarkdownImage {
	const value = (src ?? '').trim();
	if (!value) return { kind: 'unsupported' };

	if (value.toLowerCase().startsWith('data:')) {
		return SAFE_DATA_IMAGE.test(value) ? { kind: 'external', url: value } : { kind: 'unsupported' };
	}

	if (SCHEME.test(value) || value.startsWith('//')) {
		try {
			const url = new URL(value);
			// Plain http images would be mixed content and can be altered on the way; only https is loaded.
			if (url.protocol === 'https:') return { kind: 'external', url: url.href };
		} catch {
			// Not a valid URL.
		}
		return { kind: 'unsupported' };
	}

	const id = resolveRelativeDocumentId(currentDocumentId, value);
	return id ? { kind: 'document', id } : { kind: 'unsupported' };
}

/** GitHub-style heading slug, so links like `#getting-started` keep working. */
export function slugifyHeading(text: string): string {
	return text
		.trim()
		.toLowerCase()
		.replace(/[^\p{L}\p{N}\s_-]/gu, '')
		.replace(/\s/g, '-');
}

function safeDecode(value: string): string {
	try {
		return decodeURIComponent(value);
	} catch {
		return value;
	}
}
