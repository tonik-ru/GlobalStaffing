export const exchangeTypes = {
		Binance: 1,
		Coinbase: 2,
		SendWyre: 3,
		BitPay: 4,
		SendWyreExternal: 5,
		Kuna: 6,
		BinanceJE: 7
	},
	appTypes = {
		Wallet: 1,
		Bank: 4,
		Exchange: 5,
		DebitCard: 6
	},
	accountType = {
		IncomeWallet: 1,
		StorageWallet: 2,
		InterestWalet: 3,
		Bank: 4,
		Exchange: 5,
		DebitCard: 6,
		InternalUse: 7
	},
	walletType = {
		DEFAULT_WALLET: 1,
		MONITOR_WALLET: 3,
		IMPORT_WALLET: 2
	},
	eTransactionType = {
		'0': 'Unknown',
		'1': 'Incoming',
		'2': 'ServiceFee',
		'3': 'ServiceTax',
		'4': 'ExchangeFee',
		'5': 'Vendor',
		'6': 'VendorAutoPay',
		'7': 'Reserved_NonTaxable',
		'8': 'Refund',
		'9': 'Transfer',
		'10': 'ServiceReplenish',
		'11': 'Consolidation',
		'12': 'ForwardIncoming'
	},
	profileTypes = {
		'1': 'Wallet / Wallet',
		'2': 'Exchange / Wallet',
		'3': 'Exmo / Wallet',
		'4': 'Bitpay',
		'5': 'Wallet / Withdraw'
	},
	destinationTypes = {
		Wallet: 1,
		Exchange: 2,
		BitPay: 4,
		Wire: 5,
		Withdraw: 55, // 55 used by UI only, server reads 5, (wire/withdrawal is very similar, only ui changes) - SWITCHED to 5 when sent to server
		BitRefill: 6
	},
	profileSegments = {
		Vendor: 1,
		Income: 2,
		Bank: 3,
		Wire: 4,
		GiftCard: 5,
		DebitCard: 6
	},
	// ACTIVITY TYPES
	activityType = {
		Credits: 0,
		Scheduled: 1,
		Quickbooks: 2
	},
	fileTypes = {
		PDF: 2,
		CSV: 3,
		TAB: 4,
		EXCEL: 5
	},
	stateTypes = {
		SUCCESS: 1,
		FAILED: 2,
		LOADING: 3,
		WARNING: 4,
		PENDING: 5,
		PROCESSING: 6
	},
	transactionStatuses = {
		'-1': 'Waiting Admin Confirmation',
		'0': 'Unknown',
		'1': 'Pending',
		'2': 'Complete',
		'3': 'Cancelled',
		'4': 'Processing',
		'5': 'Processing Int',
		'6': 'Preparing Reserve',
		'7': 'Processing',
		'8': 'Almost Complete',
		'9': 'Cleanup'
	},
	eApproveStatus = {
		None: -1,
		Pending: 0,
		Approved: 1,
		Synced: 2
	},
	swInstallingState = {
		activated: 'activated',
		activating: 'activating',
		initial: 'initial',
		installing: 'installing',
		installed: 'installed',
		parsed: 'parsed',
		redundant: 'redundant'
	},
	proxyStateTypes = {
		initial: 0,
		loading: 1,
		fail: 2,
		success: 3
	};

export const findById = (id: any, array: any) => {
	return array.find((e: any) => {
		return e.id == id;
	})['name'];
};

export const getKeyByValue = (obj: any, value: any) => Object.keys(obj).find((key) => obj[key] === value);

export enum EEAccountType {
	None = 0,
	IncomeWallet = 1,
	StorageWallet = 2,
	InterestWalet = 3,
	Bank = 4,
	Exchange = 5,
	DebitCard = 6,
	InternalUse = 7
}

export enum EEActiveStatus {
	None = 0,
	Active = 1,
	Locked = 2,
	ViewOnly = 3
}

export enum EEAnnouncementType {
	None = 0,
	Info = 1,
	System = 2
}

export enum EEChangeReason {
	Invalid = 0,
	Repair = 1,
	Relocation = 2,
	Sale = 3,
	Decommission = 4
}

