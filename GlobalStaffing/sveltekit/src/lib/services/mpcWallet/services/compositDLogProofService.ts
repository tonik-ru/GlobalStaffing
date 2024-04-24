import { powerModBigInt } from './misc';
import { HashTools } from './hashTools';
import { BigInteger } from './bigInt';
import { MpcWallet } from '../services';

export class CompositDLogProofService {
	static readonly K = 128;
	static readonly K_PRIME = 128;
	static readonly SAMPLE_S = 256;
	run = 0;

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

	verify = async (res: MpcWallet.Model.CompositeDLogProof, statement: MpcWallet.Model.DLogStatement, note?: string): Promise<boolean> => {
		const HI = new HashTools();
		const BI = new BigInteger();

		const test = BI.gcd(statement.g, statement.n) === BigInt(1);
		// if (!test) {
		// 	debugger;
		// }

		this.assert(() => statement.n > BigInt(2) ** BigInt(CompositDLogProofService.K), `${note}-v1`);
		this.assert(() => BI.gcd(statement.g, statement.n) === BigInt(1), `${note}-v2`); // Implement gcd accordingly
		this.assert(() => BI.gcd(statement.ni, statement.n) === BigInt(1), `${note}-v3`);

		const e = await HI.computeDigestBigInt(res.x, statement.g, statement.n);
		const ni_e = powerModBigInt(statement.ni, e, statement.n);
		const g_y = powerModBigInt(statement.g, res.y, statement.n);
		const g_y_ni_e = (g_y * ni_e) % statement.n;

		this.assert(() => res.x === g_y_ni_e, `${note}-v3`);
		return res.x === g_y_ni_e;
	};

	assert = (predicate: () => boolean, note?: string) => {
		if (!predicate()) {
			if (note?.startsWith('phase1') && this.run < 2) {
				// const MW = new MpcWallet();
				// this.run += 1;
				// console.log('Phase 1 failed, restarting mpc generation process');
				// return MW.test3_GenKeys();
				throw new Error(`Phase 1 failed, restarting mpc generation process ${note}`);
			} else {
				throw new Error('Invalid CompositeDLogProof');
			}
		} else {
			return true;
		}
	};
}
