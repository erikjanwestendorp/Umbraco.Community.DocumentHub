import type { DocumentListQuery, DocumentSortDirection, DocumentSortField } from '../api/types.js';
import type { DocumentHubCollectionFilterModel } from './types.js';

/** Table column alias per sort field: every column of the list view can be sorted. */
export const DOCUMENT_HUB_SORT_COLUMNS: Readonly<Record<DocumentSortField, string>> = {
	Name: 'name',
	FileName: 'fileName',
	Size: 'size',
	Modified: 'modified',
};

/** Same limit as the server (DocumentListQuery.MaxFilterLength). */
export const DOCUMENT_HUB_MAX_FILTER_LENGTH = 200;

const SORT_FIELDS = Object.keys(DOCUMENT_HUB_SORT_COLUMNS) as Array<DocumentSortField>;
const SORT_DIRECTIONS: ReadonlyArray<DocumentSortDirection> = ['Ascending', 'Descending'];

export function isDocumentSortField(value: unknown): value is DocumentSortField {
	return SORT_FIELDS.includes(value as DocumentSortField);
}

export function isDocumentSortDirection(value: unknown): value is DocumentSortDirection {
	return SORT_DIRECTIONS.includes(value as DocumentSortDirection);
}

/** The sort field of a table column, or undefined for a column that cannot be sorted. */
export function getSortFieldOfColumn(columnAlias: string): DocumentSortField | undefined {
	return SORT_FIELDS.find((field) => DOCUMENT_HUB_SORT_COLUMNS[field] === columnAlias);
}

/**
 * Translates the collection filter into the API query. Unknown or missing values are left out, so the server uses
 * the collection's default; a blank text filter means no filter.
 */
export function toDocumentListQuery(filter: DocumentHubCollectionFilterModel): DocumentListQuery {
	const text = filter.filter?.trim().slice(0, DOCUMENT_HUB_MAX_FILTER_LENGTH);
	return {
		filter: text || undefined,
		sortBy: isDocumentSortField(filter.orderBy) ? filter.orderBy : undefined,
		sortDirection: isDocumentSortDirection(filter.orderDirection) ? filter.orderDirection : undefined,
	};
}
