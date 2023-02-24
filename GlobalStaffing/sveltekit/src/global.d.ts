// 🔴🔴🔴 IMPORTANT BBA INTERNALIZED FORMATS:
// Prefixes for types and intefraces names logic:
// i - for interfaces created and used for front end purposes, example: iAccountNFTAssetTag
// t - for types created and used for front end purposes, example: tApps
// e - for enums created and used for front end purposes, example: eAccountNFTAssetTagType

// 🙏 Store general types in app.d.ts, global.d.ts, specific types should go in appropriate Components folders /src/components/...

/// <reference types="svelte" />

declare namespace svelte.JSX {
	type HTMLAttrs<T> = {
		[key in keyof EventList as `on${key}`]: CustomEventHandler<T, EventList[key]>;
	};
	interface HTMLAttributes<T> extends HTMLAttrs<T> {
		hover: CompositionEventHandler<T>;
		leave: CompositionEventHandler<T>;
		'overflow-y': any; // BottomPane component CupertinoPane
		'hide-on-bottom': any; // BottomPane component CupertinoPane
	}
}

interface Dictionary<T> {
	[Key: string]: T;
}

type tTransactionStatusesKeys = keyof typeof eTransactionStatuses;

type tETransactionTypeKeys = keyof typeof eTransactionType;

type tProfileTypesKeys = keyof typeof eProfileTypes;

type tMenus = Record<string, string>;

type tProxies = Array<iProxy>;

type tKeyboardEvent = KeyboardEvent & { currentTarget: EventTarget & HTMLElement };

type tMouseEvent = MouseEvent & { currentTarget: EventTarget & HTMLElement };

type tApps = Array<iApp>;

type tAccountsType = iAccountView3 & { app: tApps };

type tAccountsTypes = Array<tAccountsType>;

type tBankAccounts = Array<iLookupItem>;

type tPlaids = Array<iPlaid>;

type tNetworks = Array<iNetwork>;

type tObject2 = { [key: string]: string | null | undefined } | null | undefined;

interface iCryptoCoinView1 {
	coinCode: string;
	coinCodeDisplay: string;
	decimals: number;
	network: string;
	isCredit: boolean;
	displayName: string;
}

interface iLookupItem {
	ID: string;
	Value: string;
	Selected: boolean;
}

interface iAnnouncement {
	id: number;
	type: eAnnouncementType;
	dt: Date;
	title: string;
	text: string;
	lastViewed: Date;
}

interface iProxy {
	id: number;
	zoneName: string;
	proxyZoneID: number;
	name: string;
	proxy: string;
	proxyStatus: number;
}

/* START: BBA GLOBALS */
interface iSessionSettingsOutput {
	locale: string;
	currency: string;
	cryptoDefault: string;
	decimals: string;
	thousands: string;
	currencyFormat: string;
	theme: number;
	dictDt: string;
	isLoggedIn: boolean;
	isSuperUser: boolean;
	isMasterUser: boolean;
	tokenDt: string;
	publicTokens?: {
		coinCode: string;
		coinCodeDisplay: string;
		decimals: number;
		network: string;
		isCredit: boolean;
		displayName: string;
	}[];
	headerMenu?: {
		[key: string]: string;
	};
	customerName: string;
	startDate: string;
	firstName: string;
	emailAddress: string;
	countryCode: string;
	approvals: {
		id: string;
		transactionID: string;
		customer: string;
		triggerBy: string;
		amountFiat: string;
		type: string;
		detail: string;
	}[];
	notifications: {
		id: string;
		transactionID: string;
		customer: string;
		triggerBy: string;
		amountFiat: string;
		type: string;
		detail: string;
	}[];
	escrow: number;
	availableFunds: number;
	customerList: null;
	pendingInvoices: number;
	gasPrices: null;
	announcements: any[];
	customerState: number;
	publicInvoice: boolean;
	reserveID: number;
	systemState: number;
	accountingToken: boolean;
	kycLevel: number;
	uKycId: number;
	uid: number;
	cid: number;
	kycApproved: boolean;
	kycSubmitted: boolean;
	kycRejectReasons: null;
	loginStatus: number;
	captchaNeeded: boolean;
	advancedSettings: boolean;
}

