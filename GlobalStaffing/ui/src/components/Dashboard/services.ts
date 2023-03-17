import { writable, get, derived, type Writable } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import Data from '../../services/utilities/data';
import clone from 'just-clone';
import { Regex } from '../../services/utilities/regex';
import Storage from '../../services/utilities/storage';
import { accountInformation, accounts, accountsIncludingSub, UpdateStore, MultiUpdateStore, availableAssets, storeUpdate } from '../../services/utilities/stores';
import { generatePDFfromBlob, scrollTo } from '../../services/utilities/general';
import { goto } from '../../services/utilities/urls';
import { ModalCreate } from '../modals/modalHandler';
import { getSessionSettings } from '../../main-shared';
import fullPageLoader from '../loaders/FullpageLoader';
import { HelpdeskInterface } from '../Helpdesk/services';
import { TransactionsInterface } from '../Transactions/services';
import { FormatString, round } from '../../services/utilities/format';
import { Accounts as AccountSettings, accountEdit } from '../Accounts/services';
import { accountType } from '../../services/misc/types';
let data = new Data();
const storage = new Storage();
const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();
const modal = new ModalCreate();

let accInfo = get(accountInformation);
if (accInfo == undefined) {
	getSessionSettings();
	accInfo = get(accountInformation);
}
const filterKey = (accInfo && accInfo['firstName'] ? accInfo['firstName'] : '') + (accInfo && accInfo['customerName'] ? accInfo['customerName'] : '_filters');

let accountsLength = 0;

const AccountsMethods = {
	ui: {
		dashSettings: false,
		largeList: false,
		filterredAssets: [],
		filteringAssets: false,
		rememberFilter: false,
		balanceFilter: {
			isActive: false,
			filterMod: '>',
			filterAmount: undefined,
		},
		searchString: '',
		receiptChoiceModal: false,
	},
	objects: {
		accounts: [],
		accountsTotal: 0,
		accountsVersion: 0,
		availableAccTypes: [],
		availableAssets: [],
		details: false,
		detailsData: undefined,
		transactions: {
			processed: false,
			recent: [],
			pending: [],
			transactionsExist: false,
		},
		machinesPendingBalance: {},
		detailsTransactions: undefined,
	},
	modals: {
		NFTModal: {
			modalOpen: false,
			nftIndex: undefined,
		},
		modifyNFTPayments: {
			open: false,
			selectedID: 0,
			owners: [],
		},
		HelpDeskModal: {
			open: false,
			action: undefined,
			Id: undefined,
		},
		receiptModal: {
			open: false,
			type: '',
			data: {},
			id: undefined,
		},
		editAccountModal: {
			open: false,
			type: 'accountW',
			editType: '',
			data: undefined,
		},
	},
};
export const AccountsInterface = writable(clone(AccountsMethods));
export let VisibleAccountsCount = writable(0);

export const MachinesData = writable([]);
export const NFTs = writable([]);
export const NFTContracts = writable({});

export const BalanceCollection = writable([]);

export const updateAccounts = {
	objects: (key: string = '', object) => {
		AccountsInterface.update((value) => {
			if (key) {
				value.objects[key] = object;
			} else {
				value.objects = object;
			}
			// console.log(value)
			return value;
		});
	},
};

interface getAccountsOptions {
	forceRerender?: boolean;
	loader?: boolean;
	returnIncludingSubAccounts?: boolean;
	cache?: boolean;
	forceNewCache?: boolean;
}
export const getAccounts = async (options: getAccountsOptions = { forceRerender: false, loader: false, returnIncludingSubAccounts: false, cache: false, forceNewCache: false }) => {
	let request = await data.download(
		'getAccounts',
		{ dashboard: true },
		{ loader: options.loader, cache: options.cache ? true : false, cacheMaxAgeSeconds: 3600, forceNewCache: options.forceNewCache ? true : false }
	);
	let d = await processAccounts(request);
	if (!d) return;
	accountsLength = d.length;

	// preprocess accounts list with subaccounts
	let as = [];
	for (let account of d) {
		if (account.nftStore) {
			account.isPaymentAllowed = false;
			account.isTransferAllowed = false;
			account.isDepositAllowed = false;
		}
		as.push(account);
		if (account.subAccounts) {
			for (let sub of account.subAccounts) {
				as.push(sub);
			}
		}
	}

	// returnIncludingSubAccounts will return sub accounts in parent list! Not ok for cases like dashboard, but ok and used in dropdowns where all accounts are shown
	if (options.forceRerender) {
		// reset accounts view to recreate after store updates
		updateStore.store = accounts;
		updateStore.value = [];
		await updateStore.update();
	}

	// console.log(d);
	updateStore.store = accounts;
	updateStore.value = d;
	await updateStore.update();

	updateStore.store = accountsIncludingSub;
	updateStore.value = as;
	await updateStore.update();
	return options.returnIncludingSubAccounts ? as : d;
};

