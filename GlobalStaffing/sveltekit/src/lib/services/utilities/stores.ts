import { writable, derived, type Writable } from 'svelte/store';
import { eTestingLevel } from '../misc/types';
import { get } from 'svelte/store';
import type { AfterNavigate, BeforeNavigate } from '@sveltejs/kit';

// GENERAL STORES
class SessionSettingsInitial implements Session.sessionSettingsResult {
	locale = 'en-US';
	currency = 'USD-';
	cryptoDefault = 'USDC-ETH';
	decimals = '.';
	thousands = ',';
	currencyFormat = '$x';
	theme = 2;
	dictDt = '2022-11-15T14:28:22.6562044+01:00';
	isLoggedIn = false;
	isSuperUser = false;
	isMasterUser = false;
	tokenDt = '2023-02-09T14:34:01Z';
	customerName = 'XXX';
	startDate = '2019-11-11T00:00:00';
	firstName = 'User';
	emailAddress = 'user@email.com';
	countryCode = 'US';
	approvals = [];
	notifications = [];
	escrow = 0.0;
	availableFunds = 0.0;
	customerList = null;
	pendingInvoices = 0;
	gasPrices = [];
	incomingGasWallet = '';
	replenishGasWallet = '';
	replenishGasWalletBalanceCoin = '';
	replenishGasWalletBalanceFiat = '';
	announcements = [];
	customerState = 1;
	publicInvoice = false;
	reserveID = 1;
	systemState = 1;
	accountingToken = false;
	kycLevel = 0;
	uKycId = 3;
	uid = 0;
	cid = 0;
	kycApproved = false;
	kycSubmitted = false;
	kycRejectReasons = null;
	loginStatus = 0;
	captchaNeeded = false;
	advancedSettings = false;
	publicTokens = [];
	// headerMenu = {};
	permissions = {} as Session.Permissions;
	testingLevel = eTestingLevel.None;
}
export const sessionSettings = writable<Session.sessionSettingsResult>(new SessionSettingsInitial());
export const accountInformationObject = (sessionSettings: Session.sessionSettingsResult) => {
	return {
		uid: sessionSettings.uid,
		cid: sessionSettings.cid,
		emailAddress: sessionSettings.emailAddress,
		customerName: sessionSettings.customerName,
		customerState: sessionSettings.customerState,
		firstName: sessionSettings.firstName,
		isLoggedIn: sessionSettings.isLoggedIn,
		isSuperUser: sessionSettings.isSuperUser,
		isMasterUser: sessionSettings.isMasterUser,
		kycLevel: sessionSettings.kycLevel,
		kycApproved: sessionSettings.kycApproved,
		kycSubmitted: sessionSettings.kycSubmitted,
		kycRejectReasons: sessionSettings.kycRejectReasons,
		loginStatus: sessionSettings.loginStatus,
		systemState: sessionSettings.systemState,
		captchaNeeded: sessionSettings.captchaNeeded,
		publicInvoice: sessionSettings.publicInvoice,
		accountingToken: sessionSettings.accountingToken,
		reserveID: sessionSettings.reserveID,
		testingLevel: sessionSettings.testingLevel,
		incomingGasWallet: sessionSettings.incomingGasWallet,
		replenishGasWallet: sessionSettings.replenishGasWallet,
		replenishGasWalletBalanceCoin: sessionSettings.replenishGasWalletBalanceCoin,
		replenishGasWalletBalanceFiat: sessionSettings.replenishGasWalletBalanceFiat,
		settingsData: {} as Settings.getSettingsDataResult
	};
};
export const accountInformation = writable(accountInformationObject(get(sessionSettings)));
export const updateAccountInformation = async () => {
	const _sessionSettings: Session.sessionSettingsResult = get(sessionSettings);
	const r = accountInformationObject(_sessionSettings);
	let permissionsImport = (await import('$lib/services/utilities/permissions').then((module) => module.permissions)) ?? undefined;
	if (permissionsImport) {
		const _permissions = get(permissionsImport);
		const settingsData = _permissions?.settingsData ?? ({} as Settings.getSettingsDataResult);
		r.settingsData = settingsData;
	}
	await storeUpdate(accountInformation, r);
	return r ? r : undefined;
};

export const clearAccountInformation = async (preserveThemeID?: number) => {
	const resetSettings = new SessionSettingsInitial();
	if (preserveThemeID !== undefined) {
		resetSettings.theme = preserveThemeID;
	}
	await storeUpdate(sessionSettings, resetSettings);
};

class SessionStore {
	testingLevel = 0;
}
export const sessionStore = writable<SessionStore>(new SessionStore());