interface iGetSessionSettingsPayload {
	approvals: boolean;
	menu: boolean;
	announcements: boolean;
	escrow: boolean;
	gasPrices: boolean;
	notifications: boolean;
}
/* END: BBA GLOBALS */

/* START: Payments */
interface User {
	name: string;
	age: number;
}
interface User2 {
	name: string;
	age: number;
}
/* END: Payments */

/* START: Accounts */
interface iAccountsMethods {
	ui: {
		createType: number; // used on UI to determine what account type is being created
		wizardTitle: string;
		newMultiCoinWallet: boolean;
		apiConnectors: Array<{ text: string; value: number; disabled?: boolean }>;
		//allowCreate : false,
		w_count: number;
		a_count: number;
		c_count: number;
		b_count: number;
		showWizard: boolean;
		ref: {
			wallets: Array<HTMLElement>;
			apps: Array<HTMLElement>;
			cards: Array<HTMLElement>;
			banks: Array<HTMLElement>;
		};
	};
	account: {
		type: number;
		bankID: string | undefined; // wallet address or < NEW > if new wallet
		name: string; // app name
		// bankName: '', // coinCode
		coins: Array<{ coinCode: string | undefined; network: string | undefined }>;
		wyreUserID: string | undefined;
		exchangeID: EExchange | undefined;
		id: number;
		apiKey: string; //
		secretKey: string; //
		appID: string; //
		proxyID: number; //
		proxy: string; //
		tag: string; //
		lockedType: number; // coin exchange dropdown
		status: number;
		favorite: boolean;
		recreateInterval: number;
		autoReplenish: boolean;
		useIntermediate: boolean;
		threatMonitor: boolean;
		clearGas: number; // 2 is NO
		forwardToGroupID: number | undefined;
		forceOriginalBlockchain: boolean;
	};
	objects: {
		bankAccounts: tBankAccounts;
		coinExchanges: Array<{ text: string; value: number }>;
		monitorWallet: {
			coinCode: string | undefined;
			network: string | undefined;
			availableNetworks: string[];
		};
		forwardToWallets: string[];
		proxyList: tProxies;
		plaid: {
			plaidMeta: any;
			plaidToken: string | undefined;
			plaidLoaded: boolean;
			plaidError: any;
		};
		modal: {
			open: boolean;
			title: string;
			text: string;
			type: string;
		};
		accounts: tAccountsTypes;
		wallets: tAccountsTypes;
		apps: tAccountsTypes;
		cards: tAccountsTypes;
		banks: tAccountsTypes;
		plaids: tPlaids;
		authentication_atempt: number;
		authentication: any;
		wallet_id: number;

		editItem: any;
		editType: string | undefined;
	};
	states: {
		isLoad: boolean;
		isLoadApps: boolean;
		isLoadWallets: boolean;
		isLoadCards: boolean;
		isLoadBanks: boolean;
		authOpen: boolean;
		appAdd: boolean;
		cardAdd: boolean;
		proxyState: (typeof proxyStateTypes)[keyof typeof proxyStateTypes];
		appState: (typeof proxyStateTypes)[keyof typeof proxyStateTypes];
		showEdit: boolean;
		showWallets: boolean;
		showApps: boolean;
		showBanks: boolean;
		showCards: boolean;
		showEmpty: boolean;
	};
}

