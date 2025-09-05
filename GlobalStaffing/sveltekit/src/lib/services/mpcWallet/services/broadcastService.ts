import fetch from '$lib/services/utilities/fetch';
import { isProduction, sleep } from '$lib/services/utilities/general';
import * as bigintConversion from 'bigint-conversion';
import { get } from 'svelte/store';
import { signShouldCancel } from './signingClient';

export class BroadcastService {
	pollForBroadcasts = async <T>(partyNum: number, n: number, round: string, senderUuid: string, partyUuid: string) => {
		const res: Array<T> = [];
		for (let i = 1; i <= n; i++) {
			if (i === partyNum) continue;
			let val: MpcWallet.Dealer.mpcPollForBroadcastsResult = { value: null };

			while (!val || val?.value === null) {
				if (round === 'round0') {
					if (get(signShouldCancel)) {
						return new Response('SignMessage operation timed out', { status: 408 });
					}
				}
				const response: Response = await fetch.POSTJSONSILENT('mpcPollForBroadcasts', { PartyUuid: partyUuid, Party: i, SessionUuid: senderUuid, Round: round });
				if (response.ok) {
					val = await response.json();
					if (val?.value === null) {
						await sleep(3000);
					}
				} else {
					return response;
				}
			}

			if (val.value) {
				const valParsed = JSON.parse(val.value);
				if (!isProduction) {
					console.log('mpcPollForBroadcasts', valParsed);
				}
				res.push(valParsed);
			}
		}
		return res;
	};

	pollForBroadcastsRound1 = async (partyNum: number, n: number, round: string, senderUuid: string, partyUuid: string, speciality: undefined | 'keygen-round1') => {
		let res: any = speciality === 'keygen-round1' ? {} : [];
		for (let i = 1; i <= n; i++) {
			if (i === partyNum) continue;
			let val: MpcWallet.Dealer.mpcPollForBroadcastsResult = { value: null };

			while (!val || val?.value === null) {
				const response = await fetch.POSTJSONSILENT('mpcPollForBroadcasts', { PartyUuid: partyUuid, Party: i, SessionUuid: senderUuid, Round: round });
				val = await response.json();
				if (val?.value === null) {
					await sleep(3000);
				}
			}
			if (val?.value) {
				const valParsed = JSON.parse(val.value); //: MpcWallet.Model.KeyGenBroadcastMessage1
				if (!isProduction) {
					console.log('pollForBroadcastsRound1', valParsed);
				}
				// res.push(valParsed);
				valParsed.com = bigintConversion.hexToBigint(valParsed.com);
				valParsed.composite_dlog_proof.x = bigintConversion.hexToBigint(valParsed.composite_dlog_proof.x);
				valParsed.composite_dlog_proof.y = bigintConversion.hexToBigint(valParsed.composite_dlog_proof.y);
				valParsed.correct_key_proof.sigma_vec = valParsed.correct_key_proof.sigma_vec.map((x) => bigintConversion.hexToBigint(x));

				if (speciality === 'keygen-round1') {
					if (!res[i]) res[i] = [];
					res[i].push({ [partyNum]: valParsed });
				} else {
					res.push(valParsed);
				}
			}
		}
		return res;
	};

	pollForBroadcastsRound2 = async (partyNum: number, n: number, round: string, senderUuid: string, partyUuid: string, speciality: undefined | 'keygen-round2') => {
		let res: any = speciality === 'keygen-round2' ? {} : [];
		for (let i = 1; i <= n; i++) {
			if (i === partyNum) continue;
			let val: MpcWallet.Dealer.mpcPollForBroadcastsResult = { value: null };

			while (!val || val?.value === null) {
				const response = await fetch.POSTJSONSILENT('mpcPollForBroadcasts', { PartyUuid: partyUuid, Party: i, SessionUuid: senderUuid, Round: round });
				val = await response.json();
				if (val?.value === null) {
					await sleep(3000);
				}
			}

			if (val?.value) {
				const valParsed = JSON.parse(val.value);
				if (!isProduction) {
					console.log('pollForBroadcastsRound2', valParsed);
				}
				valParsed.blind_factor = bigintConversion.hexToBigint(valParsed.blind_factor);

				if (speciality === 'keygen-round2') {
					if (!res[i]) res[i] = [];
					res[i].push({ [partyNum]: valParsed });
				} else {
					res.push(valParsed);
				}
			}
		}
		return res;
	};

	pollForBroadcastsRound4 = async (partyNum: number, n: number, round: string, senderUuid: string, partyUuid: string) => {
		let res: MpcWallet.Model.VerifiableSS[] = [];
		for (let i = 1; i <= n; i++) {
			if (i === partyNum) continue;
			let val: MpcWallet.Dealer.mpcPollForBroadcastsResult = { value: null };

			let returned = false;
			while (!returned) {
				await sleep(300);
				const response = await fetch.POSTJSONSILENT('mpcPollForBroadcasts', { PartyUuid: partyUuid, Party: i, SessionUuid: senderUuid, Round: round });
				val = await response.json();
				if (!val || val.value === null || Object.keys(val).length === 0) {
					await sleep(3000);
				} else {
					returned = true;
				}
			}

			if (val.value) {
				const valParsed = JSON.parse(val.value);
				if (!isProduction) {
					console.log('pollForBroadcastsRound4', valParsed);
				}
				res.push(valParsed);
			}
		}
		// console.log("mpcPollForBroadcasts-response", res)
		return res;
	};

