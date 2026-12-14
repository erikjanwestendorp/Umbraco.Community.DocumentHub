import { describe, expect, it } from 'vitest';
import { getSafeSourceUrl } from './safe-source-url.js';

describe('getSafeSourceUrl', () => {
	it.each([
		['https://dev.azure.com/org/project/_git/repo?path=/docs/a.md', 'https://dev.azure.com/org/project/_git/repo?path=/docs/a.md'],
		['http://example.com/a.pdf', 'http://example.com/a.pdf'],
		['HTTPS://EXAMPLE.COM/a', 'https://example.com/a'],
	])('keeps %s', (input, expected) => {
		expect(getSafeSourceUrl(input)).toBe(expected);
	});

	it.each([
		['javascript:alert(1)'],
		[' JavaScript:alert(1)'],
		['data:text/html,<script>alert(1)</script>'],
		['vbscript:msgbox(1)'],
		['file:///C:/secret.txt'],
		['/relative/path'],
		['//example.com/protocol-relative'],
		['not a url'],
		[''],
	])('drops %s', (input) => {
		expect(getSafeSourceUrl(input)).toBeUndefined();
	});

	it('drops missing values', () => {
		expect(getSafeSourceUrl(null)).toBeUndefined();
		expect(getSafeSourceUrl(undefined)).toBeUndefined();
	});
});
