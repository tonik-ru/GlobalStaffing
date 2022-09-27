export const exchangeTypesArray = [
		{ name: 'None', id: 0 },
		{ name: 'Binance', id: 1 },
		{ name: 'Coinbase', id: 2 },
		{ name: 'SendWyre', id: 3 },
		{ name: 'BitPay', id: 4 },
		{ name: 'SendWyreExternal', value: 5 },
		{ name: 'Kuna', id: 6 },
		{ name: 'BinanceJE', id: 7 },
	],
	// NEVER USED YET
	// accountsTypes = [
	// 	{ name: 'None', id: 0 },
	// 	{ name: 'IncomeWallet', id: 1 },
	// 	{ name: 'StorageWallet', id: 2 },
	// 	{ name: 'InterestWalet', id: 3 },
	// 	{ name: 'Bank', id: 4 },
	// 	{ name: 'Exchange', id: 5 },
	// 	{ name: 'DebitCard', id: 6 },
	// 	{ name: 'InternalUse', id: 7 },
	// ],
	appTypes = [
		{ name: 'None', id: 0 },
		{ name: 'Wallet', id: 1 },
		{ name: 'Bank', id: 4 },
		{ name: 'Exchange', id: 5 },
		{ name: 'DebitCard', id: 6 },
	],
	accountType = {
		None: 0,
		IncomeWallet: 1,
		StorageWallet: 2,
		InterestWalet: 3,
		Bank: 4,
		Exchange: 5,
		DebitCard: 6,
		InternalUse: 7,
	},
	walletType = {
		DEFAULT_WALLET: 1,
		MONITOR_WALLET: 3,
		IMPORT_WALLET: 2,
	},
	exchangeTypes = {
		None: 0,
		Binance: 1,
		Coinbase: 2,
		SendWyre: 3,
		BitPay: 4,
		SendWyreExternal: 5,
		Kuna: 6,
		BinanceJE: 7,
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
		'12': 'ForwardIncoming',
	},
	profileTypes = {
		'1': 'Wallet / Wallet',
		'2': 'Exchange / Wallet',
		'3': 'Exmo / Wallet',
		'4': 'Bitpay',
		'5': 'Wallet / Withdraw',
	},
	destinationTypes = {
		None: 0,
		Wallet: 1,
		Exchange: 2,
		BitPay: 4,
		Withdraw: 5,
		BitRefill: 6,
	},
	profileSegments = {
		None: 0,
		Vendor: 1,
		Income: 2,
		Bank: 3,
		Wire: 4,
		GiftCard: 5,
		DebitCard: 6,
	},
	// ACTIVITY TYPES
	activityType = {
		Credits: 0,
		Scheduled: 1,
		Quickbooks: 2,
	},
	fileTypes = {
		PDF: 2,
		CSV: 3,
		TAB: 4,
		EXCEL: 5,
	};

export const findById = (id, array) => {
	return array.find((e) => {
		return e.id == id;
	})['name'];
};

export const getKeyByValue = (obj, value) => Object.keys(obj).find((key) => obj[key] === value);
