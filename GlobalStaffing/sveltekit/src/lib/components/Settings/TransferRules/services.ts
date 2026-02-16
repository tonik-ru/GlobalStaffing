import { eStatus, eTransferRuleType, eFrequency, eExchangeProviderType } from '$lib/services/misc/types';
import { writable, get } from 'svelte/store';
import fetch from '$lib/services/utilities/fetch';
import { storeUpdate } from '$lib/services/utilities/stores';
import { accountsIncludingSub } from '$lib/services/utilities/stores';
import { recipientsGet } from '$lib/components/AddressBook/services';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { permissions } from '$lib/services/utilities/permissions';
import { ApprovalRequestNote } from '../Security/services';
import { fetchAvailableExchangeProviders } from '$lib/services/utilities/exchange';
import { IntegrationsServices } from '$lib/components/Integrations/services';

const recurringModals = new RecurringModals();
const approvalRequestNote = new ApprovalRequestNote();

export enum eTransferRulesMode {
	None = 0,
	MaintainBalance = 1,
	KeepZeroBalance = 2,
	DistributeByPercentage = 4
}

export enum eRuleType {
	None = 0,
	AutoForwardDust = 1,
	AutoForwardPartial = 2,
	AutoForwardSplit = 3,
	MaintainBalance = 4
}

class UI {
	id = -1;
	typeID = eRuleType.None as eRuleType;
	authentication = {} as iUserAuthenticationResult;
	addRule = false;
	editRule = false;
	viewRule = false;
	viewRules = false;
	openAuth = false;
	shortcutAccount: iAccountView3 | undefined = undefined;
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
	minBalanceFiat: number | '' = '';
	maxBalanceFiat: number | '' = '';
	transferAmountFiat: number | '' = '';
	invoiceLine = '';
	Distributions = [] as { appGroupID?: number; profileID?: number; percentage: number; _destinationType?: number }[];
	frequencyID = eFrequency.PerTransaction;
	_distributionsCount = 0;
	_totalPercentage = 0;
	exchangeProviderType = 0;
	exchangeProviderAppID = 0;
	availableExchangeTypes = [] as iLookupItem[];
	availableExchangeProviders = [] as iLookupItem[];
	availableExchangeProvidersLoading = false;
}

type TransferRule = UI & { status?: eStatus; appGroupID?: number; fundAppGroupID?: number; exchangeProviderType?: number; exchangeProviderAppID?: number };

class TransferRulesMethods {
	ui = new UI();

	dictionary = {} as {
		accountsDict: any;
		accountsByGroupIDDict: Record<number, iAccountView3>;
		profilesDict: Record<number, iProfileViewFull & { mergedName: string }>;
		profiles: iProfileViewFull[];
	};

	rules = [] as tGetTransferRulesResponse[];

	viewRule = {} as tGetTransferRulesResponse;
	viewRules = [] as tGetTransferRulesResponse[];
}

export const TransferRulesInterface = writable(new TransferRulesMethods());

export class TransferRules {
	newTransferRule = async (account?: iAccountView3) => {
		const _permissions = get(permissions);
		if (!_permissions.wallets) {
			recurringModals.noPermissions();
			return;
		}
		let _TransferRulesInterface = get(TransferRulesInterface);
		_TransferRulesInterface.ui.addRule = true;
		_TransferRulesInterface.ui.shortcutAccount = account ?? undefined;

		if (account) {
			if (_TransferRulesInterface.ui.mode === eTransferRulesMode.MaintainBalance) {
				_TransferRulesInterface.ui.destinationGroupID = account.GroupID;
			} else {
				_TransferRulesInterface.ui.sourceGroupID = account.GroupID;
			}
		}

		storeUpdate(TransferRulesInterface, _TransferRulesInterface, { replace: false });
	};

