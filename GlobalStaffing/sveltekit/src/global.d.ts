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

class cUserDetails {
	open = false;
	data: iBackofficeGetUserDetailsResult | undefined;
	documents: tKycDocViews = [];
	masterAccounts: Record<number, iKycCustomer> | undefined;
	activityLog: tEventLogs | undefined;
	verified = false;
}

const cTransactionType = {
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
}

const eProfileTypes = {
	'1': 'Wallet / Wallet',
	'2': 'Exchange / Wallet',
	'3': 'Exmo / Wallet',
	'4': 'Bitpay',
	'5': 'Wallet / Withdraw'
}

const eTransactionStatuses = {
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
}

enum eExchangeTypes {
	Binance = 1,
	Coinbase = 2,
	SendWyre = 3,
	BitPay = 4,
	SendWyreExternal = 5,
	Kuna = 6,
	BinanceJE = 7
}

enum eAppTypes {
	Wallet = 1,
	Bank = 4,
	Exchange = 5,
	DebitCard = 6
}

enum eWalletType {
	DEFAULT_WALLET = 1,
	MONITOR_WALLET = 3,
	IMPORT_WALLET = 2
}

enum eDestinationTypes {
	Wallet = 1,
	Exchange = 2,
	BitPay = 4,
	Wire = 5,
	Withdraw = 55, // 55 used by UI only, server reads 5, (wire/withdrawal is very similar, only ui changes) - SWITCHED to 5 when sent to server
	BitRefill = 6
}

enum eProfileSegments {
	Vendor = 1,
	Income = 2,
	Bank = 3,
	Wire = 4,
	GiftCard = 5,
	DebitCard = 6
}

// ACTIVITY TYPES
enum eActivityType {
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

enum eStatus {
	Invalid = 0,
	Existing = 1,
	NewAdded = 2,
	Updated = 3,
	Deleted = 4
}

enum eTicketPlatform {
	None = 0,
	Asana = 1,
	SCE = 2,
	Zammad = 3
}

enum eType {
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

enum eExchange {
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

enum eNetworkProvider {
	Blockchain = 0,
	Wyre = 1
}

enum eDestinationProfileType {
    None = 0,
    Wallet = 1,
    Exchange = 2,
    BitPay = 4,
    Withdraw = 5,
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

enum eAnonymousType {
    None = 0,
    Exchange = 1,
    Monero = 2
}

enum eKYCDocType {
    None = 0,
    Passport = 1,
    Driver_License = 2,
    Identity_Card = 3,
    Company_Identification = 4,
    Beneficial_Owners = 5
}

enum eTransactionStatus {
    AdminConfirmation = -1,
    Unknown = 0,
    Pending = 1,
    Complete = 2,
    Cancelled = 3,
    Processing = 4,
    ProcessingInt = 5,
    Step6 = 6,
    Step7 = 7,
    SentToDestination = 8,
    bbBurn = 9
}

enum eTransactionType {
    Unknown = 0,
    Incoming = 1,
    ServiceFee = 2,
    ServiceTax = 3,
    ExchangeFee = 4,
    Vendor = 5,
    VendorAutoPay = 6,
    Reserved_NonTaxable = 7,
    Refund = 8,
    Transfer = 9,
    ServiceReplenish = 10,
    Consolidation = 11,
    ForwardIncoming = 12,
    AccountClosing = 13
}

enum eTransferSpeed {
    Auto = 0,
    Safe = 1,
    Normal = 2,
    Fast = 3,
    Urgent = 4,
    Immediate = 10
}

enum eScheduleFrequency {
    None = 0,
    Daily = 1,
    Weekly = 2,
    Monthly = 3,
    Annually = 4
}

enum ePowerType {
	None = 0,
	Grid = 1,
	Coal = 2,
	Gas = 3,
	Hydro = 4,
	Solar = 5
}

type tExchangeTypeKeys = keyof typeof eExchangeTypes;

type tTransactionStatusesKeys = keyof typeof eTransactionStatuses;

type tCTransactionTypeKeys = keyof typeof cTransactionType;

type tProfileTypeKeys = keyof typeof eProfileTypes;

type tMenus = Record<string, string>;

type tProxies = Array<iProxy>;

type tKeyboardEvent = KeyboardEvent & { currentTarget: EventTarget & HTMLElement };

type tMouseEvent = MouseEvent & { currentTarget: EventTarget & HTMLElement };

type tApps = Array<iApp>;

type tAccountsType = iAccountView3 & { app?: tApps };

type tAccountsTypes = Array<tAccountsType>;

type tLookupItems = Array<iLookupItem>;

type tPlaids = Array<iPlaid>;

type tNetworks = Array<iNetwork>;

type tObject2 = { [key: string]: string | null | undefined } | null | undefined;

type tProfiles = Array<iProfileViewFull>;

type tAddresses = Array<iAddress>;

type tGenericArray<T> = Array<T>;

type tEventLogs = Array<iEventLog>;

type tDataItems = Array<iDataItem>;

type tUserViewBackoffices = Array<iUserViewBackoffice>;

type tUserViewCustomerAccesses = Array<iUserViewCustomerAccess>;

type tKycDocViews = Array<iKycDocView>;

interface iCryptoCoinView1 {
	coinCode: string;
	coinCodeDisplay: string;
	decimals: number;
	network: string;
	isCredit: boolean;
	displayName: string;
}

interface iLookupItem {
	ID?: string | number | undefined;
	Value?: string;
	Selected?: boolean;
}

interface iAnnouncement {
	id: number;
	type: eAnnouncementType;
	dt: string;
	title: string;
	text: string;
	lastViewed: string;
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
	publicTokens?: iCryptoCoinView1[];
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
		exchangeID: eExchange | undefined;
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
		bankAccounts: tLookupItems;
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
		proxyState: (typeof eProxyStateTypes)[keyof typeof eProxyStateTypes];
		appState: (typeof eProxyStateTypes)[keyof typeof eProxyStateTypes];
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

interface iAccountBalanceCoin {
	balanceCoin: number;
	balanceFiat: number;
}

interface iAccountCoinView extends iAccountBalanceCoin {
	coinCode: string;
	network: string;
	bbCoinCode: string;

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
	dueDate: string;
	parent: string;

