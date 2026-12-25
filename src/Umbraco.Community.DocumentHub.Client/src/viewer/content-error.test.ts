import { describe, expect, it } from 'vitest';
import { DocumentHubContentError, getContentErrorTerm } from './content-error.js';

describe('getContentErrorTerm', () => {
	it('explains documents above the maximum file size', () => {
		expect(getContentErrorTerm(new DocumentHubContentError('x', 413))).toBe('documentHub_fileTooLarge');
	});

	it('uses the general message for other failures', () => {
		expect(getContentErrorTerm(new DocumentHubContentError('x', 502))).toBe('documentHub_contentError');
		expect(getContentErrorTerm(new DocumentHubContentError('x'))).toBe('documentHub_contentError');
		expect(getContentErrorTerm(new Error('x'))).toBe('documentHub_contentError');
	});
});
