import { describe, expect, it } from 'vitest';
import { getSortFieldOfColumn, toDocumentListQuery } from './document-hub-sort.js';

describe('getSortFieldOfColumn', () => {
	it('maps every list view column to its sort field', () => {
		expect(getSortFieldOfColumn('name')).toBe('Name');
		expect(getSortFieldOfColumn('fileName')).toBe('FileName');
		expect(getSortFieldOfColumn('size')).toBe('Size');
		expect(getSortFieldOfColumn('modified')).toBe('Modified');
	});

	it('returns undefined for unknown columns', () => {
		expect(getSortFieldOfColumn('Name')).toBeUndefined();
		expect(getSortFieldOfColumn('icon')).toBeUndefined();
	});
});

describe('toDocumentListQuery', () => {
	it('passes a trimmed filter and a known sort order', () => {
		expect(
			toDocumentListQuery({ collectionAlias: 'a', filter: '  guide ', orderBy: 'Modified', orderDirection: 'Descending' }),
		).toEqual({ filter: 'guide', sortBy: 'Modified', sortDirection: 'Descending' });
	});

	it('leaves out blank filters and unknown sort values, so the server default applies', () => {
		expect(toDocumentListQuery({ filter: '   ', orderBy: 'createDate', orderDirection: 'asc' })).toEqual({
			filter: undefined,
			sortBy: undefined,
			sortDirection: undefined,
		});
		expect(toDocumentListQuery({})).toEqual({ filter: undefined, sortBy: undefined, sortDirection: undefined });
	});

	it('cuts the filter at the server limit', () => {
		expect(toDocumentListQuery({ filter: 'a'.repeat(250) }).filter).toHaveLength(200);
	});
});