	status: eStatus;
	usedCount: number;
}

interface iAccountNFTAttachment {
	id: number;
	name: string;
	type: eType;
	filename: string;
	startDate: string;
	endDate: string;
	renewInterval: number;

	data: string;
	bytes: number;

	status: eStatus;
}

interface iAccountNFTAssetLock {
	LockBy: iLookupItem | null;
	LockDate: string;
	systemLock?: boolean;

	VersionStamp: number;
	status: eStatus;
}

interface iAccountNFTAssetHistory {
	id: number;
	type: eChangeType;
	reason: eChangeReason;
	createDate: string;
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

	status: eStatus;
}

interface iAccountNFTAssetTask {
	id: number;
	createBy: string;
	createDate: string;
	closeDate: string;
	title: string;
	url: string;
	platform: eTicketPlatform;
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
	createDate: string;
	internalName: string;
	ipAddress: string;
	macAddress: string;
	psuSerialNumber: string;
	hostingType: eHostingType;
	sellerWarrantyDate: string;
	manufWarrantyDate: string;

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

	checked?: boolean;

	ui_active: boolean;
	owners: iNFTOwner[];

	poolURL: string;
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
	nftDate: string;
}

interface iAccountNFTLocationView1 {
	id: number;
	name: string;
}

interface iNFTHarvestData {
	type: eNFTHarvestDataType;
	accessKey: string;
	userID: string;
	apiKey: string;
	accountName: string;
	minimalPaymentAmount: string;
}

interface iAccountNFT {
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
	pendingBalanceCheckDate: string;
	coinCode: string;
	harvestList: Array<iNFTHarvestData>;

	expand?: boolean;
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
	investedPaydate: string;
	nfts: Array<iAccountNFT>;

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
	balanceLastCheckDt: string;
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
	status: eStatus;

	subAccounts: Array<iAccountView3>;
	_ui_hidden?: boolean;
}

interface iApp {
	id?: number;
	groupID?: number;
	recreateInterval?: number;
	name?: string;
	displayName?: string;
	exchangeID?: eExchange;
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
	archiveDate?: string;
	archiveScanDate?: string;
	archiveLastTransferDate?: string;
	useIntermediate?: eChoice;
	clearGas?: eChoice;
	tag?: string;
	bbWallet?: string;
	secretKeyExposedDate?: string;
	forwardToGroupID?: number;

