import BN from 'bn.js'; // https://github.com/indutny/bn.js

export class BigInteger {
	bigIntegerRandom = (sizeInBits: number, bytes?: Uint8Array): bigint => {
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

		return bigInt;
	};

	bigIntegerRandomFromBigInt = async (max: bigint): Promise<bigint> => {
		if (max <= 0n) {
			throw new Error('Max must be positive');
		}
		const maxBytes = (max.toString(2).length + 7) >> 3; // Calculate byte length
		const maxBits = maxBytes * 8;
		let randBigInt;
		do {
			const randBytes = new Uint8Array(maxBytes);
			await window.crypto.getRandomValues(randBytes);
			randBigInt = BigInt(
				'0x' +
					Array.from(randBytes)
						.map((b) => b.toString(16).padStart(2, '0'))
						.join('')
			);
			// Clear bits above the maximum's bit length to ensure uniform distribution
			randBigInt = randBigInt & ((1n << BigInt(maxBits)) - 1n);
		} while (randBigInt >= max);
		return randBigInt;
	};

	genRandomBigIntInRange = async (minValue: bigint, maxValue: bigint): Promise<bigint> => {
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
		return BigInt(randomBN.add(minBN).toString(10));
	};
	// // Usage, equivalent to BigInteger.One.GenRandomBits(BigInteger.One, phi, _rng);
	// const minValue = BigInt(1);
	// const maxValue = /* Your phi value as BigInt */;
	// genRandomBigIntInRange(minValue, maxValue).then(randomBigInt => {
	//     console.log(`Random BigInt: ${randomBigInt}`);
	// });

	bigIntToUint8Array = (bigint: bigint): Uint8Array => {
		const hex = bigint.toString(16);
		const size = Math.ceil(hex.length / 2);
		const buffer = new Uint8Array(size);
		for (let i = 0; i < size; i++) {
			buffer[i] = parseInt(hex.substr(i * 2, 2), 16);
		}
		return buffer;
	};

	uint8ArrayToBigInt = (bytes: Uint8Array): bigint => {
		// Convert a Uint8Array to a hexadecimal string
		const hex = Array.from(bytes)
			.map((b) => b.toString(16).padStart(2, '0'))
			.join('');
		// Convert the hexadecimal string to BigInt
		return BigInt(`0x${hex}`);
	};

	gcd = (a: bigint, b: bigint): bigint => {
		// Ensure inputs are non-negative
		let u = a >= 0n ? a : -a;
		let v = b >= 0n ? b : -b;

		while (v !== 0n) {
			let r = u % v;
			u = v;
			v = r;
		}

		return u;
	};

	genRandomBits(minValue: bigint, maxValue: bigint): bigint {
		if (minValue > maxValue) {
			throw new Error('minValue must be less than or equal to maxValue');
		}
	
		if (minValue === maxValue) {
			return minValue;
		}
	
		const range = maxValue - minValue;
		const rangeBytes = range.toString(16).length;
		let randomBigInt: bigint;
	
		do {
			const randomBytes = new Uint8Array(Math.ceil(rangeBytes / 2));
			window.crypto.getRandomValues(randomBytes); // Securely generate random bytes
	
			randomBigInt = BigInt(0);
			for (const byte of randomBytes) {
				randomBigInt = (randomBigInt << BigInt(8)) + BigInt(byte);
			}
	
			// Ensure the random bigint is within the range
			randomBigInt = randomBigInt & range;
		} while (randomBigInt > range);
	
		return randomBigInt + minValue;
	}
}
