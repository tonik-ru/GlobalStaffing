export const eTransactionType = {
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

export const eProfileTypes = {
	'1': 'Wallet / Wallet',
	'2': 'Exchange / Wallet',
	'3': 'Exmo / Wallet',
	'4': 'Bitpay',
	'5': 'Wallet / Withdraw'
}

export const eTransactionStatuses = {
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

export const findById = (id: any, array: any) => {
	return array.find((e: any) => {
		return e.id == id;
	})['name'];
};

export const getKeyByValue = (obj: any, value: any) => Object.keys(obj).find((key) => obj[key] === value);