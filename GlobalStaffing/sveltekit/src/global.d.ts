/// <reference types="svelte" />

import type { eTransactionType, exchangeTypes, profileTypes, transactionStatuses } from './services/misc/types';

// import { SvelteComponentTyped } from 'svelte';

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

enum EEAccountType {
	None = 0,
	IncomeWallet = 1,
	StorageWallet = 2,
	InterestWalet = 3,
	Bank = 4,
	Exchange = 5,
	DebitCard = 6,
	InternalUse = 7
}

enum EEActiveStatus {
	None = 0,
	Active = 1,
	Locked = 2,
	ViewOnly = 3
}

enum EEAnnouncementType {
	None = 0,
	Info = 1,
	System = 2
}

enum EEChangeReason {
	Invalid = 0,
	Repair = 1,
	Relocation = 2,
	Sale = 3,
	Decommission = 4
}

enum EEChangeType {
	Invalid = 0,
	Unlock = 1,
	Lock = 2,
	TagsRemoved = 3,
	TagsChanged = 4,
	AssetChange = 5,
	CustomNote = 6,
	ChangeOwnership = 7,
	PhysicalMove = 8
}

enum EEHostingType {
	None = 0,
	Air = 1,
	Immersion = 2,
	Hydro = 3
}

enum EEInvestAccountType {
	Unknown = 0,
	CoinLoan = 1,
	SendWyre = 2,
	CoinChange = 3
}

enum EELoginStatus {
	None = 0,
	Success = 200,
	needLAD = 1,
	need2fa = 20,
	passReset = 30,
	missingQuestions = 35,
	chooseCustomer = 38,
	needKYC = 42
}

enum EENftContractType {
	WattumMiningMachine = 1
}

enum EENFTHarvestDataType {
	None = 0,
	viaBTC = 1
}

enum EEStatus {
	Invalid = 0,
	Existing = 1,
	NewAdded = 2,
	Updated = 3,
	Deleted = 4
}

enum EETicketPlatform {
	None = 0,
	Asana = 1,
	SCE = 2,
	Zammad = 3
}

enum EEType {
	General = 0,
	NftAgreement = 1,
	NFtAgreementAmendment = 2,
	NftAgreementReserved1 = 3,
	NftAgreementReserved2 = 4,
	NftAgreementReserved3 = 5,
	NftAgreementReserved4 = 6,
	NftAgreementReserved5 = 7,
	Shipping = 8,
	Facility = 9,
	Customer = 10
}

enum EExchange {
	None = 0,
	Binance = 1,
	Coinbase = 2,
	SendWyre = 3,
	BitPay = 4,
	SendWyreExternal = 5,
	Kuna = 6,
	BinanceJE = 7
}

enum EEAppLockType {
	None = 0,
	CoinExchange = 1,
	Anonymous = 2,
	NftDeposit = 3,
	NftStorage = 4,
	SubApp = 5,
	SystemAccount = 6,
	CreditAccount = 7
}

enum EEChoice {
	Auto = 0,
	Yes = 1,
	No = 2
}

enum EEAppType {
	None = 0,
	Wallet = 1,
	not_used1 = 2,
	not_used2 = 3,
	Bank = 4,
	Exchange = 5,
	DebitCard = 6
}

enum EENetworkProvider {
	Blockchain = 0,
	Wyre = 1
}

type TExchangeTypeKeys = keyof typeof exchangeTypes;

type TTransactionStatusesKeys = keyof typeof transactionStatuses;

type TETransactionTypeKeys = keyof typeof eTransactionType;

type TProfileTypesKeys = keyof typeof profileTypes;

type TMenus = Record<string, string>;

type TProxies = Array<IProxy>;

// type THTMLElementEvent<T extends HTMLElement> = Event & {
// 	target: T;
// };

type TKeyboardEvent = KeyboardEvent & { currentTarget: EventTarget & HTMLElement };

type TMouseEvent = MouseEvent & { currentTarget: EventTarget & HTMLElement };

type TApps = Array<IApp>;

type TAccountsType = IAccountView3 & { app: TApps };

type TAccountsTypes = Array<TAccountsType>;

type TBankAccounts = Array<ILookupItem>;

type TPlaids = Array<IPlaid>;

type TNetworks = Array<INetwork>;

type TObject2 = { [key: string]: string | null | undefined } | null | undefined;

interface IGetSessionSettingsPayload {
	approvals: boolean;
	menu: boolean;
	announcements: boolean;
	escrow: boolean;
	gasPrices: boolean;
	notifications: boolean;
}

interface ICryptoCoinView1 {
	coinCode: string;
	coinCodeDisplay: string;
	decimals: number;
	network: string;
	isCredit: boolean;
	displayName: string;
}

interface ILookupItem {
	ID: string;
	Value: string;
	Selected: boolean;
}

interface IAnnouncement {
	id: number;
	type: EEAnnouncementType;
	dt: Date;
	title: string;
	text: string;
	lastViewed: Date;
}

interface IProxy {
	id: number;
	zoneName: string;
	proxyZoneID: number;
	name: string;
	proxy: string;
	proxyStatus: number;
}

