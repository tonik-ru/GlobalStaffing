import { eAccountType, eInvoiceStatus } from '$lib/services/misc/types';
// 🔴🔴🔴 IMPORTANT BBA INTERNALIZED FORMATS:
// Prefixes for types and intefraces names logic:
// i - for interfaces created and used for front end purposes, example: iAccountNFTAssetTag
// t - for types created and used for front end purposes, example: tApps
// e - for enums created and used for front end purposes, example: eAccountNFTAssetTagType

// 🙏 Store general types in app.d.ts, global.d.ts, specific types should go in appropriate Components folders /src/components/...

/// <reference types="svelte" />

import {
	eExchangeTypes,
	eTransactionStatuses,
	cTransactionType,
	eProfileTypes,
	eAnnouncementType,
	eStatus,
	eChangeType,
	eChangeReason,
	eTicketPlatform,
	eHostingType,
	eActiveStatus,
	eNFTHarvestDataType,
	eNftContractType,
	eAccountType,
	eInvestAccountType,
	eAppLockType,
	eChoice,
	eAppType,
	eNetworkProvider,
	eDestinationTypes,
	eSegment,
	eAnonymousType,
	eKYCDocType,
	eTransactionType,
	eTransferSpeed,
	eScheduleFrequency,
	ePowerType,
	eExchange
} from '$lib/services/misc/types';

declare interface Window {
	onSubmit: () => void;
}

