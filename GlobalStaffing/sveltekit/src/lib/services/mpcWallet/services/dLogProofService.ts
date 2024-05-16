import { BigInteger } from './bigInt';
import { HashTools } from './hashTools';
import { ec as EC } from 'elliptic';
import BN from 'bn.js';
const { keccak256 } = require('js-sha3');
import * as bigintConversion from 'bigint-conversion';

export class DLogProofService {
	static readonly K = 128;
	static readonly K_PRIME = 128;
	static readonly SAMPLE_S = 256;
	run = 0;

	prove = async (x_i: bigint): Promise<MpcWallet.Model.DLogProof> => {
		const ec = new EC('secp256k1');
		const BI = new BigInteger();
		const HT = new HashTools();
		const secureRandom = BI.bigIntToUint8Array(BI.bigIntegerRandom(256));

		//REAL
		const generator_x:bigint = BigInt(new BN(ec.g.encodeCompressed()).toString(10));
		const sk_t_rand_commitment = BI.bigIntegerRandom(256, secureRandom);
		const pk_t_rand_commitment:EC = ec.g.mul(bigintConversion.bigintToHex(sk_t_rand_commitment));

		const ec_point = ec.g;
		const pk = ec_point.mul(bigintConversion.bigintToHex(x_i));

		const challenge: bigint = await HT.createCommitmentWithUserDefinedRandomnessDataBuffer([bigintConversion.bufToBigint(new Uint8Array(pk_t_rand_commitment.encodeCompressed())), generator_x, bigintConversion.bufToBigint(new Uint8Array(pk.encodeCompressed()))]);
		const challenge_fe = challenge;
		
		
		const fe_bn = new BN(challenge_fe);
		const challenge_mul_sk = fe_bn.mul(new BN(x_i)).mod(ec.curve.n); 
		const skt_bn = new BN(sk_t_rand_commitment);
		const sub = skt_bn.sub(challenge_mul_sk);

		let challenge_response = sub.mod(ec.curve.n);
		if (challenge_response.isNeg()) {
			challenge_response = challenge_response.add(ec.curve.n); // TEST OK
		}

		const challenge_responseHex = challenge_response.toString(16);
		const challenge_responseBi =  BigInt(challenge_response.toString(10));
		const pkComp = pk.encodeCompressed();
		const pkHex = bigintConversion.bufToHex(pkComp);
		const pkBi = bigintConversion.bufToBigint(pkComp);
		const pk_t_rand_commitmentComp = pk_t_rand_commitment.encodeCompressed();
		const pk_t_rand_commitmentHex = bigintConversion.bufToHex(pk_t_rand_commitmentComp);
		const pk_t_rand_commitmentBi = bigintConversion.bufToBigint(pk_t_rand_commitmentComp);
		
		let res: MpcWallet.Model.DLogProof = {
			PK: pkHex,
			PKtRandCommitment: pk_t_rand_commitmentHex,
			ChallengeResponse: challenge_responseHex,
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
		
		let pk_verifier = ec.g.mul(proof.ChallengeResponse);
		pk_verifier = pk_verifier.add(pk_challenge);

		const PKtRandCommitmentEC = ec.keyFromPublic(proof.PKtRandCommitment, 'hex').getPublic();

		let r = true;

		if (!pk_verifier.eq(PKtRandCommitmentEC)) {
			r = false;
		}

		return r; // TEST OK !!!
	};
}
