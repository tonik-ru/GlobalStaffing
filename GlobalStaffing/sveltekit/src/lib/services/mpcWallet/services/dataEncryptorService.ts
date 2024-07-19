import { arrayBufferToBase64, powerModBigInt } from './misc';
import { HashTools } from './hashTools';
import { BigInteger } from './bigInt';
import { AesEncryptor } from './aesEncryptor';
import * as bigintConversion from 'bigint-conversion';
import { base64StringToArrayBuffer } from '$lib/services/utilities/converter';

export class RSA {
    generateRSAKeyPair = async () => {
        const key = await crypto.subtle.generateKey(
            {
                name: "RSASSA-PKCS1-v1_5",
                modulusLength: 2048, //can be 1024, 2048, or 4096
                publicExponent: new Uint8Array([0x01, 0x00, 0x01]),
                hash: {name: "SHA-1"}, //can be "SHA-1", "SHA-256", "SHA-384", or "SHA-512"
            },
            true, //whether the key is extractable (i.e. can be used in exportKey)
            ["sign", "verify"] //can be any combination of "sign" and "verify"
        );
        
        const exported:ArrayBuffer = await crypto.subtle.exportKey(
            "spki", //can be "jwk" (public or private), "spki" (public only), or "pkcs8" (private only)
            key.publicKey //can be a publicKey or privateKey, as long as extractable was true
        );
        const exportedAsBase64 =  arrayBufferToBase64(new Uint8Array(exported));
        console.log('%csrc\lib\services\mpcWallet\services\dataEncryptorService.ts:32 exportedAsBase64mine', 'color: #007acc;', exportedAsBase64);
        
        const exportedPriv = await crypto.subtle.exportKey(
            "pkcs8", //can be "jwk" (public or private), "spki" (public only), or "pkcs8" (private only)
            key.privateKey //can be a publicKey or privateKey, as long as extractable was true
        );
        const exportedPrivateAsBase64 = arrayBufferToBase64(new Uint8Array(exportedPriv));
        console.log(exportedPrivateAsBase64);

        return {rsaPublic:exportedAsBase64, rsaPrivate:exportedPrivateAsBase64};

    }
}

const AES = new AesEncryptor();

export class DataEncryptorService {
	
	encrypt = async (data:Uint8Array, publicKey:string) => {
        const rsaKey = await this.importPublicKey(publicKey);
		const aesKey = crypto.getRandomValues(new Uint8Array(32));
		const encryptedData = await AES.encrypt(aesKey, data);
        const encryptedKey = await this.rsaEncrypt(rsaKey, aesKey);

		const encryptedKeyBase64 = arrayBufferToBase64(encryptedKey);
        const encryptedDataBase64 = arrayBufferToBase64(encryptedData.ciphertext);

        return `${encryptedKeyBase64}\n${encryptedDataBase64}`;
	}

	decrypt = async (encString:string, privateKey:any) => {
        if (!encString) return new Uint8Array(0);
        // const [encryptedKeyBase64, encryptedDataBase64] = encString.split('\n');
        // const encryptedKey = base64StringToArrayBuffer(encryptedKeyBase64);
        const encryptedData = new Uint8Array(base64StringToArrayBuffer(encString));

        const rsaKey = await this.importPrivateKey(privateKey);
        const decrypted = await this.rsaDecrypt(rsaKey, encryptedData);
        // const decryptedData = await AES.decrypt(new Uint8Array(aesKey), encryptedData);
        // debugger

        return new Uint8Array(decrypted);
    }

	importPublicKey = async (publicKey:string) => {
        // Convert the Base64 encoded key to an ArrayBuffer
        const binaryDerString = window.atob(publicKey);
        const binaryDer = new Uint8Array(binaryDerString.length);
        for (let i = 0; i < binaryDerString.length; i++) {
            binaryDer[i] = binaryDerString.charCodeAt(i);
        }

        // Import the key
        return window.crypto.subtle.importKey(
            'pkcs8',
            binaryDer.buffer,
            {
                name: 'RSA-OAEP', // Change to the algorithm you are using
                hash: 'SHA-1'   // Change to the hash algorithm you are using
            },
            true,
            ['decrypt'] // Usage depending on your case, e.g., 'sign', 'decrypt'
        );
    }


	importPrivateKey = async (privateKey:string) => {
        const binaryDer = new Uint8Array(base64StringToArrayBuffer(privateKey));
        const pk = await crypto.subtle.importKey(
            'pkcs8',
            binaryDer,
            {
                name: 'RSA-OAEP',
                hash: 'SHA-1'
            } as RsaHashedImportParams,
            true,
            ['decrypt']
        );
        return pk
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
        try {
            
            const decrypted = await crypto.subtle.decrypt(
                {
                    name: 'RSA-OAEP'
                },
                privateKey,
                data
            );
            return decrypted
        } catch (error) {
            throw new Error( String(error));
        }
    }

}
