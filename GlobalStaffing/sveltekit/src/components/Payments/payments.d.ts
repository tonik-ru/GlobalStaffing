import { eActivityType, eExchangeProviderType } from 'src/services/misc/types';
type tAvailableNetworks = {
	text: string;
	value: string | number;
	value2: string | number;
};

declare global {
	// type tPaymentsInterface = {
	// 	ui: {
	// 		startingType: number;
	// 		wizardType: number;
	// 		wizardStep: number;
	// 		wizardGlobalStepsBar: number;
	// 		transactionSuccess: boolean;
	// 		wizardTitle: string;
	// 		wizardSubtitle: string;
	// 		wizardActionText: string;
	// 		wizardCloseText: string;
	// 		wizardStepsBar: {
	// 			initial: {
	// 				text: string;
	// 				value: number;
	// 				icon: string;
	// 			}[];
	// 			transfer: {
	// 				text: string;
	// 				value: number;
	// 			}[];
	// 		};
	// 		showDoneButton: boolean;
	// 		doneButtonFunction: any;
	// 		amountFormat: string;
	// 		selectDestination: boolean;
	// 		editFromDestination: boolean;
	// 		newRecipient: boolean;
	// 		editRecipient: boolean;
	// 		editRecipientBank: boolean;
	// 		newRecipientBank: boolean;
	// 		newRecipientAccounting: boolean;
	// 		newRecipientDetails: boolean;
	// 		allowAccounting: boolean;
	// 		profileSetRecipientUpdate: boolean;
	// 		ignoreRecipient: boolean;
	// 		warnAutomaticNetworkSelect: boolean;
	// 		newProfile: boolean;
	// 		editProfile: boolean;
	// 		newProfileAdvanced: boolean;
	// 		profileAvailableNetworks: any[];
	// 		profileLimitType: number;
	// 		balanceConvertedToWorkingCoin: string;
	// 		enterDynamicWalletAddress: boolean;
	// 		dynamicWalletAddress: string;
	// 		accountsNeedsReloading: boolean;
	// 	};
	// 	transactionInput: tCreateTransactionPayload;
	// 	objects: {
	// 		transactionSettings: {
	// 			transferEstimate: any;
	// 			fromAccount: any;
	// 			toAccount: any;
	// 			feesConfirmed: boolean;
	// 		};
	// 		estimate: {
	// 			includeETA: boolean;
	// 			includeNetworks: boolean;
	// 		};
	// 		accounts: Array<iAccountView3>;
	// 		fromAccounts: iAccountView3[];
	// 		toAccounts: Record<string, string | number>[];
	// 		availableAssets: Record<string, string | number>[];
	// 		recipients: Record<string, string | number>[];
	// 		modal: {
	// 			open: boolean;
	// 			title: string;
	// 			text: string;
	// 			type: string;
	// 		};
	// 		authOpen: boolean;
	// 		transactionConfirmationData: any;
	// 		apps: never[];
	// 		withdrawAppID: number;
	// 		withdrawalApps: Record<string, string | number>[];
	// 		wireApps: Record<string, string | number>[];
	// 	};
	// 	recipient: {
	// 		name: string;
	// 		id: number;
	// 		data: any;
	// 	};
	// 	profile: {
	// 		data: any;
	// 		id: any;
	// 	};
	// };

	type tEstimateTransactionResult = {
		errors: any[];
		fromFees: number;
		toFees: number;
		feeType: number;
		walletFromID: number;
		walletToID: number;
		CoinFrom: iCryptoCoinView1;
		CoinTo: iCryptoCoinView1;
		CoinCurrency: any;
		maxCoinCurrency: number;
		totalCoinCurrency: number;
		feeDetails: Record<string, number>;
		etaTicks: number;
		etaText: string;
		availableNetworks: any[];
		feeConfirmations: any;
		paymentConfirmations: any[];
		fromAmountFiat: number;
		fromAmount: number;
		fromAmountFiatTotal: number;
		toAmountFiat: number;
		toAmount: number;
		toAmountFiatTotal: number;
		gasThreshold: number;
		exchangeProviderType: eExchangeProviderType;
		exchangeProviderAppID: number;
	};

	type tCreateTransactionPayload = {
		authentication_atempt: number;
		authentication: any;
		fromAccountID: number;
		toAccountID: number;
		toProfileID: number;
		toAddress: string;
		toNetwork: string; // alternative networks (override in case of destination wallets)
		coinCurrency: {
			coinCode: string;
			network: string;
		};
		fromCoin: {
			coinCode: string;
			network: string;
		};
		toCoin: {
			coinCode: string;
			network: string;
		};
		direction: number | undefined;
		gurantee: boolean;
		amount: number | undefined | null;
		prefill: number | undefined;
		speed: number;
		fees: number;
		feeType: number | undefined;
		receipt: any;
		wireNote: string;
		frequency: number | undefined;
		executeDate: Date | undefined;
	};

	// SERVER OBJECT TYPES
	type tSaveProfileResult = {
		errors: any[];
		profile: tProfileView1;
		qbURL: string;
	};

	type tProfileView1 = {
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
		errors: any;
		profile: tProfileViewFull;
	};

	type tProfileViewFull = {
		publicAddressID: number;
		withdrawApiKey: string;
		withdrawBankName: string;
		lastTransaction: Date;
		lastAmount: number;
		addressName: string;
		publicAddressName: string;
		withdrawExchangeID: number;
		withdrawBankID: string;
		withdrawProxy: string;
		createDate: Date;
		fiatLimit7Day: number;
		fiatLimit30Day: number;
		anonymous: eAnonymousType;
		locked: boolean;
		bankSettings: tBankSettings;
		exchangeDelay: string;
		exchangeSplit: number;
		accountingCompanySale: string;
		accountingCompanySaleProxyID: number;
		incomingWallet: string;
		active: boolean;
		status: eStatus;
		withdrawSecretKeyID: string;
	} & tProfileView1;

	type tAvailableExchangeProvidersResult = {
		exchangeTypes: Array<iLookupItem>;
		exchangeProviders: Array<iLookupItem>;
		directRoute: boolean;
	};

	type tCreateTransactionResult = {
		transactionID: number;
		profile: tProfileViewFull;
		sourcewallet: string;
		blockchain: string;
		authentication: tUserAuthenticationResult;
		errors: any[];
	};
}
