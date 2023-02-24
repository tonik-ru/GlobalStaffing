/* eslint-disable @typescript-eslint/no-unused-vars */
import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, MultiUpdateStore, accounts, accountsIncludingSub, accountInformation, apps } from '../../services/utilities/stores';
import { loadScript } from '../../services/utilities/general';
import { getAccounts } from '../Dashboard/services';
import { LOCATION_API, URLParams } from '../../services/utilities/urls';
import { ModalCreate } from '../modals/modalHandler';
import { exchangeTypes, accountType, walletType, proxyStateTypes } from '../../services/misc/types';
import type { EExchange, IAccountEditMethods, IAccountEditMethodsData, IAccountsMethods, IAccountView3, IApp, ISaveAccountRequestDataObject, TAccountsType, TAccountsTypes, TApps, TNetworks, TProxies } from '../../global';

const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();

// GLOBAL GET APPS
export const getApps = async (forcePull = false) => {
	const _apps = get(apps);
	if (_apps.length && !forcePull) {
		return _apps;
	}
	const responseApps = await fetch.POSTJSON('getApps', {}, { cache: true, cacheMaxAgeSeconds: 3600, forceNewCache: forcePull });
	let res: TApps = [];
	if (responseApps.ok) {
		res = await responseApps.json();
	}
	if (res.length) {
		apps.update((value) => (value = res));
	}
	return res;
};

const AccountsMethods: IAccountsMethods = {
	ui: {
		createType: 1, // used on UI to determine what account type is being created
		wizardTitle: 'New Wallet',
		newMultiCoinWallet: false,
		apiConnectors: [
			{ text: 'Binance', value: exchangeTypes.Binance },
			{ text: 'Coinbase', value: exchangeTypes.Coinbase },
			{ text: 'Wyre', value: exchangeTypes.SendWyre },
			{ text: 'Bitpay Card', value: exchangeTypes.BitPay, disabled: true }
		],
		//allowCreate : false,
		w_count: 0,
		a_count: 0,
		c_count: 0,
		b_count: 0,
		showWizard: false,
		ref: {
			wallets: [],
			apps: [],
			cards: [],
			banks: []
		}
	},
	account: {
		type: 1,
		bankID: undefined, // wallet address or < NEW > if new wallet
		name: '', // app name
		// bankName: '', // coinCode
		coins: [],
		wyreUserID: undefined,
		exchangeID: undefined,
		id: -1,
		apiKey: '', //
		secretKey: '', //
		appID: '', //
		proxyID: 0, //
		proxy: '', //
		tag: '', //
		lockedType: 0, // coin exchange dropdown
		status: 2,
		favorite: true,
		recreateInterval: 0,
		autoReplenish: false,
		useIntermediate: false,
		threatMonitor: false,
		clearGas: 2, // 2 is NO
		forwardToGroupID: undefined,
		forceOriginalBlockchain: false
	},
	objects: {
		bankAccounts: [],
		coinExchanges: [
			{ text: 'Not Used', value: 0 },
			{ text: 'Coin Exchange', value: 1 },
			{ text: 'Anonymous Exchange', value: 2 }
		],
		monitorWallet: {
			coinCode: undefined,
			network: undefined,
			availableNetworks: []
		},
		forwardToWallets: [],
		proxyList: [],
		plaid: {
			plaidMeta: undefined,
			plaidToken: undefined,
			plaidLoaded: false,
			plaidError: undefined
		},
		modal: {
			open: false,
			title: '',
			text: '',
			type: 'success'
		},
		accounts: [],
		wallets: [],
		apps: [],
		cards: [],
		banks: [],
		plaids: [],
		authentication_atempt: 0,
		authentication: {},
		wallet_id: 0,

		editItem: {},
		editType: undefined
	},
	states: {
		isLoad: false,
		isLoadApps: false,
		isLoadWallets: false,
		isLoadCards: false,
		isLoadBanks: false,
		authOpen: false,
		appAdd: false,
		cardAdd: false,
		proxyState: proxyStateTypes.initial,
		appState: proxyStateTypes.initial,
		showEdit: false,
		showWallets: true,
		showApps: true,
		showBanks: true,
		showCards: true,
		showEmpty: false
	}
};

export const VisibleAccountsCount = writable(0);
export const AccountsInterface = writable(clone(AccountsMethods));

