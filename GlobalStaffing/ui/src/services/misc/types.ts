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
		WALLET: 1,
		API_CONNECTOR: 5,
		BANK_CONNECTOR: 4,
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
	};

export const findById = (id, array) => {
	return array.find((e) => {
		return e.id == id;
	})['name'];
};

export const getKeyByValue = (obj, value) => Object.keys(obj).find((key) => obj[key] === value);
