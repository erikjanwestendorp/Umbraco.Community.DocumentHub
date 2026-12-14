/** Only absolute http(s) links are offered; anything else (javascript:, data:, relative) is dropped. */
export function getSafeSourceUrl(sourceUrl: string | null | undefined): string | undefined {
	if (!sourceUrl) return undefined;
	try {
		const url = new URL(sourceUrl);
		return url.protocol === 'http:' || url.protocol === 'https:' ? url.href : undefined;
	} catch {
		return undefined;
	}
}
