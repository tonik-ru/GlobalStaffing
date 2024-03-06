import * as bigintConversion from 'bigint-conversion';
import { BigInteger } from './bigInt';
import { sha3_256 } from 'js-sha3';
import { concatUint8Arrays } from './misc';

// TODO: TEST THIS CLASS COMPLETELY to function exactly like C:\DEV\MpcWalletV3\MpcWallet\Services\HashTools.cs
export class HashTools {
	BI = new BigInteger();

	// Directly using bigintConversion for base64 conversion, and manually handling BigInt to Uint8Array for hashing
	computeDigestBigInt = async (...values: bigint[]): Promise<bigint> => {
		const buffer = values.map((value) => this.BI.bigIntToUint8Array(value)).flat();
		const buffer_concat = concatUint8Arrays(buffer);
		const hashBuffer = await crypto.subtle.digest('SHA-256', new Uint8Array(buffer_concat));
		// Convert hashBuffer (which is an ArrayBuffer) to a hex string without using Buffer
		const hexString = Array.from(new Uint8Array(hashBuffer))
			.map((b) => b.toString(16).padStart(2, '0'))
			.join('');
		return bigintConversion.hexToBigint(hexString);
	};

	// Assuming serialization for ECPoint to Uint8Array is handled
	computeDigestECPoint = async (...values: ECPoint[]): Promise<bigint> => {
		// Assuming serializeECPoint(point) correctly serializes ECPoint to Uint8Array
		const buffer = values.map((point) => this.serializeECPoint(point)).flat();
		const buffer_concat = concatUint8Arrays(buffer);
		const hashBuffer = await crypto.subtle.digest('SHA-256', new Uint8Array(buffer_concat));
		// Convert hashBuffer to a hex string without using Buffer
		const hexString = Array.from(new Uint8Array(hashBuffer))
			.map((b) => b.toString(16).padStart(2, '0'))
			.join('');
		return bigintConversion.hexToBigint(hexString);
	};

	createCommitmentWithUserDefinedRandomnessBigInt = (...data: bigint[]): bigint => {
		const buffer = data.map((value) => this.BI.bigIntToUint8Array(value)).flat();
		const buffer_concat = concatUint8Arrays(buffer);
		const hash = sha3_256(buffer_concat);
		return bigintConversion.hexToBigint(hash);
	};

	createCommitmentWithUserDefinedRandomness = (message: ECPoint, blindingFactor: bigint): bigint => {
		// Serialize ECPoint to bigint
		const messageSerialized = this.serializeECPointToBigInt(message);
		// Use the existing method for creating a commitment
		return this.createCommitmentWithUserDefinedRandomnessBigInt(messageSerialized, blindingFactor);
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

	// Serialize ECPoint to bigint
	serializeECPointToBigInt(point: ECPoint): bigint {
		const serialized = this.serializeECPoint(point); // Assuming this method returns Uint8Array
		return this.BI.uint8ArrayToBigInt(serialized);
	}
}
