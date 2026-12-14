import { describe, expect, it } from 'vitest';
import {
	DocumentViewerMatch,
	getDocumentViewerMatch,
	getFileExtension,
	normalizeMimeType,
	resolveDocumentViewer,
	type DocumentViewerMatchInfo,
} from './resolve-document-viewer.js';

const viewer = (
	alias: string,
	meta: DocumentViewerMatchInfo['meta'],
	weight?: number,
): DocumentViewerMatchInfo => ({ alias, meta, weight });

const markdown = { mimeType: 'text/markdown', fileName: 'guide.md' };

describe('normalizeMimeType', () => {
	it('lowercases and strips parameters', () => {
		expect(normalizeMimeType(' Text/Markdown; charset=utf-8 ')).toBe('text/markdown');
	});

	it('handles missing values', () => {
		expect(normalizeMimeType(undefined)).toBe('');
		expect(normalizeMimeType(null)).toBe('');
	});
});

describe('getFileExtension', () => {
	it.each([
		['guide.md', '.md'],
		['Report.PDF', '.pdf'],
		['archive.tar.gz', '.gz'],
		['folder/guide.md', '.md'],
		['README', ''],
		['.env', ''],
		['trailing.', ''],
		['', ''],
	])('%s -> %s', (fileName, expected) => {
		expect(getFileExtension(fileName)).toBe(expected);
	});
});

describe('getDocumentViewerMatch', () => {
	it('matches an exact MIME type case-insensitively', () => {
		expect(getDocumentViewerMatch(viewer('a', { mimeTypes: ['TEXT/MARKDOWN'] }), markdown)).toBe(
			DocumentViewerMatch.MimeTypeExact,
		);
	});

	it('matches a MIME type wildcard', () => {
		expect(getDocumentViewerMatch(viewer('a', { mimeTypes: ['text/*'] }), markdown)).toBe(
			DocumentViewerMatch.MimeTypeWildcard,
		);
	});

	it('does not treat */* or a bare group as a wildcard', () => {
		expect(getDocumentViewerMatch(viewer('a', { mimeTypes: ['*/*', 'text'] }), markdown)).toBe(
			DocumentViewerMatch.None,
		);
	});

	it('matches a file extension with or without dot', () => {
		expect(getDocumentViewerMatch(viewer('a', { fileExtensions: ['MD'] }), markdown)).toBe(
			DocumentViewerMatch.FileExtension,
		);
		expect(getDocumentViewerMatch(viewer('a', { fileExtensions: ['.md'] }), markdown)).toBe(
			DocumentViewerMatch.FileExtension,
		);
	});

	it('uses the best match a viewer has', () => {
		expect(
			getDocumentViewerMatch(viewer('a', { mimeTypes: ['text/markdown'], fileExtensions: ['.md'] }), markdown),
		).toBe(DocumentViewerMatch.MimeTypeExact);
	});

	it('returns None when nothing matches', () => {
		expect(getDocumentViewerMatch(viewer('a', { mimeTypes: ['application/pdf'], fileExtensions: ['.pdf'] }), markdown)).toBe(
			DocumentViewerMatch.None,
		);
	});
});

describe('resolveDocumentViewer', () => {
	it('returns undefined without a match', () => {
		expect(resolveDocumentViewer([viewer('pdf', { mimeTypes: ['application/pdf'] })], markdown)).toBeUndefined();
		expect(resolveDocumentViewer([], markdown)).toBeUndefined();
	});

	it('prefers exact MIME type over wildcard over extension, regardless of weight', () => {
		const byExtension = viewer('byExtension', { fileExtensions: ['.md'] }, 1000);
		const wildcard = viewer('wildcard', { mimeTypes: ['text/*'] }, 500);
		const exact = viewer('exact', { mimeTypes: ['text/markdown'] }, 0);

		expect(resolveDocumentViewer([byExtension, wildcard, exact], markdown)?.alias).toBe('exact');
		expect(resolveDocumentViewer([byExtension, wildcard], markdown)?.alias).toBe('wildcard');
		expect(resolveDocumentViewer([byExtension], markdown)?.alias).toBe('byExtension');
	});

	it('prefers the higher weight for an equal match', () => {
		const low = viewer('low', { mimeTypes: ['text/markdown'] }, 10);
		const high = viewer('high', { mimeTypes: ['text/markdown'] }, 20);
		expect(resolveDocumentViewer([low, high], markdown)?.alias).toBe('high');
	});

	it('treats a missing weight as 0', () => {
		const none = viewer('none', { mimeTypes: ['text/markdown'] });
		const negative = viewer('negative', { mimeTypes: ['text/markdown'] }, -1);
		expect(resolveDocumentViewer([negative, none], markdown)?.alias).toBe('none');
	});

	it('breaks ties on alias, independent of registration order', () => {
		const b = viewer('b', { mimeTypes: ['text/markdown'] });
		const a = viewer('a', { mimeTypes: ['text/markdown'] });
		expect(resolveDocumentViewer([b, a], markdown)?.alias).toBe('a');
		expect(resolveDocumentViewer([a, b], markdown)?.alias).toBe('a');
	});

	it('falls back to the extension when the MIME type is generic', () => {
		const md = viewer('md', { fileExtensions: ['.md'] });
		const document = { mimeType: 'application/octet-stream', fileName: 'guide.md' };
		expect(resolveDocumentViewer([md], document)?.alias).toBe('md');
	});
});
