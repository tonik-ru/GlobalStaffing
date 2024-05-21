import * as bigintConversion from 'bigint-conversion';
import { BigInteger } from './bigInt';
import { sha3_256 } from 'js-sha3';
import { concatUint8Arrays, serializeECPoint, ECtoBigInt, ECtoHex } from './misc';
import BN from 'bn.js';
import { ec as EC } from 'elliptic';
import { bigintToUint8Array } from '$lib/services/utilities/converter';
// EC
// export function hexToEC (hex:string): EC {
// 	const PKEC:EC = ecPoint.keyFromPublic(hex, 'hex').getPublic();
// 	return PKEC;
// }

export class HashTools {
	BI = new BigInteger();
	baseCurve = new EC('secp256k1');

	computeDigestBigInt = async (...values: bigint[]): Promise<bigint> => {
		
		if (values[values.length - 1] === 0n) {
			// remove last item from list
			values.pop();
		}

		const buffer = values.map((value) => new Uint8Array(bigintConversion.bigintToBuf(value))).flat();
		const buffer_concat = concatUint8Arrays(buffer);
		const hashBuffer = await crypto.subtle.digest('SHA-256', new Uint8Array(buffer_concat));
		const hexString = Array.from(new Uint8Array(hashBuffer))
			.map((b) => b.toString(16).padStart(2, '0'))
			.join('');
		return bigintConversion.hexToBigint(hexString); // TEST OK !!!!!!!
	};

	computeDigestECPoint = async (...values: ECPoint[]): Promise<bigint> => {
		const buffer = values.map((point) => serializeECPoint(point)).flat();
		const buffer_concat = concatUint8Arrays(buffer);
		const hashBuffer = await crypto.subtle.digest('SHA-256', new Uint8Array(buffer_concat));
		const hexString = Array.from(new Uint8Array(hashBuffer))
			.map((b) => b.toString(16).padStart(2, '0'))
			.join('');
		return bigintConversion.hexToBigint(hexString);
	};

	createCommitmentWithUserDefinedRandomnessBigInt = (...data: bigint[]): bigint => {
		const buffer = data.map((value) => new Uint8Array(bigintConversion.bigintToBuf(value))).flat();
		const buffer_concat = concatUint8Arrays(buffer);
		const hash = sha3_256(buffer_concat);
		return bigintConversion.hexToBigint(hash);
	};

	createCommitmentWithUserDefinedRandomnessHex = (message: string, blindingFactor: bigint): bigint => {
		const messageSerialized = this.serializeHexToBigInt(message);
		return this.createCommitmentWithUserDefinedRandomnessBigInt(messageSerialized, blindingFactor);
	};

	createCommitmentWithUserDefinedRandomnessEC = (message: EC, blindingFactor: bigint): bigint => {
		const messageSerialized = ECtoBigInt(message);
		return this.createCommitmentWithUserDefinedRandomnessBigInt(messageSerialized, blindingFactor);
	};
	
	createCommitmentWithUserDefinedRandomnessECtoEC = (message: EC, blindingFactor: bigint): EC => {
		const messageSerialized = ECtoBigInt(message);
		const big = this.createCommitmentWithUserDefinedRandomnessBigInt(messageSerialized, blindingFactor);
		const hex = bigintConversion.bigintToHex(big);
		const PKEC:EC = this.baseCurve.keyFromPublic(hex, 'hex').getPublic();
		return PKEC
	};

	async createCommitmentWithUserDefinedRandomnessDataBuffer(...data: any[]) {
		let concatenatedData = new Uint8Array(0);
		let cList:any[] = [];
		for (let i in data[0]) {
			const bnBytes = new BN(data[0][i]).toArray();
			cList.push(...bnBytes);
		}

		concatenatedData = new Uint8Array(cList); 
		const hashBuffer = sha3_256(concatenatedData);
		const commitment = bigintConversion.hexToBigint(hashBuffer);

		return commitment; // TEST OK
	}

	serializeHexToBigInt(point: string): bigint {
		return bigintConversion.hexToBigint(point);
	}

}
