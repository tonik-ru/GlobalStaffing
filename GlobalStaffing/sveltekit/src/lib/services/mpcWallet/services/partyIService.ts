import * as paillierBigint from 'paillier-bigint';
import { BigInteger } from './bigInt';
import { keyToXmlString, powerModBigInt, calculateModularInverse, serializeECPoint } from './misc';
import { NICorrectKeyProofService } from './niCorrectKeyProofService';
import { CompositDLogProofService } from './compositDLogProofService';
import { HashTools } from './hashTools';
import { FeldmanVssService } from './feldmanVssService';
import { ec as EC } from 'elliptic';
import * as bigintConversion from 'bigint-conversion';
import * as bigintSerializer from 'bigint-serialiser'; //https://github.com/michaelficarra/bigint-serialiser

const BI = new BigInteger();
const ec: EC = new EC('secp256k1');

export class PartyIService {
	createKeys = async (index: number): Promise<MpcWallet.Model.Keys> => {
		var u = BI.bigIntegerRandom(256); //new BigInteger(256, _secureRandom);

		const G = ec.g;
		const pointY = G.mul(u);

		const normalizedY = {
			x: bigintConversion.hexToBigint(pointY.getX().toString(16)), // Getting x coordinate in hex
			y: bigintConversion.hexToBigint(pointY.getY().toString(16)), // Getting y coordinate in hex
			_ECPoint: pointY
		};
		const pk = await paillierBigint.generateRandomKeys(2048); //new Paillier(2048, 2048);

		//var pkp = pk.ExportParameters(true);
		const h1h2 = await this.generate_h1_h2_n_tilde();

		const testPositive = BI.gcd(h1h2.h1, h1h2.N_tilde) === BigInt(1);
		// console.log('testPositive', testPositive);
		if (!testPositive) {
			return this.createKeys(index);
		}

		const res: MpcWallet.Model.Keys = {
			u_i: u,
			y_i: normalizedY,
			dk: keyToXmlString(pk, true), //pk.ToXmlString(true)
			ek: keyToXmlString(pk, false),
			party_index: index,
			n_tilde: h1h2.N_tilde,
			h1: h1h2.h1,
			h2: h1h2.h2,
			xhi: h1h2.xhi
		};
		return res;
	};

	generate_h1_h2_n_tilde = async () => {
		const bi = new BigInteger();

		const pk = await paillierBigint.generateRandomKeys(2048);
		const bitSizeOfN = pk.publicKey.n.toString(2).length;
		const N = bi.bigIntegerRandom(bitSizeOfN, bigintSerializer.encode(pk.publicKey.n));
		const bitSizeOflambda = pk.privateKey.lambda.toString(2).length;
		const phi = bi.bigIntegerRandom(bitSizeOflambda, bigintSerializer.encode(pk.privateKey.lambda));
		const h1 = await bi.genRandomBigIntInRange(BigInt(1), phi); //BigInteger.One.GenRandomBits(BigInteger.One, phi, _rng);
		const s = BigInt(2) ** BigInt(256); // var s = BigInteger.Two.Pow(256);
		const xhi = await bi.genRandomBigIntInRange(BigInt(1), s); //BigInteger.One.GenRandomBits(BigInteger.One, s, _rng);
		const h1_inv = calculateModularInverse(String(h1), String(N)); //h1.ModInverse(N);
		const h2 = powerModBigInt(h1_inv, xhi, N); //h1_inv.ModPow(xhi, N);

		return { h1: h1, h2: h2, N_tilde: N, xhi: xhi };

		/* REFERENCE OF PALIILIER KEY VALUE WHAT'S PRIVATE AND WHAT'S PUBLIC
         StringBuilder stringBuilder = new StringBuilder();
 stringBuilder.Append("<PaillierKeyValue>");
 stringBuilder.Append("<N>" + Convert.ToBase64String(N) + "</N>");
 stringBuilder.Append("<G>" + Convert.ToBase64String(G) + "</G>");
 stringBuilder.Append("<MaxPlaintextBits>" + MaxPlaintextBits + "</MaxPlaintextBits>");
 stringBuilder.Append("<PlaintextDecPlace>" + PlaintextDecPlace + "</PlaintextDecPlace>");
 if (includePrivateParameters)
 {
     stringBuilder.Append("<Lambda>" + Convert.ToBase64String(Lambda) + "</Lambda>");
     stringBuilder.Append("<Mu>" + Convert.ToBase64String(Mu) + "</Mu>");
     stringBuilder.Append("<P>" + Convert.ToBase64String(P) + "</P>");
     stringBuilder.Append("<Q>" + Convert.ToBase64String(Q) + "</Q>");
 }

 stringBuilder.Append("</PaillierKeyValue>");
 return stringBuilder.ToString(); */
	};

