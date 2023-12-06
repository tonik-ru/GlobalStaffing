import { writable, get } from 'svelte/store';
import fetch from '$lib/services/utilities/fetch';
import { storeUpdate } from '$lib/services/utilities/stores';
import { accountsIncludingSub } from '$lib/services/utilities/stores';
import { recipientsGet } from '$lib/components/AddressBook/services';
import { profilesGet } from '$lib/components/AddressBook/services';
import { eStatus } from '$lib/services/misc/types';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { round } from '$lib/services/utilities/format';

const recurringModals = new RecurringModals();

export enum eTransferRulesMode {
	None = 0,
	MaintainBalance = 1,
	KeepZeroBalance = 2,
	DistributeByPercentage = 4
}

class UI {
	authentication = {} as iUserAuthenticationResult;
	addRule = false;
	viewRule = false;
	openAuth = false;
	loading: boolean = false;
	mode = eTransferRulesMode.None as eTransferRulesMode;
	modes = [
		{ text: 'Maintain a Minimum Balance', value: eTransferRulesMode.MaintainBalance, description: 'Maintain a target balance for a designated account by moving money to and from another account.' },
		{ text: 'Keep a Zero Balance', value: eTransferRulesMode.KeepZeroBalance, description: 'Move all incoming funds from one account to another automatically to maintain a zero balance.' },
		{ text: 'Distribute a Balance', value: eTransferRulesMode.DistributeByPercentage, description: 'Distribute the funds of one account into another or multiple accounts by percentage.' }
	];
	sourceID = -1;
	sourceGroupID = -1;
	destinationID = -1;
	destinationGroupID = -1;
	minBalanceFiat = 0;
	maxBalanceFiat = 0;
	transferAmountFiat = 0;
	invoiceLine = '';
	Distributions = [] as { appGroupID?: number; profileID?: number; percentage: number; _destinationType?: number }[];
	_distributionsCount = 0;
	_totalPercentage = 0;
}

class TransferRulesMethods {
	ui = new UI();

	dictionary = {} as {
		accountsDict: any;
		accountsByGroupIDDict: Record<number, iAccountView3>;
		profilesDict: Record<number, iAddress & { mergedName: string }>;
		profiles: iAddress[];
	};

	rules = [] as tGetTransferRulesResponse[];

	viewRule = {} as tGetTransferRulesResponse;
}

export const TransferRulesInterface = writable(new TransferRulesMethods());

export class TransferRules {
	newTransferRule = async (account?: iAccountView3) => {
		let _TransferRulesInterface = get(TransferRulesInterface);
		let _ui = _TransferRulesInterface.ui;
		_TransferRulesInterface.ui.addRule = true;
		storeUpdate(TransferRulesInterface, _TransferRulesInterface, { replace: false });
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

		const _recipients = await recipientsGet({ cache: true, cacheMaxAgeSeconds: 120 });
		const _recipientsProfiles = _recipients?.recipients?.flatMap((r) => {
			return r.profiles.map((profile) => ({ ...profile, recipientName: r.name, mergedName: r.name !== profile.name ? ` ${r.name} - ${profile.name}` : r.name }));
		}) as iAddress[] & Partial<tAddresses>;
		console.log(_recipientsProfiles);
		const profilesDict = Object.assign(
			{},
			..._recipientsProfiles.map((a) => {
				return { [a.id]: a };
			})
		);
		const dictionary = { accountsDict, accountsByGroupIDDict, profilesDict, profiles: _recipientsProfiles };
		console.log(dictionary);
		storeUpdate(TransferRulesInterface, { dictionary: dictionary }, { replace: false });
		return dictionary;
	};

	getTransferRules = async (purgeCache = false) => {
		const response = await fetch.POSTJSON('getTransferRule', {}, { cache: true, cacheMaxAgeSeconds: 60, forceNewCache: purgeCache });
		let res = [] as tGetTransferRulesResponse[];

		await storeUpdate(TransferRulesInterface, { 'ui.loading': true }, { replace: false });

		if (response.ok) {
			res = await response.json();
			await storeUpdate(TransferRulesInterface, { rules: res, 'ui.loading': false }, { replace: false });
		}
		return res;
	};