interface iAccountEditMethodsData extends iAccountView3 {
	name: string;
	secretKey: string;
	type: number;
	appID: number;
	favorite: boolean;
	bankName: string;
	typeAccount: string;
	blockchainInternalURL: string;
	isBB: boolean;
	isCreditAccount: boolean;
	blockchainExternalURL: string;
	bankID: string;
	forceOriginalBlockchain: boolean;
	coins: [];
	plaidID: number;
	lockedType: string;
	tag: string;
	isSecretKeyExists: boolean;
	forwardToGroupID: number;
}

interface iAccountEditMethods {
	open: boolean;
	data: iAccountEditMethodsData;
	app: iApp;
}
/* END: Accounts */

interface iAccountCoinView {
	coinCode: string;
	network: string;
	bbCoinCode: string;

	balanceCoin: number;
	balanceFiat: number;

	investedFiat: number;
	investedEarnedFiat: number;
	investedUnpaidFiat: number;

	displayName: string;
	coinCodeDisplay: string;
}

interface iAccountNFTAssetTag {
	id: string;
	tag: string;
	tag2: string;
	displayOrder: number;
	color: string;
	icon: string;
	dueDate: Date;
	parent: string;

	status: EEStatus;
	usedCount: number;
}

interface iAccountNFTAttachment {
	id: number;
	name: string;
	type: eNFTAttachmentType;
	filename: string;
	startDate: Date;
	endDate: Date;
	renewInterval: number;

	data: string;
	bytes: number;

	status: EEStatus;
}

interface iAccountNFTAssetLock {
	LockBy: iLookupItem;
	LockDate: Date;
	systemLock: boolean;

	VersionStamp: number;
	status: EEStatus;
}

interface iAccountNFTAssetHistory {
	id: number;
	type: eChangeType;
	reason: eChangeReason;
	createDate: Date;
	createBy: string;
	notes: string;

	poNumber: string;
	salesNumber: string;
	fromAddress: string;
	toAddress: string;
	trackingNumber: string;
	cost: number;
	shippingCost: number;
	taxCost: number;
	images: Array<iAccountNFTAttachment>;

	status: EEStatus;
}

interface iAccountNFTAssetTask {
	id: number;
	createBy: string;
	createDate: Date;
	closeDate: Date;
	title: string;
	url: string;
	platform: EETicketPlatform;
}

interface iAccountNFTAsset {
	id: number;
	nftID: number;
	serialNumber: string;
	minerName: string;
	power: number;
	brand: string;
	name: string;
	description: string;
	OutputTH: number;
	tags: Array<iAccountNFTAssetTag>;
	images: Array<iAccountNFTAttachment>;
	lock: iAccountNFTAssetLock;

	imagesData: Array<string>;

	address: string;
	createDate: Date;
	internalName: string;
	ipAddress: string;
	macAddress: string;
	psuSerialNumber: string;
	hostingType: eHostingType;
	sellerWarrantyDate: Date;
	manufWarrantyDate: Date;

	hashrateLabels: Array<string>;
	hashrateValues: Array<number>;
	activeStatus: eActiveStatus;
	currentHashrate: number;
	avgHashrate: number;
	upTimeMinutes: number;
	upTime: string;
	history: Array<iAccountNFTAssetHistory>;
	historyCount: number;
	tasks: Array<iAccountNFTAssetTask>;
	tasksCount: number;
	ticketCount: number;

	forceSaveTags: boolean;
	status: EEStatus;

	coinCode: string;
}

interface iNFTOwner {
	mappingID: number;
	emailAddress: string;
	customerID: number;
	ownershipPercent: number;
	customerName: string;
	userName: string;
	paymentAccountID: number;
	nftName: string;
	nftDate: Date;
}

interface iAccountNFTLocationView1 {
	id: number;
	name: string;
}

interface INFTHarvestData {
	type: eNFTHarvestDataType;
	accessKey: string;
	userID: string;
	apiKey: string;
	accountName: string;
	minimalPaymentAmount: string;
}

