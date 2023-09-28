import type { eNetworkProvider } from '$lib/services/misc/types';

////////// ENUMS
enum eExchangeTypes {
	Binance = 1,
	Coinbase = 2,
	SendWyre = 3,
	BitPay = 4,
	SendWyreExternal = 5,
	Kuna = 6,
	BinanceJE = 7
}

enum eAccountType {
	None = 0,
	IncomeWallet = 1,
	StorageWallet = 2,
	InterestWalet = 3,
	Bank = 4,
	Exchange = 5,
	DebitCard = 6,
	InternalUse = 7
}

enum eActiveStatus {
	None = 0,
	Active = 1,
	Locked = 2,
	ViewOnly = 3
}

enum eAnnouncementType {
	None = 0,
	Info = 1,
	System = 2
}

enum eChangeReason {
	Invalid = 0,
	Repair = 1,
	Relocation = 2,
	Sale = 3,
	Decommission = 4
}

enum eChangeType {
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

enum eHostingType {
	None = 0,
	Air = 1,
	Immersion = 2,
	Hydro = 3
}

enum eInvestAccountType {
	Unknown = 0,
	CoinLoan = 1,
	SendWyre = 2,
	CoinChange = 3
}

enum eLoginStatus {
	None = 0,
	Success = 200,
	needLAD = 1,
	need2fa = 20,
	passReset = 30,
	missingQuestions = 35,
	chooseCustomer = 38,
	needKYC = 42
}

enum eNftContractType {
	WattumMiningMachine = 1
}

enum eNFTHarvestDataType {
	None = 0,
	viaBTC = 1
}

enum EETicketPlatform {
	None = 0,
	Asana = 1,
	SCE = 2,
	Zammad = 3
}

enum eNFTAttachmentType {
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

enum eAppLockType {
	None = 0,
	CoinExchange = 1,
	Anonymous = 2,
	NftDeposit = 3,
	NftStorage = 4,
	SubApp = 5,
	SystemAccount = 6,
	CreditAccount = 7
}

enum eChoice {
	Auto = 0,
	Yes = 1,
	No = 2
}

enum eAppType {
	None = 0,
	Wallet = 1,
	not_used1 = 2,
	not_used2 = 3,
	Bank = 4,
	Exchange = 5,
	DebitCard = 6
}

enum EEAppTypes {
	Wallet = 1,
	Bank = 4,
	Exchange = 5,
	DebitCard = 6
}

enum eAccountType {
	IncomeWallet = 1,
	StorageWallet = 2,
	InterestWalet = 3,
	Bank = 4,
	Exchange = 5,
	DebitCard = 6,
	InternalUse = 7
}

enum EEWalletType {
	DEFAULT_WALLET = 1,
	MONITOR_WALLET = 3,
	IMPORT_WALLET = 2
}

enum eTransactionType {
	'0' = 'Unknown',
	'1' = 'Incoming',
	'2' = 'ServiceFee',
	'3' = 'ServiceTax',
	'4' = 'ExchangeFee',
	'5' = 'Vendor',
	'6' = 'VendorAutoPay',
	'7' = 'Reserved_NonTaxable',
	'8' = 'Refund',
	'9' = 'Transfer',
	'10' = 'ServiceReplenish',
	'11' = 'Consolidation',
	'12' = 'ForwardIncoming'
}

enum eProfileTypes {
	'1' = 'Wallet / Wallet',
	'2' = 'Exchange / Wallet',
	'3' = 'Exmo / Wallet',
	'4' = 'Bitpay',
	'5' = 'Wallet / Withdraw'
}

enum eDestinationProfileType {
	Wallet = 1,
	Exchange = 2,
	BitPay = 4,
	Wire = 5,
	Withdraw = 55, // 55 used by UI only, server reads 5, (wire/withdrawal is very
	BitRefill = 6
}

enum eSegment {
	None = 0,
	Vendor = 1,
	Income = 2,
	Bank = 3,
	Wire = 4,
	GiftCard = 5,
	DebitCard = 6
}

enum eActivityTypes {
	Credits = 0,
	Scheduled = 1,
	Quickbooks = 2
}

enum eFileTypes {
	PDF = 2,
	CSV = 3,
	TAB = 4,
	EXCEL = 5
}

enum eStateTypes {
	SUCCESS = 1,
	FAILED = 2,
	LOADING = 3,
	WARNING = 4,
	PENDING = 5,
	PROCESSING = 6
}

enum eTransactionStatuses {
	'-1' = 'Waiting Admin Confirmation',
	'0' = 'Unknown',
	'1' = 'Pending',
	'2' = 'Complete',
	'3' = 'Cancelled',
	'4' = 'Processing',
	'5' = 'Processing Int',
	'6' = 'Preparing Reserve',
	'7' = 'Processing',
	'8' = 'Almost Complete',
	'9' = 'Cleanup'
}

enum eApproveStatus {
	None = -1,
	Pending = 0,
	Approved = 1,
	Synced = 2
}

enum eSwInstallingState {
	activated = 'activated',
	activating = 'activating',
	initial = 'initial',
	installing = 'installing',
	installed = 'installed',
	parsed = 'parsed',
	redundant = 'redundant'
}

enum eProxyStateTypes {
	initial = 0,
	loading = 1,
	fail = 2,
	success = 3
}

////////// INTERFACES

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

interface iAccountNFTAssetTag {
	id: string;
	tag: string;
	tag2: string;
	displayOrder: number;
	color: string;
	icon: string;
	dueDate: string;
	parent: string;

	status: eStatus;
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

	status: eStatus;
}

interface iAccountNFTAssetLock {
	LockBy?: iLookupItem | null;
	LockDate?: Date;
	systemLock?: boolean;

