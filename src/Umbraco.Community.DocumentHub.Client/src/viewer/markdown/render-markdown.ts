import { classifyMarkdownImage, classifyMarkdownLink, slugifyHeading } from './markdown-urls.js';
import { DOMPurify } from '@umbraco-cms/backoffice/external/dompurify';
import { Marked } from '@umbraco-cms/backoffice/external/marked';

/** Markdown larger than this is not rendered; the viewer offers the download instead. */
export const MARKDOWN_MAX_LENGTH = 1024 * 1024;

const marked = new Marked({ gfm: true, async: false });

// Raw HTML in Markdown is allowed only as far as it is harmless for reading documentation.
const PURIFY_CONFIG = {
	FORBID_TAGS: ['style', 'form', 'input', 'button', 'textarea', 'select', 'option', 'iframe', 'frame', 'object', 'embed', 'base', 'link', 'meta', 'svg', 'math'],
	FORBID_ATTR: ['style', 'srcset', 'action', 'formaction', 'target', 'ping'],
	ALLOW_DATA_ATTR: false,
};

export interface RenderedMarkdown {
	fragment: DocumentFragment;
	/** Images that point to another document of the collection; their content must be loaded separately. */
	documentImages: Array<{ element: HTMLImageElement; id: string }>;
}

/**
 * Renders Markdown to a sanitized fragment. Links and images are rewritten after sanitizing:
 * - http(s) and mailto links open outside the backoffice; relative links point to documents of the same collection;
 *   `#anchor` links point to headings; everything else becomes plain text.
 * - https and inline (data:) raster images are shown; relative images are loaded through the DocumentHub API;
 *   everything else is replaced by its alt text.
 */
export function renderMarkdown(markdown: string, currentDocumentId: string, ownerDocument: Document = document): RenderedMarkdown {
	const html = marked.parse(markdown, { async: false }) as string;
	const sanitized = DOMPurify.sanitize(html, { ...PURIFY_CONFIG, RETURN_DOM_FRAGMENT: true }) as DocumentFragment;
	const fragment = ownerDocument.importNode(sanitized, true);

	addHeadingIds(fragment);
	rewriteLinks(fragment, currentDocumentId);
	const documentImages = rewriteImages(fragment, currentDocumentId);

	return { fragment, documentImages };
}

function addHeadingIds(fragment: DocumentFragment) {
	const used = new Map<string, number>();
	fragment.querySelectorAll('h1, h2, h3, h4, h5, h6').forEach((heading) => {
		const base = slugifyHeading(heading.textContent ?? '') || 'section';
		const count = used.get(base) ?? 0;
		used.set(base, count + 1);
		heading.id = count === 0 ? base : `${base}-${count}`;
	});
}

function rewriteLinks(fragment: DocumentFragment, currentDocumentId: string) {
	fragment.querySelectorAll('a').forEach((anchor) => {
		const link = classifyMarkdownLink(anchor.getAttribute('href'), currentDocumentId);
		// Start from a clean element, so no attribute survives that was not set here.
		for (const name of anchor.getAttributeNames()) {
			if (name !== 'title') anchor.removeAttribute(name);
		}

		switch (link.kind) {
			case 'external':
				anchor.setAttribute('href', link.url);
				if (link.newWindow) {
					anchor.setAttribute('target', '_blank');
					anchor.setAttribute('rel', 'noopener noreferrer');
				}
				break;
			// Links inside the viewer get no href, and the backoffice router is told to ignore them: it handles
			// every anchor click as a navigation, which would close the modals. role and tabindex keep them
			// links for keyboard and screen reader users; the viewer handles the click.
			case 'anchor':
				setInternalLink(anchor);
				anchor.dataset.anchor = link.id;
				break;
			case 'document':
				setInternalLink(anchor);
				anchor.dataset.documentId = link.id;
				break;
			default: {
				const span = anchor.ownerDocument.createElement('span');
				span.className = 'unsupported-link';
				span.append(...anchor.childNodes);
				anchor.replaceWith(span);
			}
		}
	});
}

function setInternalLink(anchor: HTMLAnchorElement) {
	anchor.setAttribute('role', 'link');
	anchor.setAttribute('tabindex', '0');
	anchor.dataset.routerSlot = 'disabled';
}

function rewriteImages(fragment: DocumentFragment, currentDocumentId: string) {
	const documentImages: Array<{ element: HTMLImageElement; id: string }> = [];

	fragment.querySelectorAll('img').forEach((img) => {
		const image = classifyMarkdownImage(img.getAttribute('src'), currentDocumentId);
		const alt = img.getAttribute('alt') ?? '';
		const title = img.getAttribute('title');
		for (const name of img.getAttributeNames()) img.removeAttribute(name);
		img.setAttribute('alt', alt);
		if (title) img.setAttribute('title', title);

		switch (image.kind) {
			case 'external':
				img.setAttribute('src', image.url);
				img.setAttribute('loading', 'lazy');
				img.setAttribute('referrerpolicy', 'no-referrer');
				break;
			case 'document':
				documentImages.push({ element: img, id: image.id });
				break;
			default: {
				const span = img.ownerDocument.createElement('span');
				span.className = 'unsupported-image';
				span.textContent = alt;
				img.replaceWith(span);
			}
		}
	});

	return documentImages;
}
