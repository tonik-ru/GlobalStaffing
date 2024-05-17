import fetch from '$lib/services/utilities/fetch';
import { sleep } from '$lib/services/utilities/general';
import { BroadcastService } from './broadcastService';
import { PartyIService } from './partyIService';
import { AesEncryptor } from './aesEncryptor';
import { ec as EC } from 'elliptic';
import BN from 'bn.js';
import * as bigintConversion from 'bigint-conversion';
import { arrayBufferToBase64 } from './misc';

const AES = new AesEncryptor();

export class KeygenClient {
	baseCurve = new EC('secp256k1');

	generateKeypairs = async (p: MpcWallet.Model.GenerateKeyParams): Promise<MpcWallet.Model.PartyKeyPair> => {
		const signupService = await fetch.POSTJSON('mpcSignup', { SessionUuid: p.uuid });
		const signupData: MpcWallet.Dealer.PartySignupDto = await signupService.json();
		// const signupData: MpcWallet.Dealer.PartySignupDto = { partyNum: 1, uuid: p.uuid }; //signupService.SignupKeygen(new Dealer.Dto.PartySignupRequestDto { Uuid = gkp.Uuid });
		const bs = new BroadcastService();

		// stage 1
		//bs.Broadcast(signupData.PartyNum, "round1", ObjectConverter.Stringify(resStage1.bc_com1_l), signupData.Uuid);
		const input: MpcWallet.Model.KeyGenStage1Input = { index: signupData.PartyNum - 1 };
		const resStage1 = await this.keygenStage1(input);

		await bs.mpcBroadcast(signupData.PartyNum, 'round1', signupData.SessionUuid, signupData.PartyUuid, { bc_com1_l: resStage1.bc_com1_l });
		const round1_ans_vec = await bs.pollForBroadcastsRound1(signupData.PartyNum, p.shareCount, 'round1', signupData.SessionUuid, signupData.PartyUuid);
		const bc1_vec: MpcWallet.Model.KeyGenBroadcastMessage1[] = round1_ans_vec.map((x) => x);
		bc1_vec.splice(signupData.PartyNum - 1, 0, resStage1.bc_com1_l);

		await bs.mpcBroadcast(signupData.PartyNum, 'round2', signupData.SessionUuid, signupData.PartyUuid, { decom1_l: resStage1.decom1_l });
		const round2_ans_vec = await bs.pollForBroadcastsRound2(signupData.PartyNum, p.shareCount, 'round2', signupData.SessionUuid, signupData.PartyUuid);

		const decom1_vec: MpcWallet.Model.KeyGenDecommitMessage1[] = round2_ans_vec.map((x) => x);
		decom1_vec.splice(signupData.PartyNum - 1, 0, resStage1.decom1_l);

		// stage 2
		const inputStage2: MpcWallet.Model.KeyGenStage2Input = {
			index: signupData.PartyNum - 1,
			paramsS: p,
			partyKeys: resStage1.party_keys_l,
			decom1Vecs: decom1_vec,
			bc1Vecs: bc1_vec
		};

		
		const resStage2 = await this.keygenStage2(inputStage2);

		const lstPoint: ECPoint[] = [];
		const lstEncKeys: Uint8Array[] = [];

		for (let i = 1; i <= p.shareCount; i++) {
			const y_i = decom1_vec[i - 1].y_i;
		
			const ec = new EC('secp256k1');
			const decomPoint = ec.keyFromPublic(y_i, 'hex').getPublic();
			lstPoint.push(decomPoint); // Assuming y_i is an appropriate format

			if (i === signupData.PartyNum) continue;
			debugger
			const keyBN = decomPoint.mul(resStage1.party_keys_l.u_i).x;
			const x = keyBN.toArray();

			lstEncKeys.push(x); // TEST OK!!!
		}

		const head = lstPoint[0];
		const tail = lstPoint.slice(1);
		const y_sumEC = tail.reduce((acc: any, currentPoint: ECPoint) => {
			return acc.add(currentPoint);
		}, head);
		const y_sumComp = y_sumEC.encodeCompressed();
		const y_sum = bigintConversion.bufToHex(y_sumComp);

		let j = 0;
		
		for (let i = 1; i <= p.shareCount; i++) {
			if (i === signupData.PartyNum) {
				continue
			} else {
				const key_i = new Uint8Array(lstEncKeys[j])
				const plaintext = bigintConversion.bigintToBuf(resStage2.secretShares[i - 1])
				const { ciphertext, iv } = await AES.encrypt(key_i, plaintext);
				const base64 = arrayBufferToBase64(ciphertext);
				await bs.mpcSendP2P(signupData.PartyNum, i, 'round3', JSON.stringify({ Ciphertext: base64}), p.uuid);
				
				// console.log("encrypt", resStage2.secretShares[i - 1])
				// TEST OK !!!
			}

			j++;
		}

		
		let round3_ans_vec = await bs.pollForP2P(signupData.PartyNum, p.shareCount, 'round3', p.uuid);
		// console.log("round3_ans_vec", round3_ans_vec)
		const party_shares: bigint[] = [];
		j = 0;
		for (let i = 1; i <= p.shareCount; i++) {
			if (i === signupData.PartyNum) {
				party_shares.push(resStage2.secretShares[i - 1]);
				// console.log("not passed share", resStage2.secretShares[i - 1])
				continue;
			} else {
				const key_i = new Uint8Array(lstEncKeys[j])
				if (round3_ans_vec) {
					const obj = typeof round3_ans_vec[j] === "string" ? JSON.parse(round3_ans_vec[j]): round3_ans_vec[j]
					const b: bigint = bigintConversion.base64ToBigint(obj.Ciphertext)
					const c: ArrayBuffer = bigintConversion.bigintToBuf(b)
					const outDecrypted = await AES.decrypt(key_i, c);
					const out_bn = bigintConversion.bufToBigint(outDecrypted.plaintext)
					party_shares.push(out_bn);
					j++;
				}
			}
			// TEST OK !!!
		}

		let bsr4 = await bs.mpcBroadcast(signupData.PartyNum, 'round4', signupData.SessionUuid, signupData.PartyUuid, resStage2.vssScheme);
		const round4_ans_vec = await bs.pollForBroadcastsRound4(signupData.PartyNum, p.shareCount, 'round4', signupData.SessionUuid, signupData.PartyUuid);

		j = 0;
		const vss_scheme_vec: MpcWallet.Model.VerifiableSS[] = []
		for (let i = 1; i <= p.shareCount; i++) {
			if (i === signupData.PartyNum) {
				vss_scheme_vec.push(resStage2.vssScheme);
			} else {
				const vss_scheme_j = round4_ans_vec[j];
				vss_scheme_vec.push(vss_scheme_j);
				j++;
			}
		}

		const inputStage3: MpcWallet.Model.KeyGenStage3Input = {
			partyKeys: resStage1.party_keys_l,
			vssSchemes: vss_scheme_vec,
			secretShares: party_shares,
			ys: lstPoint,
			index: signupData.PartyNum - 1,
			keyParameters: {shareCount: p.shareCount, threshold: p.threshold, uuid: p.uuid} 
		}
		const resStage3 = await this.keygenStage3(inputStage3);
	

		let bsr5 = await bs.mpcBroadcast(signupData.PartyNum, 'round5', signupData.SessionUuid, signupData.PartyUuid, resStage3.dLogProof);
		const round5_ans_vec = await bs.pollForBroadcastsRound5(signupData.PartyNum, p.shareCount, 'round5', signupData.SessionUuid, signupData.PartyUuid);
		
		j = 0;
		const dlog_proof_vec:MpcWallet.Model.DLogProof[] = [];
		
		for (let i = 1; i <= p.shareCount; i++) {
			if (i === signupData.PartyNum) {
				dlog_proof_vec.push(resStage3.dLogProof);
			} else {
				const dlog_proof_j = round5_ans_vec[j];
				dlog_proof_vec.push(dlog_proof_j);
				j++;
			}
		}

		const inputStage4: MpcWallet.Model.KeyGenStage4Input = {
			keyParameters: {ShareCount: p.shareCount, Threshold: p.threshold},
			dLogProofs: dlog_proof_vec,
			ys: lstPoint
		}
		
		const resStage4 = await this.keygenStage4(inputStage4);

		const paillier_keys = bc1_vec.map((x)=> x.e);
		const h1_h2_N_tilde = bc1_vec.map((x)=> x.dlog_statement); 

		const party_key_pair: MpcWallet.Model.PartyKeyPair = {
			PartyKeys: resStage1.party_keys_l,
			SharedKeys: resStage3.sharedKeys,
			PartyNum: signupData.PartyNum,
			VssSchemes: vss_scheme_vec,
			PaillierKeys: paillier_keys,
			YSum: y_sum,
			H1H2NTildes: h1_h2_N_tilde,
			KeyParameters: inputStage4.keyParameters
		};

		

		return party_key_pair;
	};