const AccountEditMethods: IAccountEditMethods = {
	open: false,
	data: {
		name: '',
		secretKey: '',
		type: -1,
		appID: -1,
		favorite: false,
		bankName: '',
		typeAccount: '',
		blockchainInternalURL: '',
		isBB: false,
		isCreditAccount: false,
		blockchainExternalURL: '',
		bankID: '',
		forceOriginalBlockchain: false,
		coins: [],
		plaidID: -1,
		lockedType: '',
		tag: '',
		isSecretKeyExists: false,
		forwardToGroupID: -1
	},
	app: {
		apiKey: '',
		exchangeID: -1,
		name: '',
		proxyID: -1,
		bankName: '',
		autoReplenish: false,
		autoReplinishMinTrigger: 0,
		autoReplinishAmount: 0
	}
};
export const AccountsEditInterface = writable(clone(AccountEditMethods));

const modal = new ModalCreate();

let handleAPIInput_tmr: NodeJS.Timeout;
export class Accounts {
	init = async () => {
		const _AccountsInterface = get(AccountsInterface);
		const _accounts = get(accountsIncludingSub);

		const wallets = [];
		for (const account of _accounts) {
			if (account.isDepositAllowed) wallets.push(account);
		}

		_AccountsInterface.objects.forwardToWallets = wallets;
		updateStore.store = AccountsInterface;
		updateStore.value = _AccountsInterface;
		updateStore.update();
	};

	create = async (advancedMode = false) => {
		const _AccountsInterface = get(AccountsInterface);
		const passObj = { ..._AccountsInterface.account };

		// WALLET
		if (passObj.type == accountType.IncomeWallet) {
			if (_AccountsInterface.ui.createType == walletType.DEFAULT_WALLET) {
				passObj.bankID = '< NEW >';
			} else if (_AccountsInterface.ui.createType == walletType.IMPORT_WALLET) {
				const getWallet = await fetch.POSTJSON('getWallet', { key: passObj.secretKey });
				if (getWallet.ok) {
					const gwRes = await getWallet.json();
					passObj.bankID = gwRes;
				} else {
					return;
				}
			} else if (_AccountsInterface.ui.createType == walletType.MONITOR_WALLET) {
				_AccountsInterface.account.coins = [{ coinCode: _AccountsInterface.objects.monitorWallet.coinCode, network: _AccountsInterface.objects.monitorWallet.network }];
			}
		}

		// BANK
		if (passObj.type == accountType.Bank) {
			if (!_AccountsInterface.objects.plaid.plaidMeta) {
				_AccountsInterface.objects.plaid.plaidError = 'Plaid bank connection missing. Please connect your Plaid before saving a bank connector.';
				updateStore.store = AccountsInterface;
				updateStore.value = _AccountsInterface;
				updateStore.update();
				return false;
			}

			if (_AccountsInterface.account.type == accountType.Bank && _AccountsInterface.objects.plaid.plaidMeta) {
				const meta = _AccountsInterface.objects.plaid.plaidMeta;
				const _accountInformation = get(accountInformation);
				const passObj = {
					public_token: _AccountsInterface.objects.plaid.plaidToken,
					institution_id: meta['institution'].institution_id,
					institution_name: meta['institution'].name,
					accounts: meta['accounts'],
					userID: _accountInformation?.uid,
					customerID: _accountInformation?.cid,
					replaceID: undefined,
					name: _AccountsInterface.account.name
				};
				const retrieveToken = await fetch.fetch(`${LOCATION_API}/api/PlaidToken/RetrieveToken`, {
					method: 'POST',
					headers: {
						'Content-Type': 'application/json'
					},
					body: JSON.stringify(passObj)
				});

				if (retrieveToken.ok) {
					_AccountsInterface.objects.modal.type = 'success';
					_AccountsInterface.objects.modal.title = `${_AccountsInterface.ui.wizardTitle} Created`;
					_AccountsInterface.objects.modal.text = '';
				} else {
					_AccountsInterface.objects.modal.type = 'error';
					_AccountsInterface.objects.modal.title = `Plaid Error`;
					_AccountsInterface.objects.modal.text = `A problem occured during retrieving a Plaid token. Please try again or contact our support team for assistance.`;
				}
				_AccountsInterface.objects.modal.open = true;

				updateStore.store = AccountsInterface;
				updateStore.value = _AccountsInterface;
				updateStore.update();

				return false; // STOPS THE CODE BECUASE WITH BANK SAVEAPP AND SAVEACCOUNT SHOULDN'T BE CREATED
			}
		}

		let createAccount = undefined;
		if (passObj.type == accountType.IncomeWallet && _AccountsInterface.ui.createType == 1) {
			createAccount = { createAccount: 2 }; // storagewallet
		}

		const response = await fetch.POSTJSON('saveApp', { data: passObj, ...createAccount });
		if (response.ok) {
			// IF NOT WALLET ACCOUNT (WALLETS ACCOUNT DON'T NEED RUNNING saveAccount SEPARATLY, SERVER DOES IT AUTOMATICALLY BASED ON API FLAG )
			if (passObj.type != accountType.IncomeWallet || (passObj.type == accountType.IncomeWallet && _AccountsInterface.ui.createType != 1)) {
				// NOT NEW WALLET (ALL OTHERS AND IMPORT/MONITOR WALLET)
				const appResponse = await response.json();

				// CREATE ACCOUNT FOR JUST CREATED APP
				const accountObj: ISaveAccountRequestDataObject = {};
				accountObj.id = -1;
				accountObj.type = _AccountsInterface.account.type == accountType.IncomeWallet ? 2 : _AccountsInterface.account.type;
				accountObj.appID = appResponse.app.id;
				accountObj.name = appResponse.app.name;
				accountObj.favorite = _AccountsInterface.account.favorite;
				if (appResponse.app.exchangeID) accountObj.exchangeID = appResponse.app.exchangeID;
				accountObj.status = 2;

				const accountRes = await fetch.POSTJSON('saveAccount', { data: accountObj });

				if (accountRes.ok && _AccountsInterface.objects.modal) {
					_AccountsInterface.objects.modal.open = true;
					_AccountsInterface.objects.modal.title = `${_AccountsInterface.ui.wizardTitle} Created`;
				}
			} else {
				_AccountsInterface.objects.modal.open = true;
				_AccountsInterface.objects.modal.title = `${_AccountsInterface.ui.wizardTitle} Created`;
			}

			updateStore.store = AccountsInterface;
			updateStore.value = _AccountsInterface;
			updateStore.update();

			if (advancedMode) {
				await this.initPage(true);
			}
		}
	};

