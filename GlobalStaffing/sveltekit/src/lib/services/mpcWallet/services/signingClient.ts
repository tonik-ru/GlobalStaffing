import fetch from '$lib/services/utilities/fetch';
import { sleep } from '$lib/services/utilities/general';
import { BroadcastService } from './broadcastService';
import { PartyIService } from './partyIService';
import { AesEncryptor } from './aesEncryptor';
import { ec as EC } from 'elliptic';
import BN from 'bn.js';
import * as bigintConversion from 'bigint-conversion';
import { arrayBufferToBase64, ECtoHex } from './misc';
import { BNtoBigInt } from '$lib/services/utilities/converter';
import { signVerifyList } from '../services';
import { get } from 'svelte/store';

const AES = new AesEncryptor();

window["converter"] = bigintConversion;

export class SigningClient {
	baseCurve = new EC('secp256k1');

	signMessage = async (smInput:MpcWallet.Model.SignMessageInput) => {
		const signupService = await fetch.POSTJSON('mpcSignup', { SessionUuid: smInput.uuid });
		const signupData: MpcWallet.Dealer.PartySignupDto = await signupService.json();
debugger
		const bs = new BroadcastService();

		const keypair = smInput.partyKeyPair;

		await bs.mpcBroadcast(signupData.PartyNum, 'round0', signupData.SessionUuid, signupData.PartyUuid, keypair.PartyNum);
		const round0_ans_vec:any = await bs.pollForBroadcasts(signupData.PartyNum, keypair.KeyParameters.Threshold + 1, 'round0', signupData.SessionUuid, signupData.PartyUuid);

		let j = 0;
		const signers_vec:number[] = [];

		for (let i = 1; i <= keypair.KeyParameters.Threshold + 1; i++) {
			if (i === signupData.PartyNum) {
				signers_vec.push(smInput.partyKeyPair.PartyNum - 1);
			} else {
				const signerJ = parseInt(round0_ans_vec[j]);
				signers_vec.push(signerJ - 1);
				j++;
			}
		}

		const input_stage1:MpcWallet.Model.SignStage1Input = {
			VssScheme: keypair.VssSchemes[signers_vec[signupData.PartyNum - 1]],
			Index: signers_vec[signupData.PartyNum - 1],
			Sl: signers_vec,
			PartyKeys: keypair.PartyKeys,
			SharedKeys: keypair.SharedKeys
		}

		if (keypair.PartyNum === 3) {
			debugger
		}
		const resStage1 = await this.signStage1(input_stage1);

		const bcd:MpcWallet.Model.SignStage1BCData = {
			bc1: resStage1.bc1,
			ma: resStage1.ma,
			g_w_i: resStage1.signKeys.g_w_i,
		}

		bcd.g_w_i = ECtoHex(bcd.g_w_i);
		await bs.mpcBroadcast(signupData.PartyNum, 'round1', signupData.SessionUuid, signupData.PartyUuid, bcd);

		const round1_ans_vec:MpcWallet.Model.SignStage1BCData[] = await bs.pollForBroadcasts(signupData.PartyNum, keypair.KeyParameters.Threshold + 1, 'round1', signupData.SessionUuid, signupData.PartyUuid);
		if (keypair.PartyNum === 3) {
			debugger
		}
// TEST OK !!! line by line
		j = 0;
		const bc1_vec:MpcWallet.Model.SignBroadcastPhase1[] = [];
		const m_a_vec:MpcWallet.Model.MessageA[] = [];
		const g_w_i_vec:EC[] = [];
		
		for (let i = 1; i < keypair.KeyParameters.Threshold + 2; i++) {
			if (i === signupData.PartyNum) {
				bc1_vec.push(resStage1.bc1);
				g_w_i_vec.push(resStage1.signKeys.g_w_i);
				m_a_vec.push(resStage1.ma.A);
			} else {
				const pbcd:MpcWallet.Model.SignStage1BCData = round1_ans_vec[j];
				bc1_vec.push(pbcd.bc1);
				const pk = this.baseCurve.keyFromPublic(pbcd.g_w_i, 'hex').getPublic();
				g_w_i_vec.push(pk);
				m_a_vec.push(pbcd.ma.A);
				j++;
			}
		}

		if (signers_vec.length !== bc1_vec.length) {
			throw new Error("Invalid number of signers");
		}

		const inputStage2 :MpcWallet.Model.SignStage2Input = {
			mAs: m_a_vec,
			gammaI: resStage1.signKeys.gamma_i,
			wi: resStage1.signKeys.w_i,
			eKs: keypair.PaillierKeys,
			index: signupData.PartyNum - 1,
			lTtag: signers_vec.length,
			ls: signers_vec
		}

		const beta_vec: string[] = [];
		const ni_vec: string[] = [];
		const resStage2 = await this.signStage2(inputStage2);

		j = 0;
		for (let i = 1; i < smInput.partyKeyPair.KeyParameters.Threshold + 2; i++) {
			if (i === signupData.PartyNum) {
				continue;
			}
			// Private values that should never be sent out
			beta_vec.push(resStage2.gammaIs[j].secret);
			ni_vec.push(resStage2.wIs[j].secret);
		
			// Paillier encrypted values that are safe to send as is
			const c_b_messageb_gammai = resStage2.gammaIs[j].msgB;
			const c_b_messageb_wi = resStage2.wIs[j].msgB;
		
			// Create message data object
			const msgData = {
				GammaI: c_b_messageb_gammai,
				Wi: c_b_messageb_wi
			};
			// Send the message via P2P
			await bs.mpcSendP2P(signupData.PartyNum, i, "round2", msgData, signupData.PartyUuid);
			j++;
		}
		
		const round2_ans_vec:any[] = await bs.pollForP2P(signupData.PartyNum, keypair.KeyParameters.Threshold + 1, 'round2', signupData.SessionUuid);
		if (keypair.PartyNum === 3) {
			debugger
		}
		const m_b_gamma_rec_vec:MpcWallet.Model.MessageB[] = [];
		const m_b_w_rec_vec:MpcWallet.Model.MessageB[] = [];

		for (let i = 0; i < smInput.partyKeyPair.KeyParameters.Threshold; i++) {
			const l_mb = round2_ans_vec[i];
			m_b_gamma_rec_vec.push(l_mb.GammaI);
			m_b_w_rec_vec.push(l_mb.Wi);
		}

		const SignStage3Input: MpcWallet.Model.SignStage3Input = {
			dk_s: keypair.PartyKeys.dk,
			k_i_s: resStage1.signKeys.k_i,
			m_b_gamma_s: m_b_gamma_rec_vec,
			m_b_w_s: m_b_w_rec_vec,
			index_s: signupData.PartyNum - 1,
			ttag_s: signers_vec.length,
			g_w_i_s: g_w_i_vec
		}
		if (keypair.PartyNum === 3) {
			debugger
		}
		const resStage3 = await this.signStage3(SignStage3Input, keypair);

	} 


