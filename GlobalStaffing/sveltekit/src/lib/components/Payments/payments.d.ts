import { eActivityType, eExchangeProviderType, eDestinationTypes } from '$lib/services/misc/types';
type tAvailableNetworks = {
	text: string;
	value: string | number;
	value2: string | number;
};

declare global {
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
		newFromAmount: number;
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

	interface iGetRecipientsResult {
		recipients: iAddress[];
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

		preferredExchangeProviderAppID: number;
		preferredExchangeProviderType: number;
		availableExchangeProviderType: iLookupItem2;
	}

	interface iAddressBookMethods {
		states: {
			editRecipeint: boolean;
			missingData: boolean;
			isLoad: boolean;
			modalOpen: boolean;
			isNew: boolean;
			qboExists: boolean;
			editProfile: boolean;
		};
		objects: {
			income: {
				addressID: number;
				name: string;
				description: string;
				incomingWallet: string;
				type: number;
				toCoinCode: string;
				anonymous: number;
				status: number;
				segment: number;
				id: number;
				isClone: boolean;
				active: boolean;
			};
			addressCategories: Array<iLookupItem>;
		};
		modal: {
			type: string | undefined;
			title: string;
			modalData: undefined;
		};
		customers: iCustomer[];
		recipients: Address[];
	}

	type tProfileView1 = {
		id: number;
		name: string;
		description: string;
		type: eDestinationTypes;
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

	type tPaymentMethodsRecipient = {
		name: string;
		id: number;
		data: iGetRecipientsResult & { receipt?: any[] };
	};

	type availableExchangeProvidersInput =
		| ({
				fromCoinCode: string;
				fromNetwork: string;
				fromAccountID?: number;
				toAccountID?: number;
		  } & {
				profileID: number;
				toCoinCode?: string;
				toNetwork?: string;
		  })
		| {
				fromCoinCode: string;
				fromNetwork: string;
				profileID?: number;
				toCoinCode: string;
				toNetwork: string;
				toAccountID?: number;
		  };
}
