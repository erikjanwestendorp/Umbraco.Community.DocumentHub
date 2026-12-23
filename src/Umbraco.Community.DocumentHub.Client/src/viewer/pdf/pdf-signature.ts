/** True when the content starts with the PDF signature "%PDF-". */
export async function hasPdfSignature(blob: Blob): Promise<boolean> {
	const header = new Uint8Array(await blob.slice(0, 5).arrayBuffer());
	return header.length === 5 && String.fromCharCode(...header) === '%PDF-';
}
