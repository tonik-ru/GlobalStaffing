export class cUserDetails {
	open = false;
	data: iBackofficeGetUserDetailsResult | undefined;
	documents: User.kycDocViews = [];
	masterAccounts: Record<number, User.kycCustomer> | undefined;
	activityLog: tEventLogs | undefined;
	verified = false;
}

export enum eBankAccountType {
	Checking = 0,
	Saving = 1
}

export const cTransactionType = {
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
};

export const eProfileTypes = {
	'1': 'Wallet / Wallet',
	'2': 'Exchange / Wallet',
	'3': 'Exmo / Wallet',
	'4': 'Bitpay',
	'5': 'Wallet / Withdraw'
};

export const eTransactionStatuses = {
	'-1': 'Waiting Admin Confirmation',
	'0': 'Preparing', // 'Unknown',
	'1': 'Pending',
	'2': 'Completed',
	'3': 'Cancelled',
	'4': 'Processing',
	'5': 'Processing',
	'6': 'Preparing Reserve',
	'7': 'Processing',
	'8': 'Completing',
	'9': 'Completing' //Cleanup
};

export enum eSearchStatus {
	None = 0,
	Waiting = 1,
	InQueue = 2,
	Processing = 3,
	Complete = 4,
	Cancellled = 5
}

export enum eSearchType {
	None = 0,
	Incoming = 1,
	Refund = 2,
	System = 3,
	Transfer = 4,
	Vendor = 5
}

