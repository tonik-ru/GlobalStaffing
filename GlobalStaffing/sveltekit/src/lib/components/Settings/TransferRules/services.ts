import { writable, get } from 'svelte/store';
import fetch from '$lib/services/utilities/fetch';
import { storeUpdate } from '$lib/services/utilities/stores';
import { accountsIncludingSub } from '$lib/services/utilities/stores';
import { recipientsGet } from '$lib/components/Invoices/services';
import { profilesGet } from '$lib/components/AddressBook/services';
import { eStatus } from '$lib/services/misc/types';

export enum eTransferRulesMode {
	None = 0,
	MaintainBalance = 1,
	KeepZeroBalance = 2,
	KeepBalance = 3,
	DistributeByPercentage = 4
}

class UI {
	addRule = false;
	mode = eTransferRulesMode.None as eTransferRulesMode;
	modes = [
		{ text: 'Maintain a Minimum Balance', value: eTransferRulesMode.MaintainBalance, description: 'Maintain a target balance for a designated account by moving money to and from another account.' },
		{ text: 'Keep a Zero Balance', value: eTransferRulesMode.KeepZeroBalance, description: 'Move all incoming funds from one account to another automatically to maintain a zero balance.' },
		{ text: 'Distribute a Balance', value: eTransferRulesMode.KeepBalance, description: 'Distribute the funds of one account into another or multiple accounts by percentage.' }
	];
	sourceID = -1;
	sourceGroupID = -1;
	destinationID = -1;
	destinationGroupID = -1;
	targetBalance = 0;
	transferAmountFiat = 0;
	invoiceNote = '';
}

class TransferRulesMethods {
	ui = new UI();

	dictionary = {} as {
		accountsDict: any;
		accountsByGroupIDDict: any;
		profilesDict: any;
	};

	rules = [] as tGetTransferRulesResponse[];
}

export const TransferRulesInterface = writable(new TransferRulesMethods());

export class TransferRules {
	newTransferRule = async () => {
		storeUpdate(TransferRulesInterface, { 'ui.addRule': true }, { replace: false });
	};

	createAppsDictionary = async () => {
		const _accounts = get(accountsIncludingSub);
		const accountsDict = Object.assign(
			{},
			..._accounts.map((a) => {
				return { [a.appID]: a };
			})
		);
		const accountsByGroupIDDict = Object.assign(
			{},
			..._accounts.map((a) => {
				return { [a.GroupID]: a };
			})
		);

		const _profiles = await profilesGet();
		const profilesDict = Object.assign(
			{},
			..._profiles.map((a) => {
				return { [a.id]: a };
			})
		);
		const dictionary = { accountsDict, accountsByGroupIDDict, profilesDict };
		console.log(dictionary);
		storeUpdate(TransferRulesInterface, { dictionary: dictionary }, { replace: false });
		return dictionary;
	};

	getTransferRules = async (purgeCache = false) => {
		const response = await fetch.POSTJSON('getTransferRule', {}, { cache: true, cacheMaxAgeSeconds: 60, forceNewCache: purgeCache });
		let res = [] as tGetTransferRulesResponse[];

		if (response.ok) {
			res = await response.json();
			await storeUpdate(TransferRulesInterface, { rules: res }, { replace: false });
		}
		return res;
	};

	saveTransferRule = async () => {
		const _ui = get(TransferRulesInterface).ui;

		const rule = {
			id: 0,
			typeID: _ui.mode,
			minBalanceFiat: _ui.targetBalance,
			transferAmountFiat: _ui.targetBalance,
			appGroupID: _ui.sourceGroupID,
			fundAppGroupID: _ui.destinationGroupID,
			status: eStatus.NewAdded
		};
		const response = await fetch.POSTJSON('saveTransferRule', { rule });
	};

	clearAddRuleScreen = async () => {
		await storeUpdate(TransferRulesInterface, { ui: new UI() }, { replace: false });
	};
}
