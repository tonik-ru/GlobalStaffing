import * as paillierBigint from 'paillier-bigint';
import { BigInteger } from './bigInt';
import { keyToXmlString, powerModBigInt, calculateModularInverse, serializeECPoint } from './misc';
import { NICorrectKeyProofService } from './niCorrectKeyProofService';
import { CompositDLogProofService } from './compositDLogProofService';
import { HashTools } from './hashTools';
import { FeldmanVssService } from './feldmanVssService';
import { DLogProofService } from './dLogProofService';
import { ec as EC } from 'elliptic';
import * as bigintConversion from 'bigint-conversion';
import * as bigintSerializer from 'bigint-serialiser'; //https://github.com/michaelficarra/bigint-serialiser
import { get } from 'svelte/store';
import { sharesList, dProofList } from '../services';
import { sleep } from '$lib/services/utilities/general';
import BN from 'bn.js';

const BI = new BigInteger();
const DLog = new DLogProofService();


export class PartyIService {
	createKeys = async (index: number): Promise<MpcWallet.Model.Keys> => {
		var u = BI.bigIntegerRandom(256); //new BigInteger(256, _secureRandom);
		const ec: EC = new EC('secp256k1');
		const G = ec.g;
		const pointY = G.mul(u);

		const normalizedY = bigintConversion.bufToHex(pointY.encodeCompressed());

		const pk = await paillierBigint.generateRandomKeys(2048); //new Paillier(2048, 2048);

		//var pkp = pk.ExportParameters(true);
		const h1h2 = await this.generate_h1_h2_n_tilde();

		const testPositive = BI.gcd(h1h2.h1, h1h2.N_tilde) === BigInt(1);
		// console.log('testPositive', testPositive);
		if (!testPositive) {
			return await this.createKeys(index);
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

		// const y_i_serialized = serializeECPoint(keys.y_i);
		// const y_i_bigint = BI.uint8ArrayToBigInt(y_i_serialized);
		const y_i_bigint = bigintConversion.hexToBigint(keys.y_i)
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

	phase2_verify_vss_construct_keypair_phase3_pok_dlog = async (keyParameters:MpcWallet.Model.GenerateKeyParams, ys:ECPoint[], secretShares: bigint[], vssSchemes:MpcWallet.Model.VerifiableSS[], index:number) => {
		if (ys.length !== keyParameters.shareCount || secretShares.length !== keyParameters.shareCount || vssSchemes.length !== keyParameters.shareCount) {
			throw new Error("Invalid number of Ys, SecretShares, or VssSchemes");
		}

		const vssService = new FeldmanVssService();
		const badIndexes: number[] = [];
		
		let existingSharesList:any[] = get(sharesList)
		const mergedList:any[] = mergeUniqueItems(existingSharesList, secretShares);
		sharesList.set(mergedList);

		// THIS IS IMPORTANT TO KEEP IN A WHILE STATE. MULTIPLE ITERATIONS OF SHARE COUNT ARE NOT IN AWAIT STATE AND RUN INDENDENTLY
		// WAIT FOR THE SHARES TO BE BROADCASTED AND CONTINUE ONCE ALL (shareCount * 3) SHARES ARE AVAILABLE  
		while (existingSharesList.length < keyParameters.shareCount * 3) {
			await sleep(500);
			existingSharesList = get(sharesList);
		}

		ys.forEach(async (y, i) => {
			const isValid = await vssService.validateShare(vssSchemes[i], secretShares[i], index, existingSharesList);
			if (!isValid) {
				badIndexes.push(i);
			}
		});

		const ec = new EC('secp256k1');

		const head = ys[0];
		const y = ys.slice(1).reduce((acc:any, x) => acc.add(x), head);
		
		const x_ipre:BN = secretShares.reduce((acc, x) => {const acc_bn = new BN(acc); const x_bn = new BN(x);  return acc_bn.add(x_bn).mod(ec.curve.n)}, new BN(0));
		const x_i:bigint = x_ipre.mod(ec.curve.n).toString(10);// TEST OK !!!

		const dlog_proof_ = await DLog.prove(x_i);

		const res: MpcWallet.Model.Phase2VerifyResult = {
			sharedKeys: {y:y, x_i:x_i},
			dLogProof: dlog_proof_,
			allCorrect: badIndexes.length === 0,
			badActors: badIndexes
		};

		return res;
	}

	verify_dlog_proofs = async (keyParameters:MpcWallet.Model.KeyParameters, dLogProofs:MpcWallet.Model.DLogProof[], ys:EC[] ) => {
		const bad_actors_vec: number[] = [];
		if (ys.length !== keyParameters.ShareCount || dLogProofs.length !== keyParameters.ShareCount) {
			throw new Error("Invalid number of Ys or DLogProofs");
		}

		for (let i = 0; i < keyParameters.ShareCount; i++) {
			if (!await DLog.verify(dLogProofs[i])) {
				bad_actors_vec.push(i);
			}
		}

		const r = {
			AllCorrect: bad_actors_vec.length === 0,
			BadActors: bad_actors_vec
		}	
		
		return r;
	}
}

function mergeUniqueItems(target, itemsToAdd) {
    const uniqueItems = new Set(target);
    itemsToAdd.forEach(item => uniqueItems.add(item));
    return Array.from(uniqueItems);
}
function mergeUniqueVssItems(target:MpcWallet.Model.VerifiableSS[], itemsToAdd:MpcWallet.Model.VerifiableSS[]) {
	const list:MpcWallet.Model.VerifiableSS[] = target;
	const targetMap = target.map((item) => item.Commitments[0]);
	for (let item of itemsToAdd) {
		if (!targetMap.includes(item.Commitments[0]) ) {
			list.push(item);
		}
	}
	return list;
}
function mergeUniqueDProofItems(target:MpcWallet.Model.DLogProof[], itemsToAdd:MpcWallet.Model.DLogProof[]) {
	const list:MpcWallet.Model.DLogProof[] = target;
	const targetMap = target.map((item) => item.PK[0]);
	for (let item of itemsToAdd) {
		list.push(item);
		if (!targetMap.includes(item.PK[0]) ) {
		}
	}
	return list;
}