	keygenStage1 = async (input: MpcWallet.Model.KeyGenStage1Input): Promise<MpcWallet.Model.KeyGenStage1Result> => {
		const pIservice = new PartyIService();

		const party_keys = await pIservice.createKeys(input.index);
		// console.log('party keys created', party_keys);

		const phase1Result = await pIservice.phase1_broadcast_phase3_proof_of_correct_key_proof_of_correct_h1h2(party_keys);

		const res: MpcWallet.Model.KeyGenStage1Result = {
			party_keys_l: party_keys,
			bc_com1_l: phase1Result.broadcastMessage,
			decom1_l: phase1Result.decommitMessage,
			h1_h2_N_tilde_l: phase1Result.broadcastMessage.dlog_statement
		};
		// console.log('stage1 done', res);
		return res;
	};

	keygenStage2 = async (input: MpcWallet.Model.KeyGenStage2Input): Promise<MpcWallet.Model.KeyGenStage2Result> => {
		const pIservice = new PartyIService();

		const vssResult = await pIservice.phase1_verify_com_phase3_verify_correct_key_verify_dlog_phase2_distribute(input.partyKeys, input.paramsS, input.decom1Vecs, input.bc1Vecs);

		if (!vssResult.allCorrect) {
			throw new Error(`KeygenStage2 failed validation. Bad indexes: ${vssResult.badActors.join(', ')}`);
		}

		const res: MpcWallet.Model.KeyGenStage2Result = {
			index: vssResult.partyIndex,
			vssScheme: vssResult.vssScheme,
			secretShares: vssResult.secretShares
		};
		// console.log('stage2 done', res);
		return res;
	};
	
	keygenStage3 = async (input: MpcWallet.Model.KeyGenStage3Input) => {
		const pIservice = new PartyIService();
		const res = await pIservice.phase2_verify_vss_construct_keypair_phase3_pok_dlog(input.keyParameters, input.ys, input.secretShares, input.vssSchemes, input.index + 1);
		if (!res.allCorrect) {
			throw new Error(`KeygenStage3 failed validation. Bad indexes: ${res.badActors.join(', ')}`);
		}
		let ret: MpcWallet.Model.KeyGenStage3Result = {
			sharedKeys: res.sharedKeys,
			dLogProof: res.dLogProof
		}

		return ret;
	}

	keygenStage4 = async (input: MpcWallet.Model.KeyGenStage4Input) => {
		const pIservice = new PartyIService();
		const res = await pIservice.verify_dlog_proofs(input.keyParameters, input.dLogProofs, input.ys);
		if (!res.AllCorrect) {
			throw new Error(`KeygenStage4 failed validation. Bad indexes: ${res.BadActors.join(', ')}`);
		}
		return res;
	}
}