	VersionStamp?: number;
	status?: eStatus;
}

interface iAccountNFTAssetHistory {
	id?: number;
	type?: eChangeType;
	reason?: eChangeReason;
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
	images?: Array<iAccountNFTAttachment>;

	status?: eStatus;
}

interface iAccountNFTAssetTask {
	id?: number;
	createBy?: string;
	createDate?: Date;
	closeDate: string;
	title?: string;
	url?: string;
	platform?: EETicketPlatform;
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
	status: eStatus;

	coinCode: string;

	HashrateDividePower: number;
	HashratePresentation: string;
}

interface iAccountNFTLocationView1 {
	id: number;
	name: string;
}

type tAccountsType = Array<iAccountView3>;

type tAccountsType2 = Array<iAccountView3 & { app: tApps }>;

type tApps = Array<iApp>;

type tBankAccounts = Array<iLookupItem>;

type tPlaids = Array<Plaid>;

interface iNFTOwner {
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

interface INFTHarvestData {
	type?: eNFTHarvestDataType;
	accessKey?: string;
	userID?: string;
	apiKey?: string;
	accountName?: string;
	minimalPaymentAmount?: string;
}

interface iAccountNFT {
	assets: Array<iAccountNFTAsset>;
	name: string;
	nftType: eNftContractType;
	owners: Array<iNFTOwner>;
	id: number;
	location: iAccountNFTLocationView1;
	attachments: Array<iAccountNFTAttachment>;

	HashrateDividePower: number;
	HashratePresentation: string;

	poolURL: string;
	poolMinWithdrawAmount: number;
	// pendingBalance: number;
	// pendingBalanceFiat: number;
	// pendingBalanceCheckDate: Date;
	pendingBalances: Array<{ balance: number; balanceFiat: number; coinCode: string; updateDate: Date }>;
	coinCode: string;
	harvestList: Array<INFTHarvestData>;
}

interface iAccountView2 extends iAccountView1 {
	isDefault: boolean;
	displayOrder: number;
	investedPaydate: Date;
	nfts: Array<iAccountNFT>;
}

interface iAccountView3 extends iAccountView2 {
	type: number;
	investType: eInvestAccountType;
	investAPR: number;
	autoInvest: boolean;
	appID: number;
	GroupID: number;
	plaidID: number;
	favorite: boolean;
	checkBalance: boolean;
	balanceLastCheckDt: string;
	balanceLastError: string;
	bbWallet: string;
	secretKeyExposed: boolean;
	isPrivateKeyExists: boolean;
	typeAccount?: string; // added by SERVICES
	showSubAccounts?: boolean; // added by SERVICES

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
	status: eStatus;

	subAccounts: Array<iAccountView3>;

	forwardToGroupID: number;

	isRemoveAllowed: boolean;
}

interface iApp {
	id: number;
	groupID: number;
	recreateInterval: number;
	name: string;
	displayName: string;
	exchangeID: EExchange;
	apiKey: string;
	isSecretKeyExists: boolean;
	isSignerKeyExists: boolean;
	bankID: string;
	bankName: string;
	bbWalletAddress: string;
	bbWalletSecretKey: string;
	network: string;
	plaidID: number;
	cardExternalID: string;
	wyreUserID: string;
	autoReplenish: boolean;
	autoReplinishMinTrigger: number;
	autoReplinishAmount: number;
	proxyID: number;
	locked: boolean;
	lockedType: eAppLockType;
	investTypeID: eInvestAccountType;
	archiveDate: Date;
	archiveScanDate: Date;
	archiveLastTransferDate: Date;
	useIntermediate: eChoice;
	clearGas: eChoice;
	tag: string;
	bbWallet: string;
	secretKeyExposedDate: Date;
	forwardToGroupID: number;

	type: eAppType;
	withdrawAvailable: boolean;
	wireAvailable: boolean;
	status: eStatus;

	secretKey: string;
	bbSecretKeyID: string;
	forceOriginalBlockchain: boolean;
	reserveWalletNetwork: string;
	provider: eNetworkProvider;
	providerData: string;
	coins: Array<iCryptoCoinView1>;

	errors?: iDataItem[];
}

interface PlaidAccountView1 {
	id?: number;
	name?: string;
	officialName?: string;
	mask?: string;
	maskCustom?: string;
}

interface Plaid {
	id?: number;
	name?: string;
	institutionID?: string;
	institutionName?: string;

	accounts?: Array<PlaidAccountView1>;
}

interface iAccountsMethods {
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
			wallets?: tAccountsType2 | any; // TODO: REMOVE ANY AFTER FIXING
			apps?: tAccountsType2 | any; // TODO: REMOVE ANY AFTER FIXING
			cards?: tAccountsType2 | any; // TODO: REMOVE ANY AFTER FIXING
			banks?: tAccountsType2 | any; // TODO: REMOVE ANY AFTER FIXING
		};
	};
	account: {
		type: number;
		bankID: string | undefined; // wallet address or < NEW > if new wallet
		name: string; // app name
		// bankName: '', // coinCode
		coins: Array<{ coinCode: string | undefined; network: string | undefined }>;
		wyreUserID: string | undefined;
		exchangeID: EExchange;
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
		forwardToGroupID: number;
		forceOriginalBlockchain?: boolean;
	};
	objects: {
		bankAccounts: tBankAccounts;
		coinExchanges?: Array<{ text?: string; value?: number }>;
		monitorWallet: {
			coinCode?: string | undefined;
			network?: string | undefined;
			availableNetworks?: string[];
		};
		forwardToWallets?: iAccountView3[];
		proxyList: tProxies;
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
		accounts?: tAccountsType2;
		wallets: tAccountsType2;
		apps: tAccountsType2;
		cards: tAccountsType2;
		banks: tAccountsType2;
		plaids?: tPlaids;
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
