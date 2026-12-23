import { describe, expect, it } from 'vitest';
import {
	classifyMarkdownImage,
	classifyMarkdownLink,
	resolveRelativeDocumentId,
	slugifyHeading,
} from './markdown-urls.js';

describe('resolveRelativeDocumentId', () => {
	it.each([
		['guide.md', 'other.md', 'other.md'],
		['guide.md', './other.md', 'other.md'],
		['advanced/media.md', 'other.md', 'advanced/other.md'],
		['advanced/media.md', '../getting-started.md', 'getting-started.md'],
		['advanced/media.md', '/getting-started.md', 'getting-started.md'],
		['advanced/media.md', 'images/a%20b.png', 'advanced/images/a b.png'],
		['advanced/media.md', 'other.md#section', 'advanced/other.md'],
		['advanced/media.md', 'other.md?x=1', 'advanced/other.md'],
		['a/b/c.md', '../../d.md', 'd.md'],
	])('%s + %s -> %s', (current, href, expected) => {
		expect(resolveRelativeDocumentId(current, href)).toBe(expected);
	});

	it.each([
		['guide.md', '../outside.md'],
		['advanced/media.md', '../../outside.md'],
		['guide.md', '..\\outside.md'],
		['guide.md', '//example.com/a.md'],
		['guide.md', 'https://example.com/a.md'],
		['guide.md', '#only-anchor'],
		['guide.md', ''],
		['guide.md', '%E0%A4%A'],
		['guide.md', '.'],
	])('rejects %s + %s', (current, href) => {
		expect(resolveRelativeDocumentId(current, href)).toBeUndefined();
	});
});

describe('classifyMarkdownLink', () => {
	it('opens http(s) links in a new window', () => {
		expect(classifyMarkdownLink('https://umbraco.com/docs', 'a.md')).toEqual({
			kind: 'external',
			url: 'https://umbraco.com/docs',
			newWindow: true,
		});
	});

	it('keeps mailto links in the same window', () => {
		expect(classifyMarkdownLink('mailto:docs@example.com', 'a.md')).toEqual({
			kind: 'external',
			url: 'mailto:docs@example.com',
			newWindow: false,
		});
	});

	it('recognises anchors', () => {
		expect(classifyMarkdownLink('#editing-content', 'a.md')).toEqual({ kind: 'anchor', id: 'editing-content' });
	});

	it('resolves relative links to documents', () => {
		expect(classifyMarkdownLink('advanced/working-with-media.md', 'getting-started.md')).toEqual({
			kind: 'document',
			id: 'advanced/working-with-media.md',
		});
	});

	it.each([
		['javascript:alert(1)'],
		['JAVASCRIPT:alert(1)'],
		[' javascript:alert(1)'],
		['data:text/html,<script>alert(1)</script>'],
		['vbscript:x'],
		['file:///C:/secret.txt'],
		['tel:123'],
		['../outside.md'],
		[''],
		['#'],
	])('drops %s', (href) => {
		expect(classifyMarkdownLink(href, 'guide.md')).toEqual({ kind: 'unsupported' });
	});
});

describe('classifyMarkdownImage', () => {
	it('loads https images', () => {
		expect(classifyMarkdownImage('https://example.com/a.png', 'a.md')).toEqual({
			kind: 'external',
			url: 'https://example.com/a.png',
		});
	});

	it('allows inline raster images', () => {
		const src = 'data:image/png;base64,iVBORw0KGgo=';
		expect(classifyMarkdownImage(src, 'a.md')).toEqual({ kind: 'external', url: src });
	});

	it('resolves relative images to documents', () => {
		expect(classifyMarkdownImage('images/screen.png', 'advanced/media.md')).toEqual({
			kind: 'document',
			id: 'advanced/images/screen.png',
		});
	});

	it.each([
		['http://example.com/a.png'],
		['data:image/svg+xml;base64,PHN2Zz4='],
		['data:text/html;base64,PHNjcmlwdD4='],
		['javascript:alert(1)'],
		['../../outside.png'],
		[''],
	])('drops %s', (src) => {
		expect(classifyMarkdownImage(src, 'advanced/media.md')).toEqual({ kind: 'unsupported' });
	});
});

describe('slugifyHeading', () => {
	it.each([
		['Getting started', 'getting-started'],
		['  Editing content!  ', 'editing-content'],
		['Shortcuts & keys', 'shortcuts--keys'],
		['Werken met média', 'werken-met-média'],
		['API v1.0', 'api-v10'],
	])('%s -> %s', (text, expected) => {
		expect(slugifyHeading(text)).toBe(expected);
	});
});
