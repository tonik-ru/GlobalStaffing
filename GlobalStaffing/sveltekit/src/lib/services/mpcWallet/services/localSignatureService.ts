import { BigInteger } from './bigInt';
import { HashTools } from './hashTools';
import { ec as EC } from 'elliptic';
import BN from 'bn.js';
const { keccak256 } = require('js-sha3');
import * as bigintConversion from 'bigint-conversion';
import { uint8ArrayToBigint } from '$lib/services/utilities/converter';
import { PDLwSlackProofService } from './PDLwSlackProofService';

const PDLwSlackProof = new PDLwSlackProofService();

export class LocalSignatureService {
	phase5_proof_pdl = async (rdash:EC, r:EC, k_ciphertext:string, ek:string, k_i:bigint, k_enc_randomness:bigint, key: MpcWallet.Model.Keys, dlog_statement:MpcWallet.Model.DLogStatement) => {

		const pdl_w_slack_statement:MpcWallet.Model.PDLwSlackStatement = {
			ciphertext: bigintConversion.hexToBigint(k_ciphertext),
			ek: ek,
			Q: rdash,
			G: r,
			h1: bigintConversion.hexToBigint(dlog_statement.g),
			h2: bigintConversion.hexToBigint(dlog_statement.ni),
			N_tilde: bigintConversion.hexToBigint(dlog_statement.N),
		}
		const pdl_w_slack_witness:MpcWallet.Model.PDLwSlackWitness = {
			x: k_i,
			r: k_enc_randomness,
			dk: key.dk
		}
		
		const proof = await PDLwSlackProof.prove(pdl_w_slack_witness, pdl_w_slack_statement);
		return proof;
	}

	phase5_verify_pdl = async (pdl_w_slack_proof_vec:MpcWallet.Model.PDLwSlackProof[], rdash:EC, r: EC, k_ciphertext:string, ek:string, dlog_statement:MpcWallet.Model.DLogStatement[], s:number[], i: number ) => {
		const bad_actors_vec: number[] = [];

		for (let j = 0; j < pdl_w_slack_proof_vec.length; j++) {// c# not triggering? check later, make function work first
			const ind = j < i ? j : j + 1;
			
			const pdl_w_slack_statement: MpcWallet.Model.PDLwSlackStatement = {
				ciphertext: bigintConversion.hexToBigint(k_ciphertext),
				ek: ek,
				Q: rdash,
				G: r,
				h1: bigintConversion.hexToBigint(dlog_statement[s[ind]].g),
				h2: bigintConversion.hexToBigint(dlog_statement[s[ind]].ni),
				N_tilde: bigintConversion.hexToBigint(dlog_statement[s[ind]].N)
			};
	
			const ver_res = await PDLwSlackProof.verify(pdl_w_slack_proof_vec[j], pdl_w_slack_statement);
			if (!ver_res) {
				bad_actors_vec.push(ind);
			}
		}

		const re: MpcWallet.Model.Phase5Result = {
			AllCorrect: bad_actors_vec.length === 0,
			BadActors: bad_actors_vec
		}
		return re;
	}

	phase5_check_R_dash_sum = (rDashs:EC[]):boolean => {
		const baseCurve = new EC('secp256k1');
		const sum = rDashs.reduce((acc, x) => acc.add(x), baseCurve.g);
		const r = sum.add(baseCurve.g.neg()).eq(baseCurve.g);	
		return r; // TEST OK !!!
	}

	phase7_local_sig = (k_i:bigint, message: bigint, R:EC, sigma_i:BN, pubkey:EC) => {
		const baseCurve = new EC('secp256k1');
		const order = baseCurve.curve.n;
		const r = R.x.mod(order);
		const messageBN = new BN(message);
		const s_i = messageBN.mul(new BN(k_i)).mod(order)
			.add(r.mul(sigma_i).mod(order))
			.mod(order);
		// TEST OK !!!
		return {
			r: r,
			R: R,
			s_i: s_i,
			m: message,
			y: pubkey
		};
	}

	output_signature = (l:MpcWallet.Model.LocalSignature, ss: BN[]) => {
		const baseCurve = new EC('secp256k1');
		const order = baseCurve.curve.n;
		let s = ss.reduce((acc, x) => acc.add(x).mod(order), l.s_i);
		const r = l.R.x.mod(order);
		const ry = l.R.y.mod(order);

		const is_ry_odd = ry.isOdd();
		let recid = is_ry_odd ? 1 : 0;
		const s_tag = order.sub(s).mod(order);
		if (s.gt(s_tag)) {
            s = s_tag;
            recid = recid ^ 1;
        }

		const sig: MpcWallet.Model.SignatureRecid = { r: r, s: s, recid: recid };
		const ver = this.verify(sig, l.y, l.m);
        if (!ver) {
            return null;
        }

		return sig;// TEST OK !!!
	}

	verify = (sig: MpcWallet.Model.SignatureRecid, y:EC, message:BN):boolean => {
		const baseCurve = new EC('secp256k1');
		const order = baseCurve.curve.n;
		const b = sig.s.invm(order);
		const a:BN = message;
		const u1 = a.mul(b).mod(order);
		const u2 = sig.r.mul(b).mod(order);

		const g = baseCurve.g;
		const gu1 = g.mul(u1);
		const yu2 = y.mul(u2);
		const gu1yu2 = gu1.add(yu2).x;
		const v = gu1yu2.mod(order);
		return v.eq(sig.r) // TEST OK!!!
	}
}