	keyGenPollForBroadcastsRound5 = async (partyNum: number, n: number, round: string, senderUuid: string, partyUuid: string) => {
		let res: any = [];
		for (let i = 1; i <= n; i++) {
			if (i === partyNum) continue;
			let val: MpcWallet.Dealer.mpcPollForBroadcastsResult = { value: null };

			while (!val || val.value === null) {
				await sleep(300);
				const response = await fetch.POSTJSONSILENT('mpcPollForBroadcasts', { PartyUuid: partyUuid, Party: i, SessionUuid: senderUuid, Round: round });
				val = await response.json();
				if (!val || val.value === null || Object.keys(val).length === 0) {
					await sleep(3000);
				}
			}

			if (val.value) {
				const valParsed = JSON.parse(val.value);
				if (!isProduction) {
					console.log('keyGenPollForBroadcastsRound5', valParsed);
				}
				res.push(valParsed);
				// if (!res[i]) res[i] = [];
				// res[i].push({[n]: JSON.parse(val.Value)});
			}
		}
		// console.log("mpcPollForBroadcasts-response", res)
		return res;
	};

	mpcBroadcast = async (partyNum: number, round: string, senderUuid: string, partyUuid: string, data: any) => {
		debugger;
		let dataSend: any = undefined;
		if (data?.bc_com1_l) {
			dataSend = data.bc_com1_l;
		} else if (data?.decom1_l) {
			dataSend = data.decom1_l;
			if (dataSend?.y_i?._ECPoint) {
				delete dataSend.y_i._ECPoint;
			}
		} else {
			dataSend = data;

			if (dataSend?.Commitments) {
				let cList: string[] = [];
				for (let commit of dataSend.Commitments) {
					const ecEncode = commit.encodeCompressed();
					const ecCustomSerialized = bigintConversion.bufToHex(ecEncode);

					cList.push(ecCustomSerialized);
				}
				dataSend.Commitments = cList;
			}
		}

		const response: Response = await fetch.POSTJSONSILENT('mpcBroadcast', {
			PartyUuid: partyUuid,
			PartyFrom: partyNum,
			SessionUuid: senderUuid,
			Round: round,
			Data: JSON.stringify(dataSend, replacer)
		});
		let r: boolean | Response = false;
		if (response.ok) {
			r = true;
		} else {
			r = response;
		}
		return r;
	};

	mpcSendP2P = async (PartyFrom: number, PartyTo: number, Round: string, Data: any, PartyUuid: string, SessionUuid: string) => {
		const DataString = JSON.stringify(Data, replacer);
		const response: Response = await fetch.POSTJSONSILENT('mpcSendP2P', { PartyFrom: PartyFrom, PartyTo: PartyTo, Round: Round, Data: DataString, PartyUuid: PartyUuid, SessionUuid: SessionUuid });
		let r: boolean | Response = false;
		if (response.ok) {
			r = true;
		} else {
			r = response;
		}
		return r;
	};

	pollForP2P = async (PartyFrom: number, PartyTo: number, Round, PartyUuid, SessionUuid, speciality: undefined | 'keygen-cypher') => {
		let res: any = speciality === 'keygen-cypher' ? {} : [];

		for (let i = 1; i <= PartyTo; i++) {
			if (i === PartyFrom) continue;

			let val = { value: null };

			while (true) {
				try {
					const response = await fetch.POSTJSONSILENT('mpcPollForP2P', { PartyFrom: i, PartyTo: PartyFrom, Round, PartyUuid, SessionUuid });
					val = await response.json();

					if (!val || val?.value === null) {
						await sleep(3000);
					} else {
						if (speciality === 'keygen-cypher') {
							if (!res[i]) res[i] = [];
							res[i].push({ [PartyFrom]: JSON.parse(val.value) });
						} else {
							res = JSON.parse(val.value);
							if (!isProduction) {
								console.log('pollForP2P', res);
							}
						}
						break;
					}
				} catch (error) {
					console.error(`Error fetching data for PartyTo ${i}:`, error);
					await sleep(3000);
				}
			}
		}

		// console.log("mpcPollForP2P-response", res);
		return res;
	};
}

function replacer(key, value) {
	if (typeof value === 'bigint') {
		return bigintConversion.bigintToHex(value);
	} else {
		return value;
	}
}

// function replacer(key: string, value: any): any {
//     if (typeof value === 'bigint') {
//         return bigintConversion.bigintToHex(value);
//     } else if (typeof value.constructor.BN !== "undefined") {
//         return BNtoHex(value);
//     } else if (Array.isArray(value)) {
//         return value.map(item => replacer(key, item));
// 	} else if (value !== null && typeof value === 'object') {
// 		return Object.fromEntries(Object.entries(value).map(([k, v]) => [k, replacer(k, v)]));
//     } else if (isECPoint(value)) {
//         return ECtoHex(value);
//     } else {
//         return value;
//     }
// }

function isECPoint(value: any): boolean {
	return value?.constructor?.name === 'ECPoint';
}
