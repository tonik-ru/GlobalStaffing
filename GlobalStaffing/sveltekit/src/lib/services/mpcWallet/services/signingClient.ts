import fetch from '$lib/services/utilities/fetch';
import { sleep } from '$lib/services/utilities/general';
import { BroadcastService } from './broadcastService';
import { PartyIService } from './partyIService';
import { AesEncryptor } from './aesEncryptor';
import { ec as EC } from 'elliptic';
import BN from 'bn.js';
import * as bigintConversion from 'bigint-conversion';
import { arrayBufferToBase64, ECtoHex } from './misc';

const AES = new AesEncryptor();

export class SigningClient {
	baseCurve = new EC('secp256k1');

	signMessage = async (smInput:MpcWallet.Model.SignMessageInput) => {
		const signupService = await fetch.POSTJSON('mpcSignup', { SessionUuid: smInput.uuid });
		const signupData: MpcWallet.Dealer.PartySignupDto = await signupService.json();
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

		const resStage1 = await this.signStage1(input_stage1);

		const bcd:MpcWallet.Model.SignStage1BCData = {
			bc1: resStage1.bc1,
			ma: resStage1.ma,
			g_w_i: resStage1.signKeys.g_w_i,
		}

		bcd.g_w_i = ECtoHex(bcd.g_w_i);
		await bs.mpcBroadcast(signupData.PartyNum, 'round1', signupData.SessionUuid, signupData.PartyUuid, bcd);

		const round1_ans_vec:MpcWallet.Model.SignStage1BCData[] = await bs.pollForBroadcasts(signupData.PartyNum, keypair.KeyParameters.Threshold + 1, 'round1', signupData.SessionUuid, signupData.PartyUuid);

		j = 0;
		const bc1_vec:MpcWallet.Model.SignBroadcastPhase1[] = [];
		const m_a_vec:MpcWallet.Model.MessageA[] = [];
		const g_w_i_vec:EC[] = [];
		for (let i = 1; i < keypair.KeyParameters.Threshold + 2; i++) {
			if (i === signupData.PartyNum) {
				bc1_vec.push(resStage1.bc1);
				g_w_i_vec.push(resStage1.signKeys.g_w_i);
				m_a_vec.push(resStage1.ma.a);
			} else {
				const pbcd:MpcWallet.Model.SignStage1BCData = round1_ans_vec[j];
				bc1_vec.push(pbcd.bc1);
				g_w_i_vec.push(EC.fromHex(pbcd.g_w_i));
				m_a_vec.push(pbcd.ma.a);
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

		const beta_vec: bigint[] = [];
		const ni_vec: bigint[] = [];
		const resStage2 = await this.signStage2(inputStage2);
	} 


	signStage1 = async (input:MpcWallet.Model.SignStage1Input) => {
		const pIservice = new PartyIService();
		const l_party_private = {
			u_i: input.PartyKeys.u_i,
			x_i: input.SharedKeys.x_i,
			Dk: input.PartyKeys.dk,
		}

		const l_sign_keys = await pIservice.createSignKeys(l_party_private, input.VssScheme, input.Index, input.Sl);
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

		for (let i = 1; i < input.lTtag - 1; i++) {
			const ind:number = i < input.index ? i : i + 1;
			const messageB_bg = await pIservice.createMessageB(input.gammaI, input.eKs[input.ls[ind]], input.mAs[ind]);
		}
	}
	
}
