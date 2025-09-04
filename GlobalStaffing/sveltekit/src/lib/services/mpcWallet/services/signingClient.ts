import fetch from '$lib/services/utilities/fetch';
import { sleep } from '$lib/services/utilities/general';
import { BroadcastService } from './broadcastService';
import { PartyIService } from './partyIService';
import { ec as EC } from 'elliptic';
import BN from 'bn.js';
import * as bigintConversion from 'bigint-conversion';
import { ECtoHex } from './misc';
import { BNtoBigInt, hexToBN, uint8ArrayToBigint } from '$lib/services/utilities/converter';
import { signVerify0List, signVerifyList, signVerify1List, signVerify2List } from '../services';
import { get } from 'svelte/store';
import { BNtoHex } from '../../utilities/converter';
import { SignKeysService } from './signKeysService';
import { LocalSignatureService } from './localSignatureService';
import { MPCOperationalStepsInterface, MPCSignProgressUI, MPCSignProgressUIActivateStep } from '$lib/components/MPC/services';
import { storeUpdate } from '$lib/services/utilities/stores';
import { logServer } from '$lib/services/utilities/log';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { writable } from 'svelte/store';

const SKS = new SignKeysService();
const LSS = new LocalSignatureService();
const recurringModals = new RecurringModals();

export const hexToEC = (hex: string) => {
	const ec = new EC('secp256k1');
	return ec.keyFromPublic(hex, 'hex').getPublic();
};

// window["converter"] = bigintConversion; // for debugging, remove later

export const signShouldCancel = writable(false);

export class SigningClient {
	baseCurve = new EC('secp256k1');

	signupData: MpcWallet.Dealer.PartySignupDto = {} as MpcWallet.Dealer.PartySignupDto;