export enum eTransactionStatus {
	AdminConfirmation = -1,
	MPCSignature = -2,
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

export enum eExchangeTypes {
	Binance = 1,
	Coinbase = 2,
	Kuna = 6,
	OKX = 11,
	GateIo = 12,
	Mexc = 15,
	Kraken = 16
}

export enum eAppTypes {
	Wallet = 1,
	Bank = 4,
	Exchange = 5,
	DebitCard = 6
}

export enum eWalletType {
	DEFAULT_WALLET = 1,
	MONITOR_WALLET = 3,
	IMPORT_WALLET = 2,
	COLD_WALLET = 4
}

export enum eDestinationTypes {
	None = 0,
	Wallet = 1,
	Exchange = 2,
	BitPay = 4,
	// Wire = 5,
	Withdraw = 5,
	BitRefill = 6,
	SpritzBill = 7,
	SpritzBank = 8,
	SpritzCard = 9,
	_SpritzUniversal = 70
}

export enum eProfileSegments {
	Vendor = 1,
	Income = 2,
	Bank = 3,
	Wire = 4,
	GiftCard = 5,
	DebitCard = 6
}

// export enum eSegment {
// 	None = 0,
// 	Vendor = 1,
// 	Income = 2,
// 	Bank = 3,
// 	Wire = 4,
// 	GiftCard = 5,
// 	DebitCard = 6
// }

export enum eExchangeProviderType {
	None = 0,
	SystemExchange = 1,
	Defi = 2,
	UserExchange = 3
}

// ACTIVITY TYPES
export enum eActivityType {
	Credits = 0,
	Scheduled = 1,
	Quickbooks = 2
}

export enum eFileTypes {
	PDF = 2,
	CSV = 3,
	TAB = 4,
	EXCEL = 5
}
export enum eResponseType {
	None = 0,
	RawData = 1,
	Pdf = 2,
	CSV = 3,
	Tab = 4,
	Excel = 5
}

export enum eStateTypes {
	SUCCESS = 1,
	FAILED = 2,
	LOADING = 3,
	WARNING = 4,
	PENDING = 5,
	PROCESSING = 6
}

export enum eApproveStatus {
	None = -1,
	Pending = 0,
	Approved = 1,
	Synced = 2
}

export enum eSwInstallingState {
	activated = 'activated',
	activating = 'activating',
	initial = 'initial',
	installing = 'installing',
	installed = 'installed',
	parsed = 'parsed',
	redundant = 'redundant'
}

export enum eProxyStateTypes {
	initial = 0,
	loading = 1,
	fail = 2,
	success = 3
}

export enum eAccountType {
	None = 0,
	IncomeWallet = 1,
	StorageWallet = 2,
	InterestWalet = 3,
	Bank = 4,
	Exchange = 5,
	DebitCard = 6,
	InternalUse = 7
}

export enum eAnnouncementType {
	None = 0,
	Info = 1,
	System = 2
}

export enum eActiveStatus {
	None = 0,
	Active = 1,
	Locked = 2,
	ViewOnly = 3
}

export enum eChangeReason {
	Invalid = 0,
	Repair = 1,
	Relocation = 2,
	Sale = 3,
	Decommission = 4
}

export enum eChangeType {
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

export enum eHostingType {
	None = 0,
	Air = 1,
	Immersion = 2,
	Hydro = 3
}

export enum eInvestAccountType {
	Unknown = 0,
	CoinLoan = 1,
	SendWyre = 2,
	CoinChange = 3
}

export enum eLoginStatus {
	None = 0,
	Success = 200,
	needLAD = 1,
	need2fa = 20,
	passReset = 30,
	missingQuestions = 35,
	chooseCustomer = 38,
	needKYC = 42
}

export enum eLoginStates {
	None = 0,
	Waiting = 1,
	Login = 2,
	Reset = 3,
	Recover = 4,
	TempPassLink = 5,
	TempPassConfirm = 6,
	Enter2fa = 7,
	Create2fa = 8,
	Customers = 9,
	Questions = 10,
	KycComplete = 11,
	PasskeyOffer = 12,
	PasskeyCreate = 13,
	PasskeyGet = 14,
	PasskeyCreateSuccessful = 15,
	forceResetPassword = 16
}

export enum eNftContractTypeResolution {
	None = 0,
	Hourly = 1,
	Daily = 2
}
export enum eNftContractType {
	None = 0,
	viaBTC = 1,
	eZil = 2,
	Antpool = 3,
	F2Pool = 5,
	emcd = 6,
	TeaPool = 7
}

export enum eGetNFTStatsType {
	None = 0,
	Hourly = 1,
	Daily = 2
}

export enum eNFTHarvestDataType {
	None = 0,
	viaBTC = 1,
	eZil = 2,
	Antpool = 3,
	NiceHash = 4,
	F2Pool = 5,
	EMCD = 6,
	TeaPool = 7 // Miningcore internally
}

export enum eStatus {
	Invalid = 0,
	Existing = 1,
	NewAdded = 2,
	Updated = 3,
	Deleted = 4
}

enum eRuleType {
	None = 0,
	GiftCard = 1,
	Account = 2,
	Profile = 3
}

export enum eApprovalRuleType {
	None = 0,
	Transaction = 1,
	Wallet = 2,
	TransferRule = 3
}

export enum eTicketPlatform {
	None = 0,
	Asana = 1,
	SCE = 2,
	Zammad = 3
}

export enum eType {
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

// export enum eExchange {
// 	None = 0,
// 	Binance = 1,
// 	Coinbase = 2,
// 	SendWyre = 3,
// 	BitPay = 4,
// 	SendWyreExternal = 5,
// 	Kuna = 6,
// 	BinanceJE = 7
// }

export enum eAppLockType {
	None = 0,
	CoinExchange = 1,
	Anonymous = 2,
	NftDeposit = 3,
	NftStorage = 4,
	SubApp = 5,
	SystemAccount = 6,
	CreditAccount = 7
}

export enum eChoice {
	Auto = 0,
	Yes = 1,
	No = 2
}

export enum eAppType {
	None = 0,
	Wallet = 1,
	not_used1 = 2,
	not_used2 = 3,
	Bank = 4,
	Exchange = 5,
	DebitCard = 6
}

export enum eNetworkProvider {
	Blockchain = 0,
	Wyre = 1,
	Spritz = 2
}

export enum eAnonymousType {
	None = 0,
	Exchange = 1,
	Monero = 2
}

export enum eKYCDocType {
	None = 0,
	Passport = 1,
	Driver_License = 2,
	Identity_Card = 3,
	Company_Identification = 4,
	Beneficial_Owners = 5
}

export enum eTransactionType {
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

export enum eTransactionErrorSeverity {
	None = 0,
	Info = 1,
	Warning = 2,
	Error = 3
}

export enum eTransferSpeed {
	Auto = 0,
	Safe = 1,
	Normal = 2,
	Fast = 3,
	Urgent = 4,
	Immediate = 10
}

export enum eScheduleFrequency {
	None = 0,
	Daily = 1,
	Weekly = 2,
	Monthly = 3,
	Annually = 4
}

export enum ePowerType {
	None = 0,
	Grid = 1,
	Coal = 2,
	Gas = 3,
	Hydro = 4,
	Solar = 5
}

export enum eInvoiceStatus { // GlobalStaffing/Controller/Objects/InvoiceV2.vb
	None = 0,
	Paid = 1,
	NotPaid = 2,
	Expired = 3,
	PartialPaid = 4,
	ExpiredPartialPaid = 5,
	WaitingPayment = 6,
	PaidWithLoss = 7
}

export enum eTransferRuleType {
	None = 0,
	AutoForwardDust = 1,
	AutoForwardPartial = 2,
	AutoForwardSplit = 3,
	MaintainBalance = 4
}

export enum eLargeAmountDirective {
	None = 0,
	Split = 1,
	Bulk = 2
}

export enum eBalanceViewType {
	None = 0,
	Hourly = 1,
	Daily = 2,
	Monthly = 3,
	Yearly = 4,
	HourlyCandles = 5
}

export enum eBalanceViewCoinType {
	USD = 1,
	COIN = 2
}

export enum eTestingLevel {
	None = 0,
	Alpha = 1,
	Beta = 2
}

export enum eApprovalType {
	Admin = 1,
	MPCSign = 2,
	Recovery = 3,
	Wallet = 4,
	TransferRule = 5
}

export enum eFrequency {
	PerTransaction = 0,
	Daily = 1,
	Monthly = 2,
	SemiMonthly = 3,
	EndOfMonth = 4
}

export enum eViewType {
	None = 0,
	MiningWorkers = 1,
	DashboardAccounts = 2
}

export enum eDetailType {
	None = 0,
	Column = 1,
	Filter = 2,
	Tag = 3
}

export enum eAssetsSearchType {
	Any = 0,
	Name = 1,
	OutputTH = 2,
	Address = 3,
	IP = 4,
	InternalName = 5,
	CurrentTH = 6,
	DailyTH = 7,
	Uptime = 8,
	Serial = 9,
	PO = 10,
	SO = 11
}

export enum eAccountsSortBy {
	UserSort = -1,
	Balance = 0,
	CreateDate = 1,
	FrequentlyUsed = 2
}

export enum eSort {
	None = 0,
	Asc = 1,
	Desc = 2
}

export enum eBalanceOperator {
	'<' = 1,
	'>' = 2,
	'=' = 3
}

export const eInvestmentTypeByID = {
	0: 'None',
	1: 'LP',
	2: 'Lending',
	3: 'Lending'
};

export enum eOfferRisk {
	None = 0,
	Any = 1,
	Stable = 2
}

export enum eOfferType {
	None = 0,
	Staking = 1,
	Lending = 2
}

export enum eOfferProviderType {
	None = 0,
	Uniswap = 1,
	Aave = 2,
	Morpho = 3
}

export enum eNFTInvoiceCostType {
	None = 0,
	Hosting = 1,
	Onsite = 2,
	Remote = 3,
	Admin = 4,
	Any = 5
}

export enum eNftInvoiceStatus {
	None = 0,
	Pending = 1,
	Approved = 2,
	Processed = 3
}

export enum eNftMinerType {
	None = 0,
	User = 1,
	Pool = 2,
	Others = 3
}
