import { BroadcastService } from './broadcastService';
import { PartyIService } from './partyIService';

export class KeygenClient {
	generateKeypairs = async (p: MpcWallet.Model.GenerateKeyParams): Promise<MpcWallet.Model.PartyKeyPair> => {
		const signupData: MpcWallet.Dealer.PartySignupDto = { partyNum: 1, uuid: p.uuid }; //signupService.SignupKeygen(new Dealer.Dto.PartySignupRequestDto { Uuid = gkp.Uuid });
		const bs = new BroadcastService();

		// stage 1
		const input: MpcWallet.Model.KeyGenStage1Input = { index: signupData.partyNum - 1 };
		debugger;
		const resStage1 = await this.keygenStage1(input);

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
		// const resStage2 = this.keygenStage2(inputStage2);

		const party_key_pair: MpcWallet.Model.PartyKeyPair = {} as MpcWallet.Model.PartyKeyPair;
		return party_key_pair;
	};

	keygenStage1 = async (input: MpcWallet.Model.KeyGenStage1Input): Promise<MpcWallet.Model.KeyGenStage1Result> => {
		const pIservice = new PartyIService();

		const party_keys = await pIservice.createKeys(input.index);
		const phase1Result = pIservice.phase1_broadcast_phase3_proof_of_correct_key_proof_of_correct_h1h2(party_keys);

		debugger;

		const res: MpcWallet.Model.KeyGenStage1Result = {} as MpcWallet.Model.KeyGenStage1Result;

		return res;
	};

	/*private KeyGenStage1Result KeygenStage1(KeyGenStage1Input input)
{
    var pIservice = new PartyIService();

    var party_keys = pIservice.CreateKeys(input.Index);
    var phase1Result = pIservice.phase1_broadcast_phase3_proof_of_correct_key_proof_of_correct_h1h2(party_keys);
    var res = new KeyGenStage1Result
    {
        party_keys_l = party_keys,
        bc_com1_l = phase1Result.BroadcastMessage,
        decom1_l = phase1Result.DecommitMessage,
        h1_h2_N_tilde_l = phase1Result.BroadcastMessage.dlog_statement
    };


    return res;
} */
}
