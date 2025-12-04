import {
	eAccountType,
	eNftContractTypeResolution,
	eNFTHarvestDataType,
	eBalanceViewType,
	eTransactionStatus,
	eAccountsSortBy,
	eStatus,
	eViewType,
	eBalanceOperator,
	eDetailType
} from '$lib/services/misc/types';
import { writable, get, type Writable } from 'svelte/store';
import fetch, { purgeCacheByEndpoint } from '$lib/services/utilities/fetch';
import Data from '$lib/services/utilities/data';
import { device } from '$lib/services/utilities/general';
import clone from 'just-clone';
import { Regex } from '$lib/services/utilities/regex';
import Storage, { getUserStorage, setUserStorage } from '$lib/services/utilities/storage';
import {
	accountInformation,
	accounts,
	accountsIncludingSub,
	UpdateStore,
	MultiUpdateStore,
	availableAssets,
	storeUpdate,
	accountsTokens,
	accountsWithBalance,
	subAccountsWithBalance
} from '$lib/services/utilities/stores';
import { generatePDFfromBlob, isProduction, jumpTo, sleep } from '$lib/services/utilities/general';
import { calculatePercentage } from '$lib/services/utilities/math';
import { gotoAdvanced } from '$lib/services/utilities/urls';
import { ModalCreate } from '../modals/modalHandler';
import { HelpdeskInterface } from '../Helpdesk/services';
import { TransactionsInterface } from '../Transactions/services';
import { FormatString, number, round } from '$lib/services/utilities/format';
import { Accounts as AccountSettings, accountEdit, appSettings, AppSettingsInterface, getApp } from '../Accounts/services';
import { TransferRules } from '$lib/components/Settings/TransferRules/services';
import { RecurringModals } from '../modals/recurringModals';
import { goto } from '$app/navigation';
import { MPCKeysDelete, MPCKeysStorageSync, MPCKeyTransferState, MPCKeyTransferStore, MPCWalletRecoverInit, MPCKeyValidationStore, MPCSystemInterface } from '$lib/components/MPC/services';
import { Approvals } from '../Header/services';
import { route } from '$lib/services/utilities/stores';
import { permissions } from '$lib/services/utilities/permissions';
import { updateAppFromAccount } from '../Accounts/services';
import { nativeNotificationTrigger } from '$services/utilities/notifications';

const data = new Data();
const storage = new Storage();
const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();
const modal = new ModalCreate();
const recurringModals = new RecurringModals();
const mpcKeyTransferState = new MPCKeyTransferState();

let accountsLength = 0;

export class DashboardFilters {
	filterredAssets: string[] = [];
	filteringAssets: boolean = false;
	rememberFilter: boolean = false;
	balanceFilter = {
		isActive: false,
		filterMod: '>',
		filterAmount: undefined as number | undefined
	};
	walletTypesFilter = {
		security: {
			items: [
				{ text: 'Cold & Hot Wallets', value: 0 },
				{ text: 'Cold Wallets (MPC)', value: 1 },
				{ text: 'Hot Wallets', value: 2 }
			],
			selectedValue: 0
		},
		type: {
			items: [
				{ text: 'Owned & Monitored', value: 0 },
				{ text: 'Owned', value: 1 },
				{ text: 'Monitored', value: 2 }
			],
			selectedValue: 0
		},
		pinned: {
			items: [
				{ text: 'Pinned & Unpinned', value: 0 },
				{ text: 'Pinned', value: 1 },
				{ text: 'Unpinned', value: 2 }
			],
			selectedValue: 0
		}
	};
}

export class AccountsMethods {
	ui = {
		dashSettings: false,
		searchString: '',
		receiptChoiceModal: false,
		filters: new DashboardFilters(),
		sortBy: eAccountsSortBy.UserSort as eAccountsSortBy,
		sortByDirection: 'desc' as 'asc' | 'desc'
	};

	objects = {
		accounts: [] as iAccountView3[],
		accountsVersion: 0,
		availableAccTypes: [] as string[],
		availableAssets: [] as iAccountCoinView[],
		details: false,
		detailsData: {} as iAccountView3,
		transactions: {
			processed: false,
			transactions: [] as Transactions.TransactionViewDash[],
			recent: [] as Transactions.TransactionViewDash[],
			pending: [] as Transactions.TransactionViewDash[],
			firstItem: {} as Transactions.TransactionViewDash,
			transactionsExist: false,
			timestamp: 0,
			nextUpdate: 30,
			lastOutgoingDate: new Date(),
			lastIncomingDate: new Date(),
			lastOutgoingAccountID: 0,
			lastIncomingAccountID: 0,
			erroredTXs: [] as Transactions.TransactionViewDash[]
		},
		machinesPendingBalances: {} as Record<string, { pendingBalance: number; pendingBalanceFiat: number }>,
		detailsTransactions: undefined,
		forwardToWallets: [] as iAccountView3[]
	};

	modals = {
		NFTModal: {
			modalOpen: false,
			nftIndex: 0
		},
		modifyNFTPayments: {
			open: false,
			selectedID: 0,
			forwardToID: 0,
			owners: [] as iNFTOwner[],
			message: ''
		},
		HelpDeskModal: {
			open: false,
			action: undefined as string | undefined,
			Id: undefined as number | undefined
		},
		receiptModal: {
			open: false,
			type: '',
			data: {},
			id: undefined as number | undefined
		},
		editAccountModal: {
			open: false,
			type: 'accountW',
			editType: '',
			data: undefined
		}
	};
}

export class DashboardGroups {
	accountInformation = get(accountInformation);
	device = get(device);
	initGroups = async () => {
		const customViews = await this.getCustomViews();
		const groups = this.makeDefaultGroups();
		let _DashboardGroupsStore = get(DashboardGroupsStore);
		const storedUserSelectedGroup = getUserStorage(`dashboardGroup-${this.accountInformation.cid}`) ?? 1;

		_DashboardGroupsStore.groups = groups;
		if (Array.isArray(customViews?.views)) {
			_DashboardGroupsStore.customViews = customViews?.views;
			customViews?.views.forEach((view) => {
				_DashboardGroupsStore.groups.push({
					text: view.name,
					value: view.id
				});
			});
		}

		const reselect = await this.handleGroupSelect(storedUserSelectedGroup, false, true);
		_DashboardGroupsStore = reselect.state;
		_DashboardGroupsStore.groupedAccounts = reselect.groupedAccounts;
		_DashboardGroupsStore.groupedAccountsKey += 1;
		console.log('initGroups', _DashboardGroupsStore.groupedAccountsKey, _DashboardGroupsStore);

		await storeUpdate(DashboardGroupsStore, _DashboardGroupsStore, { replace: true });
	};

	getCustomViews = async () => {
		const response = await fetch.POSTJSONSILENT('getCustomViews', { type: eViewType.DashboardAccounts, customerID: this.accountInformation.cid } as GetCustomViewsInput);
		if (response.ok) {
			const res: GetCustomViewsResult = await response.json();
			return res;
		}
		return undefined;
	};

	makeDefaultGroups = () => {
		const groups = [
			{ text: 'All Wallets', value: 0 },
			{ text: 'Pinned Wallets', value: 1 },
			{ text: 'Unpinned Wallets', value: 2 }
		];

		// for (const account of accounts) {
		// 	groups.push({text: account.name, value: account.id});
		// }

		return groups;
	};

	handleGroupSelect = async (group?: number, updateStore?: boolean, forceNewAccountsCache?: boolean) => {
		let groupedAccounts: iAccountView3[] = [];
		const _accounts = get(accounts);
		const _DashboardGroupsStore = get(DashboardGroupsStore);
		const customViews = _DashboardGroupsStore.customViews;
		const coinsArray: string[] = [];
		let _customView: CustomView | undefined;
		if (group === undefined) {
			group = _DashboardGroupsStore.selectedGroup;
		}

		if (group !== 0 && group !== 1 && group !== 2) {
			_customView = customViews.find((v) => v.id === group);
			if (!_customView) {
				group = 1;
			}
		}
		if (_customView) {
			groupedAccounts = this.filterAccounts({ customView: _customView, accounts: _accounts });
			_DashboardGroupsStore.selectedGroupName = _customView.name;
		} else {
			if (group === 0) {
				groupedAccounts = _accounts;
				_DashboardGroupsStore.selectedGroupName = 'All';
			} else if (group === 1) {
				groupedAccounts = _accounts.filter((a) => a.favorite);
				_DashboardGroupsStore.selectedGroupName = 'Pinned';
			} else if (group === 2) {
				groupedAccounts = _accounts.filter((a) => !a.favorite);
				_DashboardGroupsStore.selectedGroupName = 'Unpinned';
			}
		}

		const _accountsBalances = await getAccountsBalances({ accountIDs: groupedAccounts.map((a) => a.id), cache: true, purgeCache: forceNewAccountsCache });
		let groupTotalFiat = 0;
		_DashboardGroupsStore.availableAssets = [];
		_DashboardGroupsStore.getAccountsReturnedOwnBalanceFiat = 0;
		_DashboardGroupsStore.getAccountsReturnedMonitorBalanceFiat = 0;
		for (let account of groupedAccounts) {
			const accountBalance = _accountsBalances?.[account.id];
			if (accountBalance) {
				account = accountBalance;
			}
			groupTotalFiat += account.balanceFiat;
			groupTotalFiat += account.investBalance;

			if (account.isPrivateKeyExists) {
				_DashboardGroupsStore.getAccountsReturnedOwnBalanceFiat += account.balanceFiat;
			} else {
				_DashboardGroupsStore.getAccountsReturnedMonitorBalanceFiat += account.balanceFiat;
			}

			account.coins.forEach((coin) => {
				if (!coinsArray.includes(coin.coinCode)) {
					_DashboardGroupsStore.availableAssets.push(coin);
					coinsArray.push(coin.coinCode);
				}
			});
		}
		_DashboardGroupsStore.selectedGroup = group;
		_DashboardGroupsStore.selectedGroupObject = customViews.find((v) => v.id === group);
		_DashboardGroupsStore.groupTotalFiat = groupTotalFiat;
		// await storeUpdate(DashboardGroupsStore, _DashboardGroupsStore, { replace: true });
		setUserStorage(`dashboardGroup-${this.accountInformation.cid}`, group);

		// sort by selected sort type
		//Accounts Class sortBy
		const AccountsService = new Accounts();
		const _AccountsInterface = get(AccountsInterface);
		groupedAccounts = (await AccountsService.sortBy(_AccountsInterface.ui.sortBy, groupedAccounts)) as iAccountView3[];

		if (updateStore) {
			const _DashboardGroupsStore = get(DashboardGroupsStore);
			_DashboardGroupsStore.groupedAccounts = groupedAccounts;
			await storeUpdate(DashboardGroupsStore, _DashboardGroupsStore, { replace: true });
		}

		return { state: _DashboardGroupsStore, groupedAccounts: groupedAccounts };
	};

