export function simpleHash(str: string): string {
	let hash = 0;
	for (let i = 0; i < str.length; i++) {
	  const char = str.charCodeAt(i);
	  hash = ((hash << 5) - hash) + char;
	  hash = hash & hash; // Convert to 32-bit integer
	}
	return Math.abs(hash).toString(36);
  }
  



// Matches VB.NET Encryptor: AES-256-CBC, PKCS7, ASCII, fixed IV, key padded/truncated to 32 with 'X'.
const FIXED_IV = new Uint8Array([121, 241, 10, 1, 132, 74, 11, 39, 255, 91, 45, 78, 14, 211, 22, 62]);

function stripNulls(s: string) {
	return s.replace(/\u0000/g, '');
}

// ASCII encode: >0x7F => '?'
function toAsciiBytes(s: string) {
	const out = new Uint8Array(s.length);
	for (let i = 0; i < s.length; i++) {
		const c = s.charCodeAt(i);
		out[i] = c <= 0x7f ? c : 63;
	}
	return out;
}

// Base64 helpers
function toBase64(buf: ArrayBuffer) {
	const bytes = new Uint8Array(buf);
	let bin = '';
	for (let i = 0; i < bytes.length; i++) bin += String.fromCharCode(bytes[i]);
	return btoa(bin);
}
function fromBase64(b64: string) {
	const bin = atob(b64);
	const out = new Uint8Array(bin.length);
	for (let i = 0; i < bin.length; i++) out[i] = bin.charCodeAt(i);
	return out;
}

function prepareKey32(key: string) {
	let ks = key ?? '';
	if (ks.length >= 32) ks = ks.substring(0, 32);
	else ks = ks + 'X'.repeat(32 - ks.length);
	return toAsciiBytes(ks);
}

async function importAesCbcKey(raw: Uint8Array, usage: KeyUsage[]) {
	return crypto.subtle.importKey('raw', raw, { name: 'AES-CBC' }, false, usage);
}

export async function encryptString128Bit(vstrTextToBeEncrypted: string | null | undefined, vstrEncryptionKey: string): Promise<string> {
	const text = stripNulls(vstrTextToBeEncrypted ?? '');
	const keyBytes = prepareKey32(vstrEncryptionKey);
	const valueBytes = toAsciiBytes(text);
	const key = await importAesCbcKey(keyBytes, ['encrypt']);
	const cipherBuf = await crypto.subtle.encrypt({ name: 'AES-CBC', iv: FIXED_IV }, key, valueBytes);
	return toBase64(cipherBuf);
}

export async function decryptString128Bit(vstrStringToBeDecrypted: string, vstrDecryptionKey: string): Promise<string> {
	const keyBytes = prepareKey32(vstrDecryptionKey);
	const key = await importAesCbcKey(keyBytes, ['decrypt']);
	const cipherBytes = fromBase64(vstrStringToBeDecrypted);
	const plainBuf = await crypto.subtle.decrypt({ name: 'AES-CBC', iv: FIXED_IV }, key, cipherBytes);
	// VB.NET dec builds ASCII string from a buffer that may include trailing zeros, then strips nulls.
	// WebCrypto returns the exact plaintext; we just ASCII-decode and strip nulls to match.
	const bytes = new Uint8Array(plainBuf);
	let s = '';
	for (let i = 0; i < bytes.length; i++) s += String.fromCharCode(bytes[i] <= 0x7f ? bytes[i] : 63);
	return stripNulls(s);
}