	handleType = async (reset?: boolean) => {
		const _AccountsInterface = get(AccountsInterface);

		if (reset) {
			// reset selected coins
			_AccountsInterface.account.coins = [];
		}

		if (_AccountsInterface.account.type == accountType.IncomeWallet) {
			// IF WALLET
			if (_AccountsInterface.ui.createType == walletType.DEFAULT_WALLET) {
				_AccountsInterface.ui.wizardTitle = 'New Wallet';
				if (_AccountsInterface.account.name == '' || (_AccountsInterface.account.name.startsWith('My') && _AccountsInterface.account.name.endsWith('Wallet'))) {
					// _AccountsInterface.account.name = `My ${_AccountsInterface.account.bankName} Wallet`;
					if (_AccountsInterface.account.coins.length) {
						if (_AccountsInterface.account.coins.length == 1) {
							_AccountsInterface.account.name = `My ${_AccountsInterface.account.coins[0].coinCode} Wallet`;
						} else if (_AccountsInterface.account.coins.length > 1) {
							_AccountsInterface.account.name = `My Multicoin Wallet`;
							_AccountsInterface.account.forceOriginalBlockchain = false;
						}
					}
				}
			} else if (_AccountsInterface.ui.createType == walletType.IMPORT_WALLET) {
				_AccountsInterface.account.name = '';
				_AccountsInterface.ui.wizardTitle = 'Import Wallet';
			} else {
				_AccountsInterface.account.name = '';
				_AccountsInterface.ui.wizardTitle = 'Monitor Wallet';
			}
		} else if (_AccountsInterface.account.type == accountType.Exchange) {
			// IF API CONNECTOR
			_AccountsInterface.ui.wizardTitle = 'New API Connector';
			const selectedAPI = _AccountsInterface.ui.apiConnectors.filter((type) => type.value == _AccountsInterface.account.exchangeID);
			_AccountsInterface.account.apiKey = '';
			_AccountsInterface.account.secretKey = '';
			_AccountsInterface.account.proxyID = 0;
			_AccountsInterface.account.lockedType = 0; // coin exchanges
			_AccountsInterface.account.tag = '';
			if (
				(selectedAPI && selectedAPI.length > 0 && _AccountsInterface.account.name == '') ||
				(_AccountsInterface.account.name.startsWith('My') && _AccountsInterface.account.name.endsWith('Connector'))
			) {
				_AccountsInterface.account.name = `My ${selectedAPI[0].text} Connector`;
			}

			if (_AccountsInterface.objects.proxyList.length == 0) {
				const response = await fetch.POSTJSONSILENT('getProxies', {});
				if (response.ok) {
					_AccountsInterface.objects.proxyList = await response.json();
				}
			}
		} else if (_AccountsInterface.account.type == accountType.Bank) {
			// BANK
			this.loadPlaid();
			_AccountsInterface.ui.wizardTitle = 'New Bank Connector';
		}

		updateStore.store = AccountsInterface;
		updateStore.value = _AccountsInterface;
		updateStore.update();
	};