	saveCustomGroup = async (id?: number) => {
		const _DashboardGroupNewStore = get(DashboardGroupNewStore);

		const customView: CustomView = {
			id: id ?? -1,
			name: _DashboardGroupNewStore.groupName,
			viewType: eViewType.DashboardAccounts,
			data: [] as CustomViewDetail[],
			createDate: new Date().toISOString(),
			customerID: this.accountInformation.cid
		};

		const newCustomViewData: CustomViewDetail[] = [];
		const filter_dynamicGrouping = _DashboardGroupNewStore.filters.dynamicGrouping ? eDetailType.Filter : undefined;
		for (const filterKey of Object.keys(_DashboardGroupNewStore.filters)) {
			if (!filter_dynamicGrouping && filterKey !== tDashboardGroupFiltersKeys.dynamicGrouping && filterKey !== tDashboardGroupFiltersKeys.accountIDs) {
				continue;
			}
			if (filter_dynamicGrouping && filterKey === tDashboardGroupFiltersKeys.accountIDs) {
				_DashboardGroupNewStore.filters[filterKey] = [];
			}
			newCustomViewData.push({
				type: eDetailType.Filter,
				target: filterKey,
				value1: JSON.stringify(_DashboardGroupNewStore.filters[filterKey])
			});
		}
		customView.data = newCustomViewData;
		const response = await fetch.POSTJSONSILENT('saveCustomView', customView);
		if (response.ok) {
			let res = await response.json();
			await recurringModals.hellobar_success({ open: true, type: 'success', message: 'Custom group saved successfully' });
			await this.initGroups();
			await storeUpdate(DashboardGroupNewStore, new DashboardGroupState(), { replace: true });
			if (res.id) {
				await dashboardGroupSelect(res.id);
			}
		}
	};

	deleteCustomView = async (id: number) => {
		const _DashboardGroupsStore = get(DashboardGroupsStore);
		const customView = { id: id, name: _DashboardGroupsStore.selectedGroupName, viewType: eViewType.None };
		const response = await fetch.POSTJSONSILENT('saveCustomView', customView);
		if (response.ok) {
			await this.initGroups();
			await storeUpdate(DashboardGroupNewStore, new DashboardGroupState(), { replace: true });
			await dashboardGroupSelect(1);
		} else {
			return false;
		}
	};

	handleCoinsFilter = async (coinCode: string) => {
		const _DashboardGroupNewStore = get(DashboardGroupNewStore);
		if (!_DashboardGroupNewStore.filters.coins) {
			_DashboardGroupNewStore.filters.coins = [];
		}
		if (_DashboardGroupNewStore.filters.coins.includes(coinCode)) {
			_DashboardGroupNewStore.filters.coins.splice(_DashboardGroupNewStore.filters.coins.indexOf(coinCode), 1);
		} else {
			_DashboardGroupNewStore.filters.coins.push(coinCode);
		}

		await storeUpdate(DashboardGroupNewStore, _DashboardGroupNewStore, { replace: true });
		return _DashboardGroupNewStore.filters.coins;
	};

	filterAccounts = (config: { customView: CustomView; accounts: iAccountView3[] }) => {
		const { customView, accounts } = config;
		const filteredAccounts: iAccountView3[] = [];

		const filter_dynamicGrouping = customView.data.find((f) => f.target === tDashboardGroupFiltersKeys.dynamicGrouping) ?? undefined;
		const filter_accountIDs = customView.data.find((f) => f.target === tDashboardGroupFiltersKeys.accountIDs) ?? undefined;
		const filter_balanceAmount = customView.data.find((f) => f.target === tDashboardGroupFiltersKeys.balanceAmount) ?? undefined;
		const filter_accountIDs_value = JSON.parse(filter_accountIDs?.value1 ?? '[]');

		for (const account of accounts) {
			if (filter_accountIDs_value.length) {
				if (filter_accountIDs_value.includes(account.id)) {
					filteredAccounts.push(account);
					continue;
				}
			}
			if (filter_dynamicGrouping && filter_dynamicGrouping?.value1 === 'true') {
				const accountMatches = customView.data.every((filter) => {
					const filterValue = JSON.parse(filter.value1);

					if (Array.isArray(filterValue) && filterValue.length > 0 && filter.target === tDashboardGroupFiltersKeys.coins) {
						return filterValue.includes(account.coins[0]?.coinCode);
					}

					if (filter.target === tDashboardGroupFiltersKeys.dynamicGrouping) {
						return true;
					}

					if (filter.target === tDashboardGroupFiltersKeys.exposure) {
						switch (filterValue) {
							case 0:
								return true;
							case 1:
								return account.coldStorageID ? true : false;
							case 2:
								return !account.coldStorageID ? true : false;
							default:
								return true;
						}
					}

					if (filter.target === tDashboardGroupFiltersKeys.ownership) {
						switch (filterValue) {
							case 0:
								return true;
							case 1:
								return !account.isTransferAllowed && account.typeAccount != 'debitcard' && account.typeAccount != 'bankconnector' && !account.multiCoin && !account.nftStore ? false : true;
							default:
								return true;
						}
					}

					if (filter.target === tDashboardGroupFiltersKeys.pinned) {
						switch (filterValue) {
							case 1:
								return account.favorite;
							case 2:
								return !account.favorite;
							default:
								return true;
						}
					}

					if (filter_balanceAmount && filter.target === tDashboardGroupFiltersKeys.balanceOperator) {
						const operator = filterValue;
						const amountJSON = JSON.parse(filter_balanceAmount.value1);
						const amount = number(amountJSON);
						if (isNaN(amount) || amountJSON === '') {
							return true;
						}
						const accountBalance = account.balanceFiat || 0;

						switch (operator) {
							case eBalanceOperator['>']:
								return accountBalance > amount;
							case eBalanceOperator['<']:
								return accountBalance < amount;
							case eBalanceOperator['=']:
								return accountBalance === amount;
							default:
								return false;
						}
					}

					return true;
				});

				if (accountMatches) {
					filteredAccounts.push(account);
				}
			}
		}

		return filteredAccounts;
	};

	quickFilter = (account: iAccountView3, quickFilters: Partial<tDashboardGroupFilters>) => {
		let matches = true;
		if (quickFilters.coins?.length) {
			matches = quickFilters.coins.includes(account.coins[0]?.coinCode);
		}
		if (matches && quickFilters.balanceAmount !== null && quickFilters.balanceAmount !== undefined) {
			const operator = quickFilters.balanceOperator;
			const amount: any = quickFilters.balanceAmount;
			if (amount === '' || isNaN(Number(amount))) {
				return (matches = matches);
			}
			const accountBalance = account.balanceFiat || 0;
			switch (operator) {
				case eBalanceOperator['>']:
					matches = accountBalance > Number(amount);
					return matches;
				case eBalanceOperator['<']:
					matches = accountBalance < Number(amount);
					return matches;
				case eBalanceOperator['=']:
					matches = accountBalance === Number(amount);
					return matches;
				default:
					matches = matches;
			}
		}
		return matches;
	};
	resetQuickFilters = () => {
		const _DashboardGroupNewStore = get(DashboardGroupNewStore);
		_DashboardGroupNewStore.quickFilters = {
			[tDashboardGroupFiltersKeys.coins]: [],
			[tDashboardGroupFiltersKeys.balanceOperator]: eBalanceOperator['>'],
			[tDashboardGroupFiltersKeys.balanceAmount]: null
		};
		storeUpdate(DashboardGroupNewStore, _DashboardGroupNewStore, { replace: true });
	};
}

class DashboardGroupsState {
	groups: any[] = [];
	selectedGroup: number = 1;
	selectedGroupObject: CustomView | undefined = undefined;
	selectedGroupName: string = '';
	groupedAccounts: iAccountView3[] = [];
	availableAssets: iAccountCoinView[] = [];
	groupedAccountsKey: number = 0;
	groupTotalFiat: number = 0;
	groupedAccountsSearchFiltered: iAccountView3[] = [];
	groupedAccountsHiddenByIndex: number[] = [];
	customViews: CustomView[] = [];

	getAccountsReturnedOwnBalanceFiat: number = 0;
	getAccountsReturnedMonitorBalanceFiat: number = 0;
}

type tDashboardGroupFilters = {
	dynamicGrouping?: boolean;
	exposure?: number;
	ownership?: number;
	coins?: string[];
	balanceOperator?: eBalanceOperator;
	balanceAmount?: number | null;
	accountIDs?: number[];
	pinned?: number;
};

enum tDashboardGroupFiltersKeys {
	dynamicGrouping = 'dynamicGrouping',
	exposure = 'exposure',
	ownership = 'ownership',
	coins = 'coins',
	balanceOperator = 'balanceOperator',
	balanceAmount = 'balanceAmount',
	accountIDs = 'accountIDs',
	pinned = 'pinned'
}

export class DashboardGroupState {
	open: boolean = false;
	groupName: string = '';
	id: number = -1;
	filters: tDashboardGroupFilters = {
		[tDashboardGroupFiltersKeys.dynamicGrouping]: true,
		[tDashboardGroupFiltersKeys.exposure]: 0,
		[tDashboardGroupFiltersKeys.ownership]: 0,
		[tDashboardGroupFiltersKeys.coins]: [],
		[tDashboardGroupFiltersKeys.balanceOperator]: eBalanceOperator['>'],
		[tDashboardGroupFiltersKeys.balanceAmount]: null,
		[tDashboardGroupFiltersKeys.accountIDs]: [],
		[tDashboardGroupFiltersKeys.pinned]: 0
	};
	quickFilters: Partial<tDashboardGroupFilters> = {
		[tDashboardGroupFiltersKeys.coins]: [],
		[tDashboardGroupFiltersKeys.balanceOperator]: eBalanceOperator['>'],
		[tDashboardGroupFiltersKeys.balanceAmount]: null
	};
}

export const DashboardGroupsStore: Writable<DashboardGroupsState> = writable(new DashboardGroupsState());
export const dashboardGroupSelect = async (group: number) => {
	const DashboardGroupsClass = new DashboardGroups();
	DashboardGroupsClass.resetQuickFilters();
	const reselect = await DashboardGroupsClass.handleGroupSelect(group);
	const groupedAccounts = reselect.groupedAccounts;
	DashboardGroupsStore.update((state) => ({ ...state, groupedAccounts }));
};
export const dashboardGroupNew = async () => {
	const _DashboardGroupsStore = get(DashboardGroupsStore);
	const _DashboardGroupNewState = new DashboardGroupState();
	_DashboardGroupNewState.open = true;
	await storeUpdate(DashboardGroupNewStore, _DashboardGroupNewState, { replace: true });
};
export const dashboardGroupEdit = async (group: number) => {
	const _DashboardGroupsStore = get(DashboardGroupsStore);
	const _DashboardGroupNewState = new DashboardGroupState();
	const _customView = _DashboardGroupsStore.customViews.find((v) => v.id === group);
	if (_customView) {
		_DashboardGroupNewState.open = true;
		_DashboardGroupNewState.id = group;
		_DashboardGroupNewState.groupName = _customView.name;
		_DashboardGroupNewState.filters = new DashboardGroupState().filters;
		_customView.data.forEach((filter) => {
			_DashboardGroupNewState.filters[filter.target as tDashboardGroupFiltersKeys] = JSON.parse(filter.value1);
		});
		await storeUpdate(DashboardGroupNewStore, _DashboardGroupNewState, { replace: true });
	}
};
export const DashboardGroupNewStore: Writable<DashboardGroupState> = writable(new DashboardGroupState());

