import { powerModBigInt } from './misc';
import { HashTools } from './hashTools';
import { BigInteger } from './bigInt';

export class CompositDLogProofService {
	static readonly K = 128;
	static readonly K_PRIME = 128;
	static readonly SAMPLE_S = 256;

	prove = async (statement: MpcWallet.Model.DLogStatement, secret: bigint): Promise<MpcWallet.Model.CompositeDLogProof> => {
		const HI = new HashTools();
		const BI = new BigInteger();

		const R = BigInt(2) ** BigInt(CompositDLogProofService.K + CompositDLogProofService.K_PRIME + CompositDLogProofService.SAMPLE_S);
		const r = await BI.bigIntegerRandomFromBigInt(R);
		const x = powerModBigInt(statement.g, r, statement.n); // modPow(statement.g, r, statement.N); // Implement modPow accordingly
		const e = await HI.computeDigestBigInt(x, statement.g, statement.n); // Adjust based on actual hashing function
		const y = r + e * secret;

		return { x, y };
	};

	verify = async (res: MpcWallet.Model.CompositeDLogProof, statement: MpcWallet.Model.DLogStatement): Promise<boolean> => {
		const HI = new HashTools();
		const BI = new BigInteger();

		this.assert(() => statement.n > BigInt(2) ** BigInt(CompositDLogProofService.K));
		this.assert(() => BI.gcd(statement.g, statement.n) === BigInt(1)); // Implement gcd accordingly
		this.assert(() => BI.gcd(statement.ni, statement.n) === BigInt(1));

		const e = await HI.computeDigestBigInt(res.x, statement.g, statement.n);
		const ni_e = powerModBigInt(statement.ni, e, statement.n);
		const g_y = powerModBigInt(statement.g, res.y, statement.n);
		const g_y_ni_e = (g_y * ni_e) % statement.n;

		this.assert(() => res.x === g_y_ni_e);
		return res.x === g_y_ni_e;
	};

	assert = (predicate: () => boolean) => {
		if (!predicate()) {
			throw new Error('Invalid CompositeDLogProof');
		}
	};
}