export enum EEChangeType {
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

export enum EEHostingType {
	None = 0,
	Air = 1,
	Immersion = 2,
	Hydro = 3
}

export enum EEInvestAccountType {
	Unknown = 0,
	CoinLoan = 1,
	SendWyre = 2,
	CoinChange = 3
}

export enum EELoginStatus {
	None = 0,
	Success = 200,
	needLAD = 1,
	need2fa = 20,
	passReset = 30,
	missingQuestions = 35,
	chooseCustomer = 38,
	needKYC = 42
}

export enum EENftContractType {
	WattumMiningMachine = 1
}

export enum EENFTHarvestDataType {
	None = 0,
	viaBTC = 1
}

export enum EEStatus {
	Invalid = 0,
	Existing = 1,
	NewAdded = 2,
	Updated = 3,
	Deleted = 4
}

export enum EETicketPlatform {
	None = 0,
	Asana = 1,
	SCE = 2,
	Zammad = 3
}

export enum EEType {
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

export enum EExchange {
	None = 0,
	Binance = 1,
	Coinbase = 2,
	SendWyre = 3,
	BitPay = 4,
	SendWyreExternal = 5,
	Kuna = 6,
	BinanceJE = 7
}

export enum EEAppLockType {
	None = 0,
	CoinExchange = 1,
	Anonymous = 2,
	NftDeposit = 3,
	NftStorage = 4,
	SubApp = 5,
	SystemAccount = 6,
	CreditAccount = 7
}

export enum EEChoice {
	Auto = 0,
	Yes = 1,
	No = 2
}

export enum EEAppType {
	None = 0,
	Wallet = 1,
	not_used1 = 2,
	not_used2 = 3,
	Bank = 4,
	Exchange = 5,
	DebitCard = 6
}

export enum EENetworkProvider {
	Blockchain = 0,
	Wyre = 1
}

export type TExchangeTypeKeys = keyof typeof exchangeTypes;

export type TTransactionStatusesKeys = keyof typeof transactionStatuses;

export type TETransactionTypeKeys = keyof typeof eTransactionType;

export type TProfileTypesKeys = keyof typeof profileTypes;

export type TMenus = Record<string, string>;

export type TProxies = Array<IProxy>;

export type THTMLElementEvent<T extends HTMLElement> = Event & {
	target: T;
};

export type TAccountsType = Array<IAccountView3>;

export type TAccountsType2 = Array<IAccountView3 & { app: TApps }>;

export type TApps = Array<IApp>;

export type TBankAccounts = Array<ILookupItem>;

export type TPlaids = Array<Plaid>;

export interface IGetSessionSettingsPayload {
	approvals?: boolean;
	menu?: boolean;
	announcements?: boolean;
	escrow?: boolean;
	gasPrices?: boolean;
	notifications?: boolean;
}

export interface ICryptoCoinView1 {
	coinCode?: string;
	coinCodeDisplay?: string;
	decimals?: number;
	network?: string;
	isCredit?: boolean;
	displayName?: string;
}

export interface ILookupItem {
	ID?: string;
	Value?: string;
	Selected?: boolean;
}

export interface IAnnouncement {
	id?: number;
	type?: EEAnnouncementType;
	dt?: Date;
	title?: string;
	text?: string;
	lastViewed?: Date;
}

export interface IProxy {
	id?: number;
	zoneName?: string;
	proxyZoneID?: number;
	name?: string;
	proxy?: string;
	proxyStatus?: number;
}

export interface IAccountCoinView {
	coinCode?: string;
	network?: string;
	bbCoinCode?: string;

	balanceCoin?: number;
	balanceFiat?: number;

	investedFiat?: number;
	investedEarnedFiat?: number;
	investedUnpaidFiat?: number;

	displayName?: string;
	coinCodeDisplay?: string;
}

export interface IAccountView1 {
	id?: number;
	name?: string;
	address?: string;
	coins: Array<IAccountCoinView>;
	balanceFiat?: number;
	type?: EEAccountType;
	nftStore?: boolean;
	subAccount?: boolean;
	parentAccountID?: number;
	multiCoin?: boolean;
}

export interface IAccountNFTAssetTag {
	id?: string;
	tag?: string;
	tag2?: string;
	displayOrder?: number;
	color?: string;
	icon?: string;
	dueDate?: Date;
	parent?: string;

