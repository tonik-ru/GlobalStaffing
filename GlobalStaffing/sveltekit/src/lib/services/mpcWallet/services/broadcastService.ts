import fetch from '$lib/services/utilities/fetch';
import { sleep } from '$lib/services/utilities/general';
import * as bigintConversion from 'bigint-conversion';
import { ec as EC } from 'elliptic';


type mpcBroadcastData = {
	bc_com1_l?: MpcWallet.Model.KeyGenBroadcastMessage1;
	decom1_l?: MpcWallet.Model.KeyGenDecommitMessage1;
};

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
				valParsed.y_i.x = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.y_i.x));
				valParsed.y_i.y = bigintConversion.hexToBigint(bigintConversion.bigintToHex(valParsed.y_i.y));
				res.push(valParsed);
			}
		}
		return res;
	};

	mpcBroadcast = async (partyNum: number, round: string, senderUuid: string, partyUuid: string, data: mpcBroadcastData) => {
		const dataSend = data.bc_com1_l ?? data.decom1_l;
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

	pollForP2P = async (PartyFrom: number, PartyTo: number, Round: string, PartyUuid: string) => {
		const response = await fetch.POSTJSON('mpcPollForP2P', { PartyFrom: PartyFrom, PartyTo: PartyTo, Round: Round, PartyUuid: PartyUuid });
		let ret : ArrayBuffer = new ArrayBuffer(0);
		if (response.ok) {
			let r = await response.json();
			if (r?.Value) {
				const json = JSON.parse(r.Value);
				if (json.Ciphertext) {
					const values:any[] = Object.values(json.Ciphertext);
					const byteArray = new Uint8Array(values);
					
					ret = byteArray
				}
			}
		}
		return ret;
	};
}

function replacer(key, value) {
	if (typeof value === 'bigint') {
		// return value.toString();
		return bigintConversion.bigintToHex(value);
	} else {
		return value;
	}
}