	type?: eAppType;
	withdrawAvailable?: boolean;
	wireAvailable?: boolean;
	status?: eStatus;

	secretKey?: string;
	bbSecretKeyID?: string;
	forceOriginalBlockchain?: boolean;
	reserveWalletNetwork?: string;
	Provider?: eNetworkProvider;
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

interface iProfileView1 {
    id: number;
    name: string;
    description: string;
    type: eDestinationProfileType;
    segment: eSegment;
    toAddress: string;
    toCoinCode: string;
    preferredNetwork: string;
    addressID: number;
    withdrawAppID: number;
}

interface iAddress {
    id: number;
    company: string;
    address1: string;
    address2: string;
    city: string;
    state: string;
    zip: string;
    country: string;
    name: string;
    phone: string;
    accountingVendor: string;
    accountingCategory: string;
    emailAddress: string;
    ein: string;
    bankCompanyType: number;
    bankAccountType: number;
    bankCurrency: string;
    bankFirstName: string;
    bankLastName: string;
    bankAccountNum: string;
    bankRoutingNum: string;
    bankSwiftBic: string;
    bankCountry: string;
    categoryID: number;
    typeID: number;
    triggerID: number;
    linkedCustomerID: number;
    status: eStatus;

    accountingVendorNewName: string;
    accountingCategoryNewName: string;

    profiles: Array<iProfileView1>;
}

interface iGetRecipientsResult {
    recipients: tAddresses;
    qboExists: boolean;
    hasPublicInvoice: boolean;
    accountingCompanyPrivate: string;
    accountingCompanyPublic: string;
    accountingVendor: Array<iLookupItem>;
    accountingCategory: Array<iLookupItem>;
    aggreementTrigger: Array<iLookupItem>;
    addressCategories: Array<iLookupItem>;
    bankCompanyType: Array<iLookupItem>;
    bankAccountType: Array<iLookupItem>;
    bankCurrency: Array<iLookupItem>;
    sendWyreCountries: Array<iLookupItem>;
}

interface iBankPaymentMethodInfo {
    BeneficiaryName: string;
    BeneficiaryCompanyName: string;
    Country: string;
    BeneficiaryAddress: string;
    BeneficiaryAddress2: string;
    BeneficiaryCity: string;
    BeneficiaryEinTin: string;
    BeneficiaryPhoneNumber: string;
    BeneficiaryLandlineNumber: string;
    BeneficiaryEmailAddress: string;
    BeneficiaryType: string;
    Currency: string;
    FirstNameOnAccount: string;
    LastNameOnAccount: string;
    AccountNumber: string;
    RoutingNumber: string;
    SwiftBic: string;
    AccountType: string;
}

interface iBankSettings extends iBankPaymentMethodInfo {
    profileID: number;
}

interface iProfileViewFull extends iProfileView1 {
    publicAddressID: number;
    withdrawApiKey: string;
    withdrawBankName: string;
    lastTransaction: string;
    lastAmount: number;

    addressName: string;
    publicAddressName: string;

    withdrawExchangeID: number;
    withdrawBankID: string;
    withdrawProxy: string;
    createDate: string;
    fiatLimit7Day: number;
    fiatLimit30Day: number;
    Anonymous: eAnonymousType;
    locked: boolean;
    bankSettings: iBankSettings;
    exchangeDelay: any;
    exchangeSplit: number;
    accountingCompanySale: string;
    accountingCompanySaleProxyID: number;
    incomingWallet: string;
    active: boolean;
    status: eStatus;

