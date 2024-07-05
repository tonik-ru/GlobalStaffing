import { arrayBufferToBase64, powerModBigInt } from './misc';
import { HashTools } from './hashTools';
import { BigInteger } from './bigInt';
import { AesEncryptor } from './aesEncryptor';
import * as bigintConversion from 'bigint-conversion';
import { base64StringToArrayBuffer } from '$lib/services/utilities/converter';
import OpenCrypto from 'opencrypto'

export class RSA {
    generateRSAKeyPair = async () => {
        const opencrypto = new OpenCrypto();
        try {
            // Generate RSA key pair with specified parameters
            const keyPair = await opencrypto.getRSAKeyPair(
                2048, // modulus length
                'SHA-512', // hash algorithm
                'RSA-OAEP', // padding scheme
                ['encrypt', 'decrypt', 'wrapKey', 'unwrapKey'], // usages
                true // isExtractable
            );
    
            // Export keys to PEM format
            const publicKeyPEM = await opencrypto.cryptoToBase64(keyPair.publicKey, 'spki');
            const privateKeyPEM = await opencrypto.cryptoToBase64(keyPair.privateKey, 'pkcs8');
    
            return { publicKey: publicKeyPEM, privateKey: privateKeyPEM };
        } catch (error) {
            console.error('Error generating RSA keys:', error);
        }
    }
}

const AES = new AesEncryptor();

export class DataEncryptorService {
	
	encrypt = async (data:Uint8Array, publicKey:any) => {
		const rsaKey = await this.importPublicKey(publicKey);
		const aesKey = window.crypto.getRandomValues(new Uint8Array(32));
		const encryptedData = await AES.encrypt(aesKey, data);
        const encryptedKey = await this.rsaEncrypt(rsaKey, aesKey);

		const encryptedKeyBase64 = arrayBufferToBase64(encryptedKey);
        const encryptedDataBase64 = arrayBufferToBase64(encryptedData.ciphertext);

        return `${encryptedKeyBase64}\n${encryptedDataBase64}`;
	}

	decrypt = async (encString:string, privateKey:any) => {
        if (!encString) return new Uint8Array(0);

        const [encryptedKeyBase64, encryptedDataBase64] = encString.split('\n');
        const encryptedKey = base64StringToArrayBuffer(encryptedKeyBase64);
        const encryptedData = base64StringToArrayBuffer(encryptedDataBase64);

        const rsaKey = await this.importPrivateKey(privateKey);
        const aesKey = await this.rsaDecrypt(rsaKey, encryptedKey);
        const decryptedData = await AES.decrypt(aesKey, encryptedData);

        return decryptedData.plaintext;
    }

	importPublicKey = async (pem) => {
        const binaryDer = this.pemToBinary(pem);
        return crypto.subtle.importKey(
            'spki',
            binaryDer,
            {
                name: 'RSA-OAEP',
                hash: 'SHA-256'
            },
            true,
            ['encrypt']
        );
    }


	importPrivateKey = async (pem) => {
        const binaryDer = this.pemToBinary(pem);
        return crypto.subtle.importKey(
            'pkcs8',
            binaryDer,
            {
                name: 'RSA-OAEP',
                hash: 'SHA-256'
            },
            true,
            ['decrypt']
        );
    }

	pemToBinary(pem) {
        const lines = pem.split('\n');
        const base64 = lines.slice(1, lines.length - 1).join('');
        return  base64StringToArrayBuffer(base64) //this.base64ToArrayBuffer(base64);
    }

	rsaEncrypt = async (publicKey, data:Uint8Array) => {
        return crypto.subtle.encrypt(
            {
                name: 'RSA-OAEP'
            },
            publicKey,
            data
        );
    }

	rsaDecrypt = async(privateKey, data) => {
        return crypto.subtle.decrypt(
            {
                name: 'RSA-OAEP'
            },
            privateKey,
            data
        );
    }

}