export const AccountsInterface: Writable<AccountsMethods> = writable(new AccountsMethods());
export const VisibleAccountsCount: Writable<number> = writable(0);

// export const DashboardWallets: Writable<iAccountView3[]> = writable([]);
// export const DashboardWalletsSearchFiltered: Writable<iAccountView3[]> = writable([]);
// export const DashboardWalletsHiddenByIndex: Writable<number[]> = writable([]);

export const MachinesData: Writable<iMachineData> = writable({} as iMachineData);
export const NFTs: Writable<iAccountNFT[]> = writable([]);
export const NFTContracts: Writable<Record<number, iAccountNFTAttachment[]>> = writable({});

export const BalanceCollection = writable([]);

export const ForwardToGroupName = writable('');

export const NFTPerformance = writable({} as any);
// export const FetchInterval = writable(30);

interface getAccountsOptions {
	pinned?: number;
	filters: tDashboardGroupFilters;
	includeBalance: boolean;
	accountIDs: number[];
	forceRerender: boolean;
	loader: boolean;
	returnIncludingSubAccounts: boolean;
	cache: boolean;
	forceNewCache: boolean;
	cacheMaxAgeSeconds?: number;
}
export const getAccounts = async (options: Partial<getAccountsOptions> = {}) => {
	const _permissions = get(permissions);
	const defaultOptions = {
		forceRerender: false,
		loader: false,
		returnIncludingSubAccounts: false,
		cache: false,
		forceNewCache: false,
		cacheMaxAgeSeconds: 60 * 60
	};
	const combinedOptions = { ...defaultOptions, ...options };

	const payload = {
		includeBalance: options.includeBalance ?? false,
		accountIDs: options.accountIDs ?? undefined,
		...options.filters,
		pinned: options.pinned !== undefined ? options.pinned : undefined
	};
	const request = await fetch.POSTJSONSILENT('getAccounts', { includeBalance: false }, { ...combinedOptions });
	if (request.ok) {
		const res: { accounts: iAccountView3[] } = await request.json();
		const d = await processAccounts(res.accounts);
		if (!d) return [];
		accountsLength = d.length;
		const as: iAccountView3[] = [];
		const accountsTokensList: string[] = [];
		for (const account of d) {
			if (account.nftStore) {
				account.isPaymentAllowed = false;
				account.isTransferAllowed = false;
				account.isDepositAllowed = false;
			}
			if (account.subAccounts && account.subAccounts.length) {
				for (const sub of account.subAccounts) {
					as.push(sub);
					if (sub.coins[0]?.coinCode && !accountsTokensList.includes(sub.coins[0]?.coinCode)) {
						accountsTokensList.push(sub.coins[0].coinCode);
					}
				}
			} else {
				as.push(account);
				if (account.coins[0]?.coinCode && !accountsTokensList.includes(account.coins[0]?.coinCode)) {
					accountsTokensList.push(account.coins[0].coinCode);
				}
			}
		}
		await storeUpdate(accountsTokens, accountsTokensList.sort());

		if (options.forceRerender) {
			updateStore.store = accounts;
			updateStore.value = [];
			await updateStore.update();
		}
		updateStore.store = accounts;
		updateStore.value = d;
		await updateStore.update();
		updateStore.store = accountsIncludingSub;
		updateStore.value = as;
		await updateStore.update();

		if (_permissions?.settingsData?.customer && _permissions.settingsData.customer.allowGasReplenish === false) {
			const _accountsGasMatrix = new AccountsGasMatrix();
			if (options.forceNewCache) {
				_accountsGasMatrix.gasBalancesRequest(as);
			}
		}

		if (combinedOptions.forceNewCache || combinedOptions.forceRerender) {
			const dashboardGroups = new DashboardGroups();
			await dashboardGroups.initGroups();
		}
		return options.returnIncludingSubAccounts ? as : d;

		// if (!payload.includeBalance && !payload.accountIDs) {
		// 	if (options.forceRerender) {
		// 		updateStore.store = accounts;
		// 		updateStore.value = [];
		// 		await updateStore.update();
		// 	}
		// 	updateStore.store = accounts;
		// 	updateStore.value = d;
		// 	await updateStore.update();
		// 	updateStore.store = accountsIncludingSub;
		// 	updateStore.value = as;
		// 	await updateStore.update();

		// 	if (!_permissions.settingsData.customer.allowGasReplenish) {
		// 		const _accountsGasMatrix = new AccountsGasMatrix();
		// 		if (options.forceNewCache) {
		// 			_accountsGasMatrix.gasBalancesRequest(as);
		// 		}
		// 	}
		// 	return options.returnIncludingSubAccounts ? as : d;
		// } else {
		// 	updateStore.store = accountsWithBalance;
		// 	updateStore.value = d;
		// 	await updateStore.update();
		// 	updateStore.store = accountsWithBalanceIncludingSub;
		// 	updateStore.value = as;
		// 	await updateStore.update();
		// 	return options.returnIncludingSubAccounts ? as : d;
		// }
	} else {
		return [];
	}
};

export const getAccountsBalances = async (config: { accountIDs: number[]; cache?: boolean; cacheMaxAgeSeconds?: number; purgeCache?: boolean }) => {
	let { accountIDs, cache = true, cacheMaxAgeSeconds = 60, purgeCache = false } = config;
	// const _accounts = get(accountsIncludingSub);
	const _accountsWithBalances: Record<number, iAccountView3> = get(accountsWithBalance);
	const nowDatePlusCacheMaxAgeSeconds = new Date().getTime() + cacheMaxAgeSeconds * 1000;
	for (const id of accountIDs) {
		const account = _accountsWithBalances[id];
		// if the account has balance younger than 25 seconds, remove it from the accountIDs array
		if (!purgeCache && account && account._lastPullBalance && account._lastPullBalance > nowDatePlusCacheMaxAgeSeconds) {
			accountIDs.splice(accountIDs.indexOf(id), 1);
		}
	}
	if (!accountIDs.length) {
		return _accountsWithBalances;
	}
	const request = await fetch.POSTJSONSILENT('getAccounts', { includeBalance: true, accountIDs: accountIDs }, { cache: cache, cacheMaxAgeSeconds: cacheMaxAgeSeconds, forceNewCache: purgeCache });
	if (request.ok) {
		const res = await request.json();
		console.log(res);
		const subAccountsSpread: Record<number, iAccountView3> = {};
		if (res && Array.isArray(res.accounts)) {
			const accountsStore = get(accounts);
			const accountsIncludingSubStore = get(accountsIncludingSub);
			for (const account of res.accounts) {
				_accountsWithBalances[account.id] = account;
				_accountsWithBalances[account.id]._lastPullBalance = new Date().getTime();
				if (account.subAccounts && account.subAccounts.length) {
					for (const sub of account.subAccounts) {
						subAccountsSpread[sub.id] = sub;
						let index = accountsIncludingSubStore.findIndex((a) => a.id === sub.id) ?? -1;
						if (index !== -1) {
							accountsIncludingSubStore[index] = sub;
						}
					}
				}
				const accountsStoreIndex = accountsStore.findIndex((a) => a.id === account.id);
				if (accountsStoreIndex !== -1) {
					if (accountsStore[accountsStoreIndex]) {
						accountsStore[accountsStoreIndex] = account;
					}
				}

				const accountsIncludingSubStoreIndex = accountsIncludingSubStore.findIndex((a) => a.id === account.id);
				if (accountsIncludingSubStoreIndex !== -1) {
					const acc = accountsIncludingSubStore[accountsIncludingSubStoreIndex];
					if (acc && !account.multiCoin && !account.nftStore) {
						accountsIncludingSubStore[accountsIncludingSubStoreIndex] = account;
					}
				}
			}
			await storeUpdate(accountsWithBalance, _accountsWithBalances, { replace: true });
			await storeUpdate(subAccountsWithBalance, subAccountsSpread, { replace: true });
			await storeUpdate(accounts, accountsStore, { replace: true });
			await storeUpdate(accountsIncludingSub, accountsIncludingSubStore, { replace: true });
		}
		return _accountsWithBalances;
	}
};

export const AccountsBalancesClearCache = async () => {
	console.log('AccountsBalancesClearCache');
	await purgeCacheByEndpoint('getAccounts');
	await storeUpdate(accountsWithBalance, {}, { replace: true });
	await storeUpdate(subAccountsWithBalance, {}, { replace: true });
};

