/** Thrown by DocumentHubDocumentContent when the content cannot be retrieved. */
export class DocumentHubContentError extends Error {
	/** The HTTP status of the failed request, when there was a response. */
	readonly status?: number;

	constructor(message: string, status?: number) {
		super(message);
		this.status = status;
	}
}

/** The localization key that explains why loading content failed. */
export function getContentErrorTerm(error: unknown): string {
	return error instanceof DocumentHubContentError && error.status === 413
		? 'documentHub_fileTooLarge'
		: 'documentHub_contentError';
}