    withdrawSecretKeyID: string;
    isClone: boolean;
    recipient: iAddress;
}

interface iAddressBookMethods {
	states: {
		editRecipeint: boolean,
		missingData: boolean,
		isLoad: boolean,
		modalOpen: boolean,
		isNew: boolean,
	},
	objects: {
		income: {
			addressID: number,
			name: string,
			description: string,
			incomingWallet: string,
			type: number,
			toCoinCode: string,
			anonymous: number,
			status: number,
			segment: number,
			id: number,
			isClone: boolean,
			active: boolean,
		},
	},
	modal: {
		type: string | undefined,
		title: string,
		modalData: undefined,
	},
	data: tProfiles | tAddresses | undefined,
};

interface iEventLog {
    score: number;
    reasons: string;
    dt: string;
    name: string;
    createBy: string;
    type: string;
    detail: string;
}

interface iDataItem {
    ID: string;
    Value: string;
    Value2: string;
    Value3: string;
    Value4: string;
    Value5: string;
}

interface iApplicantDoc {
    id: string;
    reviewAnswer: string;
    mime: string;
    content: string;
    type: string;
    country: string;
    rejectLabels: Array<string>;
}

interface iKycApplicant {
    reviewStatus: string;
    reviewDate: string;
    reviewType: string;
    riskScore: string;
    riskLevel: string;
    riskCheckDate: string;
    riskitems: Array<iLookupItem>;
    documents: Array<iApplicantDoc>;
}

interface iKYCdoc {
    IsDirty: boolean;
    ID: number;
    typeID: eKYCDocType;
    imgID: string;
    Filename: string;
    img: Array<string | number>;
    Verified: boolean;
}

interface iKycDocView {
    ID: number;
    typeID: eKYCDocType;
    Filename: string;
    imgData: string;
    Verified: boolean;
}

interface iKycCustomer {
    id: number;
    name: string;
    activeStatus: number;
    tierID: number;
    balance: number;
    total: number;
    total30: number;
    riskScore: number;
}

interface iKycView1 {
    kycMode: string;
    sumSubFlow: string;
    sumSubToken: string;
    sumSubURL: string;

    newssn: string;

    id: number;
    applicantID: string;
    applicant: iKycApplicant;
    createDate: string;
    rejectDate: string;
    approveDate: string;
    rejectMessage: string;
    rejectRequest: string;
    dob: string;
    ssn: string;
    countryCode: string;
    address1: string;
    address2: string;
    city: string;
    state: string;
    postalCode: string;
    occupation: string;
    grossIncome: number;
    incomeSource: number;
    accountPurpose: string;
    depositVolume: number;
    depositNumber: number;
    withdrawVolume: number;
    withdrawNumber: number;
    bankRoutingNum: string;
    bankAccountNum: string;
    bankAccounType: number;
    bankNotes: string;
    electronicSignature1: string;
    electronicSignature2: string;
    legalName: string;
    companyType: number;
    taxID: string;
    website: string;
    businessDate: string;
    publicBusiness: number;
    beneficialOwners: Array<string>;
    operatingAddress: string;
    whiteListRules: tDataItems;
    documents: tKycDocViews;

    firstName: string;
    lastName: string;
    emailAddress: string;
    mobile: string;
    mobileCountryCode: string;
    emailVerified: number;
    mobileVerified: number;

    userID: number;
    customerID: number;
    customerName: string;
    businessAccountType: number;
    customerLookup: Array<iKycCustomer>;
}

interface iBackofficeGetUserDetailsResult {
    kyc: iKycView1;
    errors: tDataItems;
}

interface iUserViewCustomerAccess {
    id: number;
    name: string;
    createDate: string;
    tierID: number;
    isMaster: boolean;
}

interface iUserViewBackoffice {
    id: number;
    username?: string;
    fname?: string;
    lname?: string;
    emailAddress?: string;
    phoneNumber?: string;
    phoneMobileCountryCode?: string;
    emailAddressVerified?: boolean;
    phoneMobileVerified?: boolean;
    kycBlockLevel?: number;
    blockLevel?: number;
    blockDate?: string;
    createDate?: string;
    kycApprove?: string;
    kycID?: number;
    lastLogin?: string;
    loginCount?: number;
    customerList: tUserViewCustomerAccesses | undefined;
}

interface iBackofficeGetUsersResult {
    users: tUserViewBackoffices;
    errors: tDataItems;
}

interface iUserAuthenticationResult {
    twoFA?: boolean;
    pin?: boolean;
    sms?: boolean;
    email?: boolean;
    question?: boolean;
    pass?: boolean;
    questionList?: Array<string>;

    agreementContent?: string;

    eventID?: number;
    success?: boolean;
    errors?: tDataItems;

    twoFAResult?: boolean;
    pinResult?: boolean;
    smsResult?: boolean;
    emailResult?: boolean;
    questionResult?: boolean;
    passResult?: boolean;