export const processAccounts = async (accounts: iAccountView3[]) => {
	const _AccountsInterface = get(AccountsInterface);
	_AccountsInterface.objects.availableAssets = [];
	const coinsArray: string[] = [];

	_AccountsInterface.objects.accounts = accounts;

	if (!_AccountsInterface.objects?.accounts) return;

	_AccountsInterface.objects.accounts.sort((a, b) => {
		//push all accounts that approveDate startsWith 000 to the end of the array
		if (a.approveDate && a.approveDate.toString().startsWith('000')) return 1;
		if (b.approveDate && b.approveDate.toString().startsWith('000')) return -1;
		return 0;
	});

	let index = 0;
	for (const a of _AccountsInterface.objects.accounts) {
		a.showSubAccounts = true; // currently showing subs, add logic to hide >3 later... add to accounts object to be used to toggle sub accounts on multi wallet accounts
		a._ui_index = index;

		if (a.typeName) {
			a['typeAccount'] = a.typeName.toLowerCase().replace(Regex.Space(), '').trim();
			if (!_AccountsInterface.objects.availableAccTypes.includes(a['typeAccount'])) {
				_AccountsInterface.objects.availableAccTypes.push(a['typeAccount']);
			}
			if (a.nftStore) {
				a.typeName = 'Mining Machines';
				const nfts = a.nfts;
				const listOfCoinsInSubAccounts: Record<string, { pendingBalance: number; pendingBalanceFiat: number }> = {};
				if (nfts && nfts.length > 0) {
					for (const sub of a.subAccounts) {
						if (sub.coins[0]) {
							if (!listOfCoinsInSubAccounts[sub.coins[0].coinCode]) {
								listOfCoinsInSubAccounts[sub.coins[0].coinCode] = { pendingBalance: 0, pendingBalanceFiat: 0 };
							}
						}
					}
					for (const nft of nfts) {
						for (const pendingBalance of nft.pendingBalances) {
							const matchedSubAccCoin = listOfCoinsInSubAccounts[pendingBalance.coinCode];
							if (matchedSubAccCoin) {
								matchedSubAccCoin.pendingBalance += pendingBalance.balance;
								matchedSubAccCoin.pendingBalanceFiat += pendingBalance.balanceFiat;
							}
						}
					}
					_AccountsInterface.objects.machinesPendingBalances = listOfCoinsInSubAccounts;
				}
			}

			a._coins = [];
			if (a.multiCoin || a.nftStore) {
				let sumMultiCoins = 0;
				let coinsWithDates: Array<{ coinCode: string; lastTransactionDate: Date }> = [];
				for (const sub of a.subAccounts) {
					if (a.multiCoin && sub.coins[0].balanceFiat) {
						sumMultiCoins += sub.coins[0].balanceFiat;
					}

					coinsWithDates.push({
						coinCode: sub.coins[0].coinCode,
						lastTransactionDate: new Date(sub.lastTransactionDate)
					});
				}
				if (a.multiCoin) {
					a.balanceFiat = sumMultiCoins;
				}
				coinsWithDates.sort((a, b) => b.lastTransactionDate.getTime() - a.lastTransactionDate.getTime());
				a._coins = coinsWithDates.map((item) => item.coinCode);
			}

			if (a['typeAccount'] != 'apiconnector' && a.coins && a.coins.length > 0) {
				for (const c of a.coins) {
					if (!coinsArray.includes(c['coinCode'])) {
						_AccountsInterface.objects.availableAssets.push(c);
						coinsArray.push(c['coinCode']);
					}
					if (!a.multiCoin && !a.nftStore) {
						a._coins.push(c['coinCode']);
					}
				}
			}
		}
		// if (a.balanceFiat) {
		// 	_AccountsInterface.objects.accountsTotalIncludingHidden += a.balanceFiat;
		// 	if (a.favorite) {
		// 		_AccountsInterface.objects.accountsTotal += a.balanceFiat;
		// 	}
		// }

		index++;
	}

	updateStore.store = availableAssets;
	updateStore.value = _AccountsInterface.objects.availableAssets;
	await updateStore.update();
	updateStore.store = AccountsInterface;
	updateStore.object = 'objects';
	updateStore.value = _AccountsInterface.objects;
	await updateStore.update();

	return _AccountsInterface.objects.accounts;
};

/* ACCOUNTS SERVICES */
/* ACCOUNTS SERVICES */
/* ACCOUNTS SERVICES */

export class AccountsGasMatrix {
	gasBalancesMatrix: Record<number, iGasBalance> = {};
	getGasBalances = async (appIDs: number[]) => {
		const request = await fetch.POSTJSONSILENT('GetGasBalance', { appIDs: appIDs }, { cache: true, cacheMaxAgeSeconds: 5 });
		if (request.ok) {
			const res: iGetGasBalanceResult = await request.json();
			return res;
		}
		return { balances: [] };
	};

	gasBalancesRequest = async (accounts: iAccountView3[]) => {
		const appIDs = accounts.filter((a) => a.gasReplenishPossible).map((a) => a.appID);
		let balancesMap: Record<number, iGasBalance> = {};
		balancesMap = appIDs.reduce(
			(acc, curr) => {
				acc[curr] = { appID: curr, network: '', coinCode: '', coinBalance: 0, fiatBalance: 0, status: 'pending', success: false } as iGasBalance;
				return acc;
			},
			{} as Record<number, iGasBalance>
		);
		await storeUpdate(GasBalancesInterface, balancesMap, { replace: true });

		let response;
		if (appIDs.length <= 20) {
			response = await this.getGasBalances(appIDs);
			if (response && Array.isArray(response.balances)) {
				balancesMap = response.balances.reduce(
					(acc, curr) => {
						acc[curr.appID] = curr;
						return acc;
					},
					{} as Record<number, iGasBalance>
				);
			}
			await storeUpdate(GasBalancesInterface, balancesMap, { replace: true });
		} else {
			const runs = Math.ceil(appIDs.length / 20);
			for (let i = 0; i < runs; i++) {
				const runAppIDs = appIDs.slice(i * 20, (i + 1) * 20);
				const runResponse = await this.getGasBalances(runAppIDs);
				if (runResponse && Array.isArray(runResponse.balances)) {
					runResponse.balances.forEach((balance) => {
						balancesMap[balance.appID] = balance;
					});
				}
				await storeUpdate(GasBalancesInterface, balancesMap, { replace: true });
			}
		}
	};
}
export const GasBalancesInterface: Writable<Record<number, iGasBalance>> = writable({});

export class Accounts {
	TransferRules = new TransferRules();
	accInfo = get(accountInformation);
	filterKey = (this.accInfo && this.accInfo['firstName'] ? this.accInfo['firstName'] : '') + (this.accInfo && this.accInfo['customerName'] ? this.accInfo['customerName'] : '_filters');
	dashboardGroups = new DashboardGroups();

	favoriteAccount = async (account: iAccountView3) => {
		if (account.subAccounts?.length) {
			let subAccounts: iAccountView3[] = [];
			account.favorite = !account.favorite;
			for (const sub of account.subAccounts) {
				sub.favorite = !sub.favorite;
				sub.status = 3; // update date Enum eStatus;
				subAccounts.push(sub);
			}
			await fetch.POSTJSONSILENT('saveAccountBulk', { data: subAccounts });
			// Retrieve the main accounts array and update it
			const _accounts = get(accounts);
			const accountIndex = _accounts.findIndex((i) => i.id === account.id);

			if (accountIndex !== -1) {
				_accounts[accountIndex] = account; // Replace the old account with the updated one
			}

			// Update the store with the modified accounts array
			updateStore.store = accounts;
			updateStore.value = _accounts;
			await updateStore.update();

			await getAccounts({ cache: true, forceRerender: true, loader: true, forceNewCache: true });
			await this.dashboardGroups.initGroups();
		} else {
			if (!account.id) return;
			const _accounts: iAccountView3[] = get(accounts);
			const currentObject = _accounts;
			const currentState = account.favorite;
			const accound_id = account.id;
			account.favorite = !currentState;
			account.status = 3; // update date Enum eStatus;
			const findIndex = currentObject.findIndex((a: iAccountView3) => a.id == accound_id);
			currentObject[findIndex] = { ...account };
			await fetch.POSTJSONSILENT('saveAccount', { data: account });
			updateStore.store = accounts;
			updateStore.value = currentObject;
			await updateStore.update();

			await getAccounts({ cache: true, forceRerender: true, loader: true, forceNewCache: true });
			await this.dashboardGroups.initGroups();
		}

		await this.dashboardGroups.handleGroupSelect(undefined, true);
	};

	sortAccounts = async (AccountsInterfaceAccounts: string[]) => {
		const _accounts: iAccountView3[] = get(accounts);
		const accountsStore: iAccountView3[] = clone(_accounts);
		const ids = AccountsInterfaceAccounts.length ? AccountsInterfaceAccounts : [];
		await fetch.POSTJSONSILENT('saveAccountSortOrder', { IDs: ids }, { singleInstance: true });

		const result: (number | iAccountView3)[] = accountsStore
			.map(function (item: iAccountView3) {
				const n = ids.indexOf(String(item.id));
				ids[n] = '';
				return [n, item];
			})
			.sort()
			.map(function (j: (number | iAccountView3)[]) {
				return j[1];
			});

		return result;
	};

	details = async (account: iAccountView3 | undefined) => {
		const _accounts: iAccountView3[] = get(accounts);
		if (account) {
			if (account.multiCoin || (account.nftStore && !account.subAccount)) {
				const accountIndex = _accounts.findIndex((a: iAccountView3) => a.id === account.id);
				if (accountIndex > -1) {
					_accounts[accountIndex].showSubAccounts = !_accounts[accountIndex].showSubAccounts;
					updateStore.store = accounts;
					updateStore.value = _accounts;
					await updateStore.update();
				}
			} else {
				const _AccountsInterface = get(AccountsInterface);
				const obj: iAccountView3 = clone(account);
				// if (obj.nfts && obj.nfts.length > 0) {
				// 	// let _NFTs: iAccountNFT[] = get(NFTs); WHY IS THIS HERE?
				// 	const _NFTs = obj.nfts;
				// 	if (_NFTs.length == 1) {
				// 		_NFTs[0]['expand'] = true;
				// 	}
				// 	updateStore.store = NFTs;
				// 	updateStore.value = _NFTs;
				// 	await updateStore.update();
				// }

				_AccountsInterface.objects.detailsData = obj;
				_AccountsInterface.objects.details = true;
				await storeUpdate(AccountsInterface, { objects: _AccountsInterface.objects }, { replace: false });
			}
		}
	};

	detailsClose = async () => {
		const _AccountsInterface = get(AccountsInterface);
		const _NFTs: iAccountNFT[] = get(NFTs);
		const _MachinesData = get(MachinesData);
		_AccountsInterface.objects.detailsData = {} as iAccountView3;
		_AccountsInterface.objects.details = false;
		await storeUpdate(AccountsInterface, { objects: _AccountsInterface.objects }, { replace: false });

		if (_NFTs.length > 0) {
			updateStore.store = NFTs;
			updateStore.value = [];
			await updateStore.update();
		}
		if (_MachinesData) {
			updateStore.store = MachinesData;
			updateStore.value = {} as iMachineData;
			await updateStore.update();
		}
	};

