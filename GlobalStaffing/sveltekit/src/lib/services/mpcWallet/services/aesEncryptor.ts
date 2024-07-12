/* 
	DON NOT CHNAGE THIS FILE!!!!!!!!!!!!!!!!
*/

import { arrayBufferToString, base64StringToArrayBuffer, stringToArrayBuffer } from '$lib/services/utilities/converter';
import * as bigintConversion from 'bigint-conversion';


export class AesEncryptor {
	async encrypt(key, plaintext) {
		const aesKey = key.slice(0, key.length / 2);
		const iv = key.slice(key.length / 2);

		const cryptoKey = await window.crypto.subtle.importKey('raw', aesKey, { name: 'AES-CBC' }, false, ['encrypt']);
		const encryptedData = await window.crypto.subtle.encrypt({ name: 'AES-CBC', iv }, cryptoKey, plaintext);
		const uinit = new Uint8Array(encryptedData);

		// console.log(uinit);
		return { ciphertext: uinit, iv };
	}

	async decrypt(key, ciphertext:ArrayBuffer) {	
		const aesKey = key.slice(0, key.length / 2);
		const iv = key.slice(key.length / 2);
		// Import the raw AES key to the CryptoKey object
		const cryptoKey = await window.crypto.subtle.importKey('raw', aesKey, { name: 'AES-CBC' }, false, ['decrypt']);
		// Decrypt the ciphertext
		
		// console.log("decrypt-cipher", ciphertext)
		const decryptedData = await window.crypto.subtle.decrypt({ name: 'AES-CBC', iv }, cryptoKey, ciphertext);
		// console.log("decryptedData", new Uint8Array(decryptedData))
		return { plaintext: new Uint8Array(decryptedData) };

		
	}

	async encryptKey(message, key) {
		const encoder = new TextEncoder();
		const keyData = encoder.encode(key);
		const hashedKey = await crypto.subtle.digest('SHA-256', keyData);
		const aesKey = new Uint8Array(hashedKey).slice(0, 16);
		const iv = crypto.getRandomValues(new Uint8Array(12));
		const cryptoKey = await crypto.subtle.importKey('raw', aesKey, { name: 'AES-GCM' }, false, ['encrypt']);
		const encrypted = await crypto.subtle.encrypt({ name: 'AES-GCM', iv }, cryptoKey, encoder.encode(message));
		// Combine the IV and the encrypted data
		const encryptedData = new Uint8Array(iv.length + encrypted.byteLength);
		encryptedData.set(iv);
		encryptedData.set(new Uint8Array(encrypted), iv.length);
		return encryptedData;
	}

	async decryptKey(encryptedData, key) {
		encryptedData = base64StringToArrayBuffer(encryptedData)
		const encoder = new TextEncoder();
		const keyData = encoder.encode(key);
		const hashedKey = await crypto.subtle.digest('SHA-256', keyData);
		const aesKey = new Uint8Array(hashedKey).slice(0, 16); // For a 128-bit AES key
		const iv = encryptedData.slice(0, 12);
		const ciphertext = encryptedData.slice(12);
		const cryptoKey = await crypto.subtle.importKey('raw', aesKey, { name: 'AES-GCM' }, false, ['decrypt']);
		let decrypted:ArrayBuffer;
		try {
			decrypted = await crypto.subtle.decrypt({ name: 'AES-GCM', iv }, cryptoKey, ciphertext);
		} catch (error) {
			throw new Error('Invalid key or encrypted data');
		}
		return new TextDecoder().decode(decrypted);
	}

}