    attempts?: number;
}

interface TransactionFee {
    amount: number;
    type: string;
    name: string;
    description: string;
    transAmount: number;
    createDate: string;
    transactionID: number;
}

interface iGetTransactionFeesResult {
    transactions: Array<TransactionFee>;
    terms: Array<iLookupItem>;
    feeReplenishAmount: number;
}

interface iTransactionViewCredit {
    id: number;
    createBy: string;
    createDate: string;
    reason: string;
    status: eTransactionStatus;
    coinCode: string;
    amount: number;
    toCustomerID: number;
    toCustomerName: string;
    toUser: string;
}

interface iCreateCreditResult {
    authentication: iUserAuthenticationResult;
    errors: iDataItem[]
    id: number;
}

interface iCreditsMethods {
	ui: {
		issueNewCredit: boolean,
		listOfCustomers: iAccountNFTAssetTag[] | undefined,
		listOfCoins: iCryptoCoinView1[] | undefined,
		openAuth: boolean,
		transactionGrid: iTransactionViewCredit[] | undefined,
	},
	credit: {
		authentication: iUserAuthenticationResult,
		coinCode: string,
		coinCodeDisplay: string,
		amountMasked: number,
		amount: number,
		reason: string,
		toCustomerID: number,
	},
	transactions: {
		accountID: number,
		fromDate: any,
		toDate: any,
		qboSyncStatus: number,
	},
};

interface iAccountNFTAssetTagCategory {
    Name: string;
    Tags: iAccountNFTAssetTag[];
}

interface iGetNFTAssetResult {
    searchID: string;
    assets?: iAccountNFTAsset[]
    nfts?: iAccountNFT[]
    searchTags: iAccountNFTAssetTagCategory[]

    currentPage: number;
    totalPages: number;
    totalItems: number;
}

interface iWorker {
	minHashrate: number;
	hourHashrate: number;
	active: eActiveStatus;
	hashrateLabels: string[];
	hashrateValues: number[];
}

interface iGetNFTStatsResult {
    LatestActiveMiners: number;
    LatestHashrate: number;
    LatestTimestamp: string;

    categories: string[];
    hashrateData: number[];
    activeMinerData: number[];

    poolURL: string;

    workers: iWorker[];

	type?: number;
}

interface iCustomFieldChoice {
	ID: string;
	Name: string;
	Color: string;
}

interface iCustomField {
	ID: string;
	Name: string;
	Required: boolean;
	Type: string;
	Choices: iCustomFieldChoice[];
}

interface iAsanaProject {
	Name: string;
	ID: string;

