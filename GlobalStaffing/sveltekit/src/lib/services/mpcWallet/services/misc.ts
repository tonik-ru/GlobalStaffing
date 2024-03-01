import * as bigintConversion from 'bigint-conversion';
import BN from 'bn.js'; // https://github.com/indutny/bn.js
import { BigInteger } from './bigInt';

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
	let xmlStr = `<PaillierKeyValue>`;
	xmlStr += `<N>${bigintConversion.bigintToBase64(key.publicKey.n)}</N>`;
	xmlStr += `<G>${bigintConversion.bigintToBase64(key.publicKey.g)}</G>`;

	const maxPlaintextBits = key.publicKey.n.toString(2).length - 1;
	xmlStr += `<MaxPlaintextBits>${maxPlaintextBits}</MaxPlaintextBits>`;
	// xmlStr += `<MaxPlaintextBits>${key.maxPlaintextBits}</MaxPlaintextBits>`;
	// xmlStr += `<PlaintextDecPlace>${key.plaintextDecPlace}</PlaintextDecPlace>`;
	xmlStr += `<PlaintextDecPlace>${0}</PlaintextDecPlace>`; // harcoding plaintextDecPlace to 0 for now

	if (includePrivateParameters) {
		xmlStr += `<Lambda>${bigintConversion.bigintToBase64(key.privateKey.lambda)}</Lambda>`;
		xmlStr += `<Mu>${bigintConversion.bigintToBase64(key.privateKey.mu)}</Mu>`;
		xmlStr += `<P>${bigintConversion.bigintToBase64(key.privateKey._p)}</P>`;
		xmlStr += `<Q>${bigintConversion.bigintToBase64(key.privateKey._q)}</Q>`;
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
	const totalLength = arrays.reduce((acc, value) => acc + value.length, 0);
	const result = new Uint8Array(totalLength);

	let offset = 0;
	for (const arr of arrays) {
		result.set(arr, offset);
		offset += arr.length;
	}

	return result;
}

export function serializeECPoint(point: ECPoint): Uint8Array {
	// Convert the x and y bigint components to Uint8Array
	const xBytes = BI.bigIntToUint8Array(point.x);
	const yBytes = BI.bigIntToUint8Array(point.y);

	const combined = new Uint8Array(xBytes.length + yBytes.length);
	combined.set(xBytes);
	combined.set(yBytes, xBytes.length);

	return combined;
}

// export const modInverse = (a: any, m: any): BigInt | null => {
// 	let [oldR, r] = [m, a];
// 	let [oldS, s]: any = [BigInt(0), BigInt(1)];

// 	while (r !== BigInt(0)) {
// 		const quotient = oldR / r;
// 		[oldR, r] = [r, oldR - quotient * r];
// 		[oldS, s] = [s, oldS - quotient * s];
// 	}

// 	if (oldR > BigInt(1)) return null; // a and m are not coprime, no modular inverse exists

// 	return oldS < BigInt(0) ? oldS + m : oldS;
// };

// function extEuclid(a: any, b: any): [any, any] {
// 	if (b === 0n) {
// 		return [1n, 0n]; // Base case: gcd(a, 0) = a
// 	} else {
// 		const [q, r] = [a / b, a % b];
// 		const [s, t] = extEuclid(b, r);
// 		return [t, s - q * t];
// 	}
// }