	fetchAvailableExchangeProvidersForRule = async (preselectedExchangeProviderAppID?: number, preselectedExchangeProviderType?: number) => {
		const _TransferRulesInterface = get(TransferRulesInterface);
		const _ui = _TransferRulesInterface.ui;
		const dict = _TransferRulesInterface.dictionary?.accountsByGroupIDDict ?? {};
		if (_ui.mode === eTransferRulesMode.DistributeByPercentage && _ui.Distributions[0]?._destinationType === 2) {
			await storeUpdate(
				TransferRulesInterface,
				{
					'ui.availableExchangeTypes': [],
					'ui.availableExchangeProviders': [],
					'ui.exchangeProviderType': 0,
					'ui.exchangeProviderAppID': 0,
					'ui.availableExchangeProvidersLoading': false
				},
				{ replace: false }
			);
			return;
		}
		let toGroupID: number | undefined;
		if (_ui.mode === eTransferRulesMode.DistributeByPercentage) {
			const first = _ui.Distributions[0];
			if (first?._destinationType !== 1 || !first.appGroupID || first.appGroupID < 1) {
				await storeUpdate(
					TransferRulesInterface,
					{
						'ui.availableExchangeProviders': [],
						'ui.exchangeProviderAppID': 0,
						'ui.availableExchangeProvidersLoading': false
					},
					{ replace: false }
				);
				return;
			}
			toGroupID = first.appGroupID;
		} else {
			toGroupID = _ui.destinationGroupID;
		}
		const sourceAccount = _ui.sourceGroupID ? dict[_ui.sourceGroupID] : undefined;
		const destAccount = toGroupID ? dict[toGroupID] : undefined;
		if (!sourceAccount?.coins?.length || !destAccount?.coins?.length) {
			await storeUpdate(
				TransferRulesInterface,
				{
					'ui.availableExchangeTypes': [],
					'ui.availableExchangeProviders': [],
					'ui.exchangeProviderType': 0,
					'ui.exchangeProviderAppID': 0,
					'ui.availableExchangeProvidersLoading': false
				},
				{ replace: false }
			);
			return;
		}
		const fromCoin = sourceAccount.coins[0];
		const toCoin = destAccount.coins[0];
		const input: availableExchangeProvidersInput = {
			direction: 1,
			fromAccountID: sourceAccount.id,
			fromCoinCode: fromCoin.coinCode,
			fromNetwork: fromCoin.network,
			profileID: 0,
			toAccountID: destAccount.id,
			toCoinCode: toCoin.coinCode,
			toNetwork: toCoin.network
		};
		await storeUpdate(TransferRulesInterface, { 'ui.availableExchangeProvidersLoading': true }, { replace: false });
		const result = await fetchAvailableExchangeProviders(input);
		const exchangeTypes = result.exchangeTypes ?? [];
		const exchangeProviders = result.exchangeProviders ?? [];
		let exchangeProviderType = 0;
		if (exchangeTypes.length) {
			const preselectedTypeInList = preselectedExchangeProviderType != null && exchangeTypes.some((t) => Number(t.ID) === preselectedExchangeProviderType);
			if (preselectedTypeInList) {
				exchangeProviderType = preselectedExchangeProviderType;
			} else {
				const selectedType = exchangeTypes.find((t) => t.Selected);
				exchangeProviderType = selectedType ? Number(selectedType.ID) : Number(exchangeTypes[0].ID);
			}
		}
		let exchangeProviderAppID = 0;
		if (exchangeProviderType === eExchangeProviderType.UserExchange && exchangeProviders.length) {
			const preselectedInList = preselectedExchangeProviderAppID != null && exchangeProviders.some((p) => Number(p.ID) === preselectedExchangeProviderAppID);
			if (preselectedInList) {
				exchangeProviderAppID = preselectedExchangeProviderAppID;
			} else {
				const customer = await new IntegrationsServices().getCustomerData();
				const defaultId = (customer?.exchangeProviderAppID ?? 0) as number;
				const match = exchangeProviders.find((p) => Number(p.ID) === defaultId);
				exchangeProviderAppID = match ? Number(match.ID) : Number(exchangeProviders[0].ID);
			}
		}
		await storeUpdate(
			TransferRulesInterface,
			{
				'ui.availableExchangeTypes': exchangeTypes,
				'ui.availableExchangeProviders': exchangeProviders,
				'ui.exchangeProviderType': exchangeProviderType,
				'ui.exchangeProviderAppID': exchangeProviderAppID,
				'ui.availableExchangeProvidersLoading': false
			},
			{ replace: false }
		);
	};

