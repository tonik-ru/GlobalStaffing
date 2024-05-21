import { BigInteger } from './bigInt';
import { HashTools } from './hashTools';
import { ec as EC } from 'elliptic';
import BN from 'bn.js';
const { keccak256 } = require('js-sha3');
import * as bigintConversion from 'bigint-conversion';
import { hexToBN, uint8ArrayToBigint} from '$lib/services/utilities/converter';

const HT = new HashTools();

export class SignKeysService {
	baseCurve = new EC('secp256k1');

	phase3_reconstruct_delta = (deltas:BN[]):BN => {
		const sum = deltas.reduce((acc, x) => acc.add(x).mod(this.baseCurve.curve.n), new BN(0));
        const res = sum.invm(this.baseCurve.curve.n);
        return res;
	}

	phase4 = async (deltaInv:BN, b_proof_vec:MpcWallet.Model.DLogProof[], phase1_decommit_vec:MpcWallet.Model.SignDecommitPhase1[], bc1s:MpcWallet.Model.SignBroadcastPhase1[], index:number) => {
		const bad_actors_vec: number[] = [];

        const test_b_vec_and_com = Array.from({ length: b_proof_vec.length }, (_, j) => {
            const ind = j < index ? j : j + 1;
			const bproofEC = this.baseCurve.keyFromPublic(b_proof_vec[j].PK, 'hex').getPublic();
			const giEC = this.baseCurve.keyFromPublic(phase1_decommit_vec[ind].gGammaI, 'hex').getPublic();
			const devecBigInt = typeof phase1_decommit_vec[ind].blindFactor === "string" ?  bigintConversion.hexToBigint(phase1_decommit_vec[ind].blindFactor) : phase1_decommit_vec[ind].blindFactor;
			const rndEC = HT.createCommitmentWithUserDefinedRandomnessEC(giEC, devecBigInt);
			const rndECBN = new BN(rndEC);
			const bc1_ = typeof bc1s[ind].com === 'string' ? bigintConversion.hexToBigint(bc1s[ind].com) : bc1s[ind].com;
			const bc1BN = new BN(bc1_);
            const res = bproofEC.eq(giEC) && rndECBN.eq(bc1BN);
            if (!res) {
                bad_actors_vec.push(j);
            }
            return res;
        }).every(x => x);

        const head = phase1_decommit_vec[0];
        const tail = phase1_decommit_vec.slice(1);

        const pRes = { BadActors: bad_actors_vec, AllCorrect: bad_actors_vec.length === 0, R: null};

        if (bad_actors_vec.length === 0) {
            const gamma_sum:EC = tail.reduce((acc, x) => this.hexToEC(acc).add(this.hexToEC(x.gGammaI)), head.gGammaI);
            const r = gamma_sum.mul(deltaInv)
            pRes.R = r;
        }

        return pRes;
	}

	hexToEC = (hex:string): EC => {
		const PKEC:EC = this.baseCurve.keyFromPublic(hex, 'hex').getPublic();
		return PKEC;
	}
	
}