export const processAccounts = async (accounts) => {
	const _AccountsInterface = get(AccountsInterface);
	let countDashboardList = 0;
	_AccountsInterface.objects.availableAssets = [];
	let coinsArray = [];

	_AccountsInterface.objects.accounts = accounts;
	_AccountsInterface.objects.accountsTotal = 0;

	let _AccountsMethods = clone(AccountsMethods);
	_AccountsInterface.objects.machinesPendingBalance = _AccountsMethods.objects.machinesPendingBalance;

	if (!_AccountsInterface.objects?.accounts) return;

	for (let a of _AccountsInterface.objects.accounts) {
		a.showSubAccounts = true; // currently showing subs, add logic to hide >3 later... add to accounts object to be used to toggle sub accounts on multi wallet accounts
		if (a.favorite) countDashboardList += 1;

		if (a.typeName) {
			a['typeAccount'] = a.typeName.toLowerCase().replace(Regex.Space(), '').trim();
			if (!_AccountsInterface.objects.availableAccTypes.includes(a['typeAccount'])) {
				_AccountsInterface.objects.availableAccTypes.push(a['typeAccount']);
			}
			if (a.nftStore) {
				a.typeName = 'Mining Machines';

				let nfts = a.nfts;
				if (nfts && nfts.length > 0) {
					for (let nft of nfts) {
						let matchAsset = _AccountsInterface.objects.machinesPendingBalance[nft.coinCode];
						if (matchAsset) {
							matchAsset['pendingCoin'] += nft.pendingBalance;
							matchAsset['pendingFiat'] += nft.pendingBalanceFiat;
						} else {
							_AccountsInterface.objects.machinesPendingBalance[nft.coinCode] = {
								pendingCoin: nft.pendingBalance,
								pendingFiat: nft.pendingBalanceFiat,
							};
						}
					}
				}
			}
			if (a.multiCoin) {
				let sumMultiCoins = 0;
				for (let sub of a.subAccounts) {
					if (sub.coins[0].balanceFiat) {
						sumMultiCoins += sub.coins[0].balanceFiat;
					}
				}
				a.balanceFiat = sumMultiCoins;
			}

			if (a['typeAccount'] != 'apiconnector' && a.coins && a.coins.length > 0) {
				for (let c of a.coins) {
					if (!coinsArray.includes(c['coinCode'])) {
						_AccountsInterface.objects.availableAssets.push(c);
						coinsArray.push(c['coinCode']);
					}
				}
			}
		}
		if (a.balanceFiat) {
			_AccountsInterface.objects.accountsTotal += a.balanceFiat;
		}

		if (countDashboardList > 10) {
			_AccountsInterface.ui.largeList = true;
		} else {
			_AccountsInterface.ui.largeList = false;
		}
	}

	// update global availableassets store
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

export class Accounts {
	favoriteAccount = async (account) => {
		if (!account.id) return;
		const _accounts = get(accounts);
		let currentObject = _accounts;
		let currentState = account.favorite;
		let accound_id = account.id;
		account.favorite = !currentState;
		account.status = 3; // update date Enum eStatus;
		let findIndex = currentObject.findIndex((a) => a.id == accound_id);
		currentObject[findIndex] = { ...account };
		await fetch.POSTJSONSILENT('saveAccount', { data: account });
		updateStore.store = accounts;
		updateStore.value = currentObject;
		updateStore.update();
		// data.remove('getAccounts');
	};

	sortAccounts = async (AccountsInterfaceAccounts) => {
		const _accounts: object = get(accounts);
		let accountsStore: any = clone(_accounts);
		let ids = AccountsInterfaceAccounts.length ? AccountsInterfaceAccounts : [];
		await fetch.POSTJSON('saveAccountSortOrder', { IDs: ids });

		let result = accountsStore
			.map(function (item) {
				var n = ids.indexOf(String(item.id));
				ids[n] = '';
				return [n, item];
			})
			.sort()
			.map(function (j) {
				return j[1];
			});

		return result;
	};

	details = async (account) => {
		if (account.multiCoin) {
			const _accounts = get(accounts);
			let accountIndex = _accounts.findIndex((a) => a.id === account.id);
			if (accountIndex > -1) {
				_accounts[accountIndex].showSubAccounts = !_accounts[accountIndex].showSubAccounts;
				updateStore.store = accounts;
				updateStore.value = _accounts;
				await updateStore.update();
			}
		} else {
			const _AccountsInterface = get(AccountsInterface);
			let obj = clone(account);
			if (obj.nfts && obj.nfts.length > 0) {
				let _NFTs = get(NFTs);
				_NFTs = obj.nfts;

				// expand nft's assets if only 1 nft exists (for easier beginner UI)
				if (_NFTs.length == 1) {
					_NFTs[0]['expand'] = true;
				}
				updateStore.store = NFTs;
				updateStore.value = _NFTs;
				await updateStore.update();

				this.loadMachineStats(obj);
			}

			_AccountsInterface.objects.detailsData = obj;
			_AccountsInterface.objects.details = true;
			updateAccounts.objects('', _AccountsInterface.objects);
		}
	};

	detailsClose = async () => {
		let _AccountsInterface = get(AccountsInterface);
		let _NFTs = get(NFTs);
		let _MachinesData = get(MachinesData);
		_AccountsInterface.objects.detailsData = undefined;
		_AccountsInterface.objects.details = false;
		updateAccounts.objects('', _AccountsInterface.objects);

		// this doesn't effect if api call is complete
		fetch.abortFetchCall();

		if (_NFTs.length > 0) {
			updateStore.store = NFTs;
			updateStore.value = [];
			await updateStore.update();
		}
		if (_MachinesData.length > 0) {
			updateStore.store = MachinesData;
			updateStore.value = [];
			await updateStore.update();
		}
	};

	showAccount = (a, uiStore, index) => {
		// a = account
		if (!uiStore) return false;
		let visible = true;

		let balanceFilter = uiStore.balanceFilter.isActive,
			balanceFilterMod = uiStore.balanceFilter.filterMod,
			balanceFilterAmount = uiStore.balanceFilter.filterAmount;

		// a.favorite || dashSettings || a.typeAccount == 'primarywallet' || a.typeAccount == 'rewardswallet') &&
		//     (dashSettings ||
		//         (
		//             (!balanceFilter || (balanceFilterMod == '<' && a.balanceFiat < balanceFilterAmount) || (balanceFilterMod == '>' && a.balanceFiat > balanceFilterAmount) || (balanceFilterMod == '=' && a.balanceFiat == balanceFilterAmount)) &&
		//             (!hideEmpty || (hideEmpty && a.balanceFiat != 0)) &&
		//             (!filtering || (filterChecking && a.typeAccount == 'primarywallet') || (filterRegularAccount && a.typeAccount == 'wallet') || (filterRewards && a.typeAccount == 'rewardswallet') || (filterBankAccounts && a.typeAccount == 'bankconnector') || (filterConnectors && a.typeAccount == 'apiconnector') || (filterDebitCards && a.typeAccount == 'debitcard')) &&
		//             (!filteringAssets || (a.coins && a.coins.length == 1 ? filterredAssets.includes(a.coins[0].coinCode) : a.coins.some((ac) => ac.balanceCoin > 0 && filterredAssets.includes(ac.coinCode))))
		//         )
		// )

		if (
			(a.favorite || uiStore.dashSettings || a.typeAccount == 'primarywallet' || a.typeAccount == 'rewardswallet') &&
			(uiStore.dashSettings ||
				((!balanceFilter ||
					!balanceFilterAmount ||
					(balanceFilterMod == '<' && a.balanceFiat < balanceFilterAmount) ||
					(balanceFilterMod == '>' && a.balanceFiat > balanceFilterAmount) ||
					(balanceFilterMod == '=' && a.balanceFiat == balanceFilterAmount)) &&
					// a.balanceFiat != 0 &&
					(!uiStore.filteringAssets ||
						(a.coins && a.coins.length == 1 ? uiStore.filterredAssets.includes(a.coins[0].coinCode) : a.coins.some((ac) => uiStore.filterredAssets.includes(ac.coinCode))))))
		) {
			a._ui_hidden = false;
			visible = true;
		} else {
			a._ui_hidden = true;
			visible = false;
		}

		if (accountsLength === index + 1) {
			this.filteredAccountsMessage();
		}
		this.countVisibleAccounts();

		return visible;
	};

	deleteApp = async (account, settings = false, confirmed = false) => {
		if (account && account.balanceFiat > 0 && (account.isTransferAllowed || account.isCreditAccount || account.isPaymentAllowed)) {
			modal.modalType = 'Error';
			modal.modalOpen = true;
			modal.modalProps = {
				width: 420,
			};
			modal.modalTitle = 'Wallet With Balance!';
			modal.modalText = 'Removing a wallet with balance is not allowed. Please empty the wallet before removing.';
			modal.create();
			return;
		}
		if (confirmed) {
			if (!account.multiCoin) {
				let delRes = await fetch.POSTJSON('saveAccount', { data: { id: account.id, status: 4 } });
				if (delRes.ok) {
					if (!settings) {
						await getAccounts({ forceRerender: true, loader: true, cache: true, forceNewCache: true });
					} else {
						let ac = new AccountSettings();
						await ac.initPage();
					}
				}
			} else {
				let subs = [];
				for (let sub of account.subAccounts) {
					sub.status = 4;
					subs.push(sub);
				}
				let delRes = await fetch.POSTJSON('saveAccountBulk', { data: subs });
				if (delRes.ok) {
					let res = await delRes.json();
					await getAccounts({ forceRerender: true, loader: true, cache: true, forceNewCache: true });
				}
			}
		} else {
			modal.modalType = 'Warning';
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

	countVisibleAccounts = () => {
		let hasResult = [],
			_element: HTMLElement = document.getElementById('accountsList'),
			child = 'account_wrp',
			_child = _element && _element.querySelectorAll<HTMLElement>(`.${child}`);

		if (!_element) return;
		if (_child.length == 0) _child = _element && _element.querySelectorAll(`${child}`); // node type selected
		_child &&
			_child.forEach((element) => {
				if (!element.classList.contains('dn-i')) {
					hasResult.push(1);
				}
			});

		setTimeout(function () {
			VisibleAccountsCount.set(hasResult.length);
			return hasResult.length;
		}, 150);
	};
	filterAsset = (asset) => {
		let _AccountsInterface = get(AccountsInterface);

		_AccountsInterface.ui.filteringAssets = false; // helps retrigger svelte html condition
		if (!_AccountsInterface.ui.filterredAssets.includes(asset)) {
			_AccountsInterface.ui.filterredAssets.push(asset);
		} else {
			const index = _AccountsInterface.ui.filterredAssets.indexOf(asset);
			if (index > -1) {
				_AccountsInterface.ui.filterredAssets.splice(index, 1);
			}
		}
		_AccountsInterface.ui.filterredAssets = _AccountsInterface.ui.filterredAssets;
		if (_AccountsInterface.ui.filterredAssets.length > 0) {
			_AccountsInterface.ui.filteringAssets = true;
		} else {
			_AccountsInterface.ui.filteringAssets = false;
		}
		// checkFiltering();
		// console.log(_AccountsInterface.ui.filterredAssets);
		updateStore.store = AccountsInterface;
		updateStore.object = 'objects';
		updateStore.value = _AccountsInterface.objects;
		updateStore.update();
	};

	getFilters = () => {
		let hasFilter = storage.get(filterKey);
		if (hasFilter) {
			return JSON.parse(hasFilter);
		}
		return false;
	};

	saveFilters = (filters?) => {
		let _AccountsInterface = get(AccountsInterface);
		let _filters = {
			filterredAssets: _AccountsInterface.ui.filterredAssets,
			filteringAssets: _AccountsInterface.ui.filteringAssets,
			balanceFilter: _AccountsInterface.ui.balanceFilter.isActive,
			balanceFilterMod: _AccountsInterface.ui.balanceFilter.filterMod,
			balanceFilterAmount: _AccountsInterface.ui.balanceFilter.filterAmount,
		};

		storage.set(filterKey, JSON.stringify(_filters));
	};

	handleFilters = () => {
		let _AccountsInterface = get(AccountsInterface);
		if (_AccountsInterface.ui.rememberFilter) {
			this.saveFilters();
		} else {
			this.removeFilters();
		}
	};

	setAllFilters = (existingFilters) => {
		let _AccountsInterface = get(AccountsInterface);
		if (typeof existingFilters == 'object') {
			_AccountsInterface.ui.filterredAssets = existingFilters.filterredAssets;
			_AccountsInterface.ui.filteringAssets = existingFilters.filteringAssets;
			_AccountsInterface.ui.balanceFilter.isActive = existingFilters.balanceFilter;
			_AccountsInterface.ui.balanceFilter.filterMod = existingFilters.balanceFilterMod;
			_AccountsInterface.ui.balanceFilter.filterAmount = existingFilters.balanceFilterAmount;
			// if (balanceFilterRef) {
			// 	balanceFilterRef.value = $AccountsInterface.ui.balanceFilter.filterAmount;
			// }

			updateStore.store = AccountsInterface;
			updateStore.value = _AccountsInterface;
			updateStore.update();
		}
	};

	clearFilters = (scroll?) => {
		let _AccountsInterface = get(AccountsInterface);
		_AccountsInterface.ui.filterredAssets = [];
		_AccountsInterface.ui.filteringAssets = false;
		_AccountsInterface.ui.balanceFilter.isActive = false;
		_AccountsInterface.ui.balanceFilter.filterMod = '>';
		_AccountsInterface.ui.balanceFilter.filterAmount = '';
		_AccountsInterface.ui.rememberFilter = false;

		updateStore.store = AccountsInterface;
		updateStore.value = _AccountsInterface;
		updateStore.update();

		this.removeFilters();

		// TEMP SOLUTION
		// retrigger search box if filters are cleared (on show all button case below accounts)
		let searchInput = document.getElementById('recSearchA');
		if (searchInput) {
			searchInput.dispatchEvent(new CustomEvent('input'));
		}
		// TEMP SOLUTION

		if (scroll) scrollTo(0);
	};

	removeFilters = () => {
		storage.remove(filterKey);
	};

	filteredAccountsMessage = async () => {
		setTimeout(() => {
			let _AccountsInterface = get(AccountsInterface);
			let countVisible = _AccountsInterface.objects.accounts.filter((a) => !a._ui_hidden && (a.favorite || a.typeAccount == 'primarywallet' || a.typeAccount == 'rewardswallet'));
			updateStore.store = VisibleAccountsCount;
			updateStore.value = countVisible.length;
			updateStore.update();
		}, 10);
	};

	loadMachineStats = async (data, type = 2) => {
		let _MachinesData = get(MachinesData);

		let nfts = data['nfts'];
		if (nfts.length > 0) {
			_MachinesData = [];
			for (let nft of nfts) {
				let minerData = await this.machineStats(nft.id, type);
				if (minerData) {
					minerData['type'] = type;
					_MachinesData.push(minerData);
				}
			}
			updateStore.store = MachinesData;
			updateStore.value = _MachinesData;
			updateStore.update();
		}
	};

	machineResolution = async (nftID, type, index) => {
		let _MachinesData = get(MachinesData);
		let minerData = await this.machineStats(nftID, type);
		minerData['type'] = type;
		_MachinesData[index] = minerData;

		updateStore.store = MachinesData;
		updateStore.value = _MachinesData;
		updateStore.update();
	};

	machineStats = async (nftID: number, type: number = 2) => {
		//type  None = 0 Hourly = 1 Daily = 2
		const request = await fetch.POSTJSONSILENT('getNFTStats', { nftID: nftID, type: type }, { cache: true, cacheMaxAgeSeconds: 3600 });
		if (request.ok) {
			let machineStats = await request.json();
			return machineStats;
		} else {
			return undefined;
		}
	};

	expandMachines = async (nftIndex) => {
		let _NFTs = get(NFTs);
		let nft = _NFTs[nftIndex];

		if (nft.expand) {
			nft.expand = false;
		} else {
			nft.expand = true;
		}

		updateStore.store = NFTs;
		updateStore.value = _NFTs;
		await updateStore.update();
	};

	getNFTContracts = async (nft) => {
		let id = nft.id;
		const _NFTContracts = get(NFTContracts);
		if (_NFTContracts && _NFTContracts[id]) {
			return _NFTContracts[id];
		}

		const request = await fetch.POSTJSON('getNFTDocument', { id: id, type: 1, anotherOwner: false }, { cache: true, cacheMaxAgeSeconds: 3600 });
		if (request.ok) {
			let res = await request.json();
			_NFTContracts[id] = res;

			updateStore.store = NFTContracts;
			updateStore.value = _NFTContracts;
			updateStore.update();

			return res;
			// let contract = await request.text();
			// generatePDFfromBlob(contract, `Contract ${id}`);
		}
	};

	getNFTContract = async (nft, id) => {
		const _NFTContracts = get(NFTContracts);
		let _NFT = _NFTContracts[nft.id];
		if (_NFT && _NFT.length) {
			let contract = _NFT.filter((i) => i.id === id);
			if (contract.length) {
				generatePDFfromBlob(contract[0].data, `Contract ${id}`);
			}
		}
	};

	currentMinWithdraw: number;
	changeMinWithdraw = (nftIndex) => {
		let _AccountsInterface = get(AccountsInterface);
		let _NFTs = get(NFTs);
		_AccountsInterface.modals.NFTModal.modalOpen = true;
		_AccountsInterface.modals.NFTModal.nftIndex = nftIndex;

		this.currentMinWithdraw = _NFTs[nftIndex].poolMinWithdrawAmount;

		updateStore.store = AccountsInterface;
		updateStore.object = 'modals';
		updateStore.value = _AccountsInterface.modals;
		updateStore.update();
	};

	modifyMinWithdrawal = async (nftID: string | number, amount: number, coinCode: string) => {
		const request = await fetch.POSTJSON('saveNFTWithdrawAmount', { nftID, amount });
		if (request.ok) {
			this.currentMinWithdraw = amount;
			modal.modalType = 'Success';
			modal.modalOpen = true;
			modal.modalTitle = 'Payment Modified';
			modal.modalText = `Auto withdrawal amount set to ${amount} ${coinCode}`;
			modal.create();
		}
	};

	modifyNFTPaymentsAccount = (nft, account) => {
		let _accounts = get(accounts);
		let selectedID = 0;
		let accountID = account.id; // NEEDS TO PULL NEW ACCOUNT TO MAKE SURE IT HAS THE LATEST NFT PAYING ACCOUNT ID
		let refreshedAccount: any = _accounts.filter((i) => i.id === accountID);
		refreshedAccount = refreshedAccount[0];
		let accountNFT = refreshedAccount.nfts.filter((i) => i.id === nft.id);
		accountNFT = accountNFT[0];
		if (accountNFT && accountNFT['owners'] && accountNFT['owners'].length && accountNFT['owners'][0].paymentAccountID) {
			selectedID = accountNFT['owners'][0].paymentAccountID;
		}

		multiUpdateStore.store = AccountsInterface;
		multiUpdateStore.set = [
			{ object: 'modals.modifyNFTPayments.open', value: true },
			{ object: 'modals.modifyNFTPayments.selectedID', value: selectedID },
			{ object: 'modals.modifyNFTPayments.owners', value: accountNFT && accountNFT['owners'] && accountNFT['owners'].length ? accountNFT['owners'] : [] },
		];
		multiUpdateStore.update();
	};

	saveNFTPaymentsAccount = async (account) => {
		let _AccountsInterface = get(AccountsInterface);
		const request = await fetch.POSTJSON('saveNFTPaymentAccount', {
			paymentAccountID: _AccountsInterface.modals.modifyNFTPayments.selectedID,
			mappingID: _AccountsInterface.modals.modifyNFTPayments.owners[0].mappingID,
		});
		if (request.ok) {
			await getAccounts({ cache: true, forceNewCache: true });
			modal.modalType = 'success';
			modal.modalTitle = 'Payment Destination Changed';
			modal.modalOpen = true;
			modal.modalOnClose = async () => {
				multiUpdateStore.store = AccountsInterface;
				multiUpdateStore.set = [
					{ object: 'modals.modifyNFTPayments.open', value: false },
					{ object: 'modals.modifyNFTPayments.selectedID', value: _AccountsInterface.modals.modifyNFTPayments.selectedID },
				];
				multiUpdateStore.update();
				await this.details(account);
			};
			modal.create();
		}
	};

	transferFromAccount = (id) => {
		let loc = location.pathname;
		goto(`${loc}/?w=transfer&s=${id}`);
	};
	transferToAccount = (id) => {
		let loc = location.pathname;
		goto(`${loc}/?w=transfer&d=${id}`);
	};
	payFromAccount = (id) => {
		let loc = location.pathname;
		goto(`${loc}/?w=pay&s=${id}`);
	};

	generateAccountContextItems = (account, advancedMode = false) => {
		let a = account;
		let items = [
			a.typeAccount == 'debitcard' ? { text: 'Fund Card', value: '1', onClick: () => goto(`/transfer?d=${a.id}`) } : null,
			(a.isTransferAllowed || a.typeAccount == 'debitcard' || a.typeAccount == 'bankconnector') && !a.multiCoin && !a.nftStore && a.typeAccount != 'apiconnector'
				? { text: 'Account Activity', value: '0', onClick: () => accountActivity(a) }
				: null,
			a.isDefault ? { text: 'Pay Bills', value: '1', onClick: () => this.payFromAccount(a.id) } : null,
			a.isTransferAllowed ? { text: 'Transfer Funds', value: '4', onClick: () => this.transferFromAccount(a.id) } : null,
			a.isDepositAllowed && !a.multiCoin ? { text: 'Deposit Funds', value: '2', onClick: () => this.details(a) } : null,
			// a.type == 3 ? {text: "Withdraw", value: "3", onClick: () => withdrawAccount(a.id)} : null,
			// {},
			a.typeAccount != 'bankconnector' && a.typeAccount != 'apiconnector' && a.blockchainInternalURL && a.isBB && !a.isCreditAccount
				? {
						text: 'Internal Blockchain',
						value: '5',
						onClick: () => window.open(a.blockchainInternalURL, '_blank'),
				  }
				: null,
			a.typeAccount != 'bankconnector' && a.typeAccount != 'apiconnector' && a.blockchainExternalURL && !a.isCreditAccount
				? {
						text: a.isBB ? 'External Blockchain' : 'View Blockchain',
						value: '6',
						onClick: () => window.open(a.blockchainExternalURL, '_blank'),
				  }
				: null,
			!a.isDefault && a.typeAccount != 'rewardswallet' && a.type != accountType.InterestWalet ? { text: 'Unpin From Dashboard', value: a.id, onClick: () => this.favoriteAccount(a) } : null,
			!a.favorite && !a.isDefault && a.typeAccount != 'rewardswallet' && a.type != accountType.InterestWalet
				? { text: 'Pin To Dashboard', value: a.id, onClick: () => this.favoriteAccount(a) }
				: null,
			// {},
			!a.isCreditAccount ? { text: 'Edit Account', value: a.id, onClick: () => accountEdit(a) } : null,
			// a.multiCoin ? { text: a.showSubAccounts ? 'Collapse Wallets' : ' Expand Wallets', onClick: () => a.showSubAccounts = !a.showSubAccounts } : null,
			!advancedMode && !a.isDefault && a.typeAccount != 'rewardswallet' && !a.isCreditAccount
				? { text: 'Delete Account', value: a.id, onClick: () => this.deleteApp(a), class: 'text-danger' }
				: null,
			// isSettings && a.type == 4 ? { text: 'Delete Account', value: a.id, onClick: () => this.deleteApp(a.app[0]), class: 'text-danger' } : null,
			advancedMode ? { text: 'Delete Account', value: a.id, onClick: () => this.deleteApp(a, true), class: 'text-danger' } : null,
		];

		return items;
	};

	generateSubAccountContextItems = (account, advancedMode = false) => {
		let sub = account;
		let items = [
			// sub.typeAccount != "apiconnector" ? {text: "Account Overview", value: "0", onClick: () => core.details(sub)} : null,
			sub.typeAccount != 'apiconnector' ? { text: 'Account Activity', value: '0', onClick: () => accountActivity(sub) } : null,
			sub.isDefault ? { text: 'Pay Bills', value: '1', onClick: () => this.payFromAccount(sub.id) } : null,
			sub.isDepositAllowed ? { text: 'Deposit Funds', value: '2', onClick: () => this.details(sub) } : null,
			sub.isTransferAllowed ? { text: 'Transfer Funds', value: '4', onClick: () => this.transferFromAccount(sub.id) } : null,
			// {},
			sub.typeAccount != 'bankconnector' && sub.typeAccount != 'apiconnector' && sub.blockchainInternalURL && sub.isBB
				? {
						text: 'Internal Blockchain',
						value: '5',
						onClick: () => window.open(sub.blockchainInternalURL, '_blank'),
				  }
				: null,
			sub.typeAccount != 'bankconnector' && sub.typeAccount != 'apiconnector' && sub.blockchainExternalURL
				? {
						text: sub.isBB ? 'External Blockchain' : 'View Blockchain',
						value: '6',
						onClick: () => window.open(sub.blockchainExternalURL, '_blank'),
				  }
				: null,
			// { text: 'Edit Account', value: sub.id, onClick: () => accountEdit(sub) }, // disabling for subaccounts
			!sub.isDefault && sub.typeAccount != 'rewardswallet' && !sub.isCreditAccount
				? { text: 'Delete Account', value: sub.id, onClick: () => this.deleteApp(sub, advancedMode), class: 'text-danger' }
				: null,
		];
		return items;
	};

	collectBalances = async () => {
		const _accountsIncludingSub = get(accountsIncludingSub);
		let collectArray = {};

		let totalBalanceFiat = 0;

		for (let wallet of _accountsIncludingSub) {
			if (wallet && Array.isArray(wallet.coins) && wallet.coins.length) {
				for (let walletCoin of wallet.coins) {
					if (walletCoin && walletCoin.balanceFiat > 0) {
						if (!collectArray[walletCoin.coinCode]) {
							collectArray[walletCoin.coinCode] = {
								balanceFiat: 0,
								balanceCoin: 0,
							};
						}
						let bFiat = walletCoin.balanceFiat;
						let bCoin = walletCoin.balanceCoin;
						collectArray[walletCoin.coinCode] = {
							balanceFiat: round(collectArray[walletCoin.coinCode]['balanceFiat'] + bFiat, 2),
							balanceCoin: round(collectArray[walletCoin.coinCode]['balanceCoin'] + bCoin, 6),
						};

						totalBalanceFiat = round(totalBalanceFiat + bFiat, 2);
					}
				}
			}
		}

		for (let coin of Object.keys(collectArray)) {
			if (collectArray && collectArray[coin]) {
				let percentage = round((collectArray[coin]['balanceFiat'] / totalBalanceFiat) * 100, 0);
				let percentageAccurate = round((collectArray[coin]['balanceFiat'] / totalBalanceFiat) * 100, 2);
				if (percentage === 0) percentage = 0.1;
				if (percentage === 100) percentage = 99.9;
				collectArray[coin]['percentOfTotalRounded'] = percentage;
				collectArray[coin]['percentOfTotal'] = percentageAccurate;
			}
		}

		let sorted = [];
		for (let coin in collectArray) {
			sorted.push({ coin: coin, balance: collectArray[coin] });
		}

		sorted.sort(function (a, b) {
			return b['balance']['percentOfTotal'] - a['balance']['percentOfTotal'];
		});

		storeUpdate(BalanceCollection, sorted, { replace: true });
		return collectArray;
	};
}

/* TRANSACTIONS SERVICES */
/* TRANSACTIONS SERVICES */
/* TRANSACTIONS SERVICES */

export class Transactions {
	getTransactions = async (walletAddress?, days = 30) => {
		let toDate, fromDate;
		let tObject = { recent: [], pending: [], transactionsExist: false, processed: false };
		if (walletAddress) {
			toDate = new Date();
			fromDate = new Date();
			fromDate = new Date(fromDate.setDate(toDate.getDate() - days));
		}
		let sendObj: object = walletAddress ? { walletAddress: walletAddress, fromDate: fromDate, toDate: toDate } : { recentOnly: true };
		const request = await fetch.POSTJSONSILENT('GetTransactions', sendObj, { cache: true, cacheMaxAgeSeconds: 10 });
		let transactions: any = {};
		if (request.ok) {
			transactions = await request.json();
			tObject.recent = [];
			tObject.pending = [];
			tObject.transactionsExist = false;
			// parsedData = false;
			for (let transaction of transactions.transactions) {
				if (transaction.confirmStatus === 2 || transaction.confirmStatus === 3) {
					tObject.recent.push(transaction);
				} else {
					tObject.pending.push(transaction);
				}
			}
			tObject.transactionsExist = transactions.transactions.length > 0 ? true : false;
			tObject.processed = true;
			return tObject;
			// parsedData = true;
		} else {
			return undefined;
		}
	};

	dashboardRecentTransactions = async () => {
		let transactions = await this.getTransactions();
		updateAccounts.objects('transactions', transactions);
		return transactions;
	};

	cancelTransaction = async (id) => {
		const request = await fetch.POSTJSONSILENT('SaveTransaction', { ID: id, Cancel: true });
		if (request.ok) {
			await this.dashboardRecentTransactions();
			await getAccounts({ forceRerender: true, loader: true, cache: true, forceNewCache: true });
		}
	};

	expediteTransaction = async (id) => {
		const request = await fetch.POSTJSONSILENT('SaveTransaction', { ID: id, Speed: 10 });
		if (request.ok) {
			this.dashboardRecentTransactions();
		}
	};

	accountDetailsGetTransactions = async (wallet, days) => {
		let transactions = await this.getTransactions(wallet, days);
		updateAccounts.objects('detailsTransactions', { ...transactions });
		return transactions;
	};

	goToTransactionDetail = async (data) => {
		if (!data) return;
		if (data.Account) {
			if (data.Account.address) {
				goto(`/activity?id=${data.Account.address}${data.ID ? `&txtID=${data.ID}` : ''}`);
			} else {
				goto(`/activity?aid=${data.Account.id}${data.ID ? `&txtID=${data.ID}` : ''}`);
			}
		}
	};

	handleGetReceipt = async (data) => {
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

	getReceipt = async (id, groupItems = true) => {
		const request = await fetch.POSTJSON('GetReciept', { invoiceID: id, renderHTML: false, groupItems });
		if (request.ok) {
			let invoice = await request.text();
			generatePDFfromBlob(invoice, `Receipt ${id}`);
		}
	};

	helpClick = async (a, reason, type) => {
		// console.log(a);
		if (type == 'view') {
			fullPageLoader();
			let ticket = {
				id: a.id,
				type: 'viewTicket',
				hideReply: false,
			};
			multiUpdateStore.store = AccountsInterface;
			multiUpdateStore.set = [
				{ object: 'modals.HelpDeskModal.open', value: true },
				{ object: 'modals.HelpDeskModal.action', value: type },
				// { object: 'modals.HelpDeskModal.assetId', value: ticket },
			];
			multiUpdateStore.update();

			multiUpdateStore.store = HelpdeskInterface;
			multiUpdateStore.set = [{ object: 'objects', key: 'zammadTicketData', value: ticket }];
			multiUpdateStore.update();
		} else if (type == 'defaultHelp') {
			multiUpdateStore.store = AccountsInterface;
			multiUpdateStore.set = [
				{ object: 'modals.HelpDeskModal.open', value: true },
				{ object: 'modals.HelpDeskModal.action', value: type },
				{ object: 'modals.HelpDeskModal.Id', value: a.ID },
			];
			multiUpdateStore.update();

			let transactionDetails = {
				from: a.fromAddress,
				to: a.toAddress,
				id: a.ID,
				reason: reason,
			};
			multiUpdateStore.store = HelpdeskInterface;
			multiUpdateStore.set = [
				{ object: 'states', key: 'newTicket', value: true },
				{ object: 'ticket', key: 'taskID', value: 2 },
				{ object: 'ticket', key: 'minerInformation', value: 'Transaction ID: ' + a.ID + ' (' + reason + ')' },
				{ object: 'objects', key: 'transactionTicketData', value: transactionDetails },
			];
			multiUpdateStore.update();
		} else {
			let zammadTicketInfo = {
				name: a.name,
				serial: a.serialNumber,
				minerName: a.minerName,
				reason: reason,
				type: type,
				id: a.id,
			};

			multiUpdateStore.store = AccountsInterface;
			multiUpdateStore.set = [
				{ object: 'modals.HelpDeskModal.open', value: true },
				{ object: 'modals.HelpDeskModal.action', value: type },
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
				{ object: 'ticket', key: 'zammadSubCategory', value: 4 },
			];
			multiUpdateStore.update();
		}
	};

	helpClickExit = async (e = 'helpdesk') => {
		let AccountsInterface_ = clone(AccountsInterface);

		if (e == 'helpdesk') {
			const _HelpdeskInterface = get(HelpdeskInterface);
			if (_HelpdeskInterface.states.ticketSubmit) {
				const _AccountsInterface = get(AccountsInterface);
				let _accounts = await getAccounts({ cache: true });

				let accountIndex = _accounts.findIndex((a) => a.id === _AccountsInterface.objects.detailsData.id);

				let accClass: Accounts = new Accounts();
				await accClass.details(_accounts[accountIndex]);

				multiUpdateStore.store = HelpdeskInterface;
				multiUpdateStore.set = [{ object: 'states', key: 'ticketSubmit', value: false }];
				multiUpdateStore.update();
			}
		}
		multiUpdateStore.store = AccountsInterface;
		multiUpdateStore.set = [
			{ object: 'modals', key: 'HelpDeskModal', value: { open: false, action: undefined, Id: undefined } },
			{ object: 'modals', key: 'receiptModal', value: { open: false, data: { externalPrivateInvoiceID: undefined, externalPrivateInvoiceDetails: undefined }, id: undefined } },
		];
		multiUpdateStore.update();
	};

	editNote = async (e) => {
		multiUpdateStore.store = TransactionsInterface;
		multiUpdateStore.set = [
			{ object: 'modal.transactionID', value: e.ID },
			{ object: 'modal.notes', value: e.notes },
		];
		multiUpdateStore.update();

		let dt = {
			data: e,
			open: true,
			id: e.ID,
			type: 'notes',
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
			ChangeNote: true,
		});
		if (response.ok) {
			modal.modalType = 'Success';
			modal.modalTitle = 'Successfully saved!';
			modal.modalOnClose = () => {
				this.helpClickExit('notes');
			};
			_TransactionsInterface.data.debit.transactions.forEach((item) => {
				if (item.ID === transactionID) {
					item.notes = notes;
				}
			});
			updateStore.store = TransactionsInterface;
			updateStore.value = _TransactionsInterface;
			updateStore.update();
			await this.dashboardRecentTransactions();
		} else {
			modal.modalType = 'Error';
			modal.modalTitle = 'Error occurred';
		}
		modal.modalOpen = true;
		modal.create();
	};
}

let gasObject = {
	gasPrices: {},
	activeModal: false,
};

export class Gas {
	getGas = async (coinCode) => {
		// gasHeatmap endpoint required to pass coinCode as Request Parameter,
		// that's why needed to call with POST method.
		const request = await fetch.POST('gasHeatmap', { coinCode: coinCode }, false);
		if (request.ok) {
			let gas = await request.json();
			gasObject.gasPrices = gas;
			gasObject.activeModal = true;
			return gasObject;
		} else {
			return undefined;
		}
	};
}

export const accountActivity = (object) => {
	// exchange no activtiy
	// banks and cards = aid
	// wallets = w
	// connector/exchange activity not allowed
	let t = 'id';
	let id = '';
	if (object.typeAccount == 'debitcard' || object.typeAccount == 'bankconnector') {
		// t = 'aid';
		id = object.id;
	} else {
		id = object.address;
	}
	if (id) {
		goto(`/activity?${t}=${id}`);
	} else {
		goto(`/activity`);
	}
};
