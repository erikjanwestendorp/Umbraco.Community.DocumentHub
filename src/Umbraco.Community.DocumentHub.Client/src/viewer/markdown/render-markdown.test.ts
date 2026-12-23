// @vitest-environment jsdom
import { describe, expect, it } from 'vitest';
import { renderMarkdown } from './render-markdown.js';

function render(markdown: string, currentId = 'guides/getting-started.md') {
	const { fragment, documentImages } = renderMarkdown(markdown, currentId);
	const container = document.createElement('div');
	container.append(fragment);
	return { container, documentImages };
}

describe('renderMarkdown', () => {
	it('renders headings, lists, tables, code blocks and links', () => {
		const { container } = render(
			[
				'# Title',
				'',
				'- one',
				'- two',
				'',
				'1. first',
				'',
				'| A | B |',
				'|---|---|',
				'| 1 | 2 |',
				'',
				'```js',
				'const x = 1;',
				'```',
				'',
				'Inline `code` and [Umbraco](https://umbraco.com).',
			].join('\n'),
		);

		expect(container.querySelector('h1')?.textContent).toBe('Title');
		expect(container.querySelectorAll('ul li')).toHaveLength(2);
		expect(container.querySelectorAll('ol li')).toHaveLength(1);
		expect(container.querySelectorAll('table td')).toHaveLength(2);
		expect(container.querySelector('pre code')?.textContent).toContain('const x = 1;');
		const link = container.querySelector('a');
		expect(link?.getAttribute('href')).toBe('https://umbraco.com/');
		expect(link?.getAttribute('target')).toBe('_blank');
		expect(link?.getAttribute('rel')).toBe('noopener noreferrer');
	});

	it('gives headings unique ids for anchor links', () => {
		const { container } = render('# Intro\n\n## Intro\n\n[jump](#intro-1)');
		expect([...container.querySelectorAll('h1, h2')].map((h) => h.id)).toEqual(['intro', 'intro-1']);
		const anchor = container.querySelector('a');
		expect(anchor?.dataset.anchor).toBe('intro-1');
		expect(anchor?.hasAttribute('href')).toBe(false);
		expect(anchor?.dataset.routerSlot).toBe('disabled');
	});

	it('removes scripts, event handlers and unsafe elements from raw HTML', () => {
		const { container } = render(
			[
				'<script>window.hacked = true</script>',
				'<img src="x" onerror="window.hacked = true">',
				'<iframe src="https://example.com"></iframe>',
				'<form action="https://example.com"><input name="a"></form>',
				'<div style="position:fixed" onclick="alert(1)">text</div>',
				'<svg><script>alert(1)</script></svg>',
				'<style>body { display: none }</style>',
			].join('\n'),
		);

		const html = container.innerHTML.toLowerCase();
		for (const forbidden of ['<script', 'onerror', 'onclick', '<iframe', '<form', '<input', 'style=', '<svg', '<style']) {
			expect(html).not.toContain(forbidden);
		}
		expect(container.textContent).toContain('text');
	});

	it('turns unsafe links into plain text', () => {
		const { container } = render(
			'[a](javascript:alert(1)) [b](data:text/html,x) [c](../../outside.md) <a href="vbscript:x">d</a>',
		);
		expect(container.querySelectorAll('a')).toHaveLength(0);
		expect(container.querySelectorAll('span.unsupported-link')).toHaveLength(4);
		expect(container.textContent).toContain('a');
	});

	it('marks relative links as documents of the collection', () => {
		const { container } = render('[media](advanced/media.md) [up](../readme.md)');
		const links = [...container.querySelectorAll('a')];
		expect(links.map((a) => a.dataset.documentId)).toEqual(['guides/advanced/media.md', 'readme.md']);
		// No href, so the backoffice router never treats them as navigation.
		expect(links.every((a) => !a.hasAttribute('href') && a.getAttribute('role') === 'link' && a.tabIndex === 0 && a.dataset.routerSlot === 'disabled')).toBe(true);
	});

	it('keeps only safe images and collects relative ones', () => {
		const { container, documentImages } = render(
			[
				'![remote](https://example.com/a.png)',
				'![insecure](http://example.com/b.png)',
				'![svg](data:image/svg+xml;base64,PHN2Zz4=)',
				'![local](images/c.png)',
			].join('\n\n'),
		);

		const remote = container.querySelector('img[alt="remote"]');
		expect(remote?.getAttribute('src')).toBe('https://example.com/a.png');
		expect(remote?.getAttribute('referrerpolicy')).toBe('no-referrer');

		expect(container.querySelector('img[alt="insecure"]')).toBeNull();
		expect(container.querySelector('img[alt="svg"]')).toBeNull();
		expect(container.querySelectorAll('span.unsupported-image')).toHaveLength(2);

		expect(documentImages.map((i) => i.id)).toEqual(['guides/images/c.png']);
		expect(documentImages[0].element.hasAttribute('src')).toBe(false);
	});
});