export const escrow = writable(0);
export const approvals = derived(sessionSettings, ($sessionSettings: Session.sessionSettingsResult) => $sessionSettings && $sessionSettings.approvals);
export const notifications = derived(sessionSettings, ($sessionSettings: Session.sessionSettingsResult) => $sessionSettings && $sessionSettings.notifications);
export const customersList: Writable<customerList | undefined> = writable(undefined);
export const pendingInvoices = writable(0);

export const tokenDate = derived(sessionSettings, ($sessionSettings: Session.sessionSettingsResult) => $sessionSettings && $sessionSettings.tokenDt);
export const captchaKey = writable('');

export const domains = writable<Session.domains>([] as Session.domains);
export const themeID = derived(sessionSettings, ($sessionSettings: Session.sessionSettingsResult) => $sessionSettings && $sessionSettings.theme);

export const dictVersion = derived(sessionSettings, ($sessionSettings: Session.sessionSettingsResult) => $sessionSettings && $sessionSettings.dictDt);
export const accountLocale = derived(sessionSettings, ($sessionSettings: Session.sessionSettingsResult) => {
	if ($sessionSettings == undefined) {
		return undefined;
	}
	const newObj = {
		countryCode: $sessionSettings.countryCode,
		locale: $sessionSettings.locale,
		currency: $sessionSettings.currency,
		cryptoDefault: $sessionSettings.cryptoDefault,
		decimals: $sessionSettings.decimals,
		thousands: $sessionSettings.thousands,
		currencyFormat: $sessionSettings.currencyFormat
	};
	return newObj;
});

export const gasInfo = derived(sessionSettings, ($sessionSettings: Session.sessionSettingsResult) => {
	if ($sessionSettings == undefined) {
		return undefined;
	}
	const newObj = {
		gasPrices: $sessionSettings.gasPrices
	};
	return newObj;
});
export const balanceChange = writable(false);

export const accounts: Writable<iAccountView3[]> = writable([]);
export const accountsWithBalance: Writable<Record<number, iAccountView3>> = writable({});
export const subAccountsWithBalance: Writable<Record<number, iAccountView3>> = writable({});
export const apps = writable<AddressBook.app[]>([]);
export const accountsIncludingSub: Writable<iAccountView3[] | []> = writable([]);
export const availableAssets = writable(undefined);

export const documentTitle = writable(undefined);

export const publicTokens = derived(sessionSettings, ($sessionSettings: Session.sessionSettingsResult) => {
	if ($sessionSettings == undefined) {
		return undefined;
	}
	let publicTokens = $sessionSettings.publicTokens && $sessionSettings.publicTokens.length > 0 ? $sessionSettings.publicTokens : undefined;
	if (publicTokens) {
		// sort by network and coinCode but all USDxxx coins sort on top then ETH network coins then the rest
		publicTokens = publicTokens
			.filter((item: any) => !item.isCredit)
			.sort((a, b) => {
				// First prioritize USD tokens
				if (a.coinCode.startsWith('USD') && !b.coinCode.startsWith('USD')) return -1;
				if (!a.coinCode.startsWith('USD') && b.coinCode.startsWith('USD')) return 1;

				// Then prioroitize BTC network tokens
				if (a.network === 'BTC' && b.network !== 'BTC') return -1;
				if (a.network !== 'BTC' && b.network === 'BTC') return 1;

				// Then prioritize ETH network tokens
				if (a.network === 'ETH' && b.network !== 'ETH') return -1;
				if (a.network !== 'ETH' && b.network === 'ETH') return 1;

				// Finally sort by network and then by coinCode
				return a.network.localeCompare(b.network) || a.coinCode.localeCompare(b.coinCode);
			});
		return publicTokens;
	}
});

export const accountsTokens: Writable<string[] | []> = writable([]);

export const publicTokensConsolidated = derived(publicTokens, ($publicTokens) => {
	if ($publicTokens == undefined) {
		return undefined;
	}
	const mergedPT: iCryptoCoinView1[] = [];
	const addedCoinCode: any = [];
	if ($publicTokens && $publicTokens.length) {
		for (const pt of $publicTokens) {
			if (addedCoinCode.includes(pt.coinCode)) continue;
			mergedPT.push(pt);
			addedCoinCode.push(pt.coinCode);
		}
	}
	return mergedPT;
});

export const allTokens = derived(sessionSettings, ($sessionSettings: Session.sessionSettingsResult) => {
	if ($sessionSettings == undefined) {
		return undefined;
	}
	let publicTokens = $sessionSettings.publicTokens && $sessionSettings.publicTokens.length > 0 ? $sessionSettings.publicTokens : undefined;
	if (publicTokens) {
		publicTokens = publicTokens.filter((item: any) => item.network);
		return publicTokens;
	}
});

export const userAccounts = writable(undefined);

