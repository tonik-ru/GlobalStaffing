import fetch from '$lib/services/utilities/fetch';
import { sleep } from '$lib/services/utilities/general';
import { BroadcastService } from './broadcastService';
import { PartyIService } from './partyIService';
import { AesEncryptor } from './aesEncryptor';
import { ec as EC } from 'elliptic';
import * as bigintConversion from 'bigint-conversion';
import { signVerify0List, signVerify1List, signVerify2List, keygenDict1 } from '../services';
import { get } from 'svelte/store';
import { arrayBufferToBase64 } from '$lib/services/utilities/converter';
import { MPCOperationalStepsInterface } from '$lib/components/MPC/services';
import { storeUpdate } from '$lib/services/utilities/stores';
import { logServer } from '$lib/services/utilities/log';

const AES = new AesEncryptor();

export class KeygenClient {
	baseCurve = new EC('secp256k1');

	generateKeypairs = async (p: MpcWallet.Model.GenerateKeyParams): Promise<MpcWallet.Model.PartyKeyPair|Response> => {

		try {
			
			// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
			const _MPCOperationalStepsInterface = get(MPCOperationalStepsInterface);
			_MPCOperationalStepsInterface.mpcSpecificSteps = 7;
			_MPCOperationalStepsInterface.mpcSpecificActiveStep = 1;
			_MPCOperationalStepsInterface.mpcSpecificActiveStepText = "Generating Personal Key";
			await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
			// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS

			const signupService: Response = await fetch.POSTJSON('mpcSignup', { SessionUuid: p.uuid });
			if (signupService.error) {
				return signupService;
			}
			const signupData: MpcWallet.Dealer.PartySignupDto = await signupService.json();
			// const signupData: MpcWallet.Dealer.PartySignupDto = { partyNum: 1, uuid: p.uuid }; //signupService.SignupKeygen(new Dealer.Dto.PartySignupRequestDto { Uuid = gkp.Uuid });
			const bs = new BroadcastService();

			// stage 1
			//bs.Broadcast(signupData.PartyNum, "round1", ObjectConverter.Stringify(resStage1.bc_com1_l), signupData.Uuid);
			const input: MpcWallet.Model.KeyGenStage1Input = { index: signupData.PartyNum - 1 };
			const resStage1 = await this.keygenStage1(input);

			// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
			_MPCOperationalStepsInterface.mpcSpecificActiveStep = 2;
			_MPCOperationalStepsInterface.mpcSpecificActiveStepText = "Validating Key 1/5";
			await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
			// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS

			const round1_broadcast =await bs.mpcBroadcast(signupData.PartyNum, 'round1', signupData.SessionUuid, signupData.PartyUuid, { bc_com1_l: resStage1.bc_com1_l });
			if (round1_broadcast instanceof Response) {
				return round1_broadcast;
			}
			const round1_ans_vec = await bs.pollForBroadcastsRound1(signupData.PartyNum, p.shareCount, 'round1', signupData.SessionUuid, signupData.PartyUuid, "keygen-round1");
			if (round1_ans_vec instanceof Response) {
				return round1_ans_vec;
			}

			let round1_ans_vecComb:any = get(signVerify0List)
			
			const merged0List:any = mergeDictionaries(round1_ans_vecComb, round1_ans_vec);
			signVerify0List.set(merged0List);
			while (Object.keys(round1_ans_vecComb).length < 2) {
				await sleep(1000);
				round1_ans_vecComb = get(signVerify0List);
			}

			const round1_ans_vec_list: MpcWallet.Model.KeyGenBroadcastMessage1[] = Object.values(round1_ans_vecComb).map((i:any)=>i[0]).map((i:any)=>Object.values(i)[0]) as MpcWallet.Model.KeyGenBroadcastMessage1[];
			const bc1_vec: MpcWallet.Model.KeyGenBroadcastMessage1[] = round1_ans_vec_list.map((x) => x);
			// const bc1_vec: MpcWallet.Model.KeyGenBroadcastMessage1[] = round1_ans_vec.map((x) => x);
			bc1_vec.splice(signupData.PartyNum - 1, 0, resStage1.bc_com1_l);

			// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
			_MPCOperationalStepsInterface.mpcSpecificActiveStep = 3;
			_MPCOperationalStepsInterface.mpcSpecificActiveStepText = "Validating Key 2/5";
			await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
			// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
			
			const round2_broadcast = await bs.mpcBroadcast(signupData.PartyNum, 'round2', signupData.SessionUuid, signupData.PartyUuid, { decom1_l: resStage1.decom1_l });
			if (round2_broadcast instanceof Response) {
				return round2_broadcast;
			}
			const round2_ans_vec = await bs.pollForBroadcastsRound2(signupData.PartyNum, p.shareCount, 'round2', signupData.SessionUuid, signupData.PartyUuid, "keygen-round2");
			if (round2_ans_vec instanceof Response) {
				return round2_ans_vec;
			}
			
			let round2_ans_vecComb:any = get(signVerify1List)
			const merged1List:any[] = mergeDictionaries(round2_ans_vecComb, round2_ans_vec);
			signVerify1List.set(merged1List);

			while (Object.keys(round2_ans_vecComb).length < 2) {
				await sleep(1000);
				round2_ans_vecComb = get(signVerify1List);
			}

			const round2_ans_vec_list: MpcWallet.Model.KeyGenDecommitMessage1[] = Object.values(round2_ans_vecComb).map((i:any)=>i[0]).map((i:any)=>Object.values(i)[0]) as MpcWallet.Model.KeyGenDecommitMessage1[];
			const decom1_vec: MpcWallet.Model.KeyGenDecommitMessage1[] = round2_ans_vec_list.map((x) => x);
			// const decom1_vec: MpcWallet.Model.KeyGenDecommitMessage1[] = round2_ans_vec.map((x) => x);
			// const decom1_vec: MpcWallet.Model.KeyGenDecommitMessage1[] = round2_ans_vecComb[signupData.PartyNum].map((x) => x);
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
				lstPoint.push(decomPoint);

				if (i === signupData.PartyNum) continue;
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
			// TEST OK !!!!
			// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
			_MPCOperationalStepsInterface.mpcSpecificActiveStep = 4;
			_MPCOperationalStepsInterface.mpcSpecificActiveStepText = "Validating Key 3/5";
			await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
			// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS

			let j = 0;
			for (let i = 1; i <= p.shareCount; i++) {
				if (i === signupData.PartyNum) {
					continue
				} else {
					const key_i = new Uint8Array(lstEncKeys[j])
					const plaintext = new Uint8Array(bigintConversion.bigintToBuf(resStage2.secretShares[i - 1]));
					const { ciphertext, iv } = await AES.encrypt(key_i, plaintext);
					const base64 = arrayBufferToBase64(ciphertext);
					const round3_send = await bs.mpcSendP2P(signupData.PartyNum, i, 'round3', { Ciphertext: base64}, p.uuid, signupData.SessionUuid);
					if (round3_send instanceof Response) {
						return round3_send;
					}
					// TEST OK !!!
				}

				j++;
			}

			let round3_ans_vec = await bs.pollForP2P(signupData.PartyNum, p.shareCount, 'round3', p.uuid, signupData.SessionUuid, 'keygen-cypher');
			let round3_ans_vecComb:any = get(keygenDict1)
			const merged2List:any = mergeDictionaries(round3_ans_vecComb, round3_ans_vec);
			keygenDict1.set(merged2List);
			// let keys = round3_ans_vecComb[signupData.PartyNum] ? Object.keys(round3_ans_vecComb[signupData.PartyNum]) ?? [] : [];
			// while (keys.length < 2 ) {
			while (Object.keys(round3_ans_vecComb).length < 2 ) {
				await sleep(500);
				round3_ans_vecComb = get(keygenDict1);
				// keys = round3_ans_vecComb[signupData.PartyNum] ? Object.keys(round3_ans_vecComb[signupData.PartyNum]) ?? [] : [];
			}

			const round3_ans_vec_list = Object.values(round3_ans_vecComb).map((i:any)=>i[0]).map((i:any)=>Object.values(i)[0]);

			const party_shares: bigint[] = [];
			j = 0;
			for (let i = 1; i <= p.shareCount; i++) {
				if (i === signupData.PartyNum) {
					party_shares.push(resStage2.secretShares[i - 1]);
					// console.log("not passed share", resStage2.secretShares[i - 1])
					continue;
				} else {
					const key_i = new Uint8Array(lstEncKeys[j]);
					const test = round3_ans_vecComb;
					// const objF = round3_ans_vecComb[signupData.PartyNum][j];
					const objF = round3_ans_vec_list[j];
					const obj = typeof objF === "string" ? JSON.parse(objF): objF;
					// const obj = typeof round3_ans_vec === "string" ? JSON.parse(round3_ans_vec): round3_ans_vec
					const b: bigint = bigintConversion.base64ToBigint(obj.Ciphertext)
					const c: ArrayBuffer = bigintConversion.bigintToBuf(b)
					const outDecrypted = await AES.decrypt(key_i, c);
					const out_bn = bigintConversion.bufToBigint(outDecrypted.plaintext)
					party_shares.push(out_bn);
					j++;
				}
				// TEST OK !!!
			}

			// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
			_MPCOperationalStepsInterface.mpcSpecificActiveStep = 5;
			_MPCOperationalStepsInterface.mpcSpecificActiveStepText = "Validating Key 4/5";
			await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
			// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS		
			
			let bsr4 = await bs.mpcBroadcast(signupData.PartyNum, 'round4', signupData.SessionUuid, signupData.PartyUuid, resStage2.vssScheme );
			if (bsr4 instanceof Response) {
				return bsr4;
			}
			const round4_ans_vec = await bs.pollForBroadcastsRound4(signupData.PartyNum, p.shareCount, 'round4', signupData.SessionUuid, signupData.PartyUuid);
			if (round4_ans_vec instanceof Response) {
				return round4_ans_vec;
			}
			
			let round4_ans_vecComb:any = get(signVerify2List)
			const merged3List:any = mergeDictionaries(round4_ans_vecComb, round4_ans_vec);
			signVerify2List.set(merged3List);
			while (Object.keys(round4_ans_vecComb).length < 2 ) {
				await sleep(1000);
				round4_ans_vecComb = get(signVerify2List);
				console.log('%csrc\lib\services\mpcWallet\services\keygenClient.ts:162 object', 'round4_ans_vecComb: #007acc;', round4_ans_vecComb);
			}

			// console.log('%csrc\lib\services\mpcWallet\services\keygenClient.ts:168 round4_ans_vecComb', 'color: #007acc;', round4_ans_vecComb);
			// const round4_ans_vec_list = Object.values(round4_ans_vecComb).map((i:any)=>i[0]).map(i=>Object.values(i)[0]);

			j = 0;
			const vss_scheme_vec: MpcWallet.Model.VerifiableSS[] = []
			for (let i = 1; i <= p.shareCount; i++) {
				if (i === signupData.PartyNum) {
					vss_scheme_vec.push(resStage2.vssScheme);
				} else {
					
					// const round4_ans_vecCombFindNonIndex = Object.keys(round4_ans_vecComb).filter((key) => key === signupData.PartyNum.toString());
					// const vss_scheme_j = round4_ans_vecComb[round4_ans_vecCombFindNonIndex[0]][j];
					const vss_scheme_j = round4_ans_vec[j];
					// const vss_scheme_j:MpcWallet.Model.VerifiableSS = round4_ans_vecComb[j] as MpcWallet.Model.VerifiableSS;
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

			// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
			_MPCOperationalStepsInterface.mpcSpecificActiveStep = 6;
			_MPCOperationalStepsInterface.mpcSpecificActiveStepText = "Validating Key 5/5";
			await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
			// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS	
			
			let bsr5 = await bs.mpcBroadcast(signupData.PartyNum, 'round5', signupData.SessionUuid, signupData.PartyUuid, resStage3.dLogProof);
			if (bsr5 instanceof Response) {	
				return bsr5;
			}
			const round5_ans_vec = await bs.keyGenPollForBroadcastsRound5(signupData.PartyNum, p.shareCount, 'round5', signupData.SessionUuid, signupData.PartyUuid);
			if (round5_ans_vec instanceof Response) {
				return round5_ans_vec;
			}
			// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
			_MPCOperationalStepsInterface.mpcSpecificActiveStep = 7;
			_MPCOperationalStepsInterface.mpcSpecificActiveStepText = "Encrypting Key";
			await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
			// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS	
			
			j = 0;
			const dlog_proof_vec:MpcWallet.Model.DLogProof[] = [];
			
			for (let i = 1; i <= p.shareCount; i++) {
				if (i === signupData.PartyNum) {
					dlog_proof_vec.push(resStage3.dLogProof);
				} else {
					const dlog_proof_j = round5_ans_vec[j];
					// const dlog_proof_j = round5_ans_vecComb[signupData.PartyNum][j];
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
				VssSchemes: vss_scheme_vec, // not normalized on server?
				PaillierKeys: paillier_keys,
				YSum: y_sum,
				H1H2NTildes: h1_h2_N_tilde,
				KeyParameters: inputStage4.keyParameters
			};
			console.log('%csrc\lib\services\mpcWallet\services\keygenClient.ts:252 party_key_pair DONE', 'color: #007acc;', party_key_pair);
			return party_key_pair;

		} catch (error) {
			await logServer(`Error in generateKeypairs: ${error}`, "generateKeypairs");
			throw error;
		}

		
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
		return res; // TEST OK !!!!
	};

	keygenStage2 = async (input: MpcWallet.Model.KeyGenStage2Input): Promise<MpcWallet.Model.KeyGenStage2Result> => {
		const pIservice = new PartyIService();
		const vssResult = await pIservice.phase1_verify_com_phase3_verify_correct_key_verify_dlog_phase2_distribute(input.partyKeys, input.paramsS, input.decom1Vecs, input.bc1Vecs);

		if (!vssResult.allCorrect) {
			await logServer(`KeygenStage2 failed validation. Bad indexes`, "generateKeypairs-keygenStage2");
			throw new Error(`KeygenStage2 failed validation. Bad indexes: ${vssResult.badActors.join(', ')}`);
		}

		const res: MpcWallet.Model.KeyGenStage2Result = {
			index: vssResult.partyIndex,
			vssScheme: vssResult.vssScheme,
			secretShares: vssResult.secretShares
		};
		
		return res; // TEST OK !!!!
	};
	
	keygenStage3 = async (input: MpcWallet.Model.KeyGenStage3Input) => {
		const pIservice = new PartyIService();
		const res = await pIservice.phase2_verify_vss_construct_keypair_phase3_pok_dlog(input.keyParameters, input.ys, input.secretShares, input.vssSchemes, input.index + 1);
		if (!res.allCorrect) {
			await logServer(`KeygenStage3 failed validation. Bad indexes`, "generateKeypairs-keygenStage3");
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
			await logServer(`KeygenStage4 failed validation. Bad indexes`, "generateKeypairs-keygenStage4");
			throw new Error(`KeygenStage4 failed validation. Bad indexes: ${res.BadActors.join(', ')}`);
		}
		return res;
	}
}

function mergeDictionaries(target, ...sources) {
    sources.forEach(source => {
        if (typeof source === 'object' && source !== null) {
            Object.keys(source).forEach(key => {
                if (!target.hasOwnProperty(key)) {
                    target[key] = source[key];
                } else {
                    if (Array.isArray(target[key]) && Array.isArray(source[key])) {
                        target[key] = target[key].concat(source[key]);
						target[key].sort(function(a, b) {
							var keyA = Object.keys(a),
							  keyB = Object.keys(b)
							// compare partyfrom and sort the list by it
							if (keyA < keyB) return -1;
							if (keyA > keyB) return 1;
							return 0;
						  });
						  for (let i in target[key]) {
							target[key][i] = Object.values(target[key][i])[0];
						  }
                    } else {
                        target[key] = source[key]; // in case it's not a list, overwrite
                    }
                }
            });
        }
    });
    return target;
}