	deleteApp = async (account: iAccountView3, settings = false, confirmed = false) => {
		const _permissions = get(permissions);
		if (!_permissions.wallets) {
			recurringModals.noPermissions();
			return;
		}
		if (account && account.balanceFiat > 0 && account.type === eAccountType.StorageWallet && (account.isTransferAllowed || account.isCreditAccount || account.isPaymentAllowed)) {
			modal.modalKind = 'error';
			modal.modalOpen = true;
			modal.modalProps = {
				width: 420
			};
			modal.modalTitle = 'Wallet With Balance!';
			modal.modalText = 'Removing a wallet with balance is not allowed. Please empty the wallet before removing.';
			modal.create();
			return;
		}
		if (confirmed) {
			if (!account.multiCoin) {
				const delRes = await fetch.POSTJSON('saveAccount', { data: { id: account.id, status: 4 } });
				if (delRes.ok) {
					let coldWalletID = account.coldStorageID;
					if (coldWalletID) {
						await MPCKeysDelete(coldWalletID);
					}

					await getAccounts({ forceRerender: true, loader: true, cache: true, forceNewCache: true });
					await this.dashboardGroups.initGroups();
					if (settings) {
						const ac = new AccountSettings();
						await ac.initManagePage();
					}
				}
			} else {
				const subs: iAccountView3[] = [];
				for (const sub of account.subAccounts) {
					sub.status = 4;
					subs.push(sub);
				}
				const delRes = await fetch.POSTJSON('saveAccountBulk', { data: subs });
				if (delRes.ok) {
					const res: iDataItem[] = await delRes.json();
					await getAccounts({ forceRerender: true, loader: true, cache: true, forceNewCache: true });
					await this.dashboardGroups.initGroups();
				}
			}
		} else {
			modal.modalKind = 'warning';
			modal.modalOpen = true;
			if (!account.multiCoin) {
				modal.modalTitle = 'Wallet Deletion';
				modal.modalHTML = `Please confirm that you would like to delete wallet<br> <b><span class='text-muted'>Name:</span> ${
					account.displayNameShort
				}</b><br><b><span class='text-muted'>Balance:</span> ${FormatString.Currency(account.balanceFiat)}</b>`;
			} else {
				modal.modalTitle = 'Multi-coin Wallet Deletion';
				modal.modalHTML = `Please confirm that you would like to delete a multi-coin wallet and all wallets that it contains.<br> <b><span class='text-muted'>Name:</span> ${
					account.displayNameShort
				}</b><br><b><span class='text-muted'>Balance:</span> ${FormatString.Currency(account.balanceFiat)}</b>`;
			}
			modal.modalOnSubmit = () => this.deleteApp(account, settings, true);
			modal.modalCloseOnSubmit = true;
			modal.modalProps = { width: 550, actionText: 'Confirm Deletion' };
			modal.create();
			return;
		}
	};

	filterAsset = async (asset: string) => {
		const _AccountsInterface: AccountsMethods = get(AccountsInterface);

		_AccountsInterface.ui.filters.filteringAssets = false; // helps retrigger svelte html condition
		if (!_AccountsInterface.ui.filters.filterredAssets.includes(asset)) {
			_AccountsInterface.ui.filters.filterredAssets.push(asset);
		} else {
			const index = _AccountsInterface.ui.filters.filterredAssets.indexOf(asset);
			if (index > -1) {
				_AccountsInterface.ui.filters.filterredAssets.splice(index, 1);
			}
		}
		// _AccountsInterface.ui.filterredAssets = _AccountsInterface.ui.filterredAssets; // yangqs
		if (_AccountsInterface.ui.filters.filterredAssets.length > 0) {
			_AccountsInterface.ui.filters.filteringAssets = true;
		} else {
			_AccountsInterface.ui.filters.filteringAssets = false;
		}
		// checkFiltering();
		// console.log(_AccountsInterface.ui.filterredAssets);
		updateStore.store = AccountsInterface;
		updateStore.object = 'objects';
		updateStore.value = _AccountsInterface.objects;
		await updateStore.update();
	};

	clearFilters = async () => {
		const _AccountsInterface = get(AccountsInterface);
		_AccountsInterface.ui.filters = new DashboardFilters();
		storage.remove('dashFilters');
		await storeUpdate(AccountsInterface, { ui: _AccountsInterface.ui }, { replace: false });
		const _DashboardGroupsStore: DashboardGroupsState = get(DashboardGroupsStore);
		_DashboardGroupsStore.groupedAccountsHiddenByIndex = [];
		await storeUpdate(DashboardGroupsStore, _DashboardGroupsStore, { replace: true });
	};

	sortBy = async (sort?: eAccountsSortBy, groupedAccounts?: iAccountView3[] | undefined) => {
		const _AccountsInterface: AccountsMethods = get(AccountsInterface);
		const _DashboardGroupsStore: DashboardGroupsState = get(DashboardGroupsStore);
		if (groupedAccounts) {
			_DashboardGroupsStore.groupedAccounts = groupedAccounts;
		}
		// let _DashboardWallets: iAccountView3[] = get(DashboardWallets);
		if (sort !== undefined) {
			const direction = _AccountsInterface.ui.sortByDirection;
			const currentSort = _AccountsInterface.ui.sortBy;
			if (currentSort === sort && !groupedAccounts) {
				_AccountsInterface.ui.sortByDirection = direction === 'desc' ? 'asc' : 'desc';
			} else {
				_AccountsInterface.ui.sortBy = sort;
			}
			await storeUpdate(AccountsInterface, { ui: _AccountsInterface.ui }, { replace: false });
		}
		sort = _AccountsInterface.ui.sortBy;
		const direction = _AccountsInterface.ui.sortByDirection;
		if (sort == eAccountsSortBy.Balance) {
			_DashboardGroupsStore.groupedAccounts.sort((a, b) => (direction === 'desc' ? b.balanceFiat - a.balanceFiat : a.balanceFiat - b.balanceFiat));
		} else if (sort == eAccountsSortBy.CreateDate) {
			_DashboardGroupsStore.groupedAccounts.sort((a, b) => (direction === 'desc' ? b.id - a.id : a.id - b.id));
		} else if (sort == eAccountsSortBy.FrequentlyUsed) {
			_DashboardGroupsStore.groupedAccounts.sort((a, b) =>
				direction === 'desc'
					? new Date(b.lastTransactionDate).getTime() - new Date(a.lastTransactionDate).getTime()
					: new Date(a.lastTransactionDate).getTime() - new Date(b.lastTransactionDate).getTime()
			);
		} else {
			_DashboardGroupsStore.groupedAccounts.sort((a, b) => (a?._ui_index ?? 0) - (b?._ui_index ?? 0));
		}

		if (groupedAccounts) {
			return _DashboardGroupsStore.groupedAccounts;
		} else {
			await storeUpdate(DashboardGroupsStore, _DashboardGroupsStore, { replace: true });
		}
	};

	removeFilters = () => {
		storage.remove(this.filterKey);
	};

	loadMachineStats = async (nft: iAccountNFT, type: eNftContractTypeResolution = eNftContractTypeResolution.Daily) => {
		let _MachinesData = get(MachinesData);
		const minerData = await this.machineStats(nft.id, type);
		if (minerData?.hashrateData) {
			minerData.scaleMin = Math.min(...minerData.hashrateData);
			minerData.scaleMax = Math.max(...minerData.hashrateData);
		}
		if (minerData) {
			minerData.type = type;
			minerData._typeKey = type;

			_MachinesData[nft.id] = minerData;
			minerData._poolURLsContext = [];
			for (let pool of minerData.poolURLs) {
				minerData._poolURLsContext.push({ text: eNFTHarvestDataType[pool.ID], value: pool.ID, onClick: () => window.open(pool.Value, '_blank') });
			}
		}

		updateStore.store = MachinesData;
		updateStore.value = _MachinesData;
		updateStore.update();

		return minerData;
	};

	machineResolution = async (nftID: number, type: eNftContractTypeResolution) => {
		const _MachinesData = get(MachinesData);
		const minerData = await this.machineStats(nftID, type);
		if (minerData) {
			minerData.type = type;
			minerData._typeKey = type;
			_MachinesData[nftID] = minerData;
			minerData._poolURLsContext = [];
			for (let pool of minerData.poolURLs) {
				minerData._poolURLsContext.push({ text: eNFTHarvestDataType[pool.ID], value: pool.ID, onClick: () => window.open(pool.Value, '_blank') });
			}

			await storeUpdate(MachinesData, _MachinesData);
		}
	};

	machineStats = async (nftID: string | number, type: eNftContractTypeResolution = eNftContractTypeResolution.Daily) => {
		//type  None = 0 Hourly = 1 Daily = 2
		const request = await fetch.POSTJSONSILENT('getNFTStats', { nftID: nftID, type: type }, { cache: true, cacheMaxAgeSeconds: 3600 });
		if (request.ok) {
			const machineStats: iGetNFTStatsResult = await request.json();
			return machineStats;
		} else {
			return undefined;
		}
	};

	// tempAssetsFetchedFlag = false;
	expandMachines = async (id: number, type: eNftContractTypeResolution = eNftContractTypeResolution.Daily, listIndex) => {
		const _NFTs: iAccountNFT[] = get(NFTs);

		let nftIndex = _NFTs.findIndex((i: iAccountNFT) => i.id === id);
		if (_NFTs[nftIndex].expand) {
			_NFTs[nftIndex].expand = false;
		} else {
			// const request = await fetch.POSTJSON('GetNFTs', { includeAssset: true, id: id }, { cache: true, cacheMaxAgeSeconds: 60 * 5 });
			const request = await fetch.POSTJSONSILENT('getNFTStats', { nftID: id, type: type, includeAssets: true }, { cache: true, cacheMaxAgeSeconds: 3600 });
			let nftIncludingAssets: Array<iAccountNFTAsset> = [];
			if (request.ok) {
				let r = await request.json();
				nftIncludingAssets = r.workers;
				// this.tempAssetsFetchedFlag = true;
			}

			for (const nft of _NFTs) {
				nft.expand = false;
			}

			if (_NFTs[nftIndex]) {
				_NFTs[nftIndex].expand = true;
				_NFTs[nftIndex].assets = nftIncludingAssets;
			}
		}

		await storeUpdate(NFTs, _NFTs);
	};

	getNFTContracts = async (nft: iAccountNFT) => {
		const id = nft.id;
		const _NFTContracts: Record<number, iAccountNFTAttachment[]> = get(NFTContracts);
		if (_NFTContracts && _NFTContracts[id]) {
			return _NFTContracts[id];
		}

		const request = await fetch.POSTJSONSILENT('getNFTDocument', { id: id, type: 1, anotherOwner: false }, { cache: true, cacheMaxAgeSeconds: 3600 });
		if (request.ok) {
			const res: iAccountNFTAttachment[] = await request.json();
			_NFTContracts[id] = res;

			updateStore.store = NFTContracts;
			updateStore.value = _NFTContracts;
			updateStore.update();

			return res;
			// let contract = await request.text();
			// generatePDFfromBlob(contract, `Contract ${id}`);
		}
	};

	getNFTContract = async (nft: iAccountNFT, id: string) => {
		const _NFTContracts: Record<number, iAccountNFTAttachment[]> = get(NFTContracts);
		const _NFT = _NFTContracts[nft.id];
		if (_NFT && _NFT.length) {
			const contract = _NFT.filter((i: iAccountNFTAttachment) => i.id.toString() === id);
			if (contract.length) {
				generatePDFfromBlob(contract[0].data, `Contract ${id}`);
			}
		}
	};

	currentMinWithdraw = 0;
	changeMinWithdraw = (nftIndex: number) => {
		const _permissions = get(permissions);
		if (!_permissions.wallets) {
			recurringModals.noPermissions();
			return;
		}
		const _AccountsInterface = get(AccountsInterface);
		const _NFTs: iAccountNFT[] = get(NFTs);
		_AccountsInterface.modals.NFTModal.modalOpen = true;
		_AccountsInterface.modals.NFTModal.nftIndex = nftIndex;

		this.currentMinWithdraw = _NFTs[nftIndex].poolMinWithdrawAmount;

		updateStore.store = AccountsInterface;
		updateStore.object = 'modals';
		updateStore.value = _AccountsInterface.modals;
		updateStore.update();
	};

