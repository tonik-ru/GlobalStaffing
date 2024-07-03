import { powerModBigInt } from './misc';
import { HashTools } from './hashTools';
import { BigInteger } from './bigInt';

import * as bigintConversion from 'bigint-conversion';
import { logServer } from '$lib/services/utilities/log';

export class CompositDLogProofService {
	static readonly K = 128;
	static readonly K_PRIME = 128;
	static readonly SAMPLE_S = 256;
	run = 0;

	prove = async (statement: MpcWallet.Model.DLogStatement, secret: string, party_index:number): Promise<MpcWallet.Model.CompositeDLogProof> => {
		const HI = new HashTools();
		const BI = new BigInteger();

		const secretBigInt = bigintConversion.hexToBigint(secret);

		const R = BigInt(2) ** BigInt(CompositDLogProofService.K + CompositDLogProofService.K_PRIME + CompositDLogProofService.SAMPLE_S);
		// TODO: UNCOMMENT
		const r = await BI.bigIntegerRandomFromBigInt(R);
		// let r;
		// if (party_index == 0) {
		// 	r = 166391657685398061672610321853388431576933740972790619588246839494901044910594596234188464672006983897974135314243222604522536463987367985300523121977896n;
		// } else if (party_index == 1) {
		// 	r = 12453171300762868213051372938422173768058170219083326808464108040327801819874995650363917629822226925812488568942068263703219320309551421962033308019686179n;
		// } else {
		// 	r = 6949524635289169886030800039767675242873052321570675373895450231550660077269617191406815695993466659069519782425793502155906110505445371978454572366969751n;
		// }

		const g_bigint = bigintConversion.hexToBigint(statement.g);
		const n_bigint = bigintConversion.hexToBigint(statement.N);
		const x = powerModBigInt(g_bigint, r, n_bigint); // modPow(statement.g, r, statement.N); // Implement modPow accordingly
		const e = await HI.computeDigestBigInt(x, g_bigint, n_bigint); // Adjust based on actual hashing function
		const y = r + e * secretBigInt;
		return { x, y }; // TEST OK !!!!
	};

	verify = async (res: MpcWallet.Model.CompositeDLogProof, statement: MpcWallet.Model.DLogStatement, note?: string): Promise<boolean> => {
		const HI = new HashTools();
		const BI = new BigInteger();

		const g_bigint = bigintConversion.hexToBigint(statement.g);
		const n_bigint = bigintConversion.hexToBigint(statement.N);
		const ni_bigint = bigintConversion.hexToBigint(statement.ni);

		const test = BI.gcd(g_bigint, n_bigint) === BigInt(1);
		// if (!test) {
		// 	debugger;
		// }

		this.assert(() => n_bigint > BigInt(2) ** BigInt(CompositDLogProofService.K), `${note}-v1`);
		this.assert(() => BI.gcd(g_bigint, n_bigint) === BigInt(1), `${note}-v2`); // Implement gcd accordingly
		this.assert(() => BI.gcd(ni_bigint, n_bigint) === BigInt(1), `${note}-v3`);

		const e = await HI.computeDigestBigInt(res.x, g_bigint, n_bigint);
		const ni_e = powerModBigInt(ni_bigint, e, n_bigint);
		const g_y = powerModBigInt(g_bigint, res.y, n_bigint);
		const g_y_ni_e = (g_y * ni_e) % n_bigint;

		this.assert(() => res.x === g_y_ni_e, `${note}-v3`);
		return res.x === g_y_ni_e;
	};

	assert = (predicate: () => boolean, note?: string) => {
		if (!predicate()) {
			if (note?.startsWith('phase1') && this.run < 2) {
				logServer('Phase 1 failed, restarting mpc generation process', 'compositDLogProofService');
				throw new Error(`Phase 1 failed, restarting mpc generation process ${note}`);
			} else {
				logServer('Invalid CompositeDLogProof', 'compositDLogProofService');
				throw new Error('Invalid CompositeDLogProof');
			}
		} else {
			return true;
		}
	};
}
