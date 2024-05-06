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
			const decomPoint = ec.keyFromPublic({ x: y_i.x.toString(16), y: y_i.y.toString(16) }, 'hex').getPublic();
			lstPoint.push(decomPoint); // Assuming y_i is an appropriate format

			if (i === signupData.PartyNum) continue;
			// const ec = new EC('secp256k1');
			// Convert to an elliptic curve point and multiply

			const u_iBN = new BN(resStage1.party_keys_l.u_i.toString(16), 16);
			const keyPoint = decomPoint.mul(u_iBN);

			// Get encoded X coordinate
			const keyBytes = keyPoint.getX().toArray('be', 32);

			// Create a template and copy keyBytes into it, ensuring it's 32 bytes long
			const template = new Uint8Array(32);
			template.set(keyBytes, 32 - keyBytes.length);

			lstEncKeys.push(template);
		}

		const head = lstPoint[0];
		const tail = lstPoint.slice(1);
		const y_sum = tail.reduce((acc: any, currentPoint: ECPoint) => {
			// console.log(acc, currentPoint);
			return acc.add(currentPoint);
		}, head);
		// TODO:

		let j = 0;
		for (let i = 1; i <= p.shareCount; i++) {
			if (i === signupData.PartyNum) continue;

			const key_i = lstEncKeys[1];
			const plaintext = new Uint8Array(bigintConversion.bigintToBuf(resStage2.secretShares[i - 1]));
			const { ciphertext, iv } = await AES.encrypt(key_i, plaintext);
			

			const hexCiphertext = bigintConversion.bufToHex(ciphertext); // ciphertext.toString('hex');
			const base64 = arrayBufferToBase64(ciphertext)
			const hexKey = bigintConversion.bufToHex(key_i); //key_i.toString('hex');
			const hexPlaintext = bigintConversion.bufToHex(plaintext); // plaintext.toString('hex');

			await bs.mpcSendP2P(signupData.PartyNum, i, 'round3', JSON.stringify({ Ciphertext: base64}), p.uuid);
			// await bs.sendP2P(signupData.PartyNum, i, "round3", JSON.stringify({ ciphertext: hexCiphertext, iv: iv.toString('hex') }), signupData.Uuid);

			j++;
		}

		let round3_ans_vec = await bs.pollForP2P(signupData.PartyNum, p.shareCount, 'round3', p.uuid);
	
		const party_shares: BigInt[] = [];
		j = 0;
		for (let i = 1; i <= p.shareCount; i++) {
			if (i === signupData.PartyNum) {
				party_shares.push(resStage2.secretShares[i - 1]);
				continue;
			} else {
				const key_i = lstEncKeys[j];
				
				if (round3_ans_vec.byteLength) {
					// const cipher = bigintConversion.bufToBigint(round3_ans_vec.Ciphertext);
					
					const outDecrypted = await AES.decrypt(key_i, round3_ans_vec);
					const out_bn = outDecrypted ? bigintConversion.bufToBigint(outDecrypted?.plaintext) : undefined;
					if (out_bn) {
						party_shares.push(out_bn);
					}
				}
			}
		}


		




		const party_key_pair: MpcWallet.Model.PartyKeyPair = {} as MpcWallet.Model.PartyKeyPair;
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
}
