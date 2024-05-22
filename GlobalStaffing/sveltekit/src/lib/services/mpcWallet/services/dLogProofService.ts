import { BigInteger } from './bigInt';
import { HashTools } from './hashTools';
import { ec as EC } from 'elliptic';
import BN from 'bn.js';
const { keccak256 } = require('js-sha3');
import * as bigintConversion from 'bigint-conversion';
import { BNtoBigInt, uint8ArrayToBigint } from '$lib/services/utilities/converter';
import { ECtoBigInt, ECtoHex } from './misc';

export class DLogProofService {
	static readonly K = 128;
	static readonly K_PRIME = 128;
	static readonly SAMPLE_S = 256;
	run = 0;

	prove = async (x_i: bigint, index:number): Promise<MpcWallet.Model.DLogProof> => {
		const ec = new EC('secp256k1');
		const BI = new BigInteger();
		const HT = new HashTools();
		const secureRandom = BI.bigIntToUint8Array(BI.bigIntegerRandom(256));

		//REAL
		const ecGComp = new Uint8Array(ec.g.encodeCompressed());
		const generator_x:bigint = uint8ArrayToBigint(ecGComp); //BigInt(new BN(ec.g.encodeCompressed()).toString(10));
		// TODO: UNCOMMENT
		let sk_t_rand_commitment = BI.bigIntegerRandom(256, secureRandom);
		// if (index < 10) {
		// 	if (index == 1) {
		// 		sk_t_rand_commitment = 69820135668952074610947756650411200287967895664838033925594741114458441279832n;
		// 	} else if(index == 2) {
		// 		sk_t_rand_commitment = 79147873384746287468453948637558384124721217363115309208197689248514854431122n;
		// 	} else {
		// 		sk_t_rand_commitment = 4425621110354668588488189016386009299415946317171918092088039957026061912366n;
		// 	}
		// }

		const sktBN = new BN(sk_t_rand_commitment);
		const pk_t_rand_commitment:EC = ec.g.mul(sktBN);

		const ec_point = ec.g;
		const x_iBN = new BN(x_i)
		const pk = ec_point.mul(x_iBN);

		
		const challenge: bigint = await HT.createCommitmentWithUserDefinedRandomnessDataBuffer([ECtoBigInt(pk_t_rand_commitment), generator_x, ECtoBigInt(pk)]);
		const challenge_fe = challenge;
		
		const fe_bn = new BN(challenge_fe);
		const challenge_mul_sk = fe_bn.mul(x_iBN).mod(ec.curve.n); 
		const skt_bn = new BN(sk_t_rand_commitment);
		const sub = skt_bn.sub(challenge_mul_sk);

		let challenge_response = sub.mod(ec.curve.n);
		if (challenge_response.isNeg()) {
			challenge_response = challenge_response.add(ec.curve.n); // TEST OK
		}
		
		let res: MpcWallet.Model.DLogProof = {
			PK: ECtoHex(pk),
			PKtRandCommitment: ECtoHex(pk_t_rand_commitment),
			ChallengeResponse: BNtoBigInt(challenge_response),
		}

		return res;  //TEST OK !!!!!!
	};

	verify = async (proof:MpcWallet.Model.DLogProof): Promise<boolean> => {
		const ec = new EC('secp256k1');
		const HT = new HashTools();
		const ec_point = ec.g;
		const ec_pointComp = ec_point.encodeCompressed();

		const pkrc = bigintConversion.bufToBigint(bigintConversion.hexToBuf(proof.PKtRandCommitment));
		const ecpc = bigintConversion.bufToBigint(new Uint8Array(ec_pointComp));
		const pk = bigintConversion.bufToBigint(bigintConversion.hexToBuf(proof.PK))
		const challenge = await HT.createCommitmentWithUserDefinedRandomnessDataBuffer([pkrc, ecpc, pk]);
		const PKEC = ec.keyFromPublic(proof.PK, 'hex').getPublic();
		const pk_challenge = PKEC.mul(bigintConversion.bigintToHex(challenge));
		
		let proofChallenge_ = typeof proof.ChallengeResponse === "string" ? bigintConversion.hexToBigint(proof.ChallengeResponse) : proof.ChallengeResponse;
		let proofChallengeBN = new BN(proofChallenge_);
		let pk_verifier = ec.g.mul(proofChallengeBN);
		pk_verifier = pk_verifier.add(pk_challenge);

		const PKtRandCommitmentEC = ec.keyFromPublic(proof.PKtRandCommitment, 'hex').getPublic();

		let r = true;

		if (!pk_verifier.eq(PKtRandCommitmentEC)) {
			r = false;
		}

		return r; // TEST OK !!!
	};
}