	signStage1 = async (input:MpcWallet.Model.SignStage1Input) => {
		const pIservice = new PartyIService();
		const l_party_private = {
			u_i: input.PartyKeys.u_i,
			x_i: input.SharedKeys.x_i,
			Dk: input.PartyKeys.dk,
		}


		const l_sign_keys = await pIservice.createSignKeys(l_party_private, input.VssScheme, input.Index, input.Sl); // TEST OK
		const phase1Result = await pIservice.phase1_broadcast(l_sign_keys);
		const ek = input.PartyKeys.ek;
		const l_m_a = await pIservice.createMessageA(l_sign_keys.k_i, ek);
		const res: MpcWallet.Model.SignStage1Result = {
			signKeys: l_sign_keys,
			partyPrivate: l_party_private,
			bc1: phase1Result.com,
			decom1: phase1Result.decom,
			ma: l_m_a
		}
		return res;
	}

	signStage2 = async (input:MpcWallet.Model.SignStage2Input) => {
		const pIservice = new PartyIService();
		const res_gamma_i: MpcWallet.Model.MessageBSecret[] = [];
		const res_w_i: MpcWallet.Model.MessageBSecret[] = [];

		
		for (let i = 0; i < input.lTtag - 1; i++) {
			const ind:number = i < input.index ? i : i + 1;
			const messageB_bg = await pIservice.createMessageB(input.gammaI, input.eKs[input.ls[ind]], input.mAs[ind]);
			let secret: MpcWallet.Model.MessageBSecret = {
				msgB: messageB_bg.MessageB,
				secret: messageB_bg.Beta
			}
			res_gamma_i.push(secret);

			const messageB_wi = await pIservice.createMessageB(input.wi, input.eKs[input.ls[ind]], input.mAs[ind]);
			let secret2: MpcWallet.Model.MessageBSecret = {
				msgB: messageB_wi.MessageB,
				secret: messageB_wi.Beta
			}
			res_w_i.push(secret2);
		}

		let res: MpcWallet.Model.SignStage2Result = {
			gammaIs: res_gamma_i,
			wIs: res_w_i
		}
		return res;
	}

	signStage3 = async (input:MpcWallet.Model.SignStage3Input, keypair: MpcWallet.Model.PartyKeyPair) => {
		const pIservice = new PartyIService();
		const res_alpha_vec_gamma: bigint[] = [];
		const res_alpha_vec_w: bigint[] = [];

		for (let i = 0; i < input.ttag_s - 1; i++) {
			// debugger
			const ind:number = i < input.index_s ? i : i + 1;
			const res = await pIservice.verify_proofs_get_alpha(input.m_b_gamma_s[i], input.dk_s, input.k_i_s);

			// let existingVerifyList:any[] = get(signVerifyList)
			// const mergedList:any[] = mergeUniqueVerifyLI(existingVerifyList, res);
			// signVerifyList.set(mergedList);

			// // THIS IS IMPORTANT TO KEEP IN A WHILE STATE. MULTIPLE ITERATIONS OF SHARE COUNT ARE NOT IN AWAIT STATE AND RUN INDENDENTLY
			// // WAIT FOR THE SHARES TO BE BROADCASTED AND CONTINUE ONCE ALL (shareCount * 3) SHARES ARE AVAILABLE  
			// while (existingVerifyList.length < keypair.KeyParameters.Threshold + 1) {
			// 	await sleep(500);
			// 	existingVerifyList = get(signVerifyList);
			// }
			
			// debugger
		}

	}
	
}


function mergeUniqueVerifyLI(target:any[], itemsToAdd:any) {
	const list:MpcWallet.Model.DLogProof[] = target;
	const targetMap = target.map((item) => item.baBtag.x.toString(16));
	if (!targetMap.includes(itemsToAdd.baBtag.x.toString(16)) ) {
		list.push(itemsToAdd);
	}
	return list;
}