	createAppsDictionary = async (purgeCache?) => {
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

		const _recipients = await recipientsGet({ cache: true, cacheMaxAgeSeconds: 120, forceNewCache: purgeCache });
		const _recipientsProfiles =
			_recipients?.recipients?.flatMap((r) => {
				return r.profilesFull.filter((i) => i.active).map((profile) => ({ ...profile, recipientName: r.name, mergedName: r.name !== profile.name ? ` ${r.name} - ${profile.name}` : r.name }));
			}) ?? [];

		const profilesDict = _recipientsProfiles.length
			? Object.assign(
					{},
					..._recipientsProfiles.map((a) => {
						return { [a.id]: a };
					})
				)
			: {};
		const dictionary = { accountsDict, accountsByGroupIDDict, profilesDict, profiles: _recipientsProfiles };
		console.log(dictionary);
		storeUpdate(TransferRulesInterface, { dictionary: dictionary }, { replace: false });
		return dictionary;
	};

	getTransferRules = async (purgeCache = false) => {
		const response = await fetch.POSTJSONSILENT('getTransferRule', {}, { cache: true, cacheMaxAgeSeconds: 60, forceNewCache: purgeCache });
		let res = [] as tGetTransferRulesResponse[];
		await storeUpdate(TransferRulesInterface, { 'ui.loading': true }, { replace: false });

		if (response.ok) {
			res = await response.json();
			res.sort((a, b) => {
				// If both items have the same isPause value, they are considered equal (return 0)
				if (a.isPause === b.isPause) return 0;
				// If a is paused and b is not, a should come after b (return 1)
				if (a.isPause && !b.isPause) return 1;
				// If b is paused and a is not, a should come before b (return -1)
				return -1;
			});
			await storeUpdate(TransferRulesInterface, { rules: res, 'ui.loading': false }, { replace: false });
			const _TransferRulesInterface = get(TransferRulesInterface);
			console.log(_TransferRulesInterface);
		}
		return res;
	};

	handleMode = async () => {
		const _ui = get(TransferRulesInterface).ui;

		_ui.sourceID = -1;
		_ui.destinationID = -1;
		_ui.Distributions = [];
		_ui.sourceGroupID = -1;
		_ui.destinationGroupID = -1;
		_ui.exchangeProviderType = 0;
		_ui.exchangeProviderAppID = 0;
		_ui.availableExchangeTypes = [];
		_ui.availableExchangeProviders = [];

		if (_ui.shortcutAccount) {
			if (_ui.mode === eTransferRulesMode.MaintainBalance) {
				_ui.destinationGroupID = _ui.shortcutAccount.GroupID;
				_ui.sourceGroupID = -1;
			} else {
				_ui.sourceGroupID = _ui.shortcutAccount.GroupID;
				_ui.destinationGroupID = -1;
			}
		}

		if (_ui.mode === eTransferRulesMode.DistributeByPercentage || _ui.mode === eTransferRulesMode.KeepZeroBalance) {
			_ui.Distributions = [{ appGroupID: -1, profileID: -1, percentage: 100, _destinationType: 1 }];
			_ui._distributionsCount = 1;
		}

		await storeUpdate(TransferRulesInterface, { ui: _ui }, { replace: false });
		return _ui;
	};

