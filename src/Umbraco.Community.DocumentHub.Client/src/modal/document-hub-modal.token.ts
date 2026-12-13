import { DOCUMENT_HUB_MODAL_ALIAS } from '../constants.js';
import { UmbModalToken } from '@umbraco-cms/backoffice/modal';

// eslint-disable-next-line @typescript-eslint/no-empty-object-type
export interface DocumentHubModalData {}

// The modal only shows documents; it returns nothing.
export type DocumentHubModalValue = never;

export const DOCUMENT_HUB_MODAL = new UmbModalToken<DocumentHubModalData, DocumentHubModalValue>(
	DOCUMENT_HUB_MODAL_ALIAS,
	{
		modal: {
			type: 'sidebar',
			size: 'large',
		},
	},
);
