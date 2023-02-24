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