/* START: BBA GLOBALS */
interface SessionSettingsOutput {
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
	publicTokens: {
		coinCode: string;
		coinCodeDisplay: string;
		decimals: number;
		network: string;
		isCredit: boolean;
		displayName: string;
	}[];
	headerMenu: {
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
interface IAccountsMethods {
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
		bankAccounts: TBankAccounts;
		coinExchanges: Array<{ text: string; value: number }>;
		monitorWallet: {
			coinCode: string | undefined;
			network: string | undefined;
			availableNetworks: string[];
		};
		forwardToWallets: string[];
		proxyList: TProxies;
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
		accounts: TAccountsTypes;
		wallets: TAccountsTypes;
		apps: TAccountsTypes;
		cards: TAccountsTypes;
		banks: TAccountsTypes;
		plaids: TPlaids;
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

interface IAccountEditMethodsData extends IAccountView3 {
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

interface IAccountEditMethods {
	open: boolean;
	data: IAccountEditMethodsData;
	app: IApp;
}
/* END: Accounts */

interface IAccountCoinView {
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

interface IAccountNFTAssetTag {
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

interface IAccountNFTAttachment {
	id: number;
	name: string;
	type: EEType;
	filename: string;
	startDate: Date;
	endDate: Date;
	renewInterval: number;

	data: string;
	bytes: number;

	status: EEStatus;
}

interface IAccountNFTAssetLock {
	LockBy: ILookupItem;
	LockDate: Date;
	systemLock: boolean;

	VersionStamp: number;
	status: EEStatus;
}

interface IAccountNFTAssetHistory {
	id: number;
	type: EEChangeType;
	reason: EEChangeReason;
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
	images: Array<IAccountNFTAttachment>;

	status: EEStatus;
}

interface IAccountNFTAssetTask {
	id: number;
	createBy: string;
	createDate: Date;
	closeDate: Date;
	title: string;
	url: string;
	platform: EETicketPlatform;
}

interface IAccountNFTAsset {
	id: number;
	nftID: number;
	serialNumber: string;
	minerName: string;
	power: number;
	brand: string;
	name: string;
	description: string;
	OutputTH: number;
	tags: Array<IAccountNFTAssetTag>;
	images: Array<IAccountNFTAttachment>;
	lock: IAccountNFTAssetLock;

	imagesData: Array<string>;

	address: string;
	createDate: Date;
	internalName: string;
	ipAddress: string;
	macAddress: string;
	psuSerialNumber: string;
	hostingType: EEHostingType;
	sellerWarrantyDate: Date;
	manufWarrantyDate: Date;

	hashrateLabels: Array<string>;
	hashrateValues: Array<number>;
	activeStatus: EEActiveStatus;
	currentHashrate: number;
	avgHashrate: number;
	upTimeMinutes: number;
	upTime: string;
	history: Array<IAccountNFTAssetHistory>;
	historyCount: number;
	tasks: Array<IAccountNFTAssetTask>;
	tasksCount: number;
	ticketCount: number;

	forceSaveTags: boolean;
	status: EEStatus;

	coinCode: string;
}

interface INFTOwner {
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

interface IAccountNFTLocationView1 {
	id: number;
	name: string;
}

interface INFTHarvestData {
	type: EENFTHarvestDataType;
	accessKey: string;
	userID: string;
	apiKey: string;
	accountName: string;
	minimalPaymentAmount: string;
}

interface IAccountNFT {
	assets: Array<IAccountNFTAsset>;
	name: string;
	nftType: EENftContractType;
	owners: Array<INFTOwner>;
	id: number;
	location: IAccountNFTLocationView1;
	attachments: Array<IAccountNFTAttachment>;

	poolURL: string;
	poolMinWithdrawAmount: number;
	pendingBalance: number;
	pendingBalanceFiat: number;
	pendingBalanceCheckDate: Date;
	coinCode: string;
	harvestList: Array<INFTHarvestData>;
}

interface IAccountView1 {
	id: number;
	name: string;
	address: string;
	coins: Array<IAccountCoinView>;
	balanceFiat: number;
	type: EEAccountType;
	nftStore: boolean;
	subAccount: boolean;
	parentAccountID: number;
	multiCoin: boolean;
}

interface IAccountView2 extends IAccountView1 {
	isDefault: boolean;
	displayOrder: number;
	investedPaydate: Date;
	nfts: Array<IAccountNFT>;

	showSubAccounts: boolean;
	typeAccount: string;
}

interface IAccountView3 extends IAccountView2 {
	investType: EEInvestAccountType;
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

	subAccounts: Array<IAccountView3>;
}

interface IApp {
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
	lockedType?: EEAppLockType;
	investTypeID?: EEInvestAccountType;
	archiveDate?: Date;
	archiveScanDate?: Date;
	archiveLastTransferDate?: Date;
	useIntermediate?: EEChoice;
	clearGas?: EEChoice;
	tag?: string;
	bbWallet?: string;
	secretKeyExposedDate?: Date;
	forwardToGroupID?: number;

	type?: EEAppType;
	withdrawAvailable?: boolean;
	wireAvailable?: boolean;
	status?: EEStatus;

	secretKey?: string;
	bbSecretKeyID?: string;
	forceOriginalBlockchain?: boolean;
	reserveWalletNetwork?: string;
	Provider?: EENetworkProvider;
	ProviderData?: string;
	coins?: Array<ICryptoCoinView1>;
}

interface IPlaidAccountView1 {
	id: number;
	name: string;
	officialName: string;
	mask: string;
	maskCustom: string;
}

interface IPlaid {
	id: number;
	name: string;
	institutionID: string;
	institutionName: string;

	accounts: Array<IPlaidAccountView1>;
}

interface ISaveAccountRequestDataObject {
	id?: number;
	type?: number;
	appID?: number;
	name?: string;
	favorite?: boolean;
	exchangeID?: number;
	status?: number;
}

interface INetwork {
	network: string;
	title: string;
	regex: string;
	isDefault: boolean;
}