	saveTransferRule = async (authenticated = false, edit = false, passRule?: tGetTransferRulesResponse) => {
		const _permissions = get(permissions);
		if (!_permissions.wallets) {
			recurringModals.noPermissions();
			return;
		}
		const _TransferRulesInterface = get(TransferRulesInterface);
		const _ui = _TransferRulesInterface.ui;

		if (_ui.sourceGroupID > 0) {
			// un/pausing doesn't have a sourceGroupID in UI since UI is not spread
			if (
				_ui.sourceGroupID &&
				(_ui.sourceGroupID === _ui.destinationGroupID ||
					(_ui.mode === eTransferRulesMode.DistributeByPercentage && _ui.Distributions.length && _ui.Distributions.some((d) => d.appGroupID === _ui.sourceGroupID)))
			) {
				return recurringModals.hellobar_error({ title: 'Source and destination cannot be the same.', open: true, type: 'error', timeout: 2000 });
			}
		}

		const allowExchange = _ui.mode !== eTransferRulesMode.DistributeByPercentage || _ui.Distributions[0]?._destinationType === 1;
		const hasExchangeTypes = _ui.availableExchangeTypes?.length > 0;
		if (allowExchange && hasExchangeTypes && (!_ui.exchangeProviderType || _ui.exchangeProviderType < 1)) {
			return recurringModals.hellobar_error({ title: 'Please select an Exchange Type.', open: true, type: 'error', timeout: 2000 });
		}
		if (allowExchange && hasExchangeTypes && _ui.exchangeProviderType === eExchangeProviderType.UserExchange && _ui.availableExchangeProviders?.length && (!_ui.exchangeProviderAppID || _ui.exchangeProviderAppID < 1)) {
			return recurringModals.hellobar_error({ title: 'Please select an Exchange App.', open: true, type: 'error', timeout: 2000 });
		}

		if (_ui.openAuth && !authenticated && !edit && !passRule) return;

		let authentication = _TransferRulesInterface.ui.authentication;

		let rule: TransferRule = _ui;

		let _ruleType = eRuleType.None;

		if (_ui.mode === eTransferRulesMode.MaintainBalance) {
			_ruleType = eRuleType.MaintainBalance;
		} else if (_ui.mode === eTransferRulesMode.KeepZeroBalance) {
			_ruleType = eRuleType.AutoForwardDust;
		} else {
			_ruleType = eRuleType.AutoForwardSplit;
		}

		if (passRule) {
			rule = { ...rule, ...passRule, typeID: _ruleType };
			rule.status = eStatus.Updated;
		} else {
			if (_ui.sourceGroupID < 1) return;

			if (edit) {
				_ui.id = _TransferRulesInterface.viewRule.id;
				rule.status = eStatus.Updated;
			} else {
				rule.status = eStatus.NewAdded;
			}
			rule.typeID = _ruleType;

			if (_ui.mode === eTransferRulesMode.MaintainBalance) {
				rule = { ...rule, minBalanceFiat: _ui.minBalanceFiat, transferAmountFiat: _ui.transferAmountFiat, fundAppGroupID: _ui.sourceGroupID, appGroupID: _ui.destinationGroupID };
			} else {
				rule.appGroupID = _ui.sourceGroupID;

				if (_ui.mode === eTransferRulesMode.KeepZeroBalance) {
					_ui.Distributions[0].appGroupID = _ui.destinationGroupID;
					_ui.Distributions[0].percentage = 100;
				}

				if (_ui.mode === eTransferRulesMode.DistributeByPercentage) {
					rule = { ...rule, frequencyID: _ui.frequencyID };
				}

				rule = _ui;
			}
			if (_ui.availableExchangeTypes?.length) {
				rule.exchangeProviderType = _ui.exchangeProviderType;
				if (_ui.exchangeProviderType === eExchangeProviderType.UserExchange && _ui.availableExchangeProviders?.length) {
					rule.exchangeProviderAppID = _ui.exchangeProviderAppID;
				}
			}
		}

		const response = await fetch.POSTJSON('saveTransferRule', { rule, authentication });
		if (response.ok) {
			let res = await response.json();
			if (res.authentication.success) {
				const approveID = res.rule?.approveID ?? 0;
				const approveDate = res.rule?.approveDate ?? '';
				if (approveID && approveDate.startsWith('000')) {
					//request note
					await approvalRequestNote.initRequest(approveID);
				}

				let _message = 'Transfer Rule Created';
				if (edit) {
					_message = 'Transfer Rule Updated';
				}
				recurringModals.hellobar_success({ title: _message, open: true, type: 'success', timeout: 2000 });
				await this.clearAddRuleScreen(true);
				await this.getTransferRules(true);
			} else {
				_ui.authentication = res.authentication;
				_ui.openAuth = true;
				await storeUpdate(TransferRulesInterface, { ui: _ui }, { replace: false });
			}
		} else {
			_ui.authentication = {} as iUserAuthenticationResult;
			_ui.openAuth = false;
			await storeUpdate(TransferRulesInterface, { ui: _ui }, { replace: false });
		}
	};

