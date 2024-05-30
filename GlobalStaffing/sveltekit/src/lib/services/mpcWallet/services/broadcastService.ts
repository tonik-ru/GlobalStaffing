import fetch from '$lib/services/utilities/fetch';
import { sleep } from '$lib/services/utilities/general';
import * as bigintConversion from 'bigint-conversion';
import { ec as EC } from 'elliptic';
import BN from 'bn.js';
import { BNtoBigInt, BNtoHex } from '$lib/services/utilities/converter';
import { ECtoHex } from './misc';



export class BroadcastService {

	pollForBroadcasts = async <T>(partyNum: number, n: number, round: string, senderUuid: string, partyUuid: string) => {
		const res: Array<T> = [];
		for (let i = 1; i <= n; i++) {
			if (i === partyNum) continue;
			let val: MpcWallet.Dealer.mpcPollForBroadcastsResult = { value: null };

			while (val?.value === null) {
				const response = await fetch.POSTJSONSILENT('mpcPollForBroadcasts', { PartyUuid: partyUuid, Party: i, SessionUuid: senderUuid, Round: round });
				val = await response.json();
				if (val?.value === null) {
					await sleep(3000);
				}
				
			}

			if (val.value) {
				res.push(JSON.parse(val.value));
			}
		}
		return res;
	}

	pollForBroadcastsRound1 = async (partyNum: number, n: number, round: string, senderUuid: string, partyUuid: string) => {
		const res: MpcWallet.Model.KeyGenBroadcastMessage1[] = [];
		for (let i = 1; i <= n; i++) {
			if (i === partyNum) continue;
			let val: MpcWallet.Dealer.mpcPollForBroadcastsResult = { value: null };

			while (val?.value === null) {
				const response = await fetch.POSTJSONSILENT('mpcPollForBroadcasts', { PartyUuid: partyUuid, Party: i, SessionUuid: senderUuid, Round: round });
				val = await response.json();
				if (val?.value === null) {
					await sleep(3000);
				}
			}

			if (val?.value) {
				const valParsed: MpcWallet.Model.KeyGenBroadcastMessage1 = JSON.parse(val.value) as MpcWallet.Model.KeyGenBroadcastMessage1;
				valParsed.com = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.com));
				valParsed.composite_dlog_proof.x = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.composite_dlog_proof.x));
				valParsed.composite_dlog_proof.y = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.composite_dlog_proof.y));
				valParsed.correct_key_proof.sigma_vec = valParsed.correct_key_proof.sigma_vec.map((x) => bigintConversion.hexToBigint(bigintConversion.bigintToHex(x)));
				valParsed.dlog_statement.g = valParsed.dlog_statement.g;
				valParsed.dlog_statement.N = valParsed.dlog_statement.N;
				valParsed.dlog_statement.ni = valParsed.dlog_statement.ni;
				res.push(valParsed);
			}
		}
		return res;
	};

	pollForBroadcastsRound2 = async (partyNum: number, n: number, round: string, senderUuid: string, partyUuid: string) => {
		const res: MpcWallet.Model.KeyGenDecommitMessage1[] = [];
		for (let i = 1; i <= n; i++) {
			if (i === partyNum) continue;
			let val: MpcWallet.Dealer.mpcPollForBroadcastsResult = { value: null };

			while (val?.value === null) {
				const response = await fetch.POSTJSONSILENT('mpcPollForBroadcasts', { PartyUuid: partyUuid, Party: i, SessionUuid: senderUuid, Round: round });
				val = await response.json();
				if (val?.value === null) {
					await sleep(3000);
				}
			}

			if (val?.value) {
				// const ec = new EC('secp256k1');
				const valParsed: MpcWallet.Model.KeyGenDecommitMessage1 = JSON.parse(val.value) as MpcWallet.Model.KeyGenDecommitMessage1;
				valParsed.blind_factor = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.blind_factor));

				// const decomPoint = ec.keyFromPublic({ x: valParsed.y_i.x.toString(16), y: valParsed.y_i.y.toString(16) }, 'hex').getPublic();
				// valParsed.y_i._ECPoint = decomPoint;
				// valParsed.y_i.x = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.y_i.x));
				// valParsed.y_i.y = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.y_i.y));
				res.push(valParsed);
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
				if (val.value === null || Object.keys(val).length === 0) {
					await sleep(3000);
				} else {
					returned = true;
				}
			}

			if (val.value) {
				res.push(JSON.parse(val.value));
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

			while (val.value === null) {
				await sleep(300);
				const response = await fetch.POSTJSONSILENT('mpcPollForBroadcasts', { PartyUuid: partyUuid, Party: i, SessionUuid: senderUuid, Round: round });
				val = await response.json();
				if (val.value === null || Object.keys(val).length === 0) {
					await sleep(3000);
				}
			}

			if (val.value) {
				res.push(JSON.parse(val.value));
				// if (!res[i]) res[i] = [];
				// res[i].push({[n]: JSON.parse(val.Value)});
			}
		}
		// console.log("mpcPollForBroadcasts-response", res)
		return res;

	}

	mpcBroadcast = async (partyNum: number, round: string, senderUuid: string, partyUuid: string, data: any ) => {
		
		let dataSend:any = undefined
		if (data?.bc_com1_l) {
			dataSend = data.bc_com1_l;
		} else if (data?.decom1_l) {
			dataSend = data.decom1_l;
			if (dataSend?.y_i?._ECPoint) {
				delete dataSend.y_i._ECPoint 
			}
		} else {
			dataSend = data;

			if (dataSend?.Commitments) {
				let cList:string[] = [];
				for (let commit of dataSend.Commitments) {
					const ecEncode = commit.encodeCompressed();
					const ecCustomSerialized = bigintConversion.bufToHex(ecEncode);
			
					cList.push(ecCustomSerialized);
				}
				dataSend.Commitments = cList
			} 
		}

		const response = await fetch.POSTJSONSILENT('mpcBroadcast', { PartyUuid: partyUuid, PartyFrom: partyNum, SessionUuid: senderUuid, Round: round, Data: JSON.stringify(dataSend, replacer) });
		let r = false;
		if (response.ok) {
			r = true;
		}
		return r;
	};

	mpcSendP2P = async (PartyFrom: number, PartyTo: number, Round: string, Data: any, PartyUuid: string, SessionUuid: string) => {
		const DataString = JSON.stringify(Data, replacer);
		const response = await fetch.POSTJSONSILENT('mpcSendP2P', { PartyFrom: PartyFrom, PartyTo: PartyTo, Round: Round, Data: DataString, PartyUuid: PartyUuid, SessionUuid:SessionUuid});
		let r =false;
		if (response.ok) {
			r = true
		}
		return r;
	};

	pollForP2P = async (PartyFrom:number, PartyTo:number, Round, PartyUuid, SessionUuid, speciality:undefined|"keygen-cypher") => {
		let res:any = speciality === "keygen-cypher" ? {} : [];
	
		for (let i = 1; i <= PartyTo; i++) {
			if (i === PartyFrom) continue;
	
			let val = { value: null };
			
			while (true) {
				try {
					const response = await fetch.POSTJSONSILENT('mpcPollForP2P', { PartyFrom, PartyTo: i, Round, PartyUuid, SessionUuid });
					val = await response.json();
	
					if (val?.value === null) {
						await sleep(3000);
					} else {
						if(speciality === "keygen-cypher") {
							
							if (!res[i]) res[i] = [];
							res[i].push({[PartyFrom]: JSON.parse(val.value)});
							
						} else {
							res = JSON.parse(val.value);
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