	phase1_broadcast_phase3_proof_of_correct_key_proof_of_correct_h1h2 = async (keys: MpcWallet.Model.Keys) => {
		const BI = new BigInteger();
		const NI = new NICorrectKeyProofService();
		const HT = new HashTools();
		const blind_factor = BI.bigIntegerRandom(256);
		const correct_key_proof = await NI.proof(keys.dk);

		const dlog_statement: MpcWallet.Model.DLogStatement = {
			n: keys.n_tilde,
			g: keys.h1,
			ni: keys.h2
		};

		const CDLPS = new CompositDLogProofService();

		const composite_dlog_proof = await CDLPS.prove(dlog_statement, keys.xhi);
		const isValidProof = await CDLPS.verify(composite_dlog_proof, dlog_statement, 'phase1');

		if (!isValidProof) {
			throw new Error('Invalid proof');
		}

		const y_i_serialized = serializeECPoint(keys.y_i);
		const y_i_bigint = BI.uint8ArrayToBigInt(y_i_serialized);
		const com = HT.createCommitmentWithUserDefinedRandomnessBigInt(y_i_bigint, blind_factor);

		const bcm1: MpcWallet.Model.KeyGenBroadcastMessage1 = {
			e: keys.ek,
			dlog_statement: dlog_statement,
			com: com,
			correct_key_proof: correct_key_proof,
			composite_dlog_proof: composite_dlog_proof
		};

		const decom1: MpcWallet.Model.KeyGenDecommitMessage1 = {
			blind_factor: blind_factor,
			y_i: keys.y_i // Assuming y_i is directly usable in TypeScript context
		};

		const r: MpcWallet.Model.Phase1Result = { broadcastMessage: bcm1, decommitMessage: decom1 };

		return r;
	};

	phase1_verify_com_phase3_verify_correct_key_verify_dlog_phase2_distribute = async (
		partyKeys: MpcWallet.Model.Keys,
		paramsS: MpcWallet.Model.GenerateKeyParams,
		decom1Vecs: MpcWallet.Model.KeyGenDecommitMessage1[],
		bc1Vecs: MpcWallet.Model.KeyGenBroadcastMessage1[]
	) => {
		let badActorsVec: number[] = [];
		const HT = new HashTools();
		const NI = new NICorrectKeyProofService();
		const CDLPS = new CompositDLogProofService();
		const vssService = new FeldmanVssService();

		if (decom1Vecs.length !== paramsS.shareCount || bc1Vecs.length !== paramsS.shareCount) {
			throw new Error(`Incorrect number of items. Required: ${paramsS.shareCount}`);
		}

		for (let i = 0; i < paramsS.shareCount; i++) {
			const commitmentMatch = (await HT.createCommitmentWithUserDefinedRandomness(decom1Vecs[i].y_i, decom1Vecs[i].blind_factor)) === bc1Vecs[i].com;
			const isCorrectKeyProofValid = await NI.verify(bc1Vecs[i].e, bc1Vecs[i].correct_key_proof);
			const isCompositeDLogProofValid = await CDLPS.verify(bc1Vecs[i].composite_dlog_proof, bc1Vecs[i].dlog_statement);

			const isValidParty = commitmentMatch && isCorrectKeyProofValid && isCompositeDLogProofValid;
			if (!isValidParty) {
				badActorsVec.push(i);
			}
		}

		const vssResult = vssService.share(paramsS.threshold, paramsS.shareCount, partyKeys.u_i);

		const res: MpcWallet.Model.Phase1VerifyResult = {
			vssScheme: vssResult.verifiableSS,
			secretShares: vssResult.secretShares,
			partyIndex: partyKeys.party_index,
			allCorrect: badActorsVec.length == 0,
			badActors: badActorsVec
		};

		return res;
	};
}