declare global {
	interface Dictionary<T> {
		[Key: string]: T;
	}

	type tExchangeTypeKeys = keyof typeof eExchangeTypes;

	type tTransactionStatusesKeys = keyof typeof eTransactionStatuses;

	type tCTransactionTypeKeys = keyof typeof cTransactionType;

	type tProfileTypeKeys = keyof typeof eProfileTypes;

	type tMenus = Record<string, string>;

	type tProxies = Array<iProxy>;

	type tKeyboardEventH = KeyboardEvent & { currentTarget: EventTarget & HTMLElement };

	type tMouseEventH = MouseEvent & { currentTarget: EventTarget & HTMLElement };

	type tKeyboardEventW = KeyboardEvent & { currentTarget: EventTarget & Window };

	type tMouseEventW = MouseEvent & { currentTarget: EventTarget & Window };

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

	type iTabs = ({ route?: undefined; routeName?: string } | { route: string; routeName: string }) & {
		group?: iTabsGroup;
		visibility?: boolean;
		name?: string;
		title?: string;
		pageTitle?: string;
		url?: string;
		icon?: string;
		iconSize?: number;
		iconAlign?: string;
		disabled?: boolean;
	};

	interface iCryptoCoinView1 {
		coinCode: string;
		coinCodeDisplay: string;
		decimals: number;
		network: string;
		isCredit: boolean;
		displayName: string;
	}

	interface iLookupItem {
		ID?: string;
		Value?: string;
		Selected?: boolean;
	}
	interface iLookupItem2 {
		ID?: string;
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
	interface iSessionSettingsResult {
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
		publicTokens: iCryptoCoinView1[];
		headerMenu: Record<string, string>;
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
		gasPrices: iLookupItem[];
		announcements: iAnnouncement[];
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

	interface iServerErrorObject {
		Message: string;
	}

	type tUserAuthenticationResult = {
		twoFA: boolean;
		pin: boolean;
		sms: boolean;
		email: boolean;
		question: boolean;
		pass: boolean;
		questionList: string[];
		agreementContent: string;
		eventID: number;
		success: boolean;
		errors: any[];
		twoFAResult: boolean;
		pinResult: boolean;
		smsResult: boolean;
		emailResult: boolean;
		questionResult: boolean;
		passResult: boolean;
		attempts: number;
	};

	/* END: BBA GLOBALS */

	/* START: Payments */
	interface User {
		name: string;
		age: number;
	}
	/* END: Payments */

	/* START: Accounts */
	interface iGeneralTVD {
		text: string;
		value: number;
		disabled?: boolean;
	}

	interface iAccountsMethods {
		ui: {
			createType: number; // used on UI to determine what account type is being created
			wizardTitle: string;
			newMultiCoinWallet: boolean;
			apiConnectors: iGeneralTVD[];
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
			coins: iAccountCoinView[];
			wyreUserID: string | undefined;
			exchangeID: eExchange;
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
			coinExchanges: iGeneralTVD[];
			monitorWallet: {
				coinCode: string | undefined;
				network: string | undefined;
				availableNetworks: string[];
			};
			forwardToWallets: iAccountView3[];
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

	interface iAccountEditMethodsData {
		id: number;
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

		subAccounts: Array<iAccountView3>;
	}

	// interface iApp {
	// 	apiKey: string;
	// 	exchangeID: number;
	// 	name: string;
	// 	proxyID: number;
	// 	bankName: string;
	// 	autoReplenish: boolean;
	// 	autoReplinishMinTrigger: number;
	// 	autoReplinishAmount: number;
	// 	forwardToGroupID: number;
	// }

	interface iAccountEditMethods {
		open: boolean;
		data: iAccountEditMethodsData;
		app: iApp;
	}
	/* END: Accounts */

	interface iAccountCoinBase {
		coinCode: string;
		network: string;
	}

	interface iAccountBalanceCoin {
		balanceCoin: number;
		balanceFiat: number;
	}

	interface iAccountCoinView extends iAccountCoinBase, iAccountBalanceCoin {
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
		pendingBalanceCheckDate: Date;
		coinCode: string;
		harvestList: Array<iNFTHarvestData>;

		expand?: boolean; //ADDED BY SERVICES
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
		id: number;
		groupID: number;
		recreateInterval: number;
		name: string;
		displayName: string;
		exchangeID: eExchange;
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
		archiveDate: string;
		archiveScanDate: string;
		archiveLastTransferDate: string;
		useIntermediate: eChoice;
		clearGas: eChoice;
		tag: string;
		bbWallet: string;
		secretKeyExposedDate: string;
		forwardToGroupID: number;

		type: eAppType;
		withdrawAvailable: boolean;
		wireAvailable: boolean;
		status: eStatus;

		secretKey: string;
		bbSecretKeyID: string;
		forceOriginalBlockchain: boolean;
		reserveWalletNetwork: string;
		Provider: eNetworkProvider;
		ProviderData: string;
		coins: Array<iCryptoCoinView1>;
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
		id: number;
		type: number;
		appID: number;
		name: string;
		favorite: boolean;
		exchangeID: number;
		status: number;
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
		type: eDestinationTypes;
		segment: eProfileSegments;
		toAddress: string;
		toCoinCode: string;
		preferredNetwork: string;
		addressID: number;
		withdrawAppID: number;
	}

	interface SaveProfileResult {
		errors: any[];
		profile: ProfileViewFull;
		qbURL: string;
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

		profiles: Array<iProfileViewFull>;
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
		};
		modal: {
			type: string | undefined;
			title: string;
			modalData: undefined;
		};
		data: tProfiles | tAddresses | undefined;
	}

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
		username: string;
		fname: string;
		lname: string;
		emailAddress: string;
		phoneNumber: string;
		phoneMobileCountryCode: string;
		emailAddressVerified: boolean;
		phoneMobileVerified: boolean;
		kycBlockLevel: number;
		blockLevel: number;
		blockDate: string;
		createDate: string;
		kycApprove: string;
		kycID: number;
		lastLogin: string;
		loginCount: number;
		customerList: tUserViewCustomerAccesses | undefined;
	}

	interface iBackofficeGetUsersResult {
		users: tUserViewBackoffices;
		errors: tDataItems;
	}

	type tUserAuthenticationInput = {
		eventID: number;
		twoFA: string;
		pin: string;
		sms: string;
		email: string;
		q1: string;
		q2: string;
		q3: string;
		pass: string;
		agreement: boolean;
	};

	interface iUserAuthenticationResult {
		twoFA: boolean;
		pin: boolean;
		sms: boolean;
		email: boolean;
		question: boolean;
		pass: boolean;
		questionList: Array<string>;

		agreementContent: string;

		eventID: number;
		success: boolean;
		errors: tDataItems;

		twoFAResult: boolean;
		pinResult: boolean;
		smsResult: boolean;
		emailResult: boolean;
		questionResult: boolean;
		passResult: boolean;

		attempts: number;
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
		errors: iDataItem[];
		id: number;
	}

	interface iCreditsMethods {
		ui: {
			issueNewCredit: boolean;
			listOfCustomers: iAccountNFTAssetTag[] | undefined;
			listOfCoins: iCryptoCoinView1[] | undefined;
			openAuth: boolean;
			transactionGrid: iTransactionViewCredit[] | undefined;
		};
		credit: {
			authentication: Partial<iUserAuthenticationResult>;
			coinCode: string;
			coinCodeDisplay: string;
			amountMasked: number;
			amount: number;
			reason: string;
			toCustomerID: number;
		};
		transactions: {
			accountID: number;
			fromDate: any;
			toDate: any;
			qboSyncStatus: number;
		};
	}

	interface iAccountNFTAssetTagCategory {
		Name: string;
		Tags: iAccountNFTAssetTag[];
	}

	interface iGetNFTAssetResult {
		searchID: string;
		assets?: iAccountNFTAsset[];
		nfts?: iAccountNFT[];
		searchTags: iAccountNFTAssetTagCategory[];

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

		type: number;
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
			checkedRows: iAccountNFTAsset[];
			activeRows: number[];
			bulkAssignTagTab: string | undefined;
			techMode: boolean;
		};
		miners: {
			// data: {
			//     assets: [],
			//     nfts: []
			// },
			edit: {
				edit: boolean;
				editTags: boolean;
				data: Partial<iAccountNFTAsset>;
				existingImages: string[];
				newImages: { file: Blob; blob: string }[];
				removedImages: string[];
				bulk: boolean;
				bulkAssignedTags: iAccountNFTAssetTag[];
			};
			history: {
				open: boolean;
				data: iAccountNFTAssetHistory[];
				tasks: iAccountNFTAssetTask[];
				tickets: iAccountNFTAssetTask[];
			};
			owner: {
				edit: boolean;
				customerID: number;
				nftID: number;
				listOfAllCustomers: iAccountNFTAssetTag[];
				affectedAssets: iAccountNFTAsset[];
			};
			stats: {
				open: boolean;
				assetIDs: number[];
				type: number;
				data: iGetNFTStatsResult | undefined;
			};
		};
		search: {
			userTags: iAccountNFTAssetTagCategory[];
			tags: iAccountNFTAssetTagCategory[];
			categories: iGeneralTVD[];
			apiParameters: {
				searchID: string | undefined;
				searchType: number;
				searchPhrase: string;
				tagIDs: string[];
				logicalOperator: number; // [And] = 1 [Or] = 2 [Not] = 3
				locations: string[];
				brands: string[];
				models: string[];
				clients: string[];
				activeStatus: number[];
				taskState: number;
				sortColumn: number;
				sortDecending: boolean;
				itemPerPage: number;
				pageNumber: undefined;
				lockState: number; // NotLocked = 1  LockedByMe = 2  LockedByAny = 3  LockedByNotMe = 4
			};
			apiResponse: undefined;
		};
		csv: {
			files: FileList | undefined;
		};
		asana: {
			open: boolean;
			data: iAsanaTeam[];
			projects: { name: string; id: string }[];
			projectUsers: iUser[];
			apiParameters: {
				assetIDs: number[];
				departmentID: string | undefined;
				projectID: string | undefined;
				userID: string | undefined;
				dueDate: string | undefined;
				title: string;
				description: string;
			};
			fields: iCustomField[];
			departmentUsers: iUser[];
			dataReady: boolean;
		};
	}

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
			somehting: boolean;
		};
		getNFTLocations: {
			payLoad: {
				powerType: undefined;
				State: undefined;
				Country: undefined;
			};
			response: iAccountNFTLocation[] | undefined;
			selectedLocation: iAccountNFTLocation[] | iAccountNFTLocation | undefined;
		};
		getNFTLocationHeatmap: {
			payLoad: {
				locationID: number | undefined;
				fromDt: string | undefined;
				toDt: string | undefined;
				reportID: number; // 1-hashrate / 2-uptime / 3-interruptions / 4-tickets
			};
			response: iHeatmapPod[] | undefined;
		};
	}

	interface iTask {
		id: string;
		url: string;
	}

	interface iSaveAsanaTaskResult {
		tasks: iTask[];
	}

	interface iDashboardTransactions {
		recent: iTransactionView1[];
		pending: iTransactionView1[];
		transactionsExist: boolean;
		processed: boolean;
		timestamp: number;
	}

	interface iAccountsMethods2Objects {
		accounts: iAccountView3[];
		accountsTotal: number;
		accountsVersion: number;
		availableAccTypes: string[];
		availableAssets: iAccountCoinView[];
		details: boolean;
		detailsData: iAccountView3;
		transactions: iDashboardTransactions;
		machinesPendingBalance: Record<string, { pendingCoin: number; pendingFiat: number }>;
		detailsTransactions: iDashboardTransactions | undefined;
		forwardToWallets: iAccountView3[];
	}

	interface iDashboardFilters {
		filterredAssets: string[];
		filteringAssets: boolean;
	}

	interface iAccountsMethods2UI extends iDashboardFilters {
		dashSettings: boolean;
		largeList: boolean;
		rememberFilter: boolean;
		balanceFilter: {
			isActive: boolean;
			filterMod: string;
			filterAmount: number | undefined;
		};
		searchString: string;
		receiptChoiceModal: boolean;
	}

	interface iAccountsMethods2 {
		ui: iAccountsMethods2UI;
		objects: iAccountsMethods2Objects;
		modals: {
			NFTModal: {
				modalOpen: boolean;
				nftIndex: number;
			};
			modifyNFTPayments: {
				open: boolean;
				selectedID: number;
				forwardToID : number
				owners: iNFTOwner[];
				message: string;
			};
			HelpDeskModal: {
				open: boolean;
				action: string | undefined;
				Id: number | undefined;
			};
			receiptModal: {
				open: boolean;
				type: string;
				data: {
					externalPrivateInvoiceID?: string | undefined;
					externalPrivateInvoiceDetails?: boolean | undefined;
				};
				id: number | undefined;
			};
			editAccountModal: {
				open: boolean;
				type: string;
				editType: string;
				data: undefined;
			};
		};
	}

	interface iDashboardBalanceFilter extends iDashboardFilters {
		balanceFilter: boolean;
		balanceFilterMod: string;
		balanceFilterAmount: number | undefined;
	}

	interface iDashboardCollectBalances extends iAccountBalanceCoin {
		percentOfTotalRounded?: number;
		percentOfTotal?: number;
	}

	interface iCreateTransactionPayload {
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
		exchangeProviderType: number;
		exchangeProviderAppID: number;
	}

	interface iSaveAppResult {
		// GlobalStaffing/Controller/Objects/Dto/SaveAppResult.vb
		errors: iDataItem[];
		app: iApp;
	}

	interface iGasHeatmap {
		// SiteController/siteCommon.vb
		title: string;
		x: string[];
		y: string[];
		series1: string[];
		series2: string[];
		series3: string[];
		series4: string[];
		series5: string[];
		series6: string[];
		series7: string[];
	}

	interface iGasObject {
		gasPrices: iGasHeatmap | undefined;
		activeModal: boolean;
	}

	interface iGetProfilesResult {
		// GlobalStaffing/Controller/Objects/Dto/GetProfilesResult.vb
		availableExchangeProviders: iLookupItem[];
		availableExchangeTypes: iLookupItem[];
		profiles: iProfileViewFull[];
	}

	interface iTransactionGridHeader {
		text: string;
		class?: string;
		type?: string;
	}

	interface iTransactionCheckedRow {
		id: number;
		checked: boolean;
		lock: undefined;
	}

	interface iTransactionsMethods {
		ui: {
			id: string;
			cboType: string;
			txtID: string;
			cboProfile: string;
			cboStatus: string;
			cboInvoice: string;
			minTxtDebitDate: Date | string;
			maxTxtDebitDate: Date | string;
			minTxtScheduleDate: string;
			maxTxtScheduleDate: string;
			choScheduleProfile: string;
			cboQBStatus: number;
			txtIDMobile: string;
			walletAddress: string;
			accountID: string;
			accountType: number;
			resultsLoading: boolean;
			activeComponent: string;
		};
		data: {
			hasAid: boolean;
			profiles: iGetProfilesResult;
			scheduled: {
				searched: boolean;
				transactions: iTransactionViewSchedule[];
				totalTransactions: number;
				totalMoney: number;
			};
			debit: {
				searched: boolean;
				searchSource: string;
				gridHeaders: iTransactionGridHeader[];
				headerRules: {
					showPO: boolean;
					showInvoice: boolean;
					showNote: boolean;
				};
				gridByAccountType: number;
				transactions: iTransactionView1[];
				pendingRefund: number;
				totalTransactions: number;
				totalCredits: number;
				totalDebits: number;
			};
			quickBooks: {
				searched: boolean;
				requestQboStatus: number;
				sortColumn: number;
				sortDecending: boolean;
				transactions: iTransactionViewQBO[];
				checkedRows: iTransactionCheckedRow[];
			};
		};
		modal: {
			notes: string;
			transactionID: string;
			open: boolean;
		};
	}

	interface iTabsGroup {
		name: string;
		visibility?: boolean;
		tabs: Array<iTabs>;
	}

	interface iContextItem {
		// empty {} will be replace with HR as a context items separator
		text?: string;
		class?: string;
		value?: string | number;
		icon?: string;
		onClick?: (e?) => void;
	}

	interface iDataGridDynamicHeader {
		text: string;
		class?: string;
		id?: string | number;
		col?: number;
		component?: string;
	}

	interface iInvoiceItem {
		// GlobalStaffingTypes/InvoiceItem.vb
		ID: number;
		Item: string;
		Price: number;
		Qty: number;
		Description: string;
		GroupName: string;
	}

	interface iInvoiceBase {
		// GlobalStaffingTypes/InvoiceBase.vb
		id: number;

		memo: string;
		addressID: number;

		items: iInvoiceItem[];
		discount: number;
		shipping: number;
		tax: number;

		exchangeFee: number;
		networkFee: number;
		createDate: string;

		invoiceDate: string;
		dueDate: string;
		expirationDate: string;
		groupNameExists: boolean;
		themeURL: string;
	}

	interface iInvoicePaymentMethod {
		// GlobalStaffing/Controller/Objects/InvoicePaymentMethod.vb
		id: number;
		status: eStatus;
		coinCode: string;
		network: string;
		walletAddress: string;
		amount: number;
		secretKeyID: string;

		invoiceID: number;
		customerID: number;
		toAccountID: number;
		toWallet: string;
		toCoinCode: string;
		toNetwork: string;
	}

	interface iInvoiceTransaction {
		// GlobalStaffing/Controller/Objects/InvoiceTransaction.vb
		id: number;
		amountCoin: number;
		amountFiat: number;
	}

	interface iInvoiceV2Item {
		// GlobalStaffing/Controller/Objects/InvoiceV2Item.vb
		id: number;
		item: string;
		price: string;
		qty: number;
		description: string;
		groupName: string;
		status: eStatus;
	}

	interface iAddressView1 {
		// GlobalStaffing/Controller/Objects/Address.vb
		id: number;
		company: string;
		address1: string;
		address2: string;
		city: string;
		state: string;
		zip: string;
		country: string;
		name: string;
		email: string;
		phone: string;
		linkedCustomerID: number;
	}

	interface iInvoiceV2 extends iInvoiceBase {
		// GlobalStaffing/Controller/Objects/InvoiceV2.vb
		status: eStatus;
		fromCustomerID: number;
		toCustomerID: number;
		toAccountID: number;
		paymentMethods: iInvoicePaymentMethod[];
		payments: iInvoiceTransaction[];
		items: iInvoiceV2Item[];
		publicInvoiceID: string;
		publicURL: string;
		invoiceStatus: eInvoiceStatus;
		isOwner: boolean;

		totalValue: number;
		totalPaid: number;
		totalSent: number;
		recipient: iAddressView1;
		toCustomer: iAddressView1;
		toCustonmerCoinCode: string;
		toCustomerFiatCode: string;
		taskCreateDate: string;

		toWalletAddress: string;
		toCoinCode: string;
		toNetwork: string;
		markPaidDate: string;

		accountingID: number;
		accountingSyncDate: string;
		accountingDocId: string;
	}

	interface iInvoicePaymentMapping {
		// GlobalStaffing/Controller/Objects/Dto/InvoicePaymentMapping.vb
		customerID: number;
		receipientID: number;
		receipientName: string;
		clientAccID: number;
		clientAppID: number;
		clientWallet: string;
		clientWalletBB: string;
		clientCoin: string;
		clientNetwork: string;
		clientProfileID: number;

		clientNote: string;
	}

	interface iGetInvoicesResult {
		// GlobalStaffing/Controller/Objects/Dto/GetInvoicesResult.vb
		invoices: iInvoiceV2[];
		accounts: iAccountView2[];
		recipient: iAddressView1[];
		paymentMapping: iInvoicePaymentMapping[];
	}

	interface iInvoiceCurrency {
		// GlobalStaffing/Controller/Objects/InvoiceCurrency.vb
		coinCode: string;
		network: string;
		networkName: string;
		expireInSeconds: number;
		depositAddress: string;
		amount: number;
		amountFormatted: number;
		amountFiat: number;
		amountFiatFormatted: string;
		isDefault: boolean;
	}

	interface iInvoiceCoin {
		// GlobalStaffing/Controller/Objects/InvoiceCoin.vb
		coinCode: string;
		currencies: iInvoiceCurrency[];
	}

	interface iCustomerView1 {
		// GlobalStaffing/Controller/Objects/Customer.vb
		id: number;
		name: string;
		tag: string;
		activeStatus: eActiveStatus;
		fiatCode: string;
		coinCode: string;
		company: string;
		address1: string;
		address2: string;
		city: string;
		state: string;
		zip: string;
		country: string;
		phone: string;

		kycBlockReason: string;
		kycBlockLevel: number;
	}

	interface iCustomerSearchResult {
		// GlobalStaffing/Controller/Objects/Dto/CustomerSearchResult.vb
		errors: iDataItem[];
		customers: iCustomerView1[];
	}

	interface iUnclaimedTransactionDto {
		// GlobalStaffing/Controller/Objects/Dto/UnclaimedTransactionDto.vb
		matchPercent: number;
		id: number;
		txId: string;
		coinCode: string;
		network: string;
		amount: number;
		amountFiat: number;
	}

	interface iInvoicesInterface {
		states: {
			hasOutgoing: boolean;
			hasIncoming: boolean;
			missingData: boolean;
			invoiceID: number;
			editInvoice: boolean;
			isNewInvoice: boolean;
			warnEditAwaitPayment: boolean;
			invoicePaid: boolean;
		};
		objects: {
			loadedInvoice: iGetInvoicesResult | undefined;
			outgoingInvoices: iInvoiceV2[];
			incomingInvoices: iInvoiceV2[];
			paymentMethods: iInvoiceV2 | undefined;
			paymentMethod: {
				coinCode: string | undefined;
				network: string | undefined;
			};
			depositInfo: iInvoiceCurrency | undefined;
			modal:
				| {
						modalOpen?: boolean;
						selectCustomerModal?: boolean;
						passData?: { recipient: iAddress | undefined; companies: iCustomerView1[] };
				  }
				| undefined;
		};
		data: {
			workingData: iGetInvoicesResult | null;
			initialData: iGetInvoicesResult | null;
			passData: null;
			selectedClient: number | null;
			recipient: iAddressView1 | null;
			recipientMapping: null;
		};
		modal: {
			modalOpen: boolean;
			invoice: iInvoiceV2[] | undefined;
			payment: iInvoiceCoin[] | undefined;
		};
		unclaimedModal: boolean;
		unclaimedTransactions: iUnclaimedTransactionDto[];
		unclaimedCurrentInvoice: iInvoiceV2 | undefined;
		mapUnclaimed: {
			invoiceId: number | undefined;
			transactionId: number | undefined;
			txId: string | undefined;
		};
		forcePayment: boolean;
		clientNote: string; // used for forced payment
		timestamp: number;
	}
}