	signMessage = async (smInput: MpcWallet.Model.SignMessageInput) => {
		try {
			// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
			const _MPCOperationalStepsInterface = get(MPCOperationalStepsInterface);
			_MPCOperationalStepsInterface.mpcSpecificSteps = 8;
			_MPCOperationalStepsInterface.mpcSpecificActiveStep = 1;
			_MPCOperationalStepsInterface.mpcSpecificActiveStepText = 'Preparing Signature';
			await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
			// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS

			let signupService: Response | undefined = undefined;
			if (!this.signupData?.PartyNum) {
				signupService = await fetch.POSTJSONSILENT('mpcSignup', { SessionUuid: smInput.uuid });
				this.signupData = (await signupService?.json()) as MpcWallet.Dealer.PartySignupDto;
			}

			let startProcessTimeAllowanceTimer: NodeJS.Timeout | undefined = undefined;

			if (this.signupData?.PartyNum) {
				const bs = new BroadcastService();
				const keypair = smInput.partyKeyPair;
				// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
				_MPCOperationalStepsInterface.mpcSpecificActiveStep = 2;
				_MPCOperationalStepsInterface.mpcSpecificActiveStepText = `Validating Signature ${smInput._messageIndex * 6 + 1}/${6 * smInput._messages.length}`;
				await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
				// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
				signShouldCancel.set(false);
				startProcessTimeAllowanceTimer = setTimeout(() => {
					signShouldCancel.set(true);
				}, 25 * 1000);

				// await sleep(30000); // dev test
				MPCSignProgressUIActivateStep(1);
				const round0_broadcast = await bs.mpcBroadcast(this.signupData.PartyNum, 'round0', this.signupData.SessionUuid, this.signupData.PartyUuid, keypair.PartyNum);
				if (round0_broadcast instanceof Response && round0_broadcast.error) {
					return round0_broadcast;
				}
				if (get(signShouldCancel)) {
					return new Response('SignMessage operation timed out', { status: 408 });
				}
				const round0_ans_vec: any = await bs.pollForBroadcasts(this.signupData.PartyNum, keypair.KeyParameters.Threshold + 1, 'round0', this.signupData.SessionUuid, this.signupData.PartyUuid);
				if (get(signShouldCancel)) {
					return new Response('SignMessage operation timed out', { status: 408 });
				}
				if (round0_ans_vec instanceof Response && round0_ans_vec.error) {
					return round0_ans_vec;
				}
				let j = 0;
				const signers_vec: number[] = [];

				for (let i = 1; i <= keypair.KeyParameters.Threshold + 1; i++) {
					if (i === this.signupData.PartyNum) {
						signers_vec.push(smInput.partyKeyPair.PartyNum - 1);
					} else {
						const signerJ = parseInt(round0_ans_vec[j]);
						signers_vec.push(signerJ - 1);
						j++;
					}
				}

				const input_stage1: MpcWallet.Model.SignStage1Input = {
					VssScheme: keypair.VssSchemes[signers_vec[this.signupData.PartyNum - 1]],
					Index: signers_vec[this.signupData.PartyNum - 1],
					Sl: signers_vec,
					PartyKeys: keypair.PartyKeys,
					SharedKeys: keypair.SharedKeys
				};

				clearTimeout(startProcessTimeAllowanceTimer);
				signShouldCancel.set(false);

				const resStage1 = await this.signStage1(input_stage1);

				const bcd: MpcWallet.Model.SignStage1BCData = {
					Bc1: resStage1.bc1,
					MA: resStage1.ma,
					g_w_i: resStage1.signKeys.g_w_i
				};

				bcd.g_w_i = ECtoHex(bcd.g_w_i);

				// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
				_MPCOperationalStepsInterface.mpcSpecificActiveStep = 3;
				_MPCOperationalStepsInterface.mpcSpecificActiveStepText = `Validating Signature ${smInput._messageIndex * 6 + 2}/${6 * smInput._messages.length}`;
				await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
				// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS

				MPCSignProgressUIActivateStep(2);
				const round1_broadcast = await bs.mpcBroadcast(this.signupData.PartyNum, 'round1', this.signupData.SessionUuid, this.signupData.PartyUuid, bcd);
				if (round1_broadcast instanceof Response && round1_broadcast.error) {
					return round1_broadcast;
				}
				const round1_ans_vec: MpcWallet.Model.SignStage1BCData[] | Response = await bs.pollForBroadcasts(
					this.signupData.PartyNum,
					keypair.KeyParameters.Threshold + 1,
					'round1',
					this.signupData.SessionUuid,
					this.signupData.PartyUuid
				);
				if (round1_ans_vec instanceof Response) {
					return round1_ans_vec;
				}

				let round1_ans_vecComb: any = get(signVerify0List);
				const merged0List: any[] = mergeUniqueVerifyLI(round1_ans_vecComb, round1_ans_vec, this.signupData.PartyNum);
				signVerify0List.set(merged0List);
				// while (Object.keys(round1_ans_vecComb).length < keypair.KeyParameters.Threshold + 1) {
				while (Object.keys(round1_ans_vecComb).length < 1) {
					await sleep(500);
					round1_ans_vecComb = get(signVerify0List);
				}

				// TEST OK
				j = 0;
				const bc1_vec: MpcWallet.Model.SignBroadcastPhase1[] = [];
				const m_a_vec: MpcWallet.Model.MessageA[] = [];
				const g_w_i_vec: EC[] = [];

				for (let i = 1; i < smInput.partyKeyPair.KeyParameters.Threshold + 2; i++) {
					if (i === this.signupData.PartyNum) {
						bc1_vec.push(resStage1.bc1);
						g_w_i_vec.push(resStage1.signKeys.g_w_i);
						m_a_vec.push(resStage1.ma.A);
					} else {
						const round1_ans_vecCombFindNonIndex = Object.keys(round1_ans_vecComb).filter((key) => key === (this.signupData.PartyNum?.toString() ?? ''));
						const pbcd: MpcWallet.Model.SignStage1BCData = round1_ans_vecComb[round1_ans_vecCombFindNonIndex[0]][0];
						// const pbcd:MpcWallet.Model.SignStage1BCData = round1_ans_vec[j];
						bc1_vec.push(pbcd.Bc1);
						const pk = this.baseCurve.keyFromPublic(pbcd.g_w_i, 'hex').getPublic();
						g_w_i_vec.push(pk);
						m_a_vec.push(pbcd.MA.A);
						j++;
					}
				}

				if (signers_vec.length !== bc1_vec.length) {
					await logServer('Invalid number of signers', 'SigningClient.signMessage');
					throw new Error('Invalid number of signers');
				}

				const inputStage2: MpcWallet.Model.SignStage2Input = {
					mAs: m_a_vec,
					gammaI: resStage1.signKeys.gamma_i,
					wi: resStage1.signKeys.w_i,
					eKs: keypair.PaillierKeys,
					index: this.signupData.PartyNum - 1,
					lTtag: signers_vec.length,
					ls: signers_vec
				};

				const beta_vec: string[] = [];
				const ni_vec: string[] = [];

				const resStage2 = await this.signStage2(inputStage2);

				// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
				_MPCOperationalStepsInterface.mpcSpecificActiveStep = 4;
				_MPCOperationalStepsInterface.mpcSpecificActiveStepText = `Validating Signature ${smInput._messageIndex * 6 + 3}/${6 * smInput._messages.length}`;
				await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
				// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS

				MPCSignProgressUIActivateStep(3);

				j = 0;
				for (let i = 1; i < smInput.partyKeyPair.KeyParameters.Threshold + 2; i++) {
					if (i === this.signupData.PartyNum) {
						continue;
					}

					beta_vec.push(resStage2.GammaIs[j].Secret);
					ni_vec.push(resStage2.WIs[j].Secret);

					const c_b_messageb_gammai = resStage2.GammaIs[j].MsgB;
					const c_b_messageb_wi = resStage2.WIs[j].MsgB;

					const msgData = {
						GammaI: c_b_messageb_gammai,
						Wi: c_b_messageb_wi
					};
					const round2_send = await bs.mpcSendP2P(this.signupData.PartyNum, i, 'round2', msgData, this.signupData.PartyUuid, this.signupData.SessionUuid);
					if (round2_send instanceof Response && round2_send.error) {
						return round2_send;
					}
					j++;
				}

				const round2_ans_vec: any[] = await bs.pollForP2P(this.signupData.PartyNum, keypair.KeyParameters.Threshold + 1, 'round2', this.signupData.PartyUuid, this.signupData.SessionUuid, undefined);

				let round2_ans_vecComb: any = get(signVerifyList);
				const mergedList: any[] = mergeUniqueVerifyLI(round2_ans_vecComb, round2_ans_vec, this.signupData.PartyNum);
				signVerifyList.set(mergedList);
				// while (Object.keys(round2_ans_vecComb).length < keypair.KeyParameters.Threshold + 1) {
				while (Object.keys(round2_ans_vecComb).length < 1) {
					await sleep(500);
					round2_ans_vecComb = get(signVerifyList);
				}

				const m_b_gamma_rec_vec: MpcWallet.Model.MessageB[] = [];
				const m_b_w_rec_vec: MpcWallet.Model.MessageB[] = [];
				// TEST OK LINE BY LINE, SAME RANDOMS

				for (let i = 0; i < smInput.partyKeyPair.KeyParameters.Threshold; i++) {
					// const round2_ans_vecCombFindNonIndex = Object.keys(round2_ans_vecComb).filter((key) => key !== signupData.PartyNum.toString());
					// const l_mb = round2_ans_vecComb[round2_ans_vecCombFindNonIndex[0]];
					const l_mb: any = round2_ans_vec;

					if (!l_mb) {
						await logServer('round2_ans_vecCombFindNonIndex missing', 'SigningClient.signMessage');
						throw new Error('round2_ans_vecCombFindNonIndex missing');
					}
					m_b_gamma_rec_vec.push(l_mb.GammaI);
					m_b_w_rec_vec.push(l_mb.Wi);
				}

				const SignStage3Input: MpcWallet.Model.SignStage3Input = {
					dk_s: keypair.PartyKeys.dk,
					k_i_s: resStage1.signKeys.k_i,
					m_b_gamma_s: m_b_gamma_rec_vec,
					m_b_w_s: m_b_w_rec_vec,
					index_s: this.signupData.PartyNum - 1,
					ttag_s: signers_vec.length,
					g_w_i_s: g_w_i_vec
				};

				// let existingVerifyList:any[] = get(signVerifyList)
				// const mergedList:any[] = mergeUniqueVerifyLI(existingVerifyList, SignStage3Input);
				// signVerifyList.set(mergedList);

				// while (existingVerifyList.length < keypair.KeyParameters.Threshold + 1) {
				// 	await sleep(500);
				// 	existingVerifyList = get(signVerifyList);
				// 	console.log('%csrc\lib\services\mpcWallet\services\signingClient.ts:154 existingVerifyList', 'color: #007acc;', existingVerifyList);
				// }

				const resStage3 = await this.signStage3(SignStage3Input);
				const alpha_vec: bigint[] = [];
				const miu_vec: bigint[] = [];
				j = 0;
				for (let i = 1; i < smInput.partyKeyPair.KeyParameters.Threshold + 2; i++) {
					if (i === this.signupData.PartyNum) continue;
					alpha_vec.push(resStage3.AlphaGammas[j]);
					miu_vec.push(resStage3.AlphaWs[j]);
					j++;
				}

				const inputStage4: MpcWallet.Model.SignStage4Input = {
					Alphas: alpha_vec,
					Betas: beta_vec,
					Mius: miu_vec,
					Nis: ni_vec,
					SignKeys: resStage1.signKeys
				};

				const resStage4 = await this.signStage4(inputStage4);
				const bcData: MpcWallet.Model.SignStage4BCData = {
					Decom1: resStage1.decom1,
					DeltaI: BNtoHex(resStage4.DeltaI)
				};
				bcData.Decom1.GGammaI = ECtoHex(bcData.Decom1.GGammaI);

				// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
				_MPCOperationalStepsInterface.mpcSpecificActiveStep = 5;
				_MPCOperationalStepsInterface.mpcSpecificActiveStepText = `Validating Signature ${smInput._messageIndex * 6 + 4}/${6 * smInput._messages.length}`;
				await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
				// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
				MPCSignProgressUIActivateStep(4);

				const round4_broadcast = await bs.mpcBroadcast(this.signupData.PartyNum, 'round4', this.signupData.SessionUuid, this.signupData.PartyUuid, bcData);
				if (round4_broadcast instanceof Response) {
					return round4_broadcast;
				}
				const round4_ans_vec: any[] | Response = await bs.pollForBroadcasts(
					this.signupData.PartyNum,
					keypair.KeyParameters.Threshold + 1,
					'round4',
					this.signupData.SessionUuid,
					this.signupData.PartyUuid
				);
				if (round4_ans_vec instanceof Response) {
					return round4_ans_vec;
				}
				// DO WHILE HERE
				let round4_ans_vecComb: any = get(signVerify1List);
				const merged1List: any[] = mergeUniqueVerifyLI(round4_ans_vecComb, round4_ans_vec, this.signupData.PartyNum);
				signVerify1List.set(merged1List);
				// while (Object.keys(round4_ans_vecComb).length < keypair.KeyParameters.Threshold + 1) {
				while (Object.keys(round4_ans_vecComb).length < 1) {
					await sleep(500);
					round4_ans_vecComb = get(signVerify1List);
				}

				const delta_i_vec: BN[] = [];
				const decom1_vec: MpcWallet.Model.SignDecommitPhase1[] = [];
				j = 0;
				for (let i = 1; i < smInput.partyKeyPair.KeyParameters.Threshold + 2; i++) {
					if (i === this.signupData.PartyNum) {
						delta_i_vec.push(resStage4.DeltaI);
						decom1_vec.push(resStage1.decom1);
					} else {
						// const round4_ans_vecCombFindNonIndex = Object.keys(round4_ans_vecComb).filter((key) => key === signupData.PartyNum.toString());
						// const bcData:MpcWallet.Model.SignStage4BCData = round4_ans_vecComb[round4_ans_vecCombFindNonIndex[0]][0];
						const bcData: MpcWallet.Model.SignStage4BCData = round4_ans_vec[j];
						delta_i_vec.push(hexToBN(bcData.DeltaI));
						decom1_vec.push(bcData.Decom1);
						j++;
					}
				}

				const delta_inv_l = SKS.phase3_reconstruct_delta(delta_i_vec);
				const inputStage5: MpcWallet.Model.SignStage5Input = {
					MBGammas: m_b_gamma_rec_vec,
					DeltaInv: delta_inv_l,
					Decoms: decom1_vec,
					Bc1s: bc1_vec,
					Index: this.signupData.PartyNum - 1,
					SignKeys: resStage1.signKeys,
					SSTag: signers_vec.length
				};

				signVerifyList.set({});
				const resStage5 = await this.signStage5(inputStage5);

				const resStage5Send = {
					R: (resStage5.R = ECtoHex(resStage5.R)),
					RDash: ECtoHex(resStage5.RDash)
				};

				// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
				_MPCOperationalStepsInterface.mpcSpecificActiveStep = 6;
				_MPCOperationalStepsInterface.mpcSpecificActiveStepText = `Validating Signature ${smInput._messageIndex * 6 + 5}/${6 * smInput._messages.length}`;
				await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
				// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
				MPCSignProgressUIActivateStep(5);

				const round5_broadcast = await bs.mpcBroadcast(this.signupData.PartyNum, 'round5', this.signupData.SessionUuid, this.signupData.PartyUuid, resStage5Send);
				if (round5_broadcast instanceof Response) {
					return round5_broadcast;
				}
				const round5_ans_vec = await bs.pollForBroadcasts(this.signupData.PartyNum, keypair.KeyParameters.Threshold + 1, 'round5', this.signupData.SessionUuid, this.signupData.PartyUuid);
				if (round5_ans_vec instanceof Response) {
					return round5_ans_vec;
				}

				// DO WHILE HERE
				let round5_ans_vecComb: any = get(signVerifyList);
				const mergedList2: any[] = mergeUniqueVerifyLI(round5_ans_vecComb, round5_ans_vec, this.signupData.PartyNum);
				signVerifyList.set(mergedList2);

				// while (Object.keys(round5_ans_vecComb).length < keypair.KeyParameters.Threshold + 1) {
				while (Object.keys(round5_ans_vecComb).length < 1) {
					await sleep(500);
					round5_ans_vecComb = get(signVerifyList);
				}

				const r_vec: EC[] = [];
				const r_dash_vec: EC[] = [];
				j = 0;
				for (let i = 1; i < smInput.partyKeyPair.KeyParameters.Threshold + 2; i++) {
					if (i === this.signupData.PartyNum) {
						r_vec.push(hexToEC(resStage5.R));
						r_dash_vec.push(resStage5.RDash);
					} else {
						// const round5_ans_vecCombFindNonIndex = Object.keys(round5_ans_vecComb).filter((key) => key === signupData.PartyNum.toString());
						// const r1:any = round5_ans_vecComb[round5_ans_vecCombFindNonIndex[0]][0];
						const r1: any = round5_ans_vec[j];
						r_vec.push(this.baseCurve.keyFromPublic(r1.R, 'hex').getPublic());
						r_dash_vec.push(this.baseCurve.keyFromPublic(r1.RDash, 'hex').getPublic());
						j++;
					}
				}

				const message_bn = uint8ArrayToBigint(smInput.message); //bigintConversion.bufToBigint(smInput.message);
				const inputStage6: MpcWallet.Model.SignStage6Input = {
					RDashs: r_dash_vec,
					R: hexToEC(resStage5.R),
					MA: resStage1.ma.A,
					EK: keypair.PaillierKeys[signers_vec[this.signupData.PartyNum - 1]],
					KI: resStage1.signKeys.k_i,
					Randomness: resStage1.ma.Randomness,
					PartyKeys: keypair.PartyKeys,
					H1H2NTildes: keypair.H1H2NTildes,
					Index: this.signupData.PartyNum - 1,
					S: signers_vec,
					Sigma: resStage4.SigmaI,
					YSum: hexToEC(keypair.YSum),
					SignKey: resStage1.signKeys,
					Message: message_bn
				};

				const resStage6 = await this.signStage6(inputStage6);

				const resStage6Send = {
					R: ECtoHex(resStage6.LocalSig.R),
					m: bigintConversion.bigintToHex(resStage6.LocalSig.m),
					r: BNtoHex(resStage6.LocalSig.r),
					s_i: BNtoHex(resStage6.LocalSig.s_i),
					y: ECtoHex(resStage6.LocalSig.y)
				};

				// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
				_MPCOperationalStepsInterface.mpcSpecificActiveStep = 7;
				_MPCOperationalStepsInterface.mpcSpecificActiveStepText = `Validating Signature ${smInput._messageIndex * 6 + 6}/${6 * smInput._messages.length}`;
				await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
				// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
				MPCSignProgressUIActivateStep(6);

				const round6_broadcast = await bs.mpcBroadcast(this.signupData.PartyNum, 'round6', this.signupData.SessionUuid, this.signupData.PartyUuid, resStage6Send);
				if (round6_broadcast instanceof Response) {
					return round6_broadcast;
				}
				const round6_ans_vec: any = await bs.pollForBroadcasts(this.signupData.PartyNum, keypair.KeyParameters.Threshold + 1, 'round6', this.signupData.SessionUuid, this.signupData.PartyUuid);
				if (round6_ans_vec instanceof Response) {
					return round6_ans_vec;
				}
				const local_sig_vec: MpcWallet.Model.LocalSignature[] = [];

				let round6_ans_vecComb: any = get(signVerify2List);
				const mergedList3: any[] = mergeUniqueVerifyLI(round6_ans_vecComb, round6_ans_vec, this.signupData.PartyNum);
				signVerify2List.set(mergedList3);

				// while (Object.keys(round6_ans_vecComb).length < keypair.KeyParameters.Threshold + 1) {
				while (Object.keys(round6_ans_vecComb).length < 1) {
					await sleep(500);
					round6_ans_vecComb = get(signVerify2List);
				}

				// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
				_MPCOperationalStepsInterface.mpcSpecificActiveStep = 8;
				_MPCOperationalStepsInterface.mpcSpecificActiveStepText = 'Signing Transaction';
				await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
				// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
				MPCSignProgressUIActivateStep(7);

				j = 0;
				for (let i = 1; i < smInput.partyKeyPair.KeyParameters.Threshold + 2; i++) {
					if (i === this.signupData.PartyNum) {
						resStage6.LocalSig.m = new BN(resStage6.LocalSig.m);
						local_sig_vec.push(resStage6.LocalSig);
					} else {
						// const round6_ans_vecCombFindNonIndex = Object.keys(round6_ans_vecComb).filter((key) => key === signupData.PartyNum.toString());
						// const local_sig:MpcWallet.Model.LocalSignature = round6_ans_vecComb[round6_ans_vecCombFindNonIndex[0]][0];
						const local_sig: MpcWallet.Model.LocalSignature = round6_ans_vec[j];

						local_sig.r = hexToBN(local_sig.r);
						local_sig.R = hexToEC(local_sig.R);
						local_sig.s_i = hexToBN(local_sig.s_i);
						local_sig.m = new BN(bigintConversion.hexToBigint(local_sig.m)); //hexToBN(local_sig.m);
						local_sig.y = hexToEC(local_sig.y);
						local_sig_vec.push(local_sig);
					}
				}

				const inputStage7: MpcWallet.Model.SignStage7Input = {
					LocalSignatures: local_sig_vec,
					ysum: hexToEC(keypair.YSum)
				};

				const resStage7 = await this.signStage7(inputStage7);
				resStage7.LocalSig.r = BNtoBigInt(resStage7.LocalSig.r);
				resStage7.LocalSig.s = BNtoBigInt(resStage7.LocalSig.s);
				debugger;
				return resStage7.LocalSig;
			} else {
				if (signupService) {
					return signupService;
				} else {
					return new Response('Server Error');
				}
			}
		} catch (error) {
			throw error;
		}
	};