	getWallet = async (key?: string) => {
		let passObj = {};
		if (key) passObj = { key: key };
		const response = await fetch.POSTJSON('getWallet', passObj);
		let res = undefined;
		if (response.ok) {
			res = await response.json();
		}
		return res;
	};

	resetWizard = async (type?: number) => {
		const _AccountsInterface = get(AccountsInterface);
		const _AccountsMethods = clone(AccountsMethods);
		const currentType = _AccountsInterface.account.type;

		if (type && type > 0) {
			// tab switch only
			_AccountsMethods.account.type = currentType;
		}

		const linkHandler: any = window['linkHandler'];
		if (linkHandler) {
			linkHandler.destory();
			delete window['linkHandler'];
		}

		_AccountsMethods.ui.w_count = _AccountsInterface.ui.w_count !== 0 ? _AccountsInterface.ui.w_count : _AccountsMethods.ui.w_count;
		_AccountsMethods.ui.a_count = _AccountsInterface.ui.a_count !== 0 ? _AccountsInterface.ui.a_count : _AccountsMethods.ui.a_count;
		_AccountsMethods.ui.c_count = _AccountsInterface.ui.c_count !== 0 ? _AccountsInterface.ui.c_count : _AccountsMethods.ui.c_count;
		_AccountsMethods.ui.b_count = _AccountsInterface.ui.b_count !== 0 ? _AccountsInterface.ui.b_count : _AccountsMethods.ui.b_count;

		multiUpdateStore.store = AccountsInterface;
		multiUpdateStore.set = [{ object: 'account', value: _AccountsMethods.account }, type && type > 0 ? null : { object: 'ui', value: _AccountsMethods.ui }];
		multiUpdateStore.update();

		if (type && type > 0) {
			// tab switch only
			await this.init();
		}
	};

	handleAPIInput = async () => {
		if (handleAPIInput_tmr) clearTimeout(handleAPIInput_tmr);
		handleAPIInput_tmr = setTimeout(async () => {
			const _AccountsInterface = get(AccountsInterface);

			if (_AccountsInterface.account.apiKey == '' || _AccountsInterface.account.secretKey == '') return false;

			const passObj: { exchangeID?: EExchange | undefined; apiK?: string; secretK?: string; appID?: string; proxy?: string } = {};
			passObj['exchangeID'] = _AccountsInterface.account.exchangeID;
			passObj['apiK'] = _AccountsInterface.account.apiKey;
			passObj['secretK'] = _AccountsInterface.account.secretKey;
			passObj['appID'] = _AccountsInterface.account.appID;
			passObj['proxy'] = _AccountsInterface.account.proxy;

			const response = await fetch.POSTJSON('getBankAccount', passObj);
			if (response.ok) {
				const bankResponse = await response.json();
				_AccountsInterface.objects.bankAccounts = bankResponse;
				updateStore.store = AccountsInterface;
				updateStore.value = _AccountsInterface;
				updateStore.update();
			}
		}, 1000);
	};

	extractProxyName = (selectedID: string | number, list: TProxies) => {
		const _AccountsInterface = get(AccountsInterface);
		let proxyString = '';
		if (list.length > 0 && selectedID > 0) {
			const ps = list.filter((proxy) => proxy.id == selectedID);
			proxyString = ps[0].proxy;
		}
		_AccountsInterface.account.proxy = proxyString;
		updateStore.store = AccountsInterface;
		updateStore.value = _AccountsInterface;
		updateStore.update();
	};

