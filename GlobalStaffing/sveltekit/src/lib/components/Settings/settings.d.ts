import { eTransferRuleType, eStatus, eFrequency } from '$lib/services/misc/types';

declare global {
	interface iCustomerView3 {
		name: string;
		tag: string;
		activeStatus: number;
		entryWallet: string;
		entryWalletPrivateKeyExists: boolean;
		serviceWallet: string;
		serviceFee: number;
		taxFee: number;
		exchangeFee: number;
		accountingCompanyPublic: string;
		accountingCompanyPrivate: string;
		accountingTokenPublic: string;
		accountingTokenPrivate: string;
		accountingProxyPublicID: number;
		accountingProxyPrivateID: number;
		accountingInvoiceToAccountID: number;
		signerName: string;
		signerEmail: string;
		company: string;
		address1: string;
		address2: string;
		city: string;
		state: string;
		zip: string;
		country: string;
		phone: string;
		tempWallet: string;
		tempWalletPrivateKeyExists: boolean;
		tempWalletAgreementHook: string;
		tempWalletRightSignatureAPI: string;
		refundWallet: string;
		refundWalletPrivateKeyExists: boolean;
		outgoingAgreements: boolean;
		tierID: number;
		confirmPaymentSMS: boolean;
		signinAlertSMS: boolean;
		backupWalletETH: string;
		backupWalletBTC: string;
		maxEthGasPrice: number;
		defaultLanguage: string;
		historyDays: number;
		feeServiceWallet: string;
		feeWallet: number;
		feeWalletType: number;
		feeWalletMin: number;
		feeWalletMax: number;
		feeExchange: number;
		feeExchangeType: number;
		feeExchangeMin: number;
		feeExchangeMax: number;
		feeAnonymous: number;
		feeAnonymousType: number;
		feeAnonymousMin: number;
		feeAnonymousMax: number;
		feeCard: number;
		feeCardType: number;
		feeReplenishMin: number;
		feeReplenishAmount: number;
		feeWithdrawCB: number;
		feeWithdrawCBType: number;
		feeWithdrawCBMin: number;
		feeWithdrawCBMax: number;
		feeWithdrawSWusdc: number;
		feeWithdrawSWusdcType: number;
		feeWithdrawSWusdcMin: number;
		feeWithdrawSWusdcMax: number;
		feeWithdrawSWoth: number;
		feeWithdrawSWothType: number;
		feeWithdrawSWothMin: number;
		feeWithdrawSWothMax: number;
		allowSystemExchange: boolean;
		allowGasReplenish: boolean;
		allowHotWallet: boolean;
		allowReserve: boolean;
		tempWalletPrivateKey: null | string;
		refundWalletPrivateKey: null | string;
		entryWalletPrivateKey: null | string;
		notificationChatID: number;
	}

	type tGetCoinBalancesObject = {
		appIDs: number[];
		coinBalance: number;
		coinCode: string;
		fiatBalance: number;
		network: string;
		withdrawAddress: string;
	};

	type tGetTransferRulesResponse = {
		status: number;
		isTranfer: boolean;
		isPause: boolean;
		frequencyID: eFrequency
		id: number;
		typeID: eTransferRuleType;
		appID: number;
		appGroupID: number;
		minBalanceFiat: number;
		maxBalanceFiat: number;
		transferAmountFiat: number;
		fundAppGroupID: number;
		invoiceLine: string;
		exchangeProviderType?: number;
		exchangeProviderAppID?: number;
		Distributions: {
			appGroupID: number;
			profileID: number;
			percentage: number;
		}[];
		versionStamp: number;
		approveDate: Date;
		approveID: number;
	};

	interface Distribution {
		appGroupID: number;
		profileID: number;
		percentage: number;
	}

	interface iAppTransferRule {
		id: number;
		typeID: number;
		appID: number;
		appGroupID: number;
		minBalanceFiat: number;
		maxBalanceFiat: number;
		transferAmountFiat: number;
		fundAppGroupID: number;
		invoiceLine: string;
		Distributions: Distribution[];
		status: number;
		isTranfer: boolean;
		isPause: boolean;
		approveID: number;
		approveDate: Date;
		versionStamp: number;
	}

	type tGetQBUrlResult = {
		qbPublicURL: string;
		qbPrivateURL: String;
	};

	interface iUserView1 {
		id: number;
		firstName: string;
		lastName: string;
		emailAddress: string;
		emailVerified: boolean;
		mobile: string;
		mobileCountryCode: string;
		mobileVerified: boolean;
		twoFAExists: boolean;
		pinExists: boolean;
		questionsExists: boolean;
		emailSecretCodeExists: boolean;
	}

	interface getUsersResult {
		users: UserViewPermissions[];
		invites: InviteView[];
	}

	interface Permission {
		id: string;
		value: boolean;
		label: string;
		toolTip: string;
	}

	interface UserViewPermissions {
		id: number;
		firstName: string;
		lastName: string;
		emailAddress: string;
		username: string;
		// permissions	sets must start with name "allow" !!
		Permissions: Permission[] ;
		

		inviteExpireMin: number;
		inviteID: number;
		status: eStatus;
		deleteAll: boolean;
		emailCode?: string;
		pinExists?: boolean;
		twoFAExists?: boolean;
		emailSecretCodeExists?: boolean;
		mobileCountryCode?: string;
		mobile?: string;
	}

	interface InviteView {
		id: number;
		inviteData: string;
		firstName: string;
		lastName: string;
		emailAddress: string;
		createDate: Date;
		expireDate: Date;
		allowTransfer: boolean;
		allowProfiles: boolean;
		allowRecipient: boolean;
		allowInvoices: boolean;
		allowUsers: boolean;
		allowDepositSchedule: boolean;
		allowInternalInvoices: boolean;
		allowNftAssets: boolean;
		allowNftAssetsEdit: boolean;
		allowReportPL: boolean;
		allowReportTransactions: boolean;
	}

	type tGetSettingsDataResult = {
		customer: iCustomerView3;
		user: iUserView1;
	};

	// type tApprovalInterface = {
	// 	ToType: number;
	// 	DayInterval: number;
	// 	AmountFiat: number;
	// 	ApproveBy1a?: number;
	// 	ApproveBy2a?: number;
	// 	ApproveBy3?: number;
	// 	ApproveBy4?: number;
	// 	ApproveBy5?: number;
	// 	TriggerBy?: string;
	// 	ID: number;
	// 	status: eStatus;
	// 	ToID: number;
	// 	FromAccountID: number;
	// };

	type tGetCredentials = {
		id: string;
		lastUsed: Date;
		name: string;
		usedCount: number;
	};
}