	handleMode = async () => {
		const _ui = get(TransferRulesInterface).ui;
		if (_ui.mode === eTransferRulesMode.DistributeByPercentage || _ui.mode === eTransferRulesMode.KeepZeroBalance) {
			_ui.Distributions = [{ appGroupID: -1, profileID: -1, percentage: 100 }];
			_ui._distributionsCount = 1;
			await storeUpdate(TransferRulesInterface, { ui: _ui }, { replace: false });
		} else {
			return true;
		}
	};

	saveTransferRule = async (authenticated = false) => {
		const _TransferRulesInterface = get(TransferRulesInterface);
		const _ui = _TransferRulesInterface.ui;

		if (_ui.openAuth && !authenticated) return;
		if (_ui.sourceGroupID < 1) return;

		let authentication = _TransferRulesInterface.ui.authentication;

		let distributions: { appGroupID?: number; profileID?: number; percentage: number }[] = [];

		let rule = {
			id: -1,
			typeID: _ui.mode,
			status: eStatus.NewAdded,
			Distributions: distributions,
			fundAppGroupID: undefined as number | undefined,
			appGroupID: undefined as number | undefined,
			minBalanceFiat: 0,
			transferAmountFiat: 0
		};

		// if (_ui.mode === eTransferRulesMode.MaintainBalance) {
		// 	rule = { ...rule, minBalanceFiat: _ui.targetBalance, transferAmountFiat: _ui.targetBalance, fundAppGroupID: _ui.sourceGroupID, appGroupID: _ui.destinationGroupID };
		// } else if (_ui.mode === eTransferRulesMode.KeepBalance || _ui.mode === eTransferRulesMode.KeepZeroBalance) {
		// 	distributions.push({ appGroupID: _ui.destinationGroupID, percentage: 100 });
		// 	rule = { ...rule, appGroupID: _ui.sourceGroupID, Distributions: distributions }; // becomes the source and add distributes object
		// } else if (_ui.mode === eTransferRulesMode.DistributeByPercentage) {
		// 	if (_ui.distributions.length > 1) {

		// 	}
		// 	rule = { ...rule, appGroupID: _ui.sourceGroupID, Distributions: _ui.distributions }; // becomes the source and add distributes object
		// }

		if (_ui.mode === eTransferRulesMode.MaintainBalance) {
			rule = { ...rule, minBalanceFiat: _ui.minBalanceFiat, transferAmountFiat: _ui.minBalanceFiat, fundAppGroupID: _ui.sourceGroupID, appGroupID: _ui.destinationGroupID };
		} else {
			rule.appGroupID = _ui.sourceGroupID;

			if (_ui.mode === eTransferRulesMode.KeepZeroBalance) {
				_ui.Distributions[0].appGroupID = _ui.destinationGroupID;
				_ui.Distributions[0].percentage = 100;
			}
			rule = { ...rule, ..._ui };
		}

		const response = await fetch.POSTJSON('saveTransferRule', { rule, authentication });
		if (response.ok) {
			let res = await response.json();
			if (res.authentication.success) {
				recurringModals.hellobar_success({ title: 'Transfer Rule Created', open: true, type: 'success', timeout: 2000 });
				await storeUpdate(TransferRulesInterface, { ui: new UI() }, { replace: false });
				await this.getTransferRules(true);
			} else {
				_ui.authentication = res.authentication;
				_ui.openAuth = true;
				await storeUpdate(TransferRulesInterface, { ui: _ui }, { replace: false });
			}
		}
	};

	deleteTransferRule = async (id: number) => {
		let rule = {
			id: id,
			status: eStatus.Deleted
		};
		const response = await fetch.POSTJSON('saveTransferRule', { rule });
		if (response.ok) {
			let res = await response.json();
			recurringModals.hellobar_success({ title: 'Transfer Rule Deleted', open: true, type: 'success', timeout: 2000 });
			await this.getTransferRules(true);
		}
	};