	pauseTransferRule = async (rule: tGetTransferRulesResponse) => {
		const _permissions = get(permissions);
		if (!_permissions.wallets) {
			recurringModals.noPermissions();
			return rule.isPause;
		}
		rule.isPause = !rule.isPause;
		await this.saveTransferRule(false, true, rule);
	};

	editTransferRule = async (id: number) => {
		const _permissions = get(permissions);
		if (!_permissions.wallets) {
			recurringModals.noPermissions();
			return;
		}
		const _TransferRulesInterface = get(TransferRulesInterface);
		// _TransferRulesInterface.ui.viewRule = false;
		_TransferRulesInterface.ui.addRule = false;
		_TransferRulesInterface.ui.editRule = true;

		// get rule
		const rules = _TransferRulesInterface.rules.length ? _TransferRulesInterface.rules : await this.getTransferRules();
		const rule = rules.find((r) => r.id === id);
		// _TransferRulesInterface.viewRule = rule ?? ({} as tGetTransferRulesResponse);

		// define mode
		if (rule?.typeID === eTransferRuleType.MaintainBalance) {
			_TransferRulesInterface.ui.mode = eTransferRulesMode.MaintainBalance;
		} else if (rule?.typeID === eTransferRuleType.AutoForwardDust) {
			_TransferRulesInterface.ui.mode = eTransferRulesMode.KeepZeroBalance;
		} else {
			_TransferRulesInterface.ui.mode = eTransferRulesMode.DistributeByPercentage;
		}

		// define rule properties
		if (rule?.typeID === eTransferRuleType.MaintainBalance) {
			_TransferRulesInterface.ui.destinationGroupID = rule.appGroupID;
			_TransferRulesInterface.ui.sourceGroupID = rule.fundAppGroupID;
			_TransferRulesInterface.ui.transferAmountFiat = rule.transferAmountFiat || '';
			_TransferRulesInterface.ui.minBalanceFiat = rule.minBalanceFiat || '';
			_TransferRulesInterface.ui.maxBalanceFiat = rule.maxBalanceFiat || '';
		} else if (rule?.typeID === eTransferRuleType.AutoForwardDust) {
			_TransferRulesInterface.ui.sourceGroupID = rule.appGroupID;
			_TransferRulesInterface.ui.destinationGroupID = rule?.Distributions[0]?.appGroupID;
			_TransferRulesInterface.ui.transferAmountFiat = rule.transferAmountFiat || '';
			_TransferRulesInterface.ui.minBalanceFiat = rule.minBalanceFiat || '';
			_TransferRulesInterface.ui.maxBalanceFiat = rule.maxBalanceFiat || '';
			_TransferRulesInterface.ui.Distributions = rule.Distributions;
		} else if (rule) {
			for (let distribution of rule.Distributions as { appGroupID?: number; profileID?: number; percentage: number; _destinationType?: number }[]) {
				if (distribution.appGroupID && distribution.appGroupID > 0) {
					distribution._destinationType = 1;
				} else {
					distribution._destinationType = 2;
				}
			}
			_TransferRulesInterface.ui.id = rule.id;
			_TransferRulesInterface.ui.sourceGroupID = rule.appGroupID;
			_TransferRulesInterface.ui.Distributions = rule.Distributions;
			_TransferRulesInterface.ui._distributionsCount = rule.Distributions.length;
			_TransferRulesInterface.ui._totalPercentage = await this.checkDistributionPercentages();
			_TransferRulesInterface.ui.transferAmountFiat = rule.transferAmountFiat || '';
			_TransferRulesInterface.ui.minBalanceFiat = rule.minBalanceFiat || '';
			_TransferRulesInterface.ui.maxBalanceFiat = rule.maxBalanceFiat || '';
			_TransferRulesInterface.ui.frequencyID = rule.frequencyID || 0;
			_TransferRulesInterface.ui.exchangeProviderType = rule.exchangeProviderType ?? 0;
			_TransferRulesInterface.ui.exchangeProviderAppID = rule.exchangeProviderAppID ?? 0;
		}
		await storeUpdate(TransferRulesInterface, _TransferRulesInterface, { replace: false });
		await this.fetchAvailableExchangeProvidersForRule(rule?.exchangeProviderAppID, rule?.exchangeProviderType);
	};