	signStage1 = async (input: MpcWallet.Model.SignStage1Input) => {
		const pIservice = new PartyIService();
		const l_party_private = {
			u_i: input.PartyKeys.u_i,
			x_i: input.SharedKeys.x_i,
			Dk: input.PartyKeys.dk
		};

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
		};
		return res;
	};

	signStage2 = async (input: MpcWallet.Model.SignStage2Input) => {
		const pIservice = new PartyIService();
		const res_gamma_i: MpcWallet.Model.MessageBSecret[] = [];
		const res_w_i: MpcWallet.Model.MessageBSecret[] = [];

		for (let i = 0; i < input.lTtag - 1; i++) {
			const ind: number = i < input.index ? i : i + 1;
			const messageB_bg = await pIservice.createMessageB(input.gammaI, input.eKs[input.ls[ind]], input.mAs[ind]);
			let secret: MpcWallet.Model.MessageBSecret = {
				MsgB: messageB_bg.MessageB,
				Secret: messageB_bg.Beta
			};
			res_gamma_i.push(secret);

			const messageB_wi = await pIservice.createMessageB(input.wi, input.eKs[input.ls[ind]], input.mAs[ind]);
			let secret2: MpcWallet.Model.MessageBSecret = {
				MsgB: messageB_wi.MessageB,
				Secret: messageB_wi.Beta
			};
			res_w_i.push(secret2);
		}

		let res: MpcWallet.Model.SignStage2Result = {
			GammaIs: res_gamma_i,
			WIs: res_w_i
		};
		return res;
	};

	signStage3 = async (input: MpcWallet.Model.SignStage3Input) => {
		const pIservice = new PartyIService();
		const res_alpha_vec_gamma: bigint[] = [];
		const res_alpha_vec_w: bigint[] = [];

		let res: MpcWallet.Model.VerifyAlphaResult;
		for (let i = 0; i < input.ttag_s - 1; i++) {
			const ind: number = i < input.index_s ? i : i + 1;
			res = await pIservice.verify_proofs_get_alpha(input.m_b_gamma_s[i], input.dk_s, input.k_i_s);
			res_alpha_vec_gamma.push(res.Alpha);
			res = await pIservice.verify_proofs_get_alpha(input.m_b_w_s[i], input.dk_s, input.k_i_s);
			const BProofPKEC = this.baseCurve.keyFromPublic(input.m_b_w_s[i].BProof.PK, 'hex').getPublic();
			if (!input.g_w_i_s[ind].eq(BProofPKEC)) {
				await logServer('MtAwc did not work', 'SigningClient.signStage3');
				throw new Error(`MtAwc did not work i = ${i}, ind = ${ind}`);
			}
			res_alpha_vec_w.push(res.Alpha);
		}
		let r: MpcWallet.Model.SignStage3Result = {
			AlphaGammas: res_alpha_vec_gamma,
			AlphaWs: res_alpha_vec_w
		};

		return r;
	};

	signStage4 = async (input: MpcWallet.Model.SignStage4Input) => {
		const pIservice = new PartyIService();
		const delta_i = pIservice.phase2_delta_i(input.SignKeys, input.Alphas, input.Betas);
		const sigma_i = pIservice.phase2_sigma_i(input.SignKeys, input.Mius, input.Nis);

		const r: MpcWallet.Model.SignStage4Result = {
			DeltaI: delta_i,
			SigmaI: sigma_i
		};
		return r;
	};

	signStage5 = async (input: MpcWallet.Model.SignStage5Input) => {
		const b_proof_vec = Array.from({ length: input.SSTag - 1 }, (_, j) => input.MBGammas[j].BProof);
		const check_Rvec_i = await SKS.phase4(input.DeltaInv, b_proof_vec, input.Decoms, input.Bc1s, input.Index);
		if (!check_Rvec_i.AllCorrect || check_Rvec_i.R === null) {
			await logServer('Failed to validate SignKeysService.Phase4', 'SigningClient.signStage5');
			throw new Error('Failed to validate SignKeysService.Phase4.');
		}

		const REC: EC = check_Rvec_i.R;
		const Rdash_vec_i = REC.mul(new BN(input.SignKeys.k_i));

		const r: MpcWallet.Model.SignStage5Result = {
			R: check_Rvec_i.R,
			RDash: Rdash_vec_i
		};
		return r;
	};

	signStage6 = async (input: MpcWallet.Model.SignStage6Input) => {
		const proof_vec: MpcWallet.Model.PDLwSlackProof[] = [];
		for (let j = 0; j < input.S.length - 1; j++) {
			const ind = j < input.Index ? j : j + 1;
			const proof = await LSS.phase5_proof_pdl(input.RDashs[input.Index], input.R, input.MA.C, input.EK, input.KI, input.Randomness, input.PartyKeys, input.H1H2NTildes[input.S[ind]]);
			proof_vec.push(proof);
		}

		const phase5_verify_zk = await LSS.phase5_verify_pdl(proof_vec, input.RDashs[input.Index], input.R, input.MA.C, input.EK, input.H1H2NTildes, input.S, input.Index);
		if (!phase5_verify_zk.AllCorrect) {
			await logServer('Failed phase5_verify_pdl', 'SigningClient.signStage6');
			throw new Error('Failed phase5_verify_pdl');
		}

		const phase5_check: boolean = LSS.phase5_check_R_dash_sum(input.RDashs);
		if (!phase5_check) {
			await logServer('phase5 R_dash_sum check failed', 'SigningClient.signStage6');
			throw new Error('phase5 R_dash_sum check failed');
		}
		const lsig = LSS.phase7_local_sig(input.SignKey.k_i, input.Message, input.R, input.Sigma, input.YSum);
		const r: MpcWallet.Model.SignStage6Result = {
			LocalSig: lsig
		};
		return r; // TEST OK !!!
	};

	signStage7 = async (input: MpcWallet.Model.SignStage7Input) => {
		const s_vec = input.LocalSignatures.slice(1).map((x) => x.s_i);
		const res_sig = LSS.output_signature(input.LocalSignatures[0], s_vec);
		if (!res_sig) {
			await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Problem With Signature', message: 'Please try signing again' });
			await logServer('error in combining sigs', 'SigningClient.signStage7');
			throw new Error('error in combining sigs');
		}

		for (let locSig of input.LocalSignatures) {
			this.checkSig(res_sig.r, res_sig.s, locSig.m, input.ysum);
		}

		const r: MpcWallet.Model.SignStage7Result = {
			LocalSig: res_sig
		};

		return r;
	};

	checkSig = async (r: BN, s: BN, msg: BN, pk: EC) => {
		//this.baseCurve
		const rx = r;
		const s_inv = s.invm(this.baseCurve.curve.n);
		const e = msg.mod(this.baseCurve.curve.n);
		const u1 = this.baseCurve.g.mul(e).mul(s_inv);
		const u2 = pk.mul(rx).mul(s_inv);

		const rBigint = BNtoBigInt(r);
		const rx_bytes = new Uint8Array(bigintConversion.bigintToBuf(rBigint));
		const u1u2X = u1.add(u2).x;
		const u1u2XBigint = BNtoBigInt(u1u2X);
		const u1_plus_u2_bytes = new Uint8Array(bigintConversion.bigintToBuf(u1u2XBigint));

		for (let i = 0; i < rx_bytes.length; i++) {
			if (rx_bytes[i] !== u1_plus_u2_bytes[i]) {
				await logServer(`VerifySignature failure. rx_bytes: ${rx_bytes}, u1_plus_u2_bytes: ${u1_plus_u2_bytes}`, 'SigningClient.checkSig');
				throw new Error(`VerifySignature failure. rx_bytes: ${rx_bytes}, u1_plus_u2_bytes: ${u1_plus_u2_bytes}`);
			}
		}
		if (s.cmp(this.baseCurve.curve.n.sub(s)) >= 0) {
			await logServer(`VerifySignature failure. S: ${s.toString(16)}`, 'SigningClient.checkSig');
			throw new Error(`VerifySignature failure. S: ${s.toString(16)}`);
		}
		// TEST OK !!!
	};
}

// function mergeUniqueItems(target, itemsToAdd) {
//     if (!target.includes(itemsToAdd)) {
// 		target.push(itemsToAdd);
// 	}
// 	return target;
// }

function mergeUniqueVerifyLI(target: any, itemsToAdd: any[], partyNum) {
	const list: any = target;
	if (!list[partyNum]) {
		list[partyNum] = itemsToAdd;
	}
	return list;
}
