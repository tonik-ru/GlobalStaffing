import fetch from '$lib/services/utilities/fetch';
import { BroadcastService } from './broadcastService';
import { PartyIService } from './partyIService';
import { ec as EC } from 'elliptic';

export class KeygenClient {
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

		console.log(inputStage2);

		const resStage2 = await this.keygenStage2(inputStage2);

		const lstPoint: ECPoint[] = [];
		const lstEncKeys: Uint8Array[] = [];

		for (let i = 1; i <= p.shareCount; i++) {
			lstPoint.push(decom1_vec[i - 1].y_i);
			if (i === signupData.PartyNum) continue;
			debugger;
			// Assuming decom1_vec[i - 1].y_i is an ECPoint or similar and you have a method to multiply and normalize it
			const point = EC.keyFromPublic({ x: decom1_vec[i - 1].y_i.x.toString(16), y: decom1_vec[i - 1].y_i.y.toString(16) }, 'hex').getPublic();
			const keyBN = point.mul(resStage1.party_keys_l.u_i); // Check how you can obtain u_i for multiplication

			// Normalize if necessary and extract X coordinate
			// Assuming XCoord gets you what you need or you might directly access x here depending on your setup
			const keyBytes = keyBN.getX().toArrayLike(Buffer, 'be', 32);

			lstEncKeys.push(new Uint8Array(keyBytes));
		}

		const party_key_pair: MpcWallet.Model.PartyKeyPair = {} as MpcWallet.Model.PartyKeyPair;
		return party_key_pair;
	};

	keygenStage1 = async (input: MpcWallet.Model.KeyGenStage1Input): Promise<MpcWallet.Model.KeyGenStage1Result> => {
		const pIservice = new PartyIService();

		const party_keys = await pIservice.createKeys(input.index);
		console.log('party keys created');
		const phase1Result = await pIservice.phase1_broadcast_phase3_proof_of_correct_key_proof_of_correct_h1h2(party_keys);

		const res: MpcWallet.Model.KeyGenStage1Result = {
			party_keys_l: party_keys,
			bc_com1_l: phase1Result.broadcastMessage,
			decom1_l: phase1Result.decommitMessage,
			h1_h2_N_tilde_l: phase1Result.broadcastMessage.dlog_statement
		};
		console.log(res);
		return res;
	};

	keygenStage2 = async (input: MpcWallet.Model.KeyGenStage2Input): Promise<MpcWallet.Model.KeyGenStage2Result> => {
		const pIservice = new PartyIService();
		debugger;
		const vssResult = await pIservice.phase1_verify_com_phase3_verify_correct_key_verify_dlog_phase2_distribute(input.partyKeys, input.paramsS, input.decom1Vecs, input.bc1Vecs);

		if (!vssResult.allCorrect) {
			throw new Error(`KeygenStage2 failed validation. Bad indexes: ${vssResult.badActors.join(', ')}`);
		}

		const res: MpcWallet.Model.KeyGenStage2Result = {
			index: vssResult.partyIndex,
			vssScheme: vssResult.vssScheme,
			secretShares: vssResult.secretShares
		};

		return res;
	};
}