	Fields: iCustomField[];
}

interface iUser {
	ID: string;
	Name: string;
}

interface iAsanaTeam {
    Name: string;
    ID: string;
    Projects: iAsanaProject[];
    Users: iUser[];
}

interface iMinersMethods {
	ui: {
		checkedRows: iAccountNFTAsset[],
		activeRows: number[],
		bulkAssignTagTab: string | undefined,
		techMode: boolean,
	},
	miners: {
		// data: {
		//     assets: [],
		//     nfts: []
		// },
		edit: {
			edit: boolean,
			editTags: boolean,
			data: iAccountNFTAsset | undefined,
			existingImages: string[],
			newImages: {file: Blob, blob: string}[],
			removedImages: string[],
			bulk: boolean,
			bulkAssignedTags: iAccountNFTAssetTag[],
		},
		history: {
			open: boolean,
			data: iAccountNFTAssetHistory[],
			tasks: iAccountNFTAssetTask[],
			tickets: iAccountNFTAssetTask[],
		},
		owner: {
			edit: boolean,
			customerID: number | undefined,
			nftID: number | undefined,
			listOfAllCustomers: iAccountNFTAssetTag[],
			affectedAssets: iAccountNFTAsset[],
		},
		stats: {
			open: boolean,
			assetIDs: number[],
			type: number,
			data: iGetNFTStatsResult | undefined,
		},
	},
	search: {
		userTags: iAccountNFTAssetTagCategory[],
		tags: iAccountNFTAssetTagCategory[],
		categories: {text: string, value: number}[],
		apiParameters: {
			searchID: string | undefined,
			searchType: number,
			searchPhrase: string,
			tagIDs: string[],
			logicalOperator: number, // [And] = 1 [Or] = 2 [Not] = 3
			locations: string[],
			brands: string[],
			models: string[],
			clients: string[],
			activeStatus: number[],
			taskState: number,
			sortColumn: number,
			sortDecending: boolean,
			itemPerPage: number,
			pageNumber: undefined,
			lockState: number, // NotLocked = 1  LockedByMe = 2  LockedByAny = 3  LockedByNotMe = 4
		},
		apiResponse: undefined,
	},
	csv: {
		files: FileList | undefined,
	},
	asana: {
		open: boolean,
		data: iAsanaTeam[],
		projects: {name: string, id: string}[],
		projectUsers: iUser[],
		apiParameters: {
			assetIDs: number[],
			departmentID: string | undefined,
			projectID: string | undefined,
			userID: string | undefined,
			dueDate: string | undefined,
			title: string,
			description: string,
		},
		fields: iCustomField[],
		departmentUsers: iUser[],
		dataReady: boolean,
	},
};

interface iSaveNFTAssetResult {
    assets: iAccountNFTAsset[];
    errors: iDataItem[];
}

interface iSaveNFTAssetBulkResult {
    errors: iDataItem[];
    matchFound: string[];
    matchNotFound: string[] | undefined;
    totalEntries: number;
}

interface iTransactionDetail {
    id: number;
    transactionID: number;
    intermediateID: number;
    reserveID: number;
    investID: number;
    dt: string;
    txID: string;
    rawTx: string;
    fromWallet: string;
    toWallet: string;
    fromCoinCode: string;
    fromAmount: number;
    gasLimit: number;
    gasPrice: number;
    nonce: number;
    isGas: boolean;
    groupID: string;
    customerID: number;
    transactionSpeed: number;
    privateKeyID: string;
    signerKeyID: string;
    Status?: boolean;
    FiatCode: string;
    GasUsed: number;
    GasFiat: number;
    Network: string;
    BlockNumber: number;
    ThemeId: number;
}

interface iTransactionView1 {
    ID: number;
    scheduleID: number;
    profileID: number;
    fromAddress: string;
    toAddress: string;
    fromCoinCode: string;
    toCoinCode: string;
    fromAmount: number;
    fromAmountFiat: number;
    fromAmountCoinPrice: number;
    toAmount: number;
    toAmountFiat: number;
    txID: string;
    confirmStatus: eTransactionStatus;
    confirmDate: string;
    type: eTransactionType;
    createDate: string;
    notes: string;
    externalPrivateInvoiceID: number;
    externalPrivateInvoiceDetails: boolean;
    name: string;
    description: string;
    invoice: string;
    po: string;
    transactionSpeed: eTransferSpeed;
    profileType: number;
    exchangeTicketID: number;
    WithdrawInvoiceID: string;
    exchangePauseReason: number;
    estimateFee: number;
    network: string;
    reserveCount: number;
    cancelBy: number;
    Details: iTransactionDetail[];
    fromWalletBB: string;
    toWalletBB: string;
    txIDBB: string;
    confirmStatusBB: eTransactionStatus;
    lastError: string;
    detailError: string;
    withdrawBankName: string;
    exchangeData: string;
    timeToComplete: number;
    withdrawExchangeID: number;
    agreement: string;
    subTotal: number;
    runningBalance: number;
    toGroupID: number;
    fromGroupID: number;

    feeStatus: eTransactionStatus;
    gasStatus: eTransactionStatus;

    Account: iAccountView1;

    processState: number;
    processStateText: string;
    etaText: string;
    allowCancel: boolean;
    allowExpedite: boolean;
    allowChangeSource: boolean;
    inputNeeded: boolean;
    inputResetNeeded: boolean;
    outgoing: boolean;
    debit: boolean;
    blockchainURL: string;
    sourceBlockchainURL: string;
    destinationBlockchainURL: string;
}

interface iGetTransactionsResult {
    transactions: iTransactionView1[];
    pendingRefund: number;
}

interface iTransactionViewSchedule {
    id: number;
    payeeName: string;
    payeeDescription: string;
    type: string;
    nextTransactoin: string;
    amount: number;
    coinCode: string;
    lastTransaction: string;
    nextTransaction: string;
    active: boolean;
    startDate: string;
    endDate: string;
    interval: eScheduleFrequency;
    transactionID: number;

