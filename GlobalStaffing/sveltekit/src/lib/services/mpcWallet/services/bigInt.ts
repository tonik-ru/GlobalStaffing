import BN from 'bn.js'; // https://github.com/indutny/bn.js

export class BigInteger {
	bigIntegerRandom = (sizeInBits: number, bytes?: Uint8Array): BigInt => {
		if (sizeInBits < 0) {
			throw new Error('sizeInBits must be non-negative');
		}

		// If bytes are provided, use them; otherwise, generate random bytes
		if (!bytes) {
			const nBytes = Math.ceil(sizeInBits / 8);
			bytes = new Uint8Array(nBytes);
			window.crypto.getRandomValues(bytes);
		}

		// Interpret the bytes array as a big-endian BigInt
		let bigInt = BigInt(0);
		for (let i = 0; i < bytes.length; i++) {
			bigInt = (bigInt << BigInt(8)) + BigInt(bytes[i]);
		}

		// If the actual bit size is larger than desired, mask off excess bits
		if (sizeInBits > 0) {
			const bitMask = (BigInt(1) << BigInt(sizeInBits)) - BigInt(1);
			bigInt &= bitMask;
		}

		return bigInt as BigInt;
	};

	genRandomBigIntInRange = async (minValue: BigInt, maxValue: BigInt): Promise<BigInt> => {
		// Ensure minValue and maxValue are BN instances
		const minBN = new BN(minValue);
		const maxBN = new BN(maxValue);

		if (minBN.gte(maxBN)) {
			throw new Error('minValue must be less than maxValue');
		}

		const range = maxBN.sub(minBN);
		const rangeByteLength = Math.ceil(range.bitLength() / 8);

		let randomBN;
		do {
			const randomBytes = new Uint8Array(rangeByteLength);
			window.crypto.getRandomValues(randomBytes);

			// Convert the Uint8Array to a BN
			randomBN = new BN(randomBytes);

			// Adjust the randomBN to be within the range [0, range)
			randomBN = randomBN.mod(range);
		} while (randomBN.gte(range)); // This check is now redundant since mod ensures it's within range

		// Shift the randomBN into the correct range [minValue, maxValue)
		return randomBN.add(minBN);
	};
	// // Usage, equivalent to BigInteger.One.GenRandomBits(BigInteger.One, phi, _rng);
	// const minValue = BigInt(1);
	// const maxValue = /* Your phi value as BigInt */;
	// genRandomBigIntInRange(minValue, maxValue).then(randomBigInt => {
	//     console.log(`Random BigInt: ${randomBigInt}`);
	// });

	bigIntToUint8Array = (bigint: BigInt): Uint8Array => {
		const hex = bigint.toString(16);
		const size = Math.ceil(hex.length / 2);
		const buffer = new Uint8Array(size);
		for (let i = 0; i < size; i++) {
			buffer[i] = parseInt(hex.substr(i * 2, 2), 16);
		}
		return buffer;
	};
}