	modifyMinWithdrawal = async (nftID: string | number, amount: number, coinCode: string) => {
		const _permissions = get(permissions);
		if (!_permissions.wallets) {
			recurringModals.noPermissions();
			return;
		}
		const request = await fetch.POSTJSON('saveNFTWithdrawAmount', { nftID, amount });
		if (request.ok) {
			this.currentMinWithdraw = amount;
			modal.modalKind = 'success';
			modal.modalOpen = true;
			modal.modalTitle = 'Payment Modified';
			modal.modalText = `Auto withdrawal amount set to ${amount} ${coinCode}`;
			modal.create();
		}
	};

	modifyNFTPaymentsAccount = async (nft: iAccountNFT, account: iAccountView3) => {
		const _permissions = get(permissions);
		if (!_permissions.wallets) {
			recurringModals.noPermissions();
			return;
		}
		const _accounts: iAccountView3[] = get(accounts);
		let selectedID = 0;
		const accountID = account.id; // NEEDS TO PULL NEW ACCOUNT TO MAKE SURE IT HAS THE LATEST NFT PAYING ACCOUNT ID
		const refreshedAccount: iAccountView3[] = _accounts.filter((i: iAccountView3) => i.id === accountID);
		if (!refreshedAccount.length) return;
		const refreshedAccountFirstItem = refreshedAccount[0];
		const accountNFT: iAccountNFT = refreshedAccountFirstItem.nfts.find((i) => i.id === nft.id) as iAccountNFT;
		// let first_accountNFT = accountNFT[0];

		if (accountNFT && accountNFT['owners'] && accountNFT['owners'][0] !== undefined && accountNFT['owners'][0].paymentAccountID) {
			selectedID = accountNFT['owners'][0].paymentAccountID;
		}
		debugger;

		// message if forwarded to wallet doesn't allow transfers, warn a user that they can't set the paying wallet to automatic
		let message = '';
		const _AppSettingsInterface = get(AppSettingsInterface);
		const app = await getApp(account.appID);
		const forwardedToWalletID = app ? app.forwardToGroupID : 0;
		const forwardedToWallet = _accounts.find((i) => i.GroupID === forwardedToWalletID);
		if (selectedID === 0 && (!forwardedToWallet || (forwardedToWallet && !forwardedToWallet.isTransferAllowed))) {
			message = "Paying wallet can't be set to automatic if auto-forwarding is set to a wallet that does not allow transfers (read only wallet).";
		}

		multiUpdateStore.store = AccountsInterface;
		multiUpdateStore.set = [
			{ object: 'modals.modifyNFTPayments.open', value: true },
			{ object: 'modals.modifyNFTPayments.selectedID', value: selectedID },
			{ object: 'modals.modifyNFTPayments.message', value: message },
			{ object: 'modals.modifyNFTPayments.owners', value: accountNFT && accountNFT['owners'] && accountNFT['owners'].length ? accountNFT['owners'] : [] }
		];
		multiUpdateStore.update();
	};

	saveNFTPaymentsAccount = async (account: iAccountView3 | undefined) => {
		const _AccountsInterface = get(AccountsInterface);
		const request = await fetch.POSTJSON('saveNFTPaymentAccount', {
			paymentAccountID: _AccountsInterface.modals.modifyNFTPayments.selectedID,
			mappingID: _AccountsInterface.modals.modifyNFTPayments.owners[0].mappingID
		});
		if (request.ok) {
			await getAccounts({ cache: true, forceNewCache: true });
			await this.dashboardGroups.initGroups();

			recurringModals.hellobar_success({ open: true, title: 'Payment destination has been changed successfully', type: 'success' });

			multiUpdateStore.store = AccountsInterface;
			multiUpdateStore.set = [
				{ object: 'modals.modifyNFTPayments.open', value: false },
				{ object: 'modals.modifyNFTPayments.selectedID', value: _AccountsInterface.modals.modifyNFTPayments.selectedID }
			];
			multiUpdateStore.update();
			await this.details(account);
		}
	};

	transferFromAccount = (id: string | number) => {
		// important timeout for other potential reoutes to resolve
		setTimeout(() => {
			gotoAdvanced('/payments', { type: 'transfer', source: id });
		}, 150);
	};
	transferToAccount = (id: string | number) => {
		// important timeout for other potential reoutes to resolve
		setTimeout(() => {
			gotoAdvanced('/payments', { type: 'transfer', destination: id });
		}, 150);
	};
	payFromAccount = (id: string | number) => {
		// important timeout for other potential reoutes to resolve
		setTimeout(() => {
			gotoAdvanced('/payments', { type: 'pay', source: id });
		}, 150);
	};

	generateAccountContextItems = (account: iAccountView3, advancedMode = false) => {
		const a = account;

		let fundCard: iContextItem = a.typeAccount == 'debitcard' ? { text: 'Fund Card', value: '1', onClick: () => gotoAdvanced('/transfer', { d: a.id }) } : null;
		let walletActivity: iContextItem =
			(a.isTransferAllowed || a.typeAccount == 'debitcard' || a.typeAccount == 'bankconnector') && !a.multiCoin && !a.nftStore && a.typeAccount != 'apiconnector'
				? { text: 'Activity', pin: true, icon: 'outline/activity', value: '0', onClick: () => accountActivity(a) }
				: null;
		let payBills: iContextItem = a.isPaymentAllowed && a.balanceFiat > 0 ? { text: 'Pay Bills', value: '1', onClick: () => this.payFromAccount(a.id) } : null;
		let transferFund: iContextItem = a.isTransferAllowed ? { text: 'Transfer Funds', value: '4', onClick: () => this.transferFromAccount(a.id) } : null;
		let depositFunds: iContextItem = a.isDepositAllowed && !a.multiCoin ? { text: 'Deposit Funds', value: '2', onClick: () => this.details(a) } : null;

		let internalBlockchain: iContextItem =
			a.typeAccount != 'bankconnector' && a.typeAccount != 'apiconnector' && a.blockchainInternalURL && a.isBB && !a.isCreditAccount
				? { text: 'Internal Blockchain', value: '5', onClick: () => window.open(a.blockchainInternalURL, '_blank') }
				: null;
		let externalBlockchain: iContextItem =
			a.typeAccount != 'bankconnector' && a.typeAccount != 'apiconnector' && a.blockchainExternalURL && !a.isCreditAccount
				? { text: a.isBB ? 'External Blockchain' : 'View Blockchain', value: '6', onClick: () => window.open(a.blockchainExternalURL, '_blank') }
				: null;

		let pinToDashboard: iContextItem =
			!a.favorite && !a.isDefault && a.typeAccount != 'rewardswallet' && a.type != eAccountType.InterestWalet && !a.subAccount
				? { pin: true, text: 'Pin', icon: 'pin', value: a.id, onClick: () => this.favoriteAccount(a) }
				: null;
		let unpinFromDashboard: iContextItem =
			a.favorite && !a.isDefault && a.typeAccount != 'rewardswallet' && a.type != eAccountType.InterestWalet && !a.subAccount
				? { pin: true, text: 'Unpin', icon: 'pin-unset', value: a.id, onClick: () => this.favoriteAccount(a) }
				: null;
		let editWallet: iContextItem = !a.isCreditAccount && !a.subAccount ? { pin: true, text: 'Edit', icon: 'pencil-square-o', value: a.id, onClick: () => accountEdit(a) } : null;
		let setAutoTransfer: iContextItem =
			(a.type == eAccountType.IncomeWallet || a.type == eAccountType.StorageWallet) && !a.isCreditAccount && !a.subAccounts?.length && !a.coldStorageID
				? { text: 'Set Auto-Transfer', value: a.id, onClick: () => this.TransferRules.newTransferRule(a) }
				: null;
		let recoverWallet: iContextItem = a.coldStorageID && a.recoveryAvailable ? { text: 'Recover', value: a.id, onClick: () => MPCWalletRecoverInit(a) } : null;
		let mpcOptions: iContextItem = a.coldStorageID ? { text: 'Validate MPC Key', value: a.id, onClick: () => get(MPCKeyValidationStore).init(account) } : null;
		let deleteWallet: iContextItem = a.isRemoveAllowed ? { pin: true, text: 'Delete', icon: 'trash-o', value: a.id, onClick: () => this.deleteApp(a), class: 'text-danger' } : null;

		let SEPARATOR: {} | undefined = {};

		// prevent wallet features if wallet not approved by admin yet
		if (String(a.approveDate).startsWith('000')) {
			fundCard = null;
			walletActivity = null;
			payBills = null;
			transferFund = null;
			depositFunds = null;
			internalBlockchain = null;
			externalBlockchain = null;
			SEPARATOR = undefined;
		}

		const items = [
			fundCard,
			walletActivity,
			payBills,
			transferFund,
			depositFunds,
			internalBlockchain,
			externalBlockchain,
			SEPARATOR,
			pinToDashboard,
			unpinFromDashboard,
			editWallet,
			setAutoTransfer,
			recoverWallet,
			deleteWallet,
			mpcOptions
		];

		return items;
	};

	generateSubAccountContextItems = (account: iAccountView3, advancedMode = false) => {
		const sub = account;
		const items = [
			// sub.typeAccount != "apiconnector" ? {text: "Account Overview", value: "0", onClick: () => core.details(sub)} : null,
			sub.typeAccount != 'apiconnector' ? { text: 'Wallet Activity', value: '0', onClick: () => accountActivity(sub) } : null,
			sub.isPaymentAllowed && sub.balanceFiat > 0 ? { text: 'Pay Bills', value: '1', onClick: () => this.payFromAccount(sub.id) } : null,
			sub.isDepositAllowed ? { text: 'Deposit Funds', value: '2', onClick: () => this.details(sub) } : null,
			sub.isTransferAllowed ? { text: 'Transfer Funds', value: '4', onClick: () => this.transferFromAccount(sub.id) } : null,
			sub.typeAccount != 'bankconnector' && sub.typeAccount != 'apiconnector' && sub.blockchainInternalURL && sub.isBB
				? {
						text: 'Internal Blockchain',
						value: '5',
						onClick: () => window.open(sub.blockchainInternalURL, '_blank')
					}
				: null,
			sub.typeAccount != 'bankconnector' && sub.typeAccount != 'apiconnector' && sub.blockchainExternalURL
				? {
						text: sub.isBB ? 'External Blockchain' : 'View Blockchain',
						value: '6',
						onClick: () => window.open(sub.blockchainExternalURL, '_blank')
					}
				: null,
			{},
			(sub.type == eAccountType.IncomeWallet || sub.type == eAccountType.StorageWallet) && !sub.isCreditAccount
				? { text: 'Set Auto-Transfer', value: sub.id, onClick: () => this.TransferRules.newTransferRule(sub) }
				: null,

			sub.isRemoveAllowed ? { text: 'Delete Wallet', value: sub.id, onClick: () => this.deleteApp(sub, advancedMode), class: 'text-danger' } : null
		];
		return items;
	};

