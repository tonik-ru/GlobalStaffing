import { BroadcastService } from './broadcastService';
import { PartyIService } from './partyIService';

export class KeygenClient {
	generateKeypairs = async (p: MpcWallet.Model.GenerateKeyParams): Promise<MpcWallet.Model.PartyKeyPair> => {
		const signupData: MpcWallet.Dealer.PartySignupDto = { partyNum: 1, uuid: p.uuid }; //signupService.SignupKeygen(new Dealer.Dto.PartySignupRequestDto { Uuid = gkp.Uuid });
		const bs = new BroadcastService();

		// stage 1
		const input: MpcWallet.Model.KeyGenStage1Input = { index: signupData.partyNum - 1 };
		const resStage1 = await this.keygenStage1(input);

		debugger;

		const round1_ans_vec = await bs.pollForBroadcasts(signupData.partyNum, p.shareCount, 'round1', signupData.uuid);
		const bc1_vec: MpcWallet.Model.KeyGenBroadcastMessage1[] = round1_ans_vec.map((x) => JSON.parse(x));
		bc1_vec.splice(signupData.partyNum - 1, 0, resStage1.bc_com1_l);

		const round2_ans_vec = await bs.pollForBroadcasts(signupData.partyNum, p.shareCount, 'round2', signupData.uuid);
		const decom1_vec: MpcWallet.Model.KeyGenDecommitMessage1[] = round2_ans_vec.map((x) => JSON.parse(x));
		decom1_vec.splice(signupData.partyNum - 1, 0, resStage1.decom1_l);

		// stage 2
		const inputStage2: MpcWallet.Model.KeyGenStage2Input = {
			index: signupData.partyNum - 1,
			paramsS: p,
			partyKeys: resStage1.party_keys_l,
			decom1Vecs: decom1_vec,
			bc1Vecs: bc1_vec
		};
		const resStage2 = this.keygenStage2(inputStage2);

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

		debugger;

		return res;
	};

	keygenStage2 = async (input: MpcWallet.Model.KeyGenStage2Input): Promise<MpcWallet.Model.KeyGenStage2Result> => {
		const pIservice = new PartyIService();

		const vssResult = await pIservice.phase1_verify_com_phase3_verify_correct_key_verify_dlog_phase2_distribute(input.partyKeys, input.paramsS, input.decom1Vecs, input.bc1Vecs);

		const res: MpcWallet.Model.KeyGenStage2Result = {
			index: vssResult.PartyIndex,
			vssScheme: vssResult.VssScheme,
			secretShares: vssResult.SecretShares
		};

		return res;
	};
}
