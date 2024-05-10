import fetch from '$lib/services/utilities/fetch';
import { sleep } from '$lib/services/utilities/general';
import * as bigintConversion from 'bigint-conversion';
import { ec as EC } from 'elliptic';




export class BroadcastService {
	pollForBroadcastsRound1 = async (partyNum: number, n: number, round: string, senderUuid: string, partyUuid: string) => {
		const res: MpcWallet.Model.KeyGenBroadcastMessage1[] = [];
		for (let i = 1; i <= n; i++) {
			if (i === partyNum) continue;
			let val: MpcWallet.Dealer.mpcPollForBroadcastsResult = { Value: null };

			while (val?.Value === null) {
				const response = await fetch.POSTJSON('mpcPollForBroadcasts', { PartyUuid: partyUuid, Party: i, SessionUuid: senderUuid, Round: round });
				val = await response.json();
				if (val?.Value === null) {
					await sleep(3000);
				}
			}

			if (val?.Value) {
				const valParsed: MpcWallet.Model.KeyGenBroadcastMessage1 = JSON.parse(val.Value) as MpcWallet.Model.KeyGenBroadcastMessage1;
				valParsed.com = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.com));
				valParsed.composite_dlog_proof.x = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.composite_dlog_proof.x));
				valParsed.composite_dlog_proof.y = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.composite_dlog_proof.y));
				valParsed.correct_key_proof.sigma_vec = valParsed.correct_key_proof.sigma_vec.map((x) => bigintConversion.hexToBigint(bigintConversion.bigintToHex(x)));
				valParsed.dlog_statement.g = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.dlog_statement.g));
				valParsed.dlog_statement.n = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.dlog_statement.n));
				valParsed.dlog_statement.ni = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.dlog_statement.ni));
				res.push(valParsed);
			}
		}
		return res;
	};

	pollForBroadcastsRound2 = async (partyNum: number, n: number, round: string, senderUuid: string, partyUuid: string) => {
		const res: MpcWallet.Model.KeyGenDecommitMessage1[] = [];
		for (let i = 1; i <= n; i++) {
			if (i === partyNum) continue;
			let val: MpcWallet.Dealer.mpcPollForBroadcastsResult = { Value: null };

			while (val?.Value === null) {
				const response = await fetch.POSTJSON('mpcPollForBroadcasts', { PartyUuid: partyUuid, Party: i, SessionUuid: senderUuid, Round: round });
				val = await response.json();
				if (val?.Value === null) {
					await sleep(3000);
				}
			}

			if (val?.Value) {
				// const ec = new EC('secp256k1');
				const valParsed: MpcWallet.Model.KeyGenDecommitMessage1 = JSON.parse(val.Value) as MpcWallet.Model.KeyGenDecommitMessage1;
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
			let val: MpcWallet.Dealer.mpcPollForBroadcastsResult = { Value: null };

			while (val.Value === null) {
				await sleep(300);
				const response = await fetch.POSTJSON('mpcPollForBroadcasts', { PartyUuid: partyUuid, Party: i, SessionUuid: senderUuid, Round: round });
				val = await response.json();
				if (val.Value === null) {
					await sleep(3000);
				}
			}

			if (val.Value) {
				res.push(JSON.parse(val.Value));
			}
		}
		// console.log("mpcPollForBroadcasts-response", res)
		return res;
	};

	pollForBroadcastsRound5 = async (partyNum: number, n: number, round: string, senderUuid: string, partyUuid: string) => {
		let res: any[] = [];
		for (let i = 1; i <= n; i++) {
			if (i === partyNum) continue;
			let val: MpcWallet.Dealer.mpcPollForBroadcastsResult = { Value: null };

			while (val.Value === null) {
				await sleep(300);
				const response = await fetch.POSTJSON('mpcPollForBroadcasts', { PartyUuid: partyUuid, Party: i, SessionUuid: senderUuid, Round: round });
				val = await response.json();
				if (val.Value === null) {
					await sleep(3000);
				}
			}

			if (val.Value) {
				res.push(JSON.parse(val.Value));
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
			// else if (dataSend?.ChallengeResponse) {
			// 	debugger
			// 	const ChallengeResponseHex = dataSend.ChallengeResponse.toString(16);
			// 	const PKComp = dataSend.PK.encodeCompressed();
			// 	const PKHex = bigintConversion.bufToHex(PKComp);
			// 	const PKtRandCommitmentComp = dataSend.PKtRandCommitment.encodeCompressed();
			// 	const PKtRandCommitmentHex = bigintConversion.bufToHex(PKtRandCommitmentComp);

			// 	dataSend = {
			// 		ChallengeResponse: ChallengeResponseHex,
			// 		PK: PKHex,
			// 		PKtRandCommitment: PKtRandCommitmentHex
			// 	}
			// }
		}

		// console.log("mpcBroadcast-payload", { PartyUuid: partyUuid, PartyFrom: partyNum, SessionUuid: senderUuid, Round: round, Data: dataSend })

		const response = await fetch.POSTJSON('mpcBroadcast', { PartyUuid: partyUuid, PartyFrom: partyNum, SessionUuid: senderUuid, Round: round, Data: JSON.stringify(dataSend, replacer) });
		let r = false;
		if (response.ok) {
			// r = await response.text();
			// debugger;
			r = true;
		}
		return r;
	};

	mpcSendP2P = async (PartyFrom: number, PartyTo: number, Round: string, Data: string, PartyUuid: string) => {
		const response = await fetch.POSTJSON('mpcSendP2P', { PartyFrom: PartyFrom, PartyTo: PartyTo, Round: Round, Data: Data, PartyUuid: PartyUuid });
		let r =false;
		if (response.ok) {
			r = true
		}
		return r;
	};

	pollForP2P = async (PartyFrom, PartyTo, Round, PartyUuid) => {
		let res:any[] = [];
	
		for (let i = 1; i <= PartyTo; i++) {
			if (i === PartyFrom) continue;
	
			let val = { Value: null };
	
			while (val?.Value === null) {
				try {
					const response = await fetch.POSTJSON('mpcPollForP2P', { PartyFrom, PartyTo: i, Round, PartyUuid });
					val = await response.json();
	
					if (val?.Value === null) {
						await sleep(3000);
					} else {
						res.push(JSON.parse(val.Value));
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
