import * as bigintConversion from 'bigint-conversion';
import { BigInteger } from './bigInt';
import { sha3_256 } from 'js-sha3';
import { concatUint8Arrays } from './misc';

// TODO: TEST THIS CLASS COMPLETELY to function exactly like C:\DEV\MpcWalletV3\MpcWallet\Services\HashTools.cs
export class HashTools {
	BI = new BigInteger();

	// Directly using bigintConversion for base64 conversion, and manually handling BigInt to Uint8Array for hashing
	computeDigestBigInt = async (...values: BigInt[]): Promise<BigInt> => {
		const buffer = values.map((value) => this.BI.bigIntToUint8Array(value)).flat();
		const buffer_concat = concatUint8Arrays(buffer);
		const hashBuffer = await crypto.subtle.digest('SHA-256', new Uint8Array(buffer_concat));
		return bigintConversion.hexToBigint(Buffer.from(hashBuffer).toString('hex'));
	};

	// Assuming serialization for ECPoint to Uint8Array is handled
	computeDigestECPoint = async (...values: ECPoint[]): Promise<BigInt> => {
		const buffer = values.map((point) => this.serializeECPoint(point)).flat();
		const buffer_concat = concatUint8Arrays(buffer);
		const hashBuffer = await crypto.subtle.digest('SHA-256', new Uint8Array(buffer_concat));
		return bigintConversion.hexToBigint(Buffer.from(hashBuffer).toString('hex'));
	};

	createCommitmentWithUserDefinedRandomnessBigInt = (...data: BigInt[]): BigInt => {
		const buffer = data.map((value) => this.BI.bigIntToUint8Array(value)).flat();
		const buffer_concat = concatUint8Arrays(buffer);
		const hash = sha3_256(buffer_concat);
		return bigintConversion.hexToBigint(hash);
	};

	// Placeholder for serialization method
	serializeECPoint = (point: ECPoint): Uint8Array => {
		// Convert the point's x and y BigInt values to Uint8Array and concatenate
		const xBytes = this.BI.bigIntToUint8Array(point.x);
		const yBytes = this.BI.bigIntToUint8Array(point.y);
		const combined = new Uint8Array(xBytes.length + yBytes.length);
		combined.set(xBytes);
		combined.set(yBytes, xBytes.length);
		return combined;
	};
}
