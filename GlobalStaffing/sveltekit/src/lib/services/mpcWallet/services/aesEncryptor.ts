import * as bigintConversion from 'bigint-conversion';

export class AesEncryptor {
	async encrypt(key, plaintext) {
		const aesKey = key.slice(0, key.length / 2);
		const iv = key.slice(key.length / 2);

		// Import the raw AES key to the CryptoKey object
		const cryptoKey = await window.crypto.subtle.importKey('raw', aesKey, { name: 'AES-CBC' }, false, ['encrypt']);

		// Encrypt the plaintext
		const encryptedData = await window.crypto.subtle.encrypt({ name: 'AES-CBC', iv }, cryptoKey, plaintext);
		const uinit = new Uint8Array(encryptedData);

		console.log(uinit);
		return { ciphertext: uinit, iv };
	}

	async decrypt(key, ciphertext) {
		const aesKey = key.slice(0, key.length / 2);
		const iv = key.slice(key.length / 2);

		// Import the raw AES key to the CryptoKey object
		const cryptoKey = await window.crypto.subtle.importKey('raw', aesKey, { name: 'AES-CBC' }, false, ['decrypt']);

		// Decrypt the ciphertext
		const decryptedData = await window.crypto.subtle.decrypt({ name: 'AES-CBC', iv }, cryptoKey, ciphertext);

		return { plaintext: new Uint8Array(decryptedData) };
	}
}
