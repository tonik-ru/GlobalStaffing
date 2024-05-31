import * as bigintConversion from 'bigint-conversion';
import { ec as EC } from 'elliptic';
import BN from 'bn.js'; // https://github.com/indutny/bn.js
import { BigInteger } from './bigInt';
import { BNtoBigInt, bigintToUint8Array, arrayBufferToBase64 as test } from '$lib/services/utilities/converter';
import { uint8ArrayToBigint } from '../../utilities/converter';

const BI = new BigInteger();
// export function bigIntToBase64(bigint: BigInt) {
// 	const hex: string = bigint.toString(16);
// 	const hexArray: number[] = [];
// 	for (let i = 0; i < hex.length; i += 2) {
// 		hexArray.push(parseInt(hex.substr(i, 2), 16));
// 	}
// 	const byteArray: any = new Uint8Array(hexArray);
// 	return btoa(String.fromCharCode.apply(null, byteArray));
// }
// export function bigIntToUint8Array(bigint: BigInt): Uint8Array {
// 	const hex = bigint.toString(16);
// 	const length = Math.ceil(hex.length / 2);
// 	const buffer = new Uint8Array(length);
// 	for (let i = 0, j = 0; j < hex.length; i++, j += 2) {
// 		buffer[i] = parseInt(hex.substr(j, 2), 16);
// 	}
// 	return buffer.reverse(); // Reverse to match the big-endian order
// }

export function keyToXmlString(key, includePrivateParameters = false) {

	// convert testing keys
	if (key.G !== undefined) {
		key = {
			publicKey: {
				n: uint8ArrayToBigint(key.N),
				g: uint8ArrayToBigint(key.G),
			},
			privateKey: {
				lambda:uint8ArrayToBigint(key.Lambda),
				mu: uint8ArrayToBigint(key.Mu),
				_p: uint8ArrayToBigint(key.P),
				_q: uint8ArrayToBigint(key.Q)
			}
		}
	}

	// debugger
	let xmlStr = `<PaillierKeyValue>`;
	xmlStr += `<N>${arrayBufferToBase64(bigintToUint8Array(key.publicKey.n))}</N>`;
	xmlStr += `<G>${arrayBufferToBase64(bigintToUint8Array(key.publicKey.g))}</G>`;

	// xmlStr += `<NTest>${ arrayBufferToBase64(bigintToUint8Array(key.publicKey.n)) }</NTest>`;

	const maxPlaintextBits = key.publicKey.n.toString(2).length;
	xmlStr += `<MaxPlaintextBits>${maxPlaintextBits}</MaxPlaintextBits>`;
	// xmlStr += `<MaxPlaintextBits>${key.maxPlaintextBits}</MaxPlaintextBits>`;
	// xmlStr += `<PlaintextDecPlace>${key.plaintextDecPlace}</PlaintextDecPlace>`;
	xmlStr += `<PlaintextDecPlace>${0}</PlaintextDecPlace>`; // harcoding plaintextDecPlace to 0 for now

	if (includePrivateParameters) {
		xmlStr += `<Lambda>${arrayBufferToBase64(bigintToUint8Array(key.privateKey.lambda))}</Lambda>`;
		xmlStr += `<Mu>${arrayBufferToBase64(bigintToUint8Array(key.privateKey.mu))}</Mu>`;
		xmlStr += `<P>${arrayBufferToBase64(bigintToUint8Array(key.privateKey._p))}</P>`;
		xmlStr += `<Q>${arrayBufferToBase64(bigintToUint8Array(key.privateKey._q))}</Q>`;
		// xmlStr += `<Q>${bigintConversion.bigintToBase64(key.privateKey._q)}</Q>`; // bad conversion example
	}

	xmlStr += `</PaillierKeyValue>`;
	return xmlStr;
}


export function calculateModularInverse(aValue: string, mValue: string): bigint {
	// Create BN instances
	const a = new BN(aValue, 10); // The '10' specifies base-10 (decimal) input
	const m = new BN(mValue, 10);

	// Calculate modular inverse
	const inverse = a.invm(m);

	// Return the result as a base-10 string
	return BigInt(inverse.toString(10));
}

export function powerModBigInt(base: bigint, exponent: bigint, modulus: bigint): bigint {
	let b = BigInt(base);
	let e = (exponent = BigInt(exponent));
	let m = (modulus = BigInt(modulus));
	if (m === 1n) return 0n;
	let result = 1n;
	b = b % m;
	while (e > 0n) {
		if (e % 2n === 1n)
			// Check if exponent is odd
			result = (result * b) % m;
		e = e >> 1n; // Divide exponent by 2
		b = (b * b) % m;
	}
	return result;
}

export function concatUint8Arrays(arrays: Uint8Array[]): Uint8Array {
	// Calculate the total length of the merged array
	let totalLength = arrays.reduce((sum, array) => sum + array.length, 0);
  
	// Create a new Uint8Array with the total length
	let mergedArray = new Uint8Array(totalLength);
  
	// Keep track of the current offset in the merged array
	let offset = 0;
  
	// Iterate through each array and set its values in the merged array
	for (let array of arrays) {
	  mergedArray.set(array, offset);
	  offset += array.length;
	}
  
	return mergedArray;
  }

export function serializeECPoint(point: ECPoint): Uint8Array {
	const xBytes = BI.bigIntToUint8Array(point.x);
	const yBytes = BI.bigIntToUint8Array(point.y);

	const combined = new Uint8Array(xBytes.length + yBytes.length);
	combined.set(xBytes);
	combined.set(yBytes, xBytes.length);

	return combined;
}


export function arrayBufferToBase64(buffer) {
    // Create a Uint8Array from ArrayBuffer
    const uint8Array = new Uint8Array(buffer);
    
    // Convert the Uint8Array to a string
    const binaryString = uint8Array.reduce((acc, byte) => acc + String.fromCharCode(byte), '');
    
    // Encode the string to Base64
    const base64String = btoa(binaryString);
    
    return base64String;
}



export function ECtoHex (ec: EC): string {
	const compress = ec.encodeCompressed();
	const hex = bigintConversion.bufToHex(compress);
	return hex;
}

export function ECtoBigInt (ec: EC): bigint {
	const compress = ec.encodeCompressed();
	const bint = bigintConversion.bufToBigint(compress);
	return bint;
}


export function plaintextAdd(first: bigint, second: bigint, n2: bigint): bigint {
	const fBN = new BN(first);
	const sBN = new BN(second);
	const n2BN = new BN(n2);
	const result = fBN.mul(sBN).mod(n2BN);
	return BNtoBigInt(result);
}


export function processByteBlock(block: bigint, lambda:bigint, n2:bigint, n: bigint, mu:bigint): BN {
	const blockBN = new BN(block);
    const lambdaBN = new BN(lambda);
    const n2BN = new BN(n2);
    const nBN = new BN(n);
    const muBN = new BN(mu);
    const oneBN = new BN(1);

    // Modular exponentiation and other operations
    const calc = blockBN.toRed(BN.red(n2BN)).redPow(lambdaBN).fromRed().sub(oneBN).div(nBN);
    const res = calc.mul(muBN).mod(nBN);
	const resBigInt = BNtoBigInt(res);
	return res;


	// const bigInteger2 = (bigInteger ** this.keyStruct.Lambda % this.keyStruct.NSquare - BigInt(1)) / this.keyStruct.N;
	// return bigInteger2 * this.keyStruct.Mu % this.keyStruct.N;
}