class authInterface {
	payload = {} as iUserAuthenticationInput;
	response = {} as iUserAuthenticationResult;
	open = false;
	id = 0;
	OnSubmitRun?: (() => void | Promise<void> | Promise<Writable<any>>) | undefined;
	OnCloseRun?: (() => void | Promise<void> | Promise<Writable<any>>) | undefined;
}
export const authenticate = writable(new authInterface());
let authValidTimeout: NodeJS.Timeout | undefined = undefined;
export const authenticateInit = async (response: iUserAuthenticationResult, OnSubmitRun: () => void | Promise<void> | Promise<Writable<any>>) => {
	await storeUpdate(authenticate, { response: response, open: true, id: response.eventID, OnSubmitRun });
};
export const authenticateRead = async () => {
	const auth = get(authenticate);
	return auth;
};

export const authenticateReset = async () => {
	await storeUpdate(authenticate, new authInterface());
};

export const latestFetchStatus = writable(0); // while fetch pending value will be -1
export const fetchPendingCount = writable(0);
export const fetchPendingEndpoints: Writable<string[]> = writable([]);
export const fetchAPIErrorID = writable('');
export const latestLoginStatus = writable(0);

class SystemInformationClass {
	ISRUNNING = true;
	MAINTENANCE = false;
}
export const SystemInformation = writable(new SystemInformationClass());

interface customerList {
	groups: string[];
	notpinned: customerItem[];
	pinned: customerItem[];
}
interface customerItem {
	allowEditTag: string;
	id: number;
	link: string;
	name: string;
	tag: string;
}

/* ROUTE */
interface routeObjectModalComponent {
	modals: number;
	fullscreenModals: number;
}
class routeObject {
	initialized = false;
	isDashboard = false;
	travelling = false;
	params: Record<string, number | string> = {};
	isPublicRoute = false;
	isSessionCreatingRoute = false;
	page: null | undefined | string = '';
	allowScroll = true;
	scrollY = 0;
	scrollX = 0;
	navigation: AfterNavigate | BeforeNavigate | undefined = undefined;
	modalComponent: routeObjectModalComponent = {
		modals: 0,
		fullscreenModals: 0
	};
	data: Route.Data = { mobileUI: {} };
	mobile = {
		header: true
	};
}
export const route: Writable<routeObject> = writable(new routeObject());

/* THEME DATA */
interface themeDataDefaults {
	statusBarColor: string;
	statusBarColor_dark: string;
	bgPanelsColor: string;
	bgPanelsColor_dark: string;
}
interface themeDataDoamin {
	domain: string;
	name: string;
	id: number;
	api: string;
	meta: {
		content: string;
	};
}
interface themeData {
	statusBarColor: string;
	darkMode: boolean;
	defaults: themeDataDefaults;
	domain: themeDataDoamin;
	coinSVGIcons: string[];
}
export const themeData: Writable<themeData> = writable({
	statusBarColor: '#FFFFFF',
	darkMode: false,
	defaults: {
		statusBarColor: '#FFFFFF',
		statusBarColor_dark: '#000',
		bgPanelsColor: '#FFFFFF',
		bgPanelsColor_dark: '#000'
	},
	domain: {
		domain: '',
		name: '',
		id: 0,
		api: '',
		meta: {
			content: ''
		}
	},
	coinSVGIcons: [] as string[]
});

class StoreObjectData {
	object?: string; // content/object of a store
	key?: string; // optional key if object of objects
	value: any; // value for selected object/key OR whole object
}
class StoreObject extends StoreObjectData {
	store: any; // select existing writable store
}
class MultiStoreObject {
	store = {} as Writable<any> | undefined; // select existing writable store
	set: ({ object?: string; key?: string; value: any } | null)[] | undefined | Array<any> | Record<any, any> = [];
}
export class UpdateStore extends StoreObject {
	update = async () => {
		if (this.store != undefined) {
			this.store.update((value: any) => {
				if (this.object) {
					if (this.key) {
						if (this.key.split('.').length > 1) {
							const selector = this.key.split('.');
							if (selector.length == 1) {
								value[this.object][selector[0]] = this.value;
							} else if (selector.length == 2) {
								value[this.object][selector[0]][selector[1]] = this.value;
							} else if (selector.length == 3) {
								value[this.object][selector[0]][selector[1]][selector[2]] = this.value;
							}
						} else {
							value[this.object][this.key] = this.value;
						}
					} else {
						if (this.object.split('.').length > 1) {
							const selector = this.object.split('.');
							if (selector.length == 1) {
								value[selector[0]] = this.value;
							} else if (selector.length == 2) {
								value[selector[0]][selector[1]] = this.value;
							} else if (selector.length == 3) {
								value[selector[0]][selector[1]][selector[2]] = this.value;
							}
						} else {
							value[this.object] = this.value;
						}
					}
				} else {
					value = this.value;
				}
				this.store = undefined;
				this.object = undefined;
				this.key = undefined;
				this.value = undefined;
				return value;
			});
		}
	};
}
type storeUpdate = {
	[key: string]: any;
};
interface suConfig {
	replace: boolean; // if true it will replace whole store with new value instead of of looking for matching keys and updating its values
}