	loadPlaid = async () => {
		const _AccountsInterface = get(AccountsInterface);

		if (!window['Plaid']) {
			loadScript('https://cdn.plaid.com/link/v2/stable/link-initialize.js')
				.then((data) => {
					this.initPlaid();
				})
				.catch((err) => {
					_AccountsInterface.objects.plaid.plaidLoaded = true;
					_AccountsInterface.objects.plaid.plaidError = err;
					updateStore.store = AccountsInterface;
					updateStore.value = _AccountsInterface;
					updateStore.update();
				});
		} else {
			this.initPlaid();
		}
	};

	initPlaid = async () => {
		const _AccountsInterface = get(AccountsInterface);

		const fetchLinkToken = async () => {
			const response = await fetch.fetch(`${LOCATION_API}/api/PlaidToken/CreateLinkToken`, { method: 'POST' });
			const responseJSON = await response.json();
			return responseJSON.link_token;
		};

		const configs = {
			// 1. Pass a new link_token to Link.
			token: await fetchLinkToken(),
			onLoad: () => {
				_AccountsInterface.objects.plaid.plaidLoaded = true;
				_AccountsInterface.objects.plaid.plaidError = undefined;
				updateStore.store = AccountsInterface;
				updateStore.value = _AccountsInterface;
				updateStore.update();
			},
			onSuccess: async function (public_token: string, metadata: any) {
				const _AccountsInterface = get(AccountsInterface);
				_AccountsInterface.objects.plaid.plaidToken = public_token;
				_AccountsInterface.objects.plaid.plaidMeta = metadata;
				_AccountsInterface.account.name = metadata['institution'].name;
				updateStore.store = AccountsInterface;
				updateStore.value = _AccountsInterface;
				updateStore.update();
			},
			onExit: async function () {
				const linkHandler: any = window['linkHandler'];
				if (!linkHandler) return;
				linkHandler.destroy();
				delete window['linkHandler'];
			}
		};

		const plaid: any = window['Plaid'];
		const linkHandler = plaid.create(configs);
		linkHandler.open();
	};

	getBanks = async () => {
		const response = await fetch.POSTJSON('getPlaids', { id: 0 });
		let res;
		if (response.ok) {
			res = await response.json();
			multiUpdateStore.store = AccountsInterface;
			multiUpdateStore.set = [{ object: 'objects', key: 'plaids', value: res }];
			multiUpdateStore.update();
		}
		return res;
	};

	close = async () => {
		const _AccountsMethods = clone(AccountsMethods);

		multiUpdateStore.store = AccountsInterface;
		multiUpdateStore.set = [
			{ object: 'objects', value: _AccountsMethods.objects },
			{ object: 'states', value: _AccountsMethods.states },
			{ object: 'account', value: _AccountsMethods.account },
			{ object: 'states', key: 'isLoadBanks', value: true }
		];
	};

	saveAccount = async (e: IAccountEditMethodsData | TAccountsType) => {
		const response = await fetch.POSTJSON('SaveAccount', { data: e });
		if (response.ok) {
			return true;
		}
		return false;
	};

	availableNetworks = async (coinCode: string, defaultOnly = true) => {
		if (!coinCode) return;
		const response = await fetch.POSTJSON('availableNetworks', { coinCode });
		if (response.ok) {
			const res: TNetworks = await response.json(),
				defaultNet = res.filter((i) => i.isDefault);
			return defaultOnly ? defaultNet : res;
		}
		return [];
	};
	getProxies = async () => {
		const response = await fetch.POSTJSON('getProxies', {});
		if (response.ok) {
			const res = await response.json();

			updateStore.store = AccountsInterface;
			updateStore.object = 'objects';
			updateStore.key = 'proxyList';
			updateStore.value = res;
			updateStore.update();

			return res;
		}
		return [];
	};