	addDistribution = async () => {
		const _ui = get(TransferRulesInterface).ui;

		// Add a new distribution with a temporary percentage
		_ui.Distributions.push({ appGroupID: -1, profileID: -1, percentage: 0 });
		const numberOfDistributions = _ui.Distributions.length;

		// Redistribute the percentages evenly across all distributions
		let evenPercentage = 100 / numberOfDistributions;
		for (let i = 0; i < numberOfDistributions; i++) {
			_ui.Distributions[i].percentage = Math.round(evenPercentage);
		}

		// Check and adjust the total percentage to 100%
		let totalPercentage = _ui.Distributions.reduce((acc, dist) => acc + dist.percentage, 0);
		if (totalPercentage !== 100) {
			let adjustment = 100 - totalPercentage;
			_ui.Distributions[0].percentage += adjustment;
		}

		_ui._distributionsCount += 1;
		_ui.minBalanceFiat = 0;
		_ui.transferAmountFiat = 0;
		_ui._totalPercentage = await this.checkDistributionPercentages();

		await storeUpdate(TransferRulesInterface, { ui: _ui }, { replace: false });
	};

	removeDistribution = async (index) => {
		const _ui = get(TransferRulesInterface).ui;

		// Remove the distribution at the specified index
		if (index >= 0 && index < _ui.Distributions.length) {
			_ui.Distributions.splice(index, 1);
		}

		const numberOfDistributions = _ui.Distributions.length;

		// Redistribute the percentages evenly if there are remaining distributions
		if (numberOfDistributions > 0) {
			let evenPercentage = 100 / numberOfDistributions;
			for (let i = 0; i < numberOfDistributions; i++) {
				_ui.Distributions[i].percentage = Math.round(evenPercentage);
			}

			// Check and adjust the total percentage to 100%
			let totalPercentage = _ui.Distributions.reduce((acc, dist) => acc + dist.percentage, 0);
			if (totalPercentage !== 100) {
				let adjustment = 100 - totalPercentage;
				_ui.Distributions[0].percentage += adjustment;
			}
		}
		_ui._distributionsCount -= 1;
		_ui._totalPercentage = await this.checkDistributionPercentages();
		await storeUpdate(TransferRulesInterface, { ui: _ui }, { replace: false });
	};

	checkDistributionPercentages = async (saveStore = false): Promise<number> => {
		let totalPercentage = 0;

		// Wrap setTimeout in a Promise with type 'void'
		await new Promise<void>((resolve) =>
			setTimeout(async () => {
				const _ui = get(TransferRulesInterface).ui;
				const numberOfDistributions = _ui.Distributions.length;

				for (let i = 0; i < numberOfDistributions; i++) {
					totalPercentage += Number(_ui.Distributions[i].percentage);
				}

				if (totalPercentage > 99.9 && totalPercentage < 100) {
					totalPercentage = 100;
				}
				_ui._totalPercentage = Math.round(totalPercentage);

				if (saveStore) {
					await storeUpdate(TransferRulesInterface, { ui: _ui }, { replace: false });
				}

				resolve();
			}, 100)
		);

		return totalPercentage;
	};

	viewRule = async (id) => {
		const _rules = get(TransferRulesInterface).rules;
		const rule = _rules.find((r) => r.id === id);
		if (rule) {
			const _TransferRulesInterface = get(TransferRulesInterface);
			_TransferRulesInterface.ui.viewRule = true;
			_TransferRulesInterface.viewRule = rule;
			await storeUpdate(TransferRulesInterface, { _TransferRulesInterface }, { replace: false });
		}
		return rule;
	};

	clearAddRuleScreen = async () => {
		await storeUpdate(TransferRulesInterface, { ui: new UI() }, { replace: false });
	};
}
