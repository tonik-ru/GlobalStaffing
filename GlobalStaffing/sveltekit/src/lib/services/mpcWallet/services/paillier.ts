// import BN from 'bn.js';
// import * as bigintConversion from 'bigint-conversion';
// import * as bigintCryptoUtils from 'bigint-crypto-utils';
// import { bigintToUint8Array, BNtoBigInt } from '$lib/services/utilities/converter';

// interface PaillierKeyStruct {
//     N: BN;
//     G: BN;
//     Lambda: BN;
//     Mu: BN;
//     NSquare: BN;
// }

// class PaillierEncryptor {
//     private keyStruct: PaillierKeyStruct;

//     constructor(keyStruct: PaillierKeyStruct) {
//         this.keyStruct = keyStruct;
//     }

//     public processBigInteger(message: BN, r: BN): Uint8Array {
//         const nSquare = this.keyStruct.NSquare;
//         const gm = this.keyStruct.G.pow(message, nSquare);
//         const rn = r.pow(this.keyStruct.N, nSquare);
//         const ra = gm.mul(rn).mod(nSquare);
//         return bigintToUint8Array(BNtoBigInt(ra)); 
//     }
// }

// class PaillierDecryptor {
//     private keyStruct: PaillierKeyStruct;

//     constructor(keyStruct: PaillierKeyStruct) {
//         this.keyStruct = keyStruct;
//     }

//     public processByteBlock(encryptedData: Uint8Array): BN {
//         const c = new BN(bigintConversion.bufToBigint(encryptedData));
//         const u = c.pow(this.keyStruct.Lambda, this.keyStruct.NSquare);
//         const l = u.subn(1).div(this.keyStruct.N);
//         return l.mul(this.keyStruct.Mu).mod(this.keyStruct.N);
//     }
// }

// export class Paillier {
//     private keyStruct: PaillierKeyStruct;
//     public Encryptor: PaillierEncryptor;
//     public Decryptor: PaillierDecryptor;

//     private constructor(keyStruct: PaillierKeyStruct) {
//         this.keyStruct = keyStruct;
//         this.Encryptor = new PaillierEncryptor(keyStruct);
//         this.Decryptor = new PaillierDecryptor(keyStruct);
//     }

//     public static async create(keySize: number): Promise<Paillier> {
//         const { p, q, N } = await this.genPaillierModulus(keySize);
//         const keyStruct = this.createKeyPair(p, q, N);
//         return new Paillier(keyStruct);
//     }

//     private static async genPaillierModulus(keySize: number): Promise<{ p: BN, q: BN, N: BN }> {
//         let N: BN, p: BN, q: BN;

//         const halfKeyStrength = keySize >> 1;
//         do {
//             p = await bigintCryptoUtils.prime(halfKeyStrength);
//             q = await bigintCryptoUtils.prime(halfKeyStrength);

//             N = new BN(p).mul(new BN(q));
//         } while (N.bitLength() !== keySize);

//         return { p, q, N };
//     }

//     private static createKeyPair(p: BN, q: BN, N: BN): PaillierKeyStruct {
//         const G = N.addn(1);
//         const Lambda = new BN(p).subn(1).mul(new BN(q).subn(1));
//         const Mu = Lambda.invm(N);

//         return {
//             N, G, Lambda, Mu, NSquare: N.mul(N)
//         };
//     }

//     public async encryptData(message: BN): Promise<Uint8Array> {
//         const encodedMessage = this.encode(message);
//         const r = await bigintCryptoUtils.randBetween(BN.one, this.keyStruct.N);
//         return this.Encryptor.processBigInteger(encodedMessage, r);
//     }

//     public decryptData(encryptedData: Uint8Array): BN {
//         return this.Decryptor.processByteBlock(encryptedData);
//     }

//     private encode(message: BN): BN {
//         if (message.isNeg()) {
//             return message.add(this.keyStruct.N);
//         }
//         return message;
//     }
// }

// // Usage example
// (async () => {
//     const keySize = 2048;
//     const paillier = await Paillier.create(keySize);

//     const message = new BN('123456789012345678901234567890');

//     const encryptedData = await paillier.encryptData(message);
//     console.log('Encrypted Data:', bigintConversion.bufToHex(encryptedData));

//     const decryptedData = paillier.decryptData(encryptedData);
//     console.log('Decrypted Data:', decryptedData.toString());
// })();