    status: eStatus;
}

interface iTransactionViewQBO {
    id: number;
    dt: string;
    type: string;
    description: string;
    recipient: string;
    recipientID: number;
    vendor: string;
    category: string;
    synced: string;
    amount: number;
}

interface iTransactionViewBank {
    dt: string;
    type: string;
    desciption: string;
    merchantName: string;
    merchantLocation: string;
    amount: number;
    status: string;
}

interface iAccountNFTLocation {
    id: number;
    name: string;
    contactName: string;
    hostingSpaces: string;
    phone: string;
    company: string;
    address1: string;
    address2: string;
    city: string;
    state: string;
    zip: string;
    country: string;
    powerType: ePowerType;
    offline: number;
    online: number;
    repair: number;
    totalUnits: number;
    avgCost: number;
    basePriceMarketPairID: number;
    versionStamp: number;

    attachments: iAccountNFTAttachment[];

    status: eStatus;
}

interface iHeatmapBin {
	type: string;
	name: string;
	value: number;
	address: string;
	empty: boolean;
	level: number;
}

interface iHeatmapShelf {
	type: string;
	name: string;
	data: iHeatmapBin[] | Record<string, iHeatmapBin>;
	binStart: number;
	binEnd: number;
}

interface iHeatmapAisle {
	type: string;
	lowerBetter: boolean;
	name: string;
	data: iHeatmapShelf[] | Record<string, Record<string, iHeatmapBin>>;

	shelfCount: number;
	binPerShelfCount: number;
	binMinValue: number;
	binMaxValue: number;

	shelfStart: number;
	shelfEnd: number;
	binStart: number;
	binEnd: number;
}

interface iHeatmapPod {
	type: string;

	name: string;
	data: iHeatmapAisle[];
}

interface iDashboardMethods {
	ui: {
		somehting: boolean,
	},
	getNFTLocations: {
		payLoad: {
			powerType: undefined,
			State: undefined,
			Country: undefined,
		},
		response: iAccountNFTLocation[] | undefined,
		selectedLocation: iAccountNFTLocation[] | iAccountNFTLocation | undefined,
	},
	getNFTLocationHeatmap: {
		payLoad: {
			locationID: number | undefined,
			fromDt: string | undefined,
			toDt: string | undefined,
			reportID: number, // 1-hashrate / 2-uptime / 3-interruptions / 4-tickets
		},
		response: iHeatmapPod[] | undefined,
	},
};

interface iTask {
	id: string;
	url: string;
}

interface iSaveAsanaTaskResult {
    tasks: iTask[];
}

interface iDashboardTransactions {
	recent: iTransactionView1[], 
	pending: iTransactionView1[], 
	transactionsExist: boolean, 
	processed: boolean
}

interface iAccountsMethods2Objects {
	accounts: iAccountView3[] | undefined,
	accountsTotal: number,
	accountsVersion: number,
	availableAccTypes: string[],
	availableAssets: iAccountCoinView[],
	details: boolean,
	detailsData: iAccountView3 | undefined,
	transactions: iDashboardTransactions,
	machinesPendingBalance: Record<string, {pendingCoin: number, pendingFiat: number}>,
	detailsTransactions: iDashboardTransactions | undefined
}

interface iDashboardFilters {
	filterredAssets: string[],
	filteringAssets: boolean
}

interface iAccountsMethods2UI extends iDashboardFilters {
	dashSettings: boolean,
	largeList: boolean,
	rememberFilter: boolean,
	balanceFilter: {
		isActive: boolean,
		filterMod: string,
		filterAmount: number | undefined
	},
	searchString: string,
	receiptChoiceModal: boolean
}

interface iAccountsMethods2 {
	ui: iAccountsMethods2UI,
	objects: iAccountsMethods2Objects,
	modals: {
		NFTModal: {
			modalOpen: boolean,
			nftIndex: number | undefined
		},
		modifyNFTPayments: {
			open: boolean,
			selectedID: number,
			owners: iNFTOwner[]
		},
		HelpDeskModal: {
			open: boolean,
			action: string | undefined,
			Id: number | undefined
		},
		receiptModal: {
			open: boolean,
			type: string,
			data: {
				externalPrivateInvoiceID?: string | undefined,
				externalPrivateInvoiceDetails?: boolean | undefined
			},
			id: number | undefined
		},
		editAccountModal: {
			open: boolean,
			type: string,
			editType: string,
			data: undefined
		}
	}
}

interface iDashboardBalanceFilter extends iDashboardFilters{
	balanceFilter: boolean,
	balanceFilterMod: string,
	balanceFilterAmount: number | undefined
};

interface iDashboardCollectBalances extends iAccountBalanceCoin {
	percentOfTotalRounded?: number,
	percentOfTotal?: number
}