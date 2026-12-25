import type {
	DocumentHubConfigurationResponseModel,
	DocumentListQuery,
	DocumentListResponseModel,
} from './types.js';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { umbHttpClient } from '@umbraco-cms/backoffice/http-client';
import { tryExecute, type UmbTryExecuteOptions } from '@umbraco-cms/backoffice/resources';

const BASE_URL = '/umbraco/documenthub/api/v1';

// Tells the backoffice client to authenticate the request like its own Management API calls.
const SECURITY = [{ type: 'http' as const, scheme: 'bearer' as const }];

/**
 * Calls the authenticated DocumentHub Management API through the backoffice HTTP client.
 * Errors are returned (not thrown) as `error`, in the same way as the core repositories.
 */
export class DocumentHubApi {
	#host: UmbControllerHost;

	constructor(host: UmbControllerHost) {
		this.#host = host;
	}

	async getConfiguration(options?: UmbTryExecuteOptions) {
		const { data, error } = await tryExecute(
			this.#host,
			umbHttpClient.get<{ 200: DocumentHubConfigurationResponseModel }, unknown, true>({
				url: `${BASE_URL}/configuration`,
				security: SECURITY,
				throwOnError: true,
			}),
			options,
		);
		return { data, error };
	}

	async getDocuments(collectionAlias: string, query: DocumentListQuery = {}, options?: UmbTryExecuteOptions) {
		const { data, error } = await tryExecute(
			this.#host,
			umbHttpClient.get<{ 200: DocumentListResponseModel }, unknown, true>({
				url: `${BASE_URL}/collection/${encodeURIComponent(collectionAlias)}/document`,
				query: Object.fromEntries(Object.entries(query).filter(([, value]) => value !== undefined)),
				security: SECURITY,
				throwOnError: true,
			}),
			options,
		);
		return { data, error };
	}

	/**
	 * Downloads the content of a document. Only the authenticated API is used, never the source itself.
	 */
	async getContent(collectionAlias: string, documentId: string, options?: UmbTryExecuteOptions) {
		const { data, error } = await tryExecute(
			this.#host,
			umbHttpClient.get<{ 200: Blob }, unknown, true>({
				url: `${BASE_URL}/collection/${encodeURIComponent(collectionAlias)}/document/content`,
				query: { id: documentId },
				parseAs: 'blob',
				security: SECURITY,
				throwOnError: true,
			}),
			options,
		);
		return { data, error };
	}
}