export const storeUpdate = async (store: Writable<any>, updateArray: Array<storeUpdate> | storeUpdate | number | string | boolean | undefined, suConfig = { replace: false }) => {
	store.update((v) => {
		// handle simple arrays without objects
		if (Array.isArray(updateArray)) {
			const arrayHasObjects =
				updateArray.length > 0 &&
				(typeof updateArray[0] === 'object' ||
					updateArray.every((value) => {
						return typeof value === 'object';
					}));
			if (!arrayHasObjects) {
				v = updateArray;
				return v;
			}
		}

		if (Array.isArray(updateArray) && !suConfig.replace) {
			for (const object of updateArray) {
				const key = Object.keys(object).pop();
				const value = Object.values(object).pop();
				if (key) {
					const selector = key.split('.');
					if (selector.length == 1) {
						v[selector[0]] = value;
					} else if (selector.length == 2) {
						v[selector[0]][selector[1]] = value;
					} else if (selector.length == 3) {
						v[selector[0]][selector[1]][selector[2]] = value;
					} else if (selector.length == 4) {
						v[selector[0]][selector[1]][selector[2]][selector[3]] = value;
					}
				} else {
					v = updateArray;
				}
			}
		} else {
			if (suConfig.replace || typeof updateArray === 'string' || typeof updateArray === 'number' || typeof updateArray === 'boolean') {
				v = updateArray;
			} else if (!Array.isArray(updateArray) && Array.isArray(updateArray) !== undefined) {
				const _updateArrayStoreObject = updateArray as storeUpdate;
				if (_updateArrayStoreObject) {
					const keys = Object.keys(_updateArrayStoreObject);

					for (const key of keys) {
						try {
							const selector = key.split('.');
							if (selector.length == 1) {
								v[selector[0]] = _updateArrayStoreObject[key];
							} else if (selector.length == 2) {
								v[selector[0]][selector[1]] = _updateArrayStoreObject[key];
							} else if (selector.length == 3) {
								v[selector[0]][selector[1]][selector[2]] = _updateArrayStoreObject[key];
							} else if (selector.length == 4) {
								v[selector[0]][selector[1]][selector[2]][selector[3]] = _updateArrayStoreObject[key];
							}
						} catch (error) {
							console.log(error);
						}
					}
				}
			}
		}
		return v;
	});
	return store;
};

/* Example of multiUpdateStore use:

    multiUpdateStore.store = HelpdeskInterface;
    multiUpdateStore.set = [
        { object: "ticket", value: _HelpdeskMethods.ticket },
        {object: "objects", key:"ticketAttachment", value:_HelpdeskMethods.objects.ticketAttachment},
        {object: "objects", key:"modal", value:_HelpdeskMethods.objects.modal}
    ]
await multiUpdateStore.update();

*/
export class MultiUpdateStore extends MultiStoreObject {
	update = async () => {
		if (this.store != undefined) {
			this.store.update((value: any) => {
				if (Array.isArray(this.set)) {
					for (const set of this.set) {
						if (!set) continue;
						if (set.object) {
							if (set.key) {
								if (set.key.split('.').length > 1) {
									const selector = set.key.split('.');
									if (selector.length == 1) {
										value[set.object][selector[0]] = set.value;
									} else if (selector.length == 2) {
										value[set.object][selector[0]][selector[1]] = set.value;
									} else if (selector.length == 3) {
										value[set.object][selector[0]][selector[1]][selector[2]] = set.value;
									}
								} else {
									value[set.object][set.key] = set.value;
								}
							} else {
								if (set.object.split('.').length > 1) {
									const selector = set.object.split('.');
									if (selector.length == 1) {
										value[selector[0]] = set.value;
									} else if (selector.length == 2) {
										value[selector[0]][selector[1]] = set.value;
									} else if (selector.length == 3) {
										value[selector[0]][selector[1]][selector[2]] = set.value;
									}
								} else {
									value[set.object] = set.value;
								}
							}
						} else {
							value = set.value;
						}
					}
				} else {
					value = this.set;
				}
				this.store = undefined;
				this.set = undefined;
				return value;
			});
		}
	};
}
/*
const updateStore = new UpdateStore;
updateStore.store = HelpdeskInterface;
updateStore.object = "objects";
updateStore.key = "tickets";
updateStore.value = tickets;
await updateStore.update();
*/