	deleteTransferRule = async (id: number) => {
		const _permissions = get(permissions);
		if (!_permissions.transferRules) {
			recurringModals.noPermissions();
			return;
		}
		let rule = {
			id: id,
			status: eStatus.Deleted
		};
		const response = await fetch.POSTJSON('saveTransferRule', { rule });
		if (response.ok) {
			let res = await response.json();
			recurringModals.hellobar_success({ title: 'Transfer Rule Deleted', open: true, type: 'success', timeout: 2000 });
			await this.getTransferRules(true);
			await this.clearAddRuleScreen(true);
		}
	};

	addDistribution = async () => {
		const _ui = get(TransferRulesInterface).ui;

		// Add a new distribution with a temporary percentage
		_ui.Distributions.push({ appGroupID: -1, profileID: -1, percentage: 0, _destinationType: _ui.Distributions[0]._destinationType });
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
		_ui.minBalanceFiat = '';
		_ui.maxBalanceFiat = '';
		_ui.transferAmountFiat = '';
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

	viewRule = async (id, pullRules = false, modal = true) => {
		if (pullRules) {
			await this.getTransferRules(true);
		}
		const _rules = get(TransferRulesInterface).rules;
		const rule = _rules.find((r) => r.id === id);
		if (rule) {
			const _TransferRulesInterface = get(TransferRulesInterface);
			if (modal) {
				_TransferRulesInterface.ui.viewRule = true;
			}
			_TransferRulesInterface.viewRule = rule;
			await storeUpdate(TransferRulesInterface, { _TransferRulesInterface }, { replace: false });
		}
		return rule;
	};

	viewRules = async (account: iAccountView3) => {
		let _rules = await this.getTransferRules();

		const accountTransferRules = account.transferRules;
		let rules = [] as tGetTransferRulesResponse[];
		if (accountTransferRules?.length) {
			for (let rule of accountTransferRules) {
				const ruleDetails = _rules.find((r) => r.id === rule.id);
				if (ruleDetails) {
					rules.push(ruleDetails);
				}
			}
			const _TransferRulesInterface = get(TransferRulesInterface);
			_TransferRulesInterface.ui.viewRules = true;
			_TransferRulesInterface.viewRules = rules;
			_TransferRulesInterface.ui.shortcutAccount = account;
			console.log(rules);
			await storeUpdate(TransferRulesInterface, { _TransferRulesInterface }, { replace: false });
		}
		return rules;
	};

	clearAddRuleScreen = async (saved = false) => {
		const _TransferRulesInterface = get(TransferRulesInterface);
		if (saved) {
			if (_TransferRulesInterface.ui.shortcutAccount !== undefined) {
				const { getAccounts, DashboardGroups } = await import('$lib/components/Dashboard/services');
				await getAccounts({ forceRerender: true, loader: true, cache: true, forceNewCache: true });
				const dashboardGroups = new DashboardGroups();
				await dashboardGroups.initGroups();
			}
		}
		let newInterface = { ..._TransferRulesInterface };

		if (!saved) {
			newInterface.ui = new UI();
			newInterface.ui.editRule = _TransferRulesInterface.ui.editRule;
			newInterface.ui.viewRule = _TransferRulesInterface.ui.viewRule;
			newInterface.ui.viewRules = _TransferRulesInterface.ui.viewRules;
		} else {
			newInterface.ui = new UI();
		}
		await storeUpdate(TransferRulesInterface, newInterface, { replace: false });
	};
}