	status?: EEStatus;
	usedCount?: number;
}

export interface IAccountNFTAttachment {
	id?: number;
	name?: string;
	type?: EEType;
	filename?: string;
	startDate?: Date;
	endDate?: Date;
	renewInterval?: number;

	data?: string;
	bytes?: number;

	status?: EEStatus;
}

export interface IAccountNFTAssetLock {
	LockBy?: ILookupItem;
	LockDate?: Date;
	systemLock?: boolean;

	VersionStamp?: number;
	status?: EEStatus;
}

export interface IAccountNFTAssetHistory {
	id?: number;
	type?: EEChangeType;
	reason?: EEChangeReason;
	createDate?: Date;
	createBy?: string;
	notes?: string;

	poNumber?: string;
	salesNumber?: string;
	fromAddress?: string;
	toAddress?: string;
	trackingNumber?: string;
	cost?: number;
	shippingCost?: number;
	taxCost?: number;
	images?: Array<IAccountNFTAttachment>;

	status?: EEStatus;
}

export interface IAccountNFTAssetTask {
	id?: number;
	createBy?: string;
	createDate?: Date;
	closeDate?: Date;
	title?: string;
	url?: string;
	platform?: EETicketPlatform;
}

export interface IAccountNFTAsset {
	id?: number;
	nftID?: number;
	serialNumber?: string;
	minerName?: string;
	power?: number;
	brand?: string;
	name?: string;
	description?: string;
	OutputTH?: number;
	tags?: Array<IAccountNFTAssetTag>;
	images?: Array<IAccountNFTAttachment>;
	lock?: IAccountNFTAssetLock;

	imagesData?: Array<string>;

	address?: string;
	createDate?: Date;
	internalName?: string;
	ipAddress?: string;
	macAddress?: string;
	psuSerialNumber?: string;
	hostingType?: EEHostingType;
	sellerWarrantyDate?: Date;
	manufWarrantyDate?: Date;

	hashrateLabels?: Array<string>;
	hashrateValues?: Array<number>;
	activeStatus?: EEActiveStatus;
	currentHashrate?: number;
	avgHashrate?: number;
	upTimeMinutes?: number;
	upTime?: string;
	history?: Array<IAccountNFTAssetHistory>;
	historyCount?: number;
	tasks?: Array<IAccountNFTAssetTask>;
	tasksCount?: number;
	ticketCount?: number;

	forceSaveTags?: boolean;
	status?: EEStatus;

	coinCode?: string;
}

export interface IAccountNFTLocationView1 {
	id?: number;
	name?: string;
}

export interface INFTOwner {
	mappingID?: number;
	emailAddress?: string;
	customerID?: number;
	ownershipPercent?: number;
	customerName?: string;
	userName?: string;
	paymentAccountID?: number;
	nftName?: string;
	nftDate?: Date;
}

export interface INFTHarvestData {
	type?: EENFTHarvestDataType;
	accessKey?: string;
	userID?: string;
	apiKey?: string;
	accountName?: string;
	minimalPaymentAmount?: string;
}

export interface IAccountNFT {
	assets?: Array<IAccountNFTAsset>;
	name?: string;
	nftType?: EENftContractType;
	owners?: Array<INFTOwner>;
	id?: number;
	location?: IAccountNFTLocationView1;
	attachments?: Array<IAccountNFTAttachment>;

	poolURL?: string;
	poolMinWithdrawAmount?: number;
	pendingBalance?: number;
	pendingBalanceFiat?: number;
	pendingBalanceCheckDate?: Date;
	coinCode?: string;
	harvestList?: Array<INFTHarvestData>;
}

export interface IAccountView2 extends IAccountView1 {
	isDefault?: boolean;
	displayOrder?: number;
	investedPaydate?: Date;
	nfts?: Array<IAccountNFT>;
}

export interface IAccountView3 extends IAccountView2 {
	investType: EEInvestAccountType;
	investAPR?: number;
	autoInvest?: boolean;
	appID?: number;
	GroupID?: number;
	plaidID?: number;
	favorite?: boolean;
	checkBalance?: boolean;
	balanceLastCheckDt?: Date;
	balanceLastError?: string;
	bbWallet?: string;
	secretKeyExposed?: boolean;
	isPrivateKeyExists?: boolean;
	typeAccount?: string; // added by SERVICES
	showSubAccounts?: boolean; // added by SERVICES