	checkProxy = async (e: number | undefined) => {
		const _AccountsInterface = get(AccountsInterface);
		_AccountsInterface.states.proxyState = proxyStateTypes.loading;
		updateStore.store = AccountsInterface;
		updateStore.value = _AccountsInterface;
		updateStore.update(); // instant update for loading icon

		const response = await fetch.POSTJSONSILENT('checkProxy?value=' + e, {});
		if (response.ok) {
			const res = await response.text();
			_AccountsInterface.states.proxyState = res == 'False' ? proxyStateTypes.fail : proxyStateTypes.success;
		} else {
			console.log('failed');
			_AccountsInterface.states.proxyState = proxyStateTypes.fail;
		}

		updateStore.store = AccountsInterface;
		updateStore.value = _AccountsInterface;
		updateStore.update();

		// logic like this should be done differently. Error states don't revert automatically, they should clear themselves either on next check with different status or once field is changed, etc.
		// setTimeout(() => {
		// 	_AccountsInterface.states.proxyState = proxyStateTypes.initial;
		// 	updateStore.store = AccountsInterface;
		// 	updateStore.value = _AccountsInterface;
		// 	updateStore.update();
		// }, 5500);
	};

	checkApp = async (e: IApp) => {
		const _AccountsInterface = get(AccountsInterface);
		_AccountsInterface.states.appState = proxyStateTypes.loading;
		updateStore.store = AccountsInterface;
		updateStore.value = _AccountsInterface;
		updateStore.update(); // instant update for loading icon

		const postData = {
			cboProxy: e.proxyID,
			txtAPIkey: e.apiKey,
			cboExchange: e.exchangeID
		};

		const response = await fetch.POSTJSONSILENT('checkAppAPI?id=app' + e.id, postData);
		if (response.ok) {
			const res = await response.text();
			_AccountsInterface.states.appState = res == 'False' ? proxyStateTypes.fail : proxyStateTypes.success;
		} else {
			_AccountsInterface.states.appState = proxyStateTypes.fail;
		}

		updateStore.store = AccountsInterface;
		updateStore.value = _AccountsInterface;
		updateStore.update();
	};

	saveApp = async (e: IApp) => {
		const response = await fetch.POSTJSON('SaveApp', { data: e });
		let res;
		if (response.ok) {
			res = await response.json();
			if (res.errors.length == 0) {
				return true;
			}
		}
		return false;
	};

	initPage = async (forcePull = false) => {
		const _AccountsInterface = get(AccountsInterface);
		const response = await fetch.POSTJSON('getAccounts', { dashboard: true }, { cache: true, cacheMaxAgeSeconds: 3600, forceNewCache: forcePull });

		let res = undefined;
		if (response.ok) {
			res = await response.json();

			res = res.sort((a: IAccountView3, b: IAccountView3) => {
				return Number(b?.favorite) - Number(a?.favorite);
			});

			// Filtering Wallets from Accounts
			const wallets = res.filter((e: IAccountView3) => {
				return (e.type === accountType.IncomeWallet || e.type === accountType.StorageWallet || e.type === accountType.InterestWalet) && !e.nftStore;
			});
			for (let index = 0; index < wallets.length; index++) {
				wallets[index].showSubAccounts = true;
			}

			let apps: TAccountsTypes = [];
			let cards: TAccountsTypes = [];
			let banks: TAccountsTypes = [];
			const responseApps: TApps = await getApps(forcePull);
			if (responseApps.length) {
				apps = res.filter((e: IAccountView3) => {
					return e.type === accountType.Exchange;
				});
				for (let index = 0; index < apps.length; index++) {
					apps[index].app = responseApps.filter((e) => {
						return e.id == apps[index].appID;
					});
				}

				// Filtering Cards
				cards = res.filter((e: IAccountView3) => {
					return e.type === accountType.DebitCard;
				});

				for (let index = 0; index < cards.length; index++) {
					cards[index].app = responseApps.filter((e: IApp) => {
						return e.id == cards[index].appID;
					});
				}

				// Filtering Banks
				banks = res.filter((e: IAccountView3) => {
					return e.type === accountType.Bank;
				});
				for (let index = 0; index < banks.length; index++) {
					banks[index].app = responseApps.filter((e: IApp) => {
						return e.id == banks[index].appID;
					});
				}
			}

			multiUpdateStore.store = AccountsInterface;
			multiUpdateStore.set = [
				{ object: 'objects', key: 'wallets', value: wallets },
				{ object: 'objects', key: 'apps', value: apps },
				{ object: 'objects', key: 'cards', value: cards },
				{ object: 'objects', key: 'accounts', value: res },
				{ object: 'objects', key: 'banks', value: banks },
				{ object: 'states', key: 'isLoad', value: true },
				{ object: 'states', key: 'showEmpty', value: _AccountsInterface.objects.banks.length == 0 && wallets.length == 0 && apps.length == 0 && cards.length == 0 ? true : false },
				{ object: 'ui', key: 'w_count', value: wallets.length },
				{ object: 'ui', key: 'a_count', value: apps.length },
				{ object: 'ui', key: 'c_count', value: cards.length },
				{ object: 'ui', key: 'b_count', value: banks.length }
			];
			multiUpdateStore.update();
		}
	};

