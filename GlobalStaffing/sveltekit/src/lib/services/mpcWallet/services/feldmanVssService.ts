import { ec as EC } from 'elliptic';
import { BigInteger } from './bigInt';
import BN from 'bn.js';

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
			const coefBN = new BN(coef.toString()); // Convert bigint to BN
			return g.mul(coefBN); // Perform point multiplication
		});
		// const commitments = poly.map((coef) => g.multiply(coef));

		const res: MpcWallet.Model.ShareResult = {
			verifiableSS: {
				parameters: {
					shareCount: n,
					threshold: t
				},
				commitments: commitments
			},
			secretShares: secretShares
		};

		return res;
	};

	samplePolynomial = (t: number, coef0: bigint): bigint[] => {
		let coefficients = [coef0];
		const BI = new BigInteger();
		const secureRandom = BI.bigIntToUint8Array(BI.bigIntegerRandom(256));

		for (let i = 0; i < t; i++) {
			coefficients.push(new BigInteger().bigIntegerRandom(256, secureRandom));
		}

		return coefficients;
	};

	evaluatePolynomial = (coefficients: bigint[], indexVec: number[]): bigint[] => {
		return indexVec.map((point) => {
			const pointBn = BigInt(point);
			return this.modEvaluatePolynomial(coefficients, pointBn);
		});
	};

	modEvaluatePolynomial = (coefficients: bigint[], point: bigint): bigint => {
		const pointBN = new BN(point.toString()); // Convert bigint to BN
		const order = this.baseCurve.n; // Assuming this.baseCurve is an instance of EC from elliptic
		const reversedCoefficients = [...coefficients].map((coef) => new BN(coef.toString())); // Convert all coefficients to BN

		const head = reversedCoefficients[0];
		const tail = reversedCoefficients.slice(1);

		const resultBN = tail.reduce((partial, coef) => {
			const partialTimesPoint = partial.mul(pointBN).mod(order);
			return partialTimesPoint.add(coef).mod(order);
		}, head);

		// Convert the result back to bigint if necessary
		return BigInt(resultBN.toString(10));
	};

	// modEvaluatePolynomial = (coefficients: bigint[], point: bigint): bigint => {
	// 	const reversedCoefficients = [...coefficients].reverse();
	// 	const head = reversedCoefficients[0];
	// 	const tail = reversedCoefficients.slice(1);

	// 	return tail.reduce((partial, coef) => {
	// 		const c = new BN(partial);
	// 		debugger;
	// 		// const partialTimesPoint = partial.multiply(point).mod(this.baseCurve.curve.order);
	// 		const partialTimesPoint = c.mul(point).mod(this.baseCurve.n); //this.baseCurve.curve.order
	// 		return partialTimesPoint.add(coef).mod(this.baseCurve.n);
	// 	}, head);
	// };

	validateShare = (vss: MpcWallet.Model.VerifiableSS, secretShare: bigint, index: number): boolean => {
		const g = this.baseCurve.g;
		const ssPoint = g.mul(secretShare);
		return this.validateSharePublic(vss, ssPoint, index);
	};

	validateSharePublic = (vss: MpcWallet.Model.VerifiableSS, ssPoint: ECPoint, index: number): boolean => {
		const commToPoint = this.getPointCommitment(vss, index);
		// return commToPoint.equals(ssPoint);
		return commToPoint.x === ssPoint.x && commToPoint.y === ssPoint.y;
	};

	getPointCommitment = (vss: MpcWallet.Model.VerifiableSS, index: number): ECPoint => {
		// const indexBi = BigInt(index);
		// const comm = [...vss.commitments].reverse();
		// const head = comm[0];
		// const tail = comm.slice(1);

		// return tail.reduce((acc, x) => acc.multiply(indexBi).add(x).normalize(), head);
		const indexBi = new EC.BN(index);

		const commitments = vss.commitments.map((commitment) => this.baseCurve.keyFromPublic({ x: commitment.x.toString(16), y: commitment.y.toString(16) }, 'hex').getPublic());

		const comm = commitments.reverse();
		const head = comm[0];
		const tail = comm.slice(1);

		const resultPoint = tail.reduce((acc, curr) => {
			return acc.add(curr.mul(indexBi));
		}, head);

		return {
			x: BigInt(`0x${resultPoint.getX().toString(16)}`),
			y: BigInt(`0x${resultPoint.getY().toString(16)}`)
			// _ECPoint: resultPoint // TODO WRONG!
		};
	};
}
