import { ec as EC } from 'elliptic';
import { BigInteger } from './bigInt';
import BN from 'bn.js';
import * as bigintConversion from 'bigint-conversion';
import { sleep } from '$lib/services/utilities/general';
import { get } from 'svelte/store';
import { sharesList } from '../services';
import { BNtoBigInt } from '$lib/services/utilities/converter';


export class FeldmanVssService {
	// private baseCurve: X9ECParameters;
	baseCurve = new EC('secp256k1');

	// constructor() {
	// 	this.baseCurve = ECNamedCurveTable.getByName('secp256k1');
	// }

	share = (t: number, n: number, secret: string): MpcWallet.Model.ShareResult => {
		
		debugger
		const secretBigInt = bigintConversion.hexToBigint(secret);
		const poly = this.samplePolynomial(t, secretBigInt);
		const indexVec = Array.from({ length: n }, (_, i) => i + 1);
		const secretShares = this.evaluatePolynomial(poly, indexVec);
		
		const g = this.baseCurve.g;
		const commitments = Array.from({ length: poly.length }, (_, i) => g.mul(new BN(poly[i])));
		
		const res: MpcWallet.Model.ShareResult = {
			verifiableSS: {
				Parameters: {
					ShareCount: n,
					Threshold: t
				},
				Commitments: commitments
			},
			secretShares: secretShares
		};

		return res; // TEST OK
	};

	samplePolynomial = (t: number, coef0: bigint): bigint[] => {
		let coefficients = [coef0];
		const BI = new BigInteger();
		const secureRandom = BI.bigIntToUint8Array(BI.bigIntegerRandom(256));

		for (let i = 0; i < t; i++) {
			// TODO: UNCOMMENT
			coefficients.push(BI.bigIntegerRandom(256, secureRandom));
			// coefficients.push(30524677531719013012744646982040614009243302755324499860227452397395914154645n);
		}

		return coefficients; //TEST OK
	};

	evaluatePolynomial = (coefficients: bigint[], indexVec: number[]): bigint[] => {
		return indexVec.map((point) => {
			const pointBn = BigInt(point);
			return this.modEvaluatePolynomial(coefficients, pointBn)
		});
	};

	modEvaluatePolynomial = (coefficients: bigint[], point: bigint): bigint => {
		const pointBN = new BN(point);
		const order = this.baseCurve.n;
		const reversedCoefficients = [...coefficients].map((coef) => new BN(coef)).reverse();
		
		const head = reversedCoefficients[0];
		const tail = reversedCoefficients.slice(1);
		
		const resultBN = tail.reduce((partial, coef) => {
			const partialTimesPoint = partial.mul(pointBN).mod(order);
			return partialTimesPoint.add(coef).mod(order);
		}, head);
		
		return BigInt(resultBN.toString(10)); // TEST OK!!!
	};

	validateShare = async (vss: MpcWallet.Model.VerifiableSS, secretShare: bigint, index: number, secretShares?, vssSchemes?): Promise<boolean> => {
		const g = this.baseCurve.g;
		const ss_point = g.mul(new BN(secretShare));
		const r = await this.validateSharePublic(vss, ss_point, index, secretShares, vssSchemes); 
		return r
	};

	validateSharePublic = async (vss: MpcWallet.Model.VerifiableSS, ss_point: EC, index: number, secretShares?, vssSchemes?): Promise<boolean> => {
		const comm_to_point = await this.getPointCommitment(vss, index);
		const equals = comm_to_point.eq(ss_point);
		console.log('%csrc\lib\services\mpcWallet\services\feldmanVssService.ts:93 equals', 'color: #007acc;', equals);

		
		// if (!equals && secretShares && secretShares.length) {
		// 	const ec = new EC('secp256k1');
		// 	const g = ec.g;
			
		// 	const getAllVss:any[] = [];
		// 	for (let vs of vssSchemes) {
		// 		const comm_to_point = await this.getPointCommitment(vs, index);
		// 		getAllVss.push(comm_to_point)
		// 	}
		// 	debugger
		// 	let equals = false;
		// 	for (let i in secretShares) {
		// 		debugger
		// 		const ssPoint = g.mul(new BN(secretShares[i]));
		// 		const eq = comm_to_point.eq(ssPoint);
		// 		if (eq) {
		// 			console.log('%csrc\lib\services\mpcWallet\services\feldmanVssService.ts:101 eq', 'color: #007acc;', eq);
		// 		}
		// 	}
		// }

		return equals;
		// const commToPoint = await this.getPointCommitment(vss, index);
		// const ec = new EC('secp256k1');
		// const g = ec.g;

		// let equals = false;
		// for (let i in secretShares) {
		// 	const ssPoint = g.mul(bigintConversion.bigintToHex(secretShares[i]));
		// 	const eq = commToPoint.eq(ssPoint);
		// 	if (eq) {
		// 		delete secretShares[i];
		// 		sharesList.set(secretShares);
		// 		equals = true;
		// 		break;
		// 	}
		// }

		// return equals;
	};

	getPointCommitment = async (vss: MpcWallet.Model.VerifiableSS, index: number) => {
		const indexBi = new BN(index);
		const commitments:any[] = [];

		debugger
		for (let commit of vss.Commitments) {
			const ec = new EC('secp256k1');
			const rawPoint = ec.keyFromPublic(commit, 'hex').getPublic();
			commitments.push(rawPoint)
		}
		const comm = commitments.reverse();
		const head = comm[0];
		const tail = comm.slice(1);

		const resultPoint: EC = tail.reduce((acc, x) => {
			let m = acc.mul(indexBi);
			let a = m.add(x);
			return a
		}, head); // TEST OK!!!!!
		
		return resultPoint
	};
}