	pinChange = async (e: TAccountsType) => {
		e.favorite = !e.favorite;
		e.status = 3;
		await this.saveAccount(e);
		await this.initPage(true);
	};

	saveAccountBulk = async (data: IAccountEditMethodsData) => {
		if (data.subAccounts.length) {
			data['subAccounts'].forEach((account) => {
				account.status = 3; // 3 for update status
				account.name = data.name; // data.name which is $AccountsEditInterface.data.name which being edited
			});

			const response = await fetch.POSTJSON('saveAccountBulk', { data: data.subAccounts });
			if (response.ok) {
				return true;
			}
		}
		return false;
	};

	updateAccount = async (fromDashboard = false) => {
		let result;
		const _AccountsEditInterface = get(AccountsEditInterface);
		if (
			!_AccountsEditInterface.data['multiCoin'] &&
			(_AccountsEditInterface.data['type'] === accountType.IncomeWallet ||
				_AccountsEditInterface.data['type'] === accountType.StorageWallet ||
				_AccountsEditInterface.data['type'] === accountType.InterestWalet ||
				_AccountsEditInterface.data['type'] === accountType.Bank)
		) {
			_AccountsEditInterface.data['status'] = 3;
			result = await this.saveAccount(_AccountsEditInterface.data);
			// result = await this.saveAccountBulk(_AccountsEditInterface.data);
		} else if (_AccountsEditInterface.data['multiCoin']) {
			_AccountsEditInterface.data['status'] = 3;
			result = await this.saveAccountBulk(_AccountsEditInterface.data);
		}

		// THIS CODE NEEDS TO BE REPLACED COMPLETELY - THERE MUST NEVER BE ANY LOGIC THAT LOOKS FOR HARDCODED CURRENCY SYMBOL! SERVER MUST BRING STRIPPED UNFORMATTED DATA
		if (_AccountsEditInterface.data['type'] === accountType.Exchange || _AccountsEditInterface.data['type'] == accountType.DebitCard) {
			_AccountsEditInterface.data['status'] = 3;
			_AccountsEditInterface.app['status'] = 3;
			let res;
			if (_AccountsEditInterface.data['type'] !== accountType.Bank) {
				res = await this.saveAccount(_AccountsEditInterface.data);
			} else {
				res = true;
			}
			if (res) {
				result = await this.saveApp(_AccountsEditInterface.app);
			}
		}

		if (result) {
			if (fromDashboard) {
				await getAccounts({ cache: true, forceNewCache: true });
			} else {
				await this.initPage(true);
			}
			modal.modalType = 'Success';
			modal.modalOpen = true;
			modal.modalTitle = 'Account Updated Successfully';
			modal.modalOnClose = async () => {
				await this.closeModal();
				// await this.close();
			};
			modal.create();
		}
	};

	closeModal = async () => {
		const _AccountEditMethods = clone(AccountEditMethods);
		updateStore.store = AccountsEditInterface;
		updateStore.value = _AccountEditMethods;
		await updateStore.update();
	};

	afterSearch = () => {
		const _AccountsInterface = get(AccountsInterface);

		if (_AccountsInterface.objects.wallets.length > 0) {
			const w_count = Object(_AccountsInterface.ui.ref.wallets).filter((e: HTMLElement) => {
				return e && e.className && !e.className.includes('dn-i');
			});
			_AccountsInterface.ui.w_count = w_count.length;
			if (_AccountsInterface.ui.w_count !== 0) {
				_AccountsInterface.states.showWallets = true;
			}
		}

		if (_AccountsInterface.objects.apps.length > 0) {
			const a_count = Object(_AccountsInterface.ui.ref.apps).filter((e: HTMLElement) => {
				return e && e.className && !e.className.includes('dn-i');
			});
			_AccountsInterface.ui.a_count = a_count.length;
			if (_AccountsInterface.ui.a_count !== 0) {
				_AccountsInterface.states.showApps = true;
			}
		}
		if (_AccountsInterface.objects.cards.length > 0) {
			const c_count = Object(_AccountsInterface.ui.ref.cards).filter((e: HTMLElement) => {
				return e && e.className && !e.className.includes('dn-i');
			});
			_AccountsInterface.ui.c_count = c_count.length;
			if (_AccountsInterface.ui.c_count !== 0) {
				_AccountsInterface.states.showCards = true;
			}
		}
		if (_AccountsInterface.objects.banks.length > 0) {
			const b_count = Object(_AccountsInterface.ui.ref.banks).filter((e: HTMLElement) => {
				return e && e.className && !e.className.includes('dn-i');
			});
			_AccountsInterface.ui.b_count = b_count.length;
			if (_AccountsInterface.ui.b_count !== 0) {
				_AccountsInterface.states.showBanks = true;
			}
		}

		if (!_AccountsInterface.ui.w_count && !_AccountsInterface.ui.a_count && !_AccountsInterface.ui.c_count && !_AccountsInterface.ui.b_count) {
			_AccountsInterface.states.showEmpty = true;
		} else {
			_AccountsInterface.states.showEmpty = false;
		}

		updateStore.store = AccountsInterface;
		updateStore.value = _AccountsInterface;
		updateStore.update();
	};

	toggleList = (e: string | number | null) => {
		const _AccountsInterface = get(AccountsInterface);
		let param = 'all';

		switch (e) {
			case 1: // all
			case 2: // wallets
			case 3: // api
			case 4: // banks
			case 5: // debit cards
				_AccountsInterface.states.showWallets = true;
				_AccountsInterface.states.showApps = true;
				_AccountsInterface.states.showBanks = true;
				_AccountsInterface.states.showCards = true;

				param = e.toString();
				// eslint-disable-next-line no-case-declarations
				const _URLParams = new URLParams();
				_URLParams.set('type', param);
				_URLParams.push();

				break;
			case 'wallets':
				_AccountsInterface.states.showWallets = !_AccountsInterface.states.showWallets;
				break;
			case 'apps':
				_AccountsInterface.states.showApps = !_AccountsInterface.states.showApps;
				break;
			case 'banks':
				_AccountsInterface.states.showBanks = !_AccountsInterface.states.showBanks;
				break;
			case 'cards':
				_AccountsInterface.states.showCards = !_AccountsInterface.states.showCards;
				break;
		}

		updateStore.store = AccountsInterface;
		updateStore.value = _AccountsInterface;
		updateStore.update();
	};

	showWizard = () => {
		updateStore.store = AccountsInterface;
		updateStore.object = 'ui';
		updateStore.key = 'showWizard';
		updateStore.value = true;
		updateStore.update();
	};

	toggleAutoReplanish = (app: IApp) => {
		if (!app.autoReplenish) {
			app.autoReplinishMinTrigger = 0;
			// data.app[0].autoReplinishMinTrigger_ = 0;
			app.autoReplinishAmount = 0;
			// data.app[0].autoReplinishAmount_ = 0;

			updateStore.store = AccountsEditInterface;
			updateStore.object = 'app';
			updateStore.value = app;
			updateStore.update();
		}
	};

	formatIfDashboard = async () => {
		const _AccountsEditInterface = get(AccountsEditInterface);
		await getApps(true);

		const app = get(apps).filter((e: IApp) => {
			return e.id === _AccountsEditInterface.data['appID'];
		});

		updateStore.store = AccountsEditInterface;
		updateStore.object = 'app';
		updateStore.value = app;
		updateStore.update();
	};
	// appsAddPopup = async() => {
	//     await this.getProxies();
	//     updateStore.store = AccountsInterface;
	//     updateStore.object = "states";
	//     updateStore.key = "appAdd";
	//     updateStore.value = true;
	//     updateStore.update();

	// }

	// https://www.globaltest.com/api/Site/saveApp
}

export const accountEdit = async (account: TAccountsType) => {
	const ac = clone(account);

	const app = account.app && account.app[0] ? clone(account.app[0]) : clone(AccountEditMethods.app);

	multiUpdateStore.store = AccountsEditInterface;
	multiUpdateStore.set = [
		{ object: 'data', value: ac },
		{ object: 'app', value: app },
		{ object: 'open', value: true }
	];
	await multiUpdateStore.update();
};

/*
Public Enum eAppType
    None = 0
    Wallet = 1
    Bank = 4
    Exchange = 5
    DebitCard = 6
End Enum
*/
