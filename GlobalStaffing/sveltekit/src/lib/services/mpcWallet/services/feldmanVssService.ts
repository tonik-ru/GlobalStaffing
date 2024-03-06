// import { ECNamedCurveTable, bigint, SecureRandom, ShareResult, VerifiableSS, ShamirSecretSharing, ECPoint } from './YourExistingModules';

class FeldmanVssService {
	private baseCurve: X9ECParameters;

	constructor() {
		this.baseCurve = ECNamedCurveTable.getByName('secp256k1');
	}

	public share(t: number, n: number, secret: bigint): ShareResult {
		const poly = this.samplePolynomial(t, secret);
		const indexVec = Array.from({ length: n }, (_, i) => i + 1);

		const secretShares = this.evaluatePolynomial(poly, indexVec);
		const g = this.baseCurve.g;
		const commitments = poly.map((coef) => g.multiply(coef));

		return new ShareResult(new VerifiableSS(new ShamirSecretSharing(n, t), commitments), secretShares);
	}

	private samplePolynomial(t: number, coef0: bigint): bigint[] {
		let coefficients = [coef0];
		const secureRandom = new SecureRandom();

		for (let i = 0; i < t; i++) {
			coefficients.push(new bigint(256, secureRandom));
		}

		return coefficients;
	}

	private evaluatePolynomial(coefficients: bigint[], indexVec: number[]): bigint[] {
		return indexVec.map((point) => {
			const pointBn = bigint.valueOf(point);
			return this.modEvaluatePolynomial(coefficients, pointBn);
		});
	}

	private modEvaluatePolynomial(coefficients: bigint[], point: bigint): bigint {
		const reversedCoefficients = [...coefficients].reverse();
		const head = reversedCoefficients[0];
		const tail = reversedCoefficients.slice(1);

		return tail.reduce((partial, coef) => {
			const partialTimesPoint = partial.multiply(point).mod(this.baseCurve.curve.order);
			return partialTimesPoint.add(coef).mod(this.baseCurve.curve.order);
		}, head);
	}

	public validateShare(vss: VerifiableSS, secretShare: bigint, index: number): boolean {
		const g = this.baseCurve.g;
		const ssPoint = g.multiply(secretShare);
		return this.validateSharePublic(vss, ssPoint, index);
	}

	private validateSharePublic(vss: VerifiableSS, ssPoint: ECPoint, index: number): boolean {
		const commToPoint = this.getPointCommitment(vss, index);
		return commToPoint.equals(ssPoint);
	}

	private getPointCommitment(vss: VerifiableSS, index: number): ECPoint {
		const indexBi = bigint.valueOf(index);
		const comm = [...vss.commitments].reverse();
		const head = comm[0];
		const tail = comm.slice(1);

		return tail.reduce((acc, x) => acc.multiply(indexBi).add(x).normalize(), head);
	}
}