	collectBalances = async () => {
		const _accountsIncludingSub: iAccountView3[] = get(accountsIncludingSub);
		const collectArray: Record<string, iDashboardCollectBalances> = {};

		let totalBalanceFiat = 0;

		for (const wallet of _accountsIncludingSub) {
			if (wallet && Array.isArray(wallet.coins) && wallet.coins.length) {
				for (const walletCoin of wallet.coins) {
					if (walletCoin && walletCoin.balanceFiat > 0) {
						if (!collectArray[walletCoin.coinCode]) {
							collectArray[walletCoin.coinCode] = {
								balanceFiat: 0,
								balanceCoin: 0
							};
						}
						const bFiat = walletCoin.balanceFiat;
						const bCoin = walletCoin.balanceCoin;
						collectArray[walletCoin.coinCode] = {
							balanceFiat: round(collectArray[walletCoin.coinCode]['balanceFiat'] + bFiat, 2),
							balanceCoin: round(collectArray[walletCoin.coinCode]['balanceCoin'] + bCoin, 6)
						};

						totalBalanceFiat = round(totalBalanceFiat + bFiat, 2);
					}
				}
			}
		}

		for (const coin of Object.keys(collectArray)) {
			if (collectArray && collectArray[coin]) {
				let percentage = round((collectArray[coin]['balanceFiat'] / totalBalanceFiat) * 100, 0);
				const percentageAccurate = round((collectArray[coin]['balanceFiat'] / totalBalanceFiat) * 100, 2);
				if (percentage === 0) percentage = 0.1;
				if (percentage === 100) percentage = 99.9;
				collectArray[coin]['percentOfTotalRounded'] = percentage;
				collectArray[coin]['percentOfTotal'] = percentageAccurate;
			}
		}

		const sorted: { coin: string; balance: iDashboardCollectBalances }[] = [];
		for (const coin in collectArray) {
			sorted.push({ coin: coin, balance: collectArray[coin] });
		}

		sorted.sort(function (a, b) {
			if (a['balance']['percentOfTotal'] && b['balance']['percentOfTotal']) {
				return b['balance']['percentOfTotal'] - a['balance']['percentOfTotal'];
			}
			return 0;
		});

		await storeUpdate(BalanceCollection, sorted, { replace: true });
		return collectArray;
	};
}

export class GasReplenishWalletModify {
	open: boolean = false;
	wallet: iAccountView3;
	gasReplenishAppID: number;
	gasReplenishAppGroupID: number;
	availableWallets: iAccountView3[] = []; // all wallets but filter by ETH network

	constructor() {
		this.open = false;
		this.wallet = {} as iAccountView3;
		this.gasReplenishAppID = 0;
		this.gasReplenishAppGroupID = 0;
		this.availableWallets = [];
	}

	openModal = async (wallet: iAccountView3) => {
		this.open = true;
		this.wallet = wallet;
		this.gasReplenishAppID = wallet.gasReplenishAppID;
		const availableAccounts = get(accounts).filter((i) => i.coins?.length && i.coins[0].network == 'ETH' && i.id !== wallet.id);
		this.availableWallets = availableAccounts;
		console.log(this.availableWallets);
		await storeUpdate(GasReplenishWalletModifyInterface, this, { replace: true });
	};

	clear = async () => {
		this.open = false;
		this.wallet = {} as iAccountView3;
		this.gasReplenishAppID = 0;
		this.gasReplenishAppGroupID = 0;
		this.availableWallets = [];
		await storeUpdate(GasReplenishWalletModifyInterface, this, { replace: true });
	};

	saveAccount = async (account: iAccountView3) => {
		const _dashboardGroups = new DashboardGroups();
		const _GasReplenishWalletModifyInterface = get(GasReplenishWalletModifyInterface);
		const accountSettings = new AccountSettings();
		await updateAppFromAccount(account, { gasReplenishAppID: _GasReplenishWalletModifyInterface.gasReplenishAppID, gasReplenishAppGroupID: _GasReplenishWalletModifyInterface.gasReplenishAppGroupID });
		await getAccounts();
		await _dashboardGroups.initGroups();
		await this.clear();
		await recurringModals.hellobar_success({ open: true, type: 'success', title: 'Gas Replenish Wallet Updated' });
	};
}
export const GasReplenishWalletModifyInterface = writable(new GasReplenishWalletModify());

/* TRANSACTIONS SERVICES */
/* TRANSACTIONS SERVICES */
/* TRANSACTIONS SERVICES */
type tTransactionsPayload = {
	walletAddress?: string;
	accountID?: number;
	days?: number;
	clearCache?: boolean;
	coinCode?: string;
	onErrorClose?: () => void | Promise<void>;
};
export class Transactions {
	permissions = get(permissions);
	getTransactions = async (config?: tTransactionsPayload) => {
		const _AccountsInterface = get(AccountsInterface);
		const _route = get(route);
		const _MPCSystemInterface = get(MPCSystemInterface);
		let toDate, fromDate;
		if (!config) config = { walletAddress: '', days: 30, clearCache: false };
		if (!config.days) config.days = 30;
		if (!_route.isDashboard && !_MPCSystemInterface?.signature?.signingInProgress && !config.walletAddress) {
			return undefined;
		}
		const tObject: iDashboardTransactions = {
			recent: [],
			pending: [],
			transactions: [],
			firstItem: {} as Transactions.TransactionViewDash,
			transactionsExist: false,
			processed: false,
			timestamp: new Date().valueOf(),
			nextUpdate: 30,
			lastOutgoingDate: new Date(),
			lastIncomingDate: new Date(),
			lastOutgoingAccountID: 0,
			lastIncomingAccountID: 0,
			erroredTXs: []
		};
		if (config.walletAddress) {
			toDate = new Date();
			fromDate = new Date();
			fromDate = new Date(fromDate.setDate(toDate.getDate() - config.days));
		}

		if (_AccountsInterface.objects.transactions?.pending.length || _AccountsInterface.objects.transactions?.recent.length) {
			// prevents showing loader skeleton if there are already transactions to avoid flicker
			tObject.processed = true;
		}

		const sendObj: Transactions.GetTransactionsInput = config.walletAddress
			? { walletAddress: config.walletAddress, fromDate: fromDate, toDate: toDate, coinCode: config.coinCode, qboSyncStatus: -1 }
			: { recentOnly: true };

		const errorHandle = config.onErrorClose ? { onErrorClose: config.onErrorClose } : undefined;

		const request = await fetch.POSTJSONSILENT('GetTransactions', sendObj, { cache: true, cacheMaxAgeSeconds: 5, forceNewCache: config.clearCache, errorHandler: errorHandle });
		if (request.ok) {
			const transactions: Transactions.GetTransactionsRecentResult = await request.json();
			tObject.recent = [];
			tObject.pending = [];
			tObject.firstItem = transactions.transactions[0];
			tObject.transactions = transactions.transactions;
			tObject.transactionsExist = false;
			tObject.nextUpdate = transactions.nextUpdate;
			tObject.lastOutgoingDate = transactions.lastOutgoingDate;
			tObject.lastIncomingDate = transactions.lastIncomingDate;
			tObject.lastOutgoingAccountID = transactions.lastOutgoingAccountID;
			tObject.lastIncomingAccountID = transactions.lastIncomingAccountID;
			for (const transaction of transactions.transactions) {
				if (transaction.confirmStatus === 2 || transaction.confirmStatus === 3) {
					tObject.recent.push(transaction);
				} else {
					tObject.pending.push(transaction);
					// error test
					// transaction.lastError = 'sd asd jaskd asjdkasjdkasdasjdk';
					// transaction.lastErrorSeverity = 3;

					if (transaction.lastError && transaction.lastErrorSeverity > 2) {
						await nativeNotificationTrigger({
							category: 'transaction',
							kind: 'error',
							id: transaction.id,
							value: transaction.confirmStatus,
							title: `Transaction ID ${transaction.id} Error`,
							body: transaction.displayName + (transaction.lastError ? ' | ' + transaction.lastError : '')
						});
						tObject.erroredTXs.push(transaction);
					}
				}
			}
			tObject.transactionsExist = transactions.transactions.length > 0 ? true : false;
			tObject.processed = true;

			return tObject;
		} else {
			return undefined;
		}
	};

	dashboardRecentTransactions = async (config?: tTransactionsPayload) => {
		if (this.permissions.activity || this.permissions.payment) {
			const transactions = await this.getTransactions(config);
			if (transactions) {
				await storeUpdate(AccountsInterface, { 'objects.transactions': transactions }, { replace: false });
			}
			return transactions;
		} else {
			return undefined;
		}
	};

	cancelTransaction = async (id: string | number) => {
		const _dashboardGroups = new DashboardGroups();
		const request = await fetch.POSTJSONSILENT('SaveTransaction', { ID: id, Cancel: true } as Transactions.SaveTransactionInput);
		if (request.ok) {
			await this.dashboardRecentTransactions({ clearCache: true });
			await getAccounts({ forceRerender: true, loader: true, cache: true, forceNewCache: true });
			await _dashboardGroups.initGroups();
		}
	};

	expediteTransaction = async (id: string | number) => {
		const _dashboardGroups = new DashboardGroups();
		const request = await fetch.POSTJSONSILENT('SaveTransaction', { ID: id, Speed: 10 } as Transactions.SaveTransactionInput);
		if (request.ok) {
			this.dashboardRecentTransactions({ clearCache: true });
			const approvals = new Approvals();
			await approvals.getApprovals(true);
			await _dashboardGroups.initGroups();
		}
	};

	accountDetailsGetTransactions = async (wallet: string, days: number, coinCode?: string) => {
		if (this.permissions.activity || this.permissions.payment) {
			const transactions = await this.getTransactions({ walletAddress: wallet, days: days, coinCode: coinCode });
			await storeUpdate(AccountsInterface, { 'objects.detailsTransactions': { ...transactions } }, { replace: false });
			return transactions;
		} else {
			return undefined;
		}
	};

	goToTransactionDetail = async (data: Transactions.iTransactionView1) => {
		if (!data) return;
		if (data.Account) {
			if (data.Account.address) {
				gotoAdvanced('/activity', { id: data.Account.address, txtID: data.id ? data.id : null });
			} else {
				gotoAdvanced('/activity', { aid: data.Account.id, txtID: data.id ? data.id : null });
			}
		}
	};

	handleGetReceipt = async (data: Transactions.iTransactionView1) => {
		let openModal = false;
		if (data.externalPrivateInvoiceDetails) {
			updateStore.store = AccountsInterface;
			updateStore.object = 'ui.receiptChoiceModal';
			updateStore.value = true;
			updateStore.update();
			openModal = true;
		} else {
			await this.getReceipt(data.externalPrivateInvoiceID);
		}
		return openModal;
	};