	typeName?: string;
	displayName?: string;
	displayNameShort?: string;
	displayNameDashboard?: string;
	blockchainExternalURL?: string;
	blockchainInternalURL?: string;
	isTransferAllowed?: boolean;
	isPaymentAllowed?: boolean;
	isDepositAllowed?: boolean;
	isCreditAccount?: boolean;
	isBB?: boolean;
	status?: EEStatus;

	subAccounts?: Array<IAccountView3>;
}

export interface IApp {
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

export interface PlaidAccountView1 {
	id?: number;
	name?: string;
	officialName?: string;
	mask?: string;
	maskCustom?: string;
}

export interface Plaid {
	id?: number;
	name?: string;
	institutionID?: string;
	institutionName?: string;

	accounts?: Array<PlaidAccountView1>;
}

export interface IAccountsMethods {
	ui: {
		createType?: number; // used on UI to determine what account type is being created
		wizardTitle?: string;
		newMultiCoinWallet?: boolean;
		apiConnectors: Array<{ text?: string; value?: number; disabled?: boolean }>;
		//allowCreate : false,
		w_count?: number;
		a_count?: number;
		c_count?: number;
		b_count?: number;
		showWizard?: boolean;
		ref: {
			wallets?: TAccountsType2 | any; // TODO: REMOVE ANY AFTER FIXING
			apps?: TAccountsType2 | any; // TODO: REMOVE ANY AFTER FIXING
			cards?: TAccountsType2 | any; // TODO: REMOVE ANY AFTER FIXING
			banks?: TAccountsType2 | any; // TODO: REMOVE ANY AFTER FIXING
		};
	};
	account: {
		type?: number;
		bankID?: string | undefined; // wallet address or < NEW > if new wallet
		name: string; // app name
		// bankName: '', // coinCode
		coins: Array<{ coinCode: string | undefined; network: string | undefined }>;
		wyreUserID?: string | undefined;
		exchangeID?: EExchange | undefined;
		id?: number;
		apiKey?: string; //
		secretKey?: string; //
		appID?: string; //
		proxyID?: number; //
		proxy?: string; //
		tag?: string; //
		lockedType?: number; // coin exchange dropdown
		status?: number;
		favorite?: boolean;
		recreateInterval?: number;
		autoReplenish?: boolean;
		useIntermediate?: boolean;
		threatMonitor?: boolean;
		clearGas?: number; // 2 is NO
		forwardToGroupID?: number | undefined;
		forceOriginalBlockchain?: boolean;
	};
	objects: {
		bankAccounts?: TBankAccounts;
		coinExchanges?: Array<{ text?: string; value?: number }>;
		monitorWallet: {
			coinCode?: string | undefined;
			network?: string | undefined;
			availableNetworks?: string[];
		};
		forwardToWallets?: string[];
		proxyList: TProxies;
		plaid: {
			plaidMeta?: any;
			plaidToken?: string | undefined;
			plaidLoaded?: boolean;
			plaidError?: any;
		};
		modal: {
			open?: boolean;
			title?: string;
			text?: string;
			type?: string;
		};
		accounts?: TAccountsType2;
		wallets: TAccountsType2;
		apps: TAccountsType2;
		cards: TAccountsType2;
		banks: TAccountsType2;
		plaids?: TPlaids;
		authentication_atempt?: number;
		authentication?: any;
		wallet_id?: number;

		editItem?: any;
		editType?: string | undefined;
	};
	states: {
		isLoad?: boolean;
		isLoadApps?: boolean;
		isLoadWallets?: boolean;
		isLoadCards?: boolean;
		isLoadBanks?: boolean;
		authOpen?: boolean;
		appAdd?: boolean;
		cardAdd?: boolean;
		proxyState?: (typeof proxyStateTypes)[keyof typeof proxyStateTypes];
		appState?: (typeof proxyStateTypes)[keyof typeof proxyStateTypes];
		showEdit?: boolean;
		showWallets?: boolean;
		showApps?: boolean;
		showBanks?: boolean;
		showCards?: boolean;
		showEmpty?: boolean;
	};
}
