import { ec as EC } from 'elliptic';
import { BigInteger } from './bigInt';
import BN from 'bn.js';
import * as bigintConversion from 'bigint-conversion';
import { sleep } from '$lib/services/utilities/general';
import { get } from 'svelte/store';
import { sharesList } from '../services';


export class FeldmanVssService {
	// private baseCurve: X9ECParameters;
	baseCurve = new EC('secp256k1');

	// constructor() {
	// 	this.baseCurve = ECNamedCurveTable.getByName('secp256k1');
	// }

	share = (t: number, n: number, secret: bigint): MpcWallet.Model.ShareResult => {
		const poly = this.samplePolynomial(t, secret);
		const indexVec = Array.from({ length: n }, (_, i) => i + 1);
		
		const secretShares = this.evaluatePolynomial(poly, indexVec);
		const g = this.baseCurve.g;

		const commitments = poly.map((coef) => {
			const coefBN = new BN(coef.toString());
			return g.mul(coefBN); 
		});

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
			coefficients.push(BI.bigIntegerRandom(256, secureRandom));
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

	validateShare = async (vss: MpcWallet.Model.VerifiableSS, secretShare: bigint, index: number, secretShares:bigint[]): Promise<boolean> => {
		// const ssPoint = g.mul(bigintConversion.bigintToHex(secretShare)); // TEST OK
		const r = await this.validateSharePublic(vss, index, secretShares); 
		return r
	};

	validateSharePublic = async (vss: MpcWallet.Model.VerifiableSS, index: number, secretShares: bigint[]): Promise<boolean> => {
		const commToPoint = await this.getPointCommitment(vss, index, secretShares);
		const ec = new EC('secp256k1');
		const g = ec.g;

		let equals = false;
		for (let i in secretShares) {
			const ssPoint = g.mul(bigintConversion.bigintToHex(secretShares[i]));
			const eq = commToPoint.eq(ssPoint);
			if (eq) {
				delete secretShares[i];
				sharesList.set(secretShares);
				equals = true;
				break;
			}
		}

		return equals;
	};

	getPointCommitment = async (vss: MpcWallet.Model.VerifiableSS, index: number, secretShares:bigint[]) => {
		const indexBi = BigInt(index);

		const commitments:any[] = []
		for (let commit of vss.Commitments) {
		
			const ec = new EC('secp256k1');
			// const g = ec.g;
			// const rawPoint = g.mul(commit); 
			const rawPoint = ec.keyFromPublic(commit, 'hex').getPublic();
			// const rawPoint = ec.keyFromPublic({ x: commit[0] ?? commit.x, y: commit[1] ?? commit.y }, 'hex').getPublic();
			commitments.push(rawPoint)
		}
		const comm = commitments.reverse();
		// const comm = commitments;
		const head = comm[0];
		const tail = comm.slice(1);

		const resultPoint: EC = tail.reduce((acc, x) => {
			let m = acc.mul(bigintConversion.bigintToHex(indexBi));
			let a = m.add(x);
			return a
		}, head); // TEST OK!!!!!
		
		
		
		// console.log("resultPoint", bigintConversion.bufToHex(new Uint8Array(resultPoint.encodeCompressed())))
		// let equalsLen = 0;

		// await sleep(100); // shares seems to come in late, timing issues so sleeping a bit seems to resolve the issue
		// // TEST EQ between all points
		// for (let i in this.shares) {
		// 	const ec = new EC('secp256k1');
		// 	const g = ec.g;
		// 	const ssPoint = g.mul(bigintConversion.bigintToHex(this.shares[i]));
		// 	if (resultPoint.eq(ssPoint)) {
		// 		console.log(resultPoint.eq(ssPoint), index, this.shares[i], resultPoint.x.toString(16))
		// 		equalsLen += 1;
		// 		// delete this.shares[i];
			
		// 	} else {
		// 		// console.log(resultPoint.eq(ssPoint), index, this.shares[i])
		// 	}

		// }
		// return {resultPoint, equalsLen}; // TEST OK
		return resultPoint
	};
}


// function addEllipticCurvePoints(P, Q) {
// 	const ec = new EC('secp256k1');
//     // Handle points at infinity
//     if (P.isInfinity()) return Q;
//     if (Q.isInfinity()) return P;

//     // Extract coordinates
//     const x1 = P.x, y1 = P.y;
//     const x2 = Q.x, y2 = Q.y;

//     // Check if points are the same or inverse
//     if (x1.eq(x2)) {
//         if (y1.eq(y2)) {
//             // Point doubling
//             return P.dbl();
//         } else {
//             // Result is point at infinity (P + (-P))
//             return ec.pointAtInfinity;
//         }
//     }

//     // Standard case: P != Q and P != -Q
//     const dx = x2.sub(x1);
//     const dy = y2.sub(y1);
//     const slope = dy.mul(dx.invm(ec.curve.n)).mod(ec.curve.n);
//     const x3 = slope.sqr().sub(x1).sub(x2).mod(ec.curve.n);
//     const y3 = slope.mul(x1.sub(x3)).sub(y1).mod(ec.curve.n);

//     return ec.curve.point(x3, y3);
// }