	getReceipt = async (id: number, groupItems = true) => {
		const request = await fetch.POSTJSONSILENT('GetReciept', { invoiceID: id, renderHTML: false, groupItems });
		if (request.ok) {
			const invoice = await request.text();
			generatePDFfromBlob(invoice, `Receipt ${id}`);
		}
	};

	helpClick = async (a: iAccountNFTAsset | Transactions.iTransactionView1, reason: string, type: string) => {
		const isITransactionView1 = (a: iAccountNFTAsset | Transactions.iTransactionView1): a is Transactions.iTransactionView1 => {
			return 'fromAddress' in a;
		};

		if (type == 'view' && isITransactionView1(a)) {
			const ticket = {
				id: a.id,
				type: 'viewTicket',
				hideReply: false
			};
			multiUpdateStore.store = AccountsInterface;
			multiUpdateStore.set = [
				{ object: 'modals.HelpDeskModal.open', value: true },
				{ object: 'modals.HelpDeskModal.action', value: type }
				// { object: 'modals.HelpDeskModal.assetId', value: ticket },
			];
			multiUpdateStore.update();

			multiUpdateStore.store = HelpdeskInterface;
			multiUpdateStore.set = [{ object: 'objects', key: 'zammadTicketData', value: ticket }];
			multiUpdateStore.update();
		} else if (type == 'defaultHelp' && isITransactionView1(a)) {
			multiUpdateStore.store = AccountsInterface;
			multiUpdateStore.set = [
				{ object: 'modals.HelpDeskModal.open', value: true },
				{ object: 'modals.HelpDeskModal.action', value: type },
				{ object: 'modals.HelpDeskModal.Id', value: a.id }
			];
			multiUpdateStore.update();

			const transactionDetails = {
				from: a.fromAddress,
				to: a.toAddress,
				id: a.id,
				reason: reason
			};
			multiUpdateStore.store = HelpdeskInterface;
			multiUpdateStore.set = [
				{ object: 'states', key: 'newTicket', value: true },
				{ object: 'ticket', key: 'taskID', value: 2 },
				{ object: 'ticket', key: 'minerInformation', value: 'Transaction ID: ' + a.id + ' (' + reason + ')' },
				{ object: 'objects', key: 'transactionTicketData', value: transactionDetails }
			];
			multiUpdateStore.update();
		} else if (!isITransactionView1(a)) {
			const zammadTicketInfo = {
				name: a.name,
				serial: a.serialNumber,
				minerName: a.minerName,
				reason: reason,
				type: type,
				id: a.id
			};

			multiUpdateStore.store = AccountsInterface;
			multiUpdateStore.set = [
				{ object: 'modals.HelpDeskModal.open', value: true },
				{ object: 'modals.HelpDeskModal.action', value: type }
				// { object: 'modals.HelpDeskModal.assetId', value: zammadTicketInfo },
			];
			multiUpdateStore.update();

			multiUpdateStore.store = HelpdeskInterface;
			multiUpdateStore.set = [
				{ object: 'objects', key: 'zammadTicketData', value: zammadTicketInfo },
				{ object: 'states', key: 'newTicket', value: true },
				{ object: 'states', key: 'zammadGroup', value: true },
				{ object: 'states', key: 'zammadPopup', value: true },
				{ object: 'ticket', key: 'taskID', value: 4 },
				{ object: 'ticket', key: 'assetID', value: a.id },
				{ object: 'ticket', key: 'platform', value: 'Zammad' },
				{ object: 'ticket', key: 'minerInformation', value: a.name + ', S/N: ' + a.serialNumber },
				{ object: 'ticket', key: 'zammadSubCategory', value: 4 }
			];
			multiUpdateStore.update();
		}
	};

	helpClickExit = async (e = 'helpdesk') => {
		const AccountsInterface_ = clone(AccountsInterface);
		const _dashboardGroups = new DashboardGroups();

		if (e == 'helpdesk') {
			const _HelpdeskInterface = get(HelpdeskInterface);
			if (_HelpdeskInterface.states.ticketSubmit) {
				const _AccountsInterface = get(AccountsInterface);
				const _accounts = await getAccounts({ cache: true });
				await _dashboardGroups.initGroups();

				if (_accounts) {
					const accountIndex = _accounts.findIndex((a: iAccountView3) => a.id === _AccountsInterface.objects.detailsData?.id);

					const accClass: Accounts = new Accounts();
					await accClass.details(_accounts[accountIndex]);
				}

				multiUpdateStore.store = HelpdeskInterface;
				multiUpdateStore.set = [{ object: 'states', key: 'ticketSubmit', value: false }];
				multiUpdateStore.update();
			}
		}
		multiUpdateStore.store = AccountsInterface;
		multiUpdateStore.set = [
			{ object: 'modals', key: 'HelpDeskModal', value: { open: false, action: undefined, Id: undefined } },
			{ object: 'modals', key: 'receiptModal', value: { open: false, data: { externalPrivateInvoiceID: undefined, externalPrivateInvoiceDetails: undefined }, id: undefined } }
		];
		multiUpdateStore.update();
	};

	editNote = async (e: any) => {
		multiUpdateStore.store = TransactionsInterface;
		multiUpdateStore.set = [
			{ object: 'modal.transactionID', value: e.ID },
			{ object: 'modal.notes', value: e.notes }
		];
		multiUpdateStore.update();

		const dt = {
			data: e,
			open: true,
			id: e.ID,
			type: 'notes'
		};
		multiUpdateStore.store = AccountsInterface;
		multiUpdateStore.set = [{ object: 'modals', key: 'receiptModal', value: dt }];
		multiUpdateStore.update();
	};
	saveNote = async () => {
		const _TransactionsInterface = get(TransactionsInterface);
		const { transactionID, notes } = _TransactionsInterface.modal;
		const response = await fetch.POSTJSON('SaveTransaction', {
			ID: transactionID,
			Note: notes,
			ChangeNote: true
		} as Transactions.SaveTransactionInput);
		if (response.ok) {
			modal.modalKind = 'success';
			modal.modalTitle = 'Successfully saved!';
			modal.modalOnClose = () => {
				this.helpClickExit('notes');
			};
			_TransactionsInterface.debitTransactions.forEach((item: Transactions.iTransactionView1) => {
				if (item.id === transactionID) {
					item.notes = notes;
				}
			});
			updateStore.store = TransactionsInterface;
			updateStore.value = _TransactionsInterface;
			updateStore.update();
			await this.dashboardRecentTransactions();
		} else {
			modal.modalKind = 'error';
			modal.modalTitle = 'Error occurred';
		}
		modal.modalOpen = true;
		modal.create();
	};
}

const gasObject: iGasObject = {
	gasPrices: undefined,
	activeModal: false
};

export class Gas {
	getGas = async (coinCode: string) => {
		// gasHeatmap endpoint required to pass coinCode as Request Parameter,
		// that's why needed to call with POST method.
		const request = await fetch.POST('gasHeatmap', { coinCode: coinCode }, false);
		if (request.ok) {
			const gas: iGasHeatmap = await request.json();
			gasObject.gasPrices = gas;
			gasObject.activeModal = true;
			return gasObject;
		} else {
			return undefined;
		}
	};
}

export const accountActivity = (object: iAccountView3) => {
	// exchange no activtiy
	// banks and cards = aid
	// wallets = w
	// connector/exchange activity not allowed
	const t = 'id';
	let id = '';
	if (object.typeAccount == 'debitcard' || object.typeAccount == 'bankconnector') {
		// t = 'aid';
		id = object.id.toString();
	} else {
		id = object.address;
	}
	if (id) {
		gotoAdvanced('/activity', { [t]: id });
	} else {
		gotoAdvanced(`/activity`);
	}
};

export class TotalBalanceViewMethods {
	open: boolean = false;
}
export const TotalBalanceViewInterface = writable(new TotalBalanceViewMethods());

export class BalanceView {
	getAppBalanceTimeline = async (id: number, type: eBalanceViewType) => {
		const payload: Balance.getAppBalanceTimelineInput = {
			accountId: id,
			type: type
		};
		const response = await fetch.POSTJSON('getAppBalanceTimeline', payload, { cache: true, cacheMaxAgeSeconds: 1 });
		let r: Balance.GetAppBalanceTimelineResult = {} as Balance.GetAppBalanceTimelineResult;
		if (response.ok) {
			r = await response.json();
			r.key = new Date();
			const coins: number[] = [];
			for (let i in r.fiatValues) {
				coins.push(r.fiatValues[i] / r.rateValues[i]);
			}
			r.coinAmounts = coins;
		}

		return r;
	};

	getTotalBalanceTimeline = async (config: { type: eBalanceViewType; coinCodes?: string[]; appGroupIDs: string[] }) => {
		const payload: Balance.getTotalBalanceTimelineInput = {
			coinCodes: config.coinCodes ?? undefined,
			type: config.type,
			appGroupIDs: config.appGroupIDs
		};
		const response = await fetch.POSTJSON('getTotalBalanceTimeline', payload, { cache: true, cacheMaxAgeSeconds: 60 });
		let r: Balance.UITotalBalanceData = {} as Balance.UITotalBalanceData;
		if (response.ok) {
			const res: Balance.GetTotalBalanceTimelineResult = await response.json();
			r.dict = res.coins.reduce((accumulator, coin) => {
				accumulator[coin.coin] = coin.candles;
				return accumulator;
			}, {});
			r.labels = res.labels;

			const pie: Balance.TimeLinePie[] = [];
			const totalFiatAmount = res.coins?.find((i) => i.coin === 'total')?.amountFiat ?? 0;

			for (let i of res.coins) {
				pie.push({ label: i.coin, amount: i.amountFiat, percentage: calculatePercentage(i.amountFiat, totalFiatAmount), coins: i.amountCoin });
			}

			r.pie = pie;
			r.key = new Date();
			console.log(r);
		}
		return r;
	};
}

export const getNFTPerformance = async (coinCode: string, selectedDateRange: string) => {
	let range = 90;
	if (selectedDateRange === '1M') {
		range = 30;
	} else if (selectedDateRange === '6M') {
		range = 180;
	}
	let now = new Date();
	let fromDate = new Date(now);
	fromDate.setDate(now.getDate() - range);
	let toDate = new Date();

	await storeUpdate(NFTPerformance, { generating: true }, { replace: false });
	const response = await fetch.POSTJSONSILENT('GetNFTPerfornace', { coinCode: coinCode, fromDate: fromDate, toDate: toDate }, { cache: true, cacheMaxAgeSeconds: 10000 });
	if (response.ok) {
		try {
			const data = await response.json();
			data.key = coinCode + fromDate + toDate;
			data.generating = false;
			await storeUpdate(NFTPerformance, data, { replace: true });
			return data;
		} catch (error) {
			throw new Error('GetNFTPerfornace api response bad');
		}
	}
};
