import { describe, expect, it } from 'vitest';
import { hasPdfSignature } from './pdf-signature.js';

describe('hasPdfSignature', () => {
	it('accepts a PDF', async () => {
		expect(await hasPdfSignature(new Blob(['%PDF-1.4\n...']))).toBe(true);
	});

	it.each([['<html><script>alert(1)</script>'], ['%PDF'], [''], [' %PDF-1.4']])('rejects %j', async (content) => {
		expect(await hasPdfSignature(new Blob([content]))).toBe(false);
	});
});