interface IAccountNFT {
	assets: Array<iAccountNFTAsset>;
	name: string;
	nftType: eNftContractType;
	owners: Array<iNFTOwner>;
	id: number;
	location: iAccountNFTLocationView1;
	attachments: Array<iAccountNFTAttachment>;

	poolURL: string;
	poolMinWithdrawAmount: number;
	pendingBalance: number;
	pendingBalanceFiat: number;
	pendingBalanceCheckDate: Date;
	coinCode: string;
	harvestList: Array<INFTHarvestData>;
}

interface iAccountView1 {
	id: number;
	name: string;
	address: string;
	coins: Array<iAccountCoinView>;
	balanceFiat: number;
	type: eAccountType;
	nftStore: boolean;
	subAccount: boolean;
	parentAccountID: number;
	multiCoin: boolean;
}

interface iAccountView2 extends iAccountView1 {
	isDefault: boolean;
	displayOrder: number;
	investedPaydate: Date;
	nfts: Array<IAccountNFT>;

	showSubAccounts: boolean;
	typeAccount: string;
}

interface iAccountView3 extends iAccountView2 {
	investType: eInvestAccountType;
	investAPR: number;
	autoInvest: boolean;
	appID: number;
	GroupID: number;
	plaidID: number;
	favorite: boolean;
	checkBalance: boolean;
	balanceLastCheckDt: Date;
	balanceLastError: string;
	bbWallet: string;
	secretKeyExposed: boolean;
	isPrivateKeyExists: boolean;

	typeName: string;
	displayName: string;
	displayNameShort: string;
	displayNameDashboard: string;
	blockchainExternalURL: string;
	blockchainInternalURL: string;
	isTransferAllowed: boolean;
	isPaymentAllowed: boolean;
	isDepositAllowed: boolean;
	isCreditAccount: boolean;
	isBB: boolean;
	status: EEStatus;

	subAccounts: Array<iAccountView3>;
}

interface iApp {
	id?: number;
	groupID?: number;
	recreateInterval?: number;
	name?: string;
	displayName?: string;
	exchangeID?: EExchange;
	apiKey?: string;
	isSecretKeyExists?: boolean;
	isSignerKeyExists?: boolean;
	bankID?: string;
	bankName?: string;
	bbWalletAddress?: string;
	bbWalletSecretKey?: string;
	network?: string;
	plaidID?: number;
	cardExternalID?: string;
	wyreUserID?: string;
	autoReplenish?: boolean;
	autoReplinishMinTrigger?: number;
	autoReplinishAmount?: number;
	proxyID?: number;
	locked?: boolean;
	lockedType?: eAppLockType;
	investTypeID?: eInvestAccountType;
	archiveDate?: Date;
	archiveScanDate?: Date;
	archiveLastTransferDate?: Date;
	useIntermediate?: eChoice;
	clearGas?: eChoice;
	tag?: string;
	bbWallet?: string;
	secretKeyExposedDate?: Date;
	forwardToGroupID?: number;

	type?: eAppType;
	withdrawAvailable?: boolean;
	wireAvailable?: boolean;
	status?: EEStatus;

	secretKey?: string;
	bbSecretKeyID?: string;
	forceOriginalBlockchain?: boolean;
	reserveWalletNetwork?: string;
	Provider?: EENetworkProvider;
	ProviderData?: string;
	coins?: Array<iCryptoCoinView1>;
}

interface iPlaidAccountView1 {
	id: number;
	name: string;
	officialName: string;
	mask: string;
	maskCustom: string;
}

interface iPlaid {
	id: number;
	name: string;
	institutionID: string;
	institutionName: string;

	accounts: Array<iPlaidAccountView1>;
}

interface iSaveAccountRequestDataObject {
	id?: number;
	type?: number;
	appID?: number;
	name?: string;
	favorite?: boolean;
	exchangeID?: number;
	status?: number;
}

interface iNetwork {
	network: string;
	title: string;
	regex: string;
	isDefault: boolean;
}
