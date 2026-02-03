// 🔴🔴🔴 IMPORTANT BBA INTERNALIZED FORMATS:
// e - for enums created and used for front end purposes, example: eAccountNFTAssetTagType
// 🙏 Store general types in global.d.ts, specific types should go into appropriate namespaces

/// <reference types="svelte" />

import {
	eAccountType,
	eInvoiceStatus,
	eExchangeTypes,
	eTransactionStatuses,
	eTransactionStatus,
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
	eNftContractTypeResolution,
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
	eLoginStatus,
	eLargeAmountDirective,
	eExchange,
	eTransactionErrorSeverity,
	eApproveStatus,
	eRuleType,
	eBalanceViewType,
	eTestingLevel,
	eApprovalType,
	eApprovalRuleType,
	eInvestmentsType,
	eOfferRisk,
	eOfferProviderType,
	eActiveStatus,
	eNftContractType,
	eNFTInvoiceCostType,
	eGetNFTStatsType,
	eNftInvoiceStatus,
	eProfileSegments
} from '$lib/services/misc/types';
import type { number } from '$lib/services/utilities/format';
import type { APIError } from '$lib/services/utilities/fetch';

declare interface Window {
	onSubmit: () => void;
}

declare global {
	interface Dictionary<T> {
		[Key: string]: T;
	}
	interface Response {
		error?: APIError;
	}

	namespace Session {
		type domains = { id: number; domain: string; name: string; api: string; cf: string; meta_content: string }[];

		interface Permissions {
			activity: boolean;
			payee: boolean;
			recipient: boolean;
			payment: boolean;
			users: boolean;
			nftAssets: boolean;
			nftAssetsEdit: boolean;
			reports: boolean;
			wallets: boolean;
			transferRules: boolean;
			globalKYC: boolean;
			globalUsers: boolean;
			globalTransactions: boolean;
		}
		interface sessionSettingsResult {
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
			// headerMenu: Record<string, string>;
			permissions: Permissions;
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
				action: eApprovalType;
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
			incomingGasWallet: string;
			replenishGasWallet: string;
			replenishGasWalletBalanceCoin: string;
			replenishGasWalletBalanceFiat: string;
			announcements: iAnnouncement[];
			customerState: number;
			publicInvoice: boolean;
			reserveID: number;
			systemState: eActiveStatus;
			accountingToken: boolean;
			kycLevel: number;
			uKycId: number;
			uid: number;
			cid: number;
			kycApproved: boolean;
			kycSubmitted: boolean;
			kycRejectReasons: null;
			loginStatus: eLoginStatus;
			captchaNeeded: boolean;
			advancedSettings: boolean;
			testingLevel: eTestingLevel;
		}
		interface getSessionSettingsPayload {
			approvals: boolean;
			menu: boolean;
			announcements: boolean;
			escrow: boolean;
			gasPrices: boolean;
			notifications: boolean;
			pendingInvoices: boolean;
		}
	}

	namespace Customers {
		interface GetCustomersInput {
			name: string;
			tag: string;
		}
		interface GetCustomersResult {
			customers: CustomerViewCompliance[];
		}

		interface CustomerViewCompliance {
			id: number;
			name: string;
			startDate: string;
			feeReplenishMin: number;
			feeExchangeSpread: number;
			activeStatus: eActiveStatus;
			allowSystemExchange: boolean;
			allowGasReplenish: boolean;
			allowHotWallet: boolean;
			allowReserve: boolean;
			tag: string;
			tierID: number;
			themeName: string;
			reserveName: string;
			masterUsername: string;
			versionStamp: number;
			status: eStatus;
		}
	}

	namespace Balance {
		interface getAppBalanceTimelineInput {
			accountId: number;
			type: eBalanceViewType;
		}

		interface getTotalBalanceTimelineInput {
			coinCodes?: string[];
			type: eBalanceViewType;
			appGroupIDs: string[];
		}

		interface GetTotalBalanceTimelineResult {
			labels: string[];
			coins: TimeLineCoin[];
		}

		interface GetAppBalanceTimelineResult {
			labels: string[];
			fiatValues: number[];
			rateValues: number[];
			coinAmounts: number[];
			key: Date;
		}

		interface TimeLineCandle {
			label: string;
			amountCoin: number;
			amountFiat: number;
		}

		interface TimeLinePie {
			label: string;
			amount: number;
			coins: number;
			percentage: number;
		}

		interface UITotalBalanceData {
			dict: Record<string, TimeLineCandle[]>;
			labels: string[];
			pie: TimeLinePie[];
			key: Date;
		}
	}

	namespace Payments {
		type exchangeTypes = keyof typeof eExchangeTypes;
	}

	namespace AddressBook {
		type account = iAccountView3 & { app?: AddressBook.app[] };

		interface app {
			errors: tDataItems;
			id: number;
			groupID: number;
			recreateInterval: number;
			name: string;
			displayName: string;
			exchangeID: eExchangeTypes;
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

			coldStorageApproveBy: number;

			status: eStatus;

			secretKey: string;
			bbSecretKeyID: string;
			forceOriginalBlockchain: boolean;
			reserveWalletNetwork: string;
			provider: eNetworkProvider;
			providerData: string;
			providerSpritzData: tSpritzAccountData;
			coins: Array<iCryptoCoinView1>;
			approveDate: Date;
			approveID: number;
			mpcRecovery: mpcRecoveryInfo;

			gasReplenishAppGroupID: number;
			gasReplenishAppID: number;
		}

		interface mpcRecoveryInfo {
			available: boolean;
			admin1ID: number;
			admin1Name: string;
			admin2ID: number;
			admin2Name: string;
		}
		interface AccountMethods_CreateAccount {
			type: number;
			bankID: string;
			name: string;
			coins: iAccountCoinBase[];
			wyreUserID: number;
			exchangeID: EExchange;
			id: number;
			apiKey: string;
			secretKey: string;
			appID: string;
			proxyID: number;
			proxy: string;
			tag: string;
			lockedType: number;
			status: number;
			favorite: boolean;
			recreateInterval: number;
			autoReplenish: boolean;
			useIntermediate: boolean;
			threatMonitor: boolean;
			clearGas: number;
			forwardToGroupID: number;
			forceOriginalBlockchain: boolean;
			coldStorageID: string;
			mpcRecovery: mpcRecoveryInfo;
		}

		interface SaveRecipientResult {
			recipient: iAddress;
			errors: iDataItem[];
		}
	}

	namespace Transactions {
		type returnStatusType = 'pending' | 'complete' | 'cancelled' | 'error';
		type cTransactionTypeKeys = keyof typeof cTransactionType;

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

		type tProcessStateText =
			| 'Scheduled'
			| 'Cancelling'
			| 'Transfer Started'
			| 'Preparing Wallet'
			| 'Preparing Transfer'
			| 'Transferring to Wallet'
			| 'Preparing Reserve'
			| 'Internal Transfer'
			| 'Transferring Reserve'
			| 'Transferring to Exchange'
			| 'Internal Ledger sync'
			| 'Confirming Transfer'
			| 'Transferring to Exchange'
			| 'Exchanging'
			| 'Withdrawing from Exchange'
			| 'Withdrawing from Exchange'
			| 'Waiting to Withdraw to Bank'
			| 'Withdrawing to Bank'
			| 'Completing Transfer'
			| 'Completing Transfer'
			| 'Cancelled'
			| 'unknown'
			| 'Waiting Admin Confirmation'
			| 'Waiting for Gas Station'
			| 'Refilling Escrow Account';

		interface iTransactionView1 extends iTransactionViewBank {
			allowCancel: boolean;
			allowChangeSource: boolean;
			allowExpedite: boolean;
			allowSlippage: boolean;
			allowedFiatLoss: number;
			allowedRetries: number;
			allowedSlippage: number;
			id: number;
			typeName: string;
			scheduleID: number;
			profileID: number;
			fromAddress: string;
			fromAccountID: number;
			toAddress: string;
			fromCoinCode: string;
			toCoinCode: string;
			fromAmount: number;
			fromAmountFiat: number;
			fromAmountCoinPrice: number;
			toAmount: number;
			toAmountFiat: number;
			txID: string;
			txBlockchainURL: string;
			confirmStatus: eTransactionStatus;
			confirmDate: string;
			type: eTransactionType;
			createDate: string;
			customerID: number;
			notes: string;
			externalPrivateInvoiceID: number;
			externalPrivateInvoiceDetails: boolean;
			name: string;
			description: string;
			invoice: string;
			po: string;
			transactionSpeed: eTransferSpeed;
			allowedSlippage: number;
			estimateCoinAmount: number;
			allowSlippage: boolean;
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
			lastErrorSeverity: eTransactionErrorSeverity;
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

			Account: iAccountView1 & { coldStorageID?: string; _coldKeyAvailable?: boolean };
			approvals: iDataItem[];

			processState: number;
			processStateText: tProcessStateText;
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

		interface GetTransactionsInput {
			recentOnly?: boolean;
			scheduleOnly?: boolean;
			credits?: boolean;
			qboSyncStatus?: eApproveStatus;
			walletAddress?: string;
			coinCode?: string;
			multiCoin?: boolean;
			accountID?: number;
			type?: number;
			fromDate?: Date;
			toDate?: Date;
			profileID?: number;
			status?: number;
			invoice?: string;
			id?: number;
			customerID?: number;
		}

		interface GetTransactionsRecentResult {
			transactions: TransactionViewDash[];
			nextUpdate: number;
			lastOutgoingDate: Date;
			lastIncomingDate: Date;
			lastOutgoingAccountID: number;
			lastIncomingAccountID: number;
		}

		interface iGetTransactionsResult {
			transactions: Transactions.iTransactionView1[];
			pendingRefund: number;
			credits: number;
			debits: number;
			startBalance: number;
			endBalance: number;
		}

		interface TransactionViewBase {
			id: number;
			type: eTransactionType;
			createDate: Date;
			name: string;
			fromAccountID: number;
			fromAccountName: string;
			toAccountName: string;
			description: string;
			outgoing: boolean;
			confirmStatus: eTransactionStatus;
			confirmDate: Date;
			lastError: string;
			fromAmountFiat: number;
			toAmountFiat: number;
			fromCoinCode: string;
			toCoinCode: string;
			toAmount: number;
			fromAmount: number;
			lastErrorSeverity: number;
			processState: number;
			processStateText: string;
		}

		interface TransactionViewDash extends TransactionViewBase {
			displayName: string;
			displayAmountFiat: number;
			cancelling: boolean;
			completting: boolean;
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
			dt?: string;
			type?: string;
			desciption?: string;
			merchantName?: string;
			merchantLocation?: string;
			amount?: number;
			status?: string;
		}

		interface SaveTransactionInput {
			ID: number;
			Speed?: eTransferSpeed;
			Cancel?: boolean;
			ChangeNote?: boolean;
			Note?: string;
			ChangeInvoice?: boolean;
			ChangeInvoiceID?: string;
			ChangeSource?: boolean;
			NewSourceAccountID?: number;
			ChangeSlippage?: boolean;
			NewSlippage?: number;
			NewSlippageMinAmount?: number;
		}
	}

	namespace Settings {
		interface getSettingsDataResult {
			customer: iCustomerView3;
			user: iUserView1;
		}

		namespace User {
			interface userLookup {
				id: number;
				firstName: string;
				lastName: string;
				emailAddress: string;
			}
		}

		namespace Security {
			interface getApprovalRulesResult {
				accounts: iAccountView1[];
				profiles: iProfileView1[];
				rules: Settings.Security.approvalRule[];
				users: Settings.User.userLookup[];
			}
			interface approvalRule {
				ID: number;
				CreateDate: Date;
				CreateBy: number;
				TriggerBy: number;
				TriggerByName: string;
				ApproveBy1a: number;
				ApproveBy1aName: string;
				ApproveBy1aMobile: string;
				ApproveBy1aEmail: string;
				ApproveBy1b: number;
				ApproveBy1bName: string;
				ApproveBy1bMobile: string;
				ApproveBy1bEmail: string;
				ApproveBy1c: number;
				ApproveBy1cName: string;
				ApproveBy1cMobile: string;
				ApproveBy1cEmail: string;
				ApproveBy2a: number;
				ApproveBy2aName: string;
				ApproveBy2aMobile: string;
				ApproveBy2aEmail: string;
				ApproveBy2b: number;
				ApproveBy2bName: string;
				ApproveBy2bMobile: string;
				ApproveBy2bEmail: string;
				ApproveBy2c: number;
				ApproveBy2cName: string;
				ApproveBy2cMobile: string;
				ApproveBy2cEmail: string;
				ApproveBy3: number;
				ApproveBy3Name: string;
				ApproveBy3Mobile: string;
				ApproveBy3Email: string;
				ApproveBy4: number;
				ApproveBy4Name: string;
				ApproveBy4Mobile: string;
				ApproveBy4Email: string;
				ApproveBy5: number;
				ApproveBy5Name: string;
				ApproveBy5Mobile: string;
				ApproveBy5Email: string;
				FromAccountID: number;
				FromAccountName: string;
				ToType: eRuleType;
				ToID: number;
				ToName: string;
				AmountFiat: number;
				DayInterval: number;
				status: eStatus;
				RuleType: eApprovalRuleType;
			}
		}
	}

	namespace Backoffice {}

	namespace Login {}

	namespace User {
		type kycDocViews = Array<kycDocView>;
		interface applicantDoc {
			id: string;
			reviewAnswer: string;
			mime: string;
			content: string;
			type: string;
			country: string;
			rejectLabels: Array<string>;
		}
		interface kycApplicant {
			reviewStatus: string;
			reviewDate: string;
			reviewType: string;
			riskScore: string;
			riskLevel: string;
			riskCheckDate: string;
			riskitems: Array<iLookupItem>;
			documents: Array<applicantDoc>;
		}
		interface kycDocView {
			ID: number;
			typeID: eKYCDocType;
			Filename: string;
			imgData: string;
			Verified: boolean;
		}
		interface kycCustomer {
			id: number;
			name: string;
			activeStatus: number;
			tierID: number;
			balance: number;
			total: number;
			total30: number;
			riskScore: number;
		}
		interface kycView1 {
			kycMode: string;
			sumSubFlow: string;
			sumSubToken: string;
			sumSubURL: string;

			newssn: string;

			id: number;
			applicantID: string;
			applicant: kycApplicant;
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
			documents: User.kycDocViews;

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
			customerLookup: Array<User.kycCustomer>;
		}

		interface Notifications {
			kycNeeded: boolean;
			kycRejectReasons: string;
			showNotifications: boolean;
			approvals: any[];
			mpcSignatures: any[];
		}
	}

	namespace Helpdesk {}

	namespace Route {
		type MobileView = 'page' | 'modal';

		interface MobileUI {
			headerBackButton?: () => void;
		}

		interface Action {
			text?: string;
			icon?: string;
			kind?: 'primary' | 'default' | 'default wire' | 'white' | 'primary-light' | 'danger' | 'success' | 'warning' | 'info' | 'link';
			callback: () => void | Promise<void>;
		}

		interface Data {
			title?: string;
			titleDesktop?: boolean;
			titleComponent?: UI.Layout.TitleComponent;
			action?: (Action | null)[];
			actionMobile?: Action[];
			mobileUI?: MobileUI;
			mobileView?: MobileView;
			customData?: Record<string, any>;
			wide?: boolean;
			autoScale?: boolean;
			allowScroll?: boolean;
			allowScrollMobile?: boolean;
			allowHeader?: boolean;
			contentPadding?: number;
			contentPaddingMobile?: number;
			background?: boolean;
			customPull?: boolean;
			isDashboard?: boolean;
			slug?: string;
			tabs?: UI.tabs[];
			permissions?: any;
		}
	}

	namespace UI {
		namespace Layout {
			type Action = {
				text: string;
				kind?: 'primary' | 'default' | 'default wire' | 'white' | 'primary-light' | 'danger' | 'success' | 'warning' | 'info' | 'link';
				callback: () => void | Promise<void>;
			}[];
			type TitleComponent = {
				component: 'ToggleButton' | 'Toggle';
				values: { text: string; value?: string | number; value2?: string | number }[];
				callback: (value: string | number | undefined) => void | Promise<void>;
				selectedValue?: string | number | undefined;
			};
		}

		type menus = Record<string, string>;
		interface tabsGroup {
			name: string;
			visibility?: boolean;
			tabs: Array<iTabs>;
		}
		// conditional types typescript
		type tabs = ({ route?: undefined; routeName?: string } | { route: string; routeName: string }) & {
			group?: tabsGroup;
			visibility?: boolean;
			name?: string;
			title?: string;
			pageTitle?: string;
			url?: string;
			icon?: string;
			iconSize?: number;
			iconAlign?: string;
			disabled?: boolean;
			classNames?: string;
		};

		type keyboardEventH = KeyboardEvent & { currentTarget: EventTarget & HTMLElement };

		type mouseEventH = MouseEvent & { currentTarget: EventTarget & HTMLElement };

		type keyboardEventW = KeyboardEvent & { currentTarget: EventTarget & Window };

		type mouseEventW = MouseEvent & { currentTarget: EventTarget & Window };

		type ModalKind = '' | 'success' | 'form' | 'iframe' | 'warning' | 'error' | 'crystal' | 'crystal-clear' | 'full' | 'page' | 'message' | 'noaction' | 'empty' | undefined;

		interface ModalInterface<TData = any> {
			modalKind: ModalKind;
			modalOpen: boolean;
			modalData?: TData;
			modalProps?: any;
			modalTitle?: string;
			modalText?: string;
			modalHTML?: string;
			modalActionText?: string;
			modalOnClose?: () => void | Promise<void>; // Consider using a more specific type instead of any if possible
			modalOnSubmit?: () => void | Promise<void>; // Same as above
			modalCloseOnSubmit?: boolean;
			modalIframeConfig?: {
				url: string;
			};
			modalID?: number;
			modalComponent?: any;
			modalVersion?: string;
		}
	}

	namespace Fetch {
		export interface FetchOptions {
			cache?: boolean;
			cacheMaxAgeSeconds?: number;
			forceNewCache?: boolean;
			purgeEndpointCache?: boolean;
			singleInstance?: boolean;
			signal?: AbortSignal;
			silent?: boolean;
			errorHandler?: {
				customErrorHandler?: boolean;
				onErrorClose?: () => void | Promise<void>;
			};
			isRetry?: boolean;
			deepCacheMinutes?: number;
		}

		interface Cache {
			cache?: boolean;
			cacheMaxAgeSeconds?: number;
			forceNewCache?: boolean;
		}
	}

	namespace ServerAPI {
		namespace MPC {
			interface CreateWalletResponseDto {
				SessionUuid: string;
				ShareCount: number;
				Threshold: number;
			}

			interface MsgToSignDto {
				Uuid: string;
				Message: string;
			}

			interface TransactionSigningDetailsResponseDto {
				SessionUuid: string;
				SessionUuid: string;
				IsTxDetailsReady: boolean;
				MessageToSign: string | null;
				MessagesToSign: MsgToSignDto[] | null;
				TxDetails: string;
				TransactionId: number;
				ExpectedTransactionsCount: number;
				Descriptions: SignTxInfo[];
				TxKey: string;
				IsFinished: boolean;
				IsSuccess: boolean;
				LastError: string;
				CustomerID?: number;
			}

			interface SignTxInfo {
				Key: string;
				Description: string;
			}

			interface mpcRecoveryDetails {
				id: number;
				appID: number;
				data: string;
				admin1CompleteDate: string;
				admin2CompleteDate: string;
				admin1userID: number;
				admin1Name: string;
				admin1Key: string;
				admin2userID: number;
				admin2Name: string;
				admin2Key: string;
			}

			interface KeyValidationGetMessageRequestDto {
				Address: string;
				CustomerID: number;
			}
		}

		namespace Transactions {
			interface processTransactionSignatureResponse {
				action: eApprovalType;
				amountFiat: number;
				amountCoin: number;
				coinCode: string;
				confirmDate: string;
				createDate: string;
				customer: string;
				customerID: number;
				detail: string;
				id: number;
				parentID: number;
				transactionID: number;
				triggerBy: string;
				type: string;
				thirdParty: boolean;
				recovery: ServerAPI.MPC.mpcRecoveryDetails;
				userNote: string;
				accountName: string;
				accountID: number;
				coldWallet: boolean;
				coldStorageID: string;
				classification: string;
				destination: string;
				source: string;
				sourceBalanceFiat: number;

				// _coldStorage: string;
				_coldKeyAvailable: boolean;
				_accountID: number;
				_accountName: string;
				_accountDisplayName: string;
			}
		}

		namespace Accounts {
			interface getBankAccountInput {
				appID?: number;
				exchangeID?: eExchange;
				apiKey?: string;
				secretKey?: string;
				proxy?: string;
			}

			interface SaveAccount {
				account: null | iAccountView3;
				errors: tDataItems;
			}
		}
	}

	namespace Storage {
		interface LocalStorage {
			key: string;
			value: any;
		}
	}

	type tProfileTypeKeys = keyof typeof eProfileTypes;

	type tLookupItems = Array<iLookupItem>;

	type tNetworks = Array<iNetwork>;

	type tObject2 = { [key: string]: string | null | undefined } | null | undefined;

	type tProfiles = Array<iProfileViewFull>;

	type tGenericArray<T> = Array<T>;

	type tEventLogs = Array<iEventLog>;

	type tDataItems = Array<iDataItem>;

	type tUserViewBackoffices = Array<iUserViewBackoffice>;

	type tUserViewCustomerAccesses = Array<iUserViewCustomerAccess>;

	interface iCryptoCoinView1 {
		coinCode: string;
		bbCoinCode: string;
		coinCodeDisplay: string;
		decimals: number;
		network: string;
		isCredit: boolean;
		displayName: string;
		walletSupport: boolean;
		isNative: boolean;
		isColdStorage: boolean;
	}

	interface iLookupItem {
		ID: string | number;
		Value: string;
		Selected: boolean;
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

	interface iUsersLoginResult {
		status: eLoginStatus;
		errors: tDataItems;
		waitingURL: string;
		captcha: boolean;
		block: boolean;
		data: Object<any> | undefined;
		lookup: Dictionary<tLookupItems>;
		lauc: string;
		lld: string;
		lad: string;
		authentication: iUserAuthenticationResult;
	}

	interface iServerErrorObject {
		Message: string;
	}

	interface iUserAuthenticationInput {
		eventID: number;
		twoFA?: string;
		pin?: string;
		sms?: string;
		email?: string;
		q1?: string;
		q2?: string;
		q3?: string;
		pass?: string;
		agreement?: boolean;
	}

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

	interface User {
		name: string;
		age: number;
	}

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
			proxyList: iProxy[];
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
			accounts: AddressBook.account[];
			wallets: AddressBook.account[];
			apps: AddressBook.account[];
			cards: AddressBook.account[];
			banks: AddressBook.account[];
			plaids: iPlaid[];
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
		coldStorageApproveBy: number;
		coldStorageID: string;

		subAccounts: Array<iAccountView3>;

		autoReplenish: boolean;
	}

	interface iAccountEditMethods {
		open: boolean;
		data: iAccountEditMethodsData;
		app: AddressBook.app;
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

		investedEarnedFiat: number;
		investedFiat: number;
		investedUnpaidFiat: number;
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
		activeStatus: number;
		currentHashrate: number;
		hashratePresentation: string;
		avgHashrate: number;
		upTimeMinutes: number;
		upTime: string;
		history: Array<iAccountNFTAssetHistory> | null;
		historyCount: number;
		tasks: Array<iAccountNFTAssetTask>;
		tasksCount: number;
		ticketCount: number;
		lastShare: string;
		reconnects: number;
		rejectRate: number;

		uiIcon: string;
		uiStyle: string;
		uiTip: string;

		forceSaveTags: boolean;
		status: eStatus;

		coinCode: string;

		checked?: boolean;

		ui_active: boolean;
		owners: iNFTOwner[];
		_owners: iNFTOwner[];

		poolURLs: iDataItem[];
		_poolURLsContext: iContextItem[];
		_HashrateDividePower: number;
		_HashratePresentation: string;
		_index: number;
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

	type tNFTBalance = {
		coinCode: string;
		balance: number;
		balanceFiat: number;
		updateDate: Date;
	};

	interface iAccountNFT {
		assets: Array<iAccountNFTAsset>;
		name: string;
		nftType: eNftContractTypeResolution;
		owners: Array<iNFTOwner>;
		id: number;
		location: iAccountNFTLocationView1;
		attachments: Array<iAccountNFTAttachment>;

		poolURLs: iDataItem[];
		poolMinWithdrawAmount: number;
		pendingBalance: number;
		pendingBalanceFiat: number;
		pendingBalanceCheckDate: Date;
		coinCode: string;
		harvestList: Array<iNFTHarvestData>;

		HashratePresentation: string;
		HashrateDividePower: number;

		pendingBalances: Array<tNFTBalance>;

		expand?: boolean; //ADDED BY SERVICES
		assetsFetched?: boolean;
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
		autoReplenish: boolean;
		typeName: string;
		displayName: string;
		displayNameShort: string;
		displayNameDashboard: string;
		blockchainExternalURL: string;
		blockchainInternalURL: string;
		isTransferAllowed: boolean;
		isTransferToAllowed: boolean;
		isPaymentAllowed: boolean;
		isDepositAllowed: boolean;
		isCreditAccount: boolean;
		isBB: boolean;
		coldStorageID: string;
		recoveryAvailable: boolean;
		status: eStatus;

		coldStorageApproveBy: number; // passes uid
		transferRules: iAppTransferRule[];

		avgCoinAmount1day: number;
		avgCoinAmount1month: number;
		avgFiatAmount1day: number;
		avgFiatAmount1month: number;
		startAmountFiat1day: number;
		startAmountFiat1month: number;
		startAmountCoin1day: number;
		startAmountCoin1month: number;
		endAmountFiat1day: number;
		endAmountFiat1month: number;
		endAmountCoin1day: number;
		endAmountCoin1month: number;

		approveDate: Date;

		subAccounts: Array<iAccountView3>;
		isRemoveAllowed: boolean;
		isPassThrough: boolean;
		lastTransactionDate: Date;
		lockType: eAppLockType;

		gasReplenishAppID: number;
		gasReplenishPossible: boolean;
		investBalance: number;
		_coins: string[];
		_gasBalance?: iGetGasBalanceResult;
		_ui_index?: number;
		_lastPullBalance?: number; //timestamp
	}

	interface iGetGasBalanceResult {
		balances: Array<iGasBalance>;
	}

	interface iGasBalance {
		appID: number;
		network: string;
		coinCode: string;
		coinBalance: number;
		fiatBalance: number;
		status: string;
		success: boolean;
	}

	type tSpritzAccountData = {
		id: string;
		email: string;
		kycStatus: string;
		kycComplete: boolean;
		kycUrl: string;
	};

	type SpritzInput = {
		institutionId: string;
		accountNumber: string;

		holder: string;
		subType: number;
		routingNumber: string;
		ownedByUser: boolean;
	};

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
		destinationTransactionNote: string;
		destinationWalletOriginID: number;
	}

	interface SaveProfileResult {
		errors: any[];
		profile: iProfileViewFull | undefined;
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
		lastTransactionDt: string;
		status: eStatus;
		tag: string;

		accountingVendorNewName: string;
		accountingCategoryNewName: string;

		// profiles: Array<iProfileView1>;
		profilesFull: Array<iProfileViewFull>;

		_addresses?: string;
		_hidden?: boolean;
	}

	interface iCustomer extends iProfileViewFull {
		active: boolean;
		description: string;
		isClone: boolean;
		addressID: number;
	}

	interface toCustomer {
		address1: string;
		address2: string;
		city: string;
		company: string;
		country: string;
		email: string;
		id: number;
		linkedCustomerID: number;
		name: string;
		phone: string;
		state: string;
		zip: string;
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
		Value: string | null;
		Value2: string | null;
		Value3: string | null;
		Value4: string | null;
		Value5: string | null;
	}

	interface iBackofficeGetUserDetailsResult {
		kyc: User.kycView1;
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

	interface ReplenishFeeAccountInput {
		replenishAmount: number;
		fromAccountID: number;
		dedicatedGasWallet?: string;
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
		MultiSelect: boolean;
		Tags: iAccountNFTAssetTag[];
		Required: boolean;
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

	interface iNftInvoicesResult {
		invoices: iNftInvoice[];
	}

	interface iNftInvoice {
		id: number;
		clientID: number;
		managerID: number;
		locationID: number;
		nftID: number;
		typeID: number;
		memo: string;
		createDate: string;
		approveDate: string;
		startDate: string;
		endDate: string;
		items: iNftInvoiceGroup[];
		ruleID: number;
		payInvoiceID: number;
		settleDate: string;
		transactionID: number;
		status: eNftInvoiceStatus;
		approvedBy: string;
		_checked?: boolean;
	}

	interface iNftInvoiceGroup {
		name: string;
		totalQty: number;
		totalFiat: number;
		items: iNftInvoiceItem[];
	}

	interface iNftInvoiceItem {
		id: number;
		description: string;
		note: string;
		qty: number;
		amountFiat: number;
		startDate: string;
		endDate: string;
		kWused: number;
		hashrateUsed: number;
		kwSpec: number;
		hashrateSpec: number;
	}

	interface iWorker {
		minHashrate: number;
		hourHashrate: number;
		active: eActiveStatus;
		hashrateLabels: string[];
		hashrateValues: number[];
	}

	interface iGetNFTStatsResultMINMAX {
		scaleMin?: number;
		scaleMax?: number;
	}

	interface iMachineData {
		[key]: iGetNFTStatsResult;
	}

	interface iGetNFTStatsResult extends iGetNFTStatsResultMINMAX {
		LatestActiveMiners: number;
		LatestHashrate: number;
		LatestTimestamp: string;

		categories: string[];
		hashrateData: number[];
		activeMinerData: number[];
		hashratePresentation: string;
		workerHashratePresentation: string | null;

		poolURLs?: iDataItem[] | null;
		rejectRateData: number[];
		kWUsed: number[];
		workers: iWorker[];
		assetsCount: number;

		type?: number;
		_typeKey?: number;
		_poolURLsContext?: iContextItem[];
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
				nftId: number;
				activeStatus: number[];
				taskState: number;
				sortColumn: number;
				sortDecending: boolean;
				itemPerPage: number;
				pageNumber: undefined;
				lockState: number[]; // NotLocked = 1  LockedByMe = 2  LockedByAny = 3  LockedByNotMe = 4
				mode: 0 | 1; // Manager = 0 / Owner = 1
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

	interface iInvoiceFiltersResult {
		filters: iAccountNFTAssetTagCategory[];
	}

	interface NftInvoiceFiltersInput {
		refresh?: boolean;
	}

	interface NftInvoicesInput {
		typeID: eNFTInvoiceCostType;
		locationID?: number;
		clientID?: number;
		nftID?: number;
		fromDt?: string;
		toDt?: string;
		approved?: eChoice;
		processed?: eChoice;
	}

	interface SaveNftInvoiceRuleInput {
		rules: iNftInvoiceRule[];
	}

	interface iNftInvoiceRule {
		id: number;
		typeID: number;
		locationID: number;
		sourceAccountID: number;
		destinationAccountID: number;
		status: eStatus;
	}

	interface PoolPayoutInput {
		nftID?: number;
		coinCode?: string;
		fromDt?: string;
		toDt?: string;
		responseType?: eResponseType;
		watcherInfo?: watcherInfo;
	}

	interface iPoolPackagesResult {
		dashboard: {
			revenue: iPoolPackagesDashboardRevenue[];
			coins: iPoolPackagesDashboardCoins[];
			algos: iPoolPackagesDashboardAlgos[];
			facilities: iPoolPackagesDashboardFacilities[];
			miners: iPoolPackagesDashboardMiners[];
			avgHashrate: number;
			currentHashrate: number;
			unit: PoolAllPackagesUnit;
		};
		packages: iPoolPackage[];
		watcher: boolean;
	}

	interface PoolPackagesInput {
		fromDt?: string;
		toDt?: string;
		watcherInfo?: watcherInfo;
		clientID?: number;
	}

	interface watcherInfo {
		viewKey: string;
		poolID: string;
		userID: string;
	}

	interface GetNFTStatsByGroupInput {
		type?: eGetNFTStatsType;
		assetIDs?: number[];
		nftID?: number;
		watcherInfo?: watcherInfo;
	}

	type PoolAllPackagesUnit = 'M' | 'K' | 'G' | 'T' | 'P' | '';

	interface iPoolPackagesDashboardRevenue {
		name: string;
		label: string;
		avghashrate: number;
		kwUsed: number;
		fiatPerU: number;
		coinPerU: number;
		costPerU: number;
		netPerU: number;
		production?: number;
		totalFiatGross: number;
		totalFiatCost: number;
		totalFiatNET: number;
		unit: PoolAllPackagesUnit;
		hashrateUnit?: PoolAllPackagesUnit;
		ma7fiat: number;
	}
	interface iPoolPackagesDashboardCoins {
		name: string;
		label: string;
		avghashrate: number;
		kwUsed: number;
		fiatPerU: number;
		coinPerU: number;
		costPerU: number;
		netPerU: number;
		production?: number;
		totalFiatGross: number;
		totalFiatCost: number;
		totalFiatNET: number;
		unit: PoolAllPackagesUnit;
		hashrateUnit?: PoolAllPackagesUnit;
		difficulty: number;
		dm?: string | null;
		expectCoinPerU: number;
	}
	interface iPoolPackagesDashboardAlgos {
		name: string;
		label: string;
		avghashrate: number;
		kwUsed: number;
		fiatPerU: number;
		coinPerU: number;
		costPerU: number;
		netPerU: number;
		production?: number;
		totalFiatGross: number;
		totalFiatCost: number;
		totalFiatNET: number;
		unit: PoolAllPackagesUnit;
		difficulties?: iDataItem[] | null;
		hashrateUnit: PoolAllPackagesUnit;
	}
	interface iPoolPackagesDashboardFacilities {
		name: string;
		label: string;
		avghashrate: number;
		kwUsed: number;
		fiatPerU: number;
		coinPerU: number;
		costPerU: number;
		netPerU: number;
		production?: number;
		totalFiatGross: number;
		totalFiatCost: number;
		totalFiatNET: number;
		unit: PoolAllPackagesUnit;
		hashrateUnit?: PoolAllPackagesUnit;
		upTime: number;
		activeMiners: number;
		totalMiners: number;
		downMiners: number;
	}
	interface iPoolPackagesDashboardMiners {
		name: string;
		label: string;
		avghashrate: number;
		kwUsed: number;
		fiatPerU: number;
		coinPerU: number;
		costPerU: number;
		netPerU: number;
		production?: number;
		totalFiatGross: number;
		totalFiatCost: number;
		totalFiatNET: number;
		unit: PoolAllPackagesUnit;
		hashrateUnit?: PoolAllPackagesUnit;
		workingMiners: number;
	}

	interface iPoolPayoutResult {
		payouts: iPoolPayout[];
		candles: iPoolPayoutCandle[];
		unit: PoolAllPackagesUnit;
	}

	interface iPoolPayoutCandle {
		avghashrate: number;
		coinCode: string;
		coinPerU: number;
		fiatPerU: number;
		costPerU: number;
		kwUsed: number;
		label: string;
		netPerU: number;
		totalFiatGross: number;
		totalFiatCost: number;
		totalFiatNET: number;
	}

	interface iPoolPayout {
		id: number;
		poolTypeID: number;
		createDate: string;
		transactionDate: string;
		coinCode: string;
		coinAmount: number;
		fromWallet: string;
		toWallet: string;
		txID: string;
		confirmations: number;
		txURL: string;
		fromWalletURL: string;
		toWalletURL: string;
		fiatAmount: number;
	}

	interface getPoolPayoutOrigin {
		minerPayouts: Array<{
			coin: string;
			address: string;
			amount: number;
			amountFiat: number;
			txId: string;
			created: string;
			minerType: number;
		}>;
		earningInfos: Array<{
			coin: string;
			amount: number;
			amountFiat: number;
			minerType: number;
			blockHash: string;
			blockUrl: string;
			totalShares: number;
			minerShares: string;
		}>;
		payoutInfo: {
			created: string;
			coin: string;
			txId: string;
			txUrl: string;
			amount: number;
			amountFiat: number;
		};
	}

	interface iPoolPackage {
		id: number;
		name: string;
		location: string;
		countAll: number;
		countActive: number;
		countPartial: number;
		clientID: number;
		clientNamte: string;
		currentPool: eNftContractType;
		algorithm: string;
		currentHashrate: number;
		hourHashrate: number;
		dailyHashrate: number;
		hashrateDividePower: number;
		hashratePresentation: string;
		coinCodes: {
			balance: number;
			balanceFiat: number;
			coinCode: string;
			network: string;
			earning30coin: number;
			earning30fiat: number;
			earningLifecoin: number;
			earningLifefiat: number;
		}[];
		locationID: number;
		location: string;
		locationCostExtra: iDataItem[];
		locationCostHost: number;
		locationCountry: string;
		locationState: string;
		locationCost: number;
		locationCostAdmin: number;
		locationCostRemote: number;
		locationCostOnsite: number;
		managerID: number;
		managerName: string;
		wallets: PoolWallet[];
		pools: Pools[];
	}

	interface Pools {
		url: string;
		type: number;
		coinCode: string;
		minimalPaymentAmount: string;
		accessKey?: string | null;
		accountName?: string | null;
		apiKey?: string | null;
		hashratePresentation?: string;
		hashrateDividePower?: number;
		poolURL?: string;
		userID?: number | null;
	}

	interface PoolWallet {
		accountID: number;
		address: string;
		coinCode: string;
		groupID: number;
		url: string;
		totalAmount3m: number;
		totalTransactions3m: number;
		network: string;
		createDate: string;
		lastTransaction: string;
		lastAmount: number;
	}

	interface PoolEarningsInput {
		nftID: number;
		coinCode: string;
		fromDt?: string;
		toDt?: string;
		watcherInfo?: watcherInfo;
	}
	interface PoolEarningsResult {
		earnings: PoolEarnings[];
	}

	interface PoolEarnings {
		id: number;
		poolTypeID: eNftContractType;
		createDate: string;
		coinCode: string;
		coinAmount: number;
		fiatAmount: number;
		blockTxID: string;
		blockTxURL: string;
		coinPrice: number;
	}

	interface iBlockchainStatsInput {
		coinCodes: string[];
	}

	interface iBlockchainStatsResult {
		candles: {
			dt?: string;
			difficulty: number;
			label: string;
			profit: number;
			rate: number;
			pm: string;
			dm: string;
			coinCode: string;
		}[];
	}

	interface iSaveNFTAssetResult {
		assets: iAccountNFTAsset[];
		errors: iDataItem[];
	}

	interface iSaveNFTAssetBulkResult {
		errors: iDataItem[];
		matchFound: string[] | null;
		matchNotFound: string[] | null;
		skipped: number;
		totalEntries: number;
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
		transactions: Transactions.TransactionViewDash[];
		recent: Transactions.TransactionViewDash[];
		pending: Transactions.TransactionViewDash[];
		firstItem: Transactions.TransactionViewDash;
		transactionsExist: boolean;
		processed: boolean;
		timestamp: number;
		nextUpdate: number;
		lastOutgoingDate: Date;
		lastIncomingDate: Date;
		lastOutgoingAccountID: number;
		lastIncomingAccountID: number;
		erroredTXs: Transactions.TransactionViewDash[];
	}

	interface iAccountsMethods2Objects {
		accounts: iAccountView3[];
		accountsTotal: number;
		accountsTotalIncludingHidden: number;
		accountsVersion: number;
		availableAccTypes: string[];
		availableAssets: iAccountCoinView[];
		details: boolean;
		detailsData: iAccountView3;
		transactions: iDashboardTransactions;
		machinesPendingBalances: Record<string, { pendingBalance: number; pendingBalanceFiat: number }>;
		detailsTransactions: iDashboardTransactions | undefined;
		forwardToWallets: iAccountView3[];
	}

	interface iDashboardFilters {
		filterredAssets: string[];
		filteringAssets: boolean;
	}

	// interface iAccountsMethods2UI extends iDashboardFilters {
	// 	dashSettings: boolean;
	// 	largeList: boolean;
	// 	rememberFilter: boolean;
	// 	balanceFilter: {
	// 		isActive: boolean;
	// 		filterMod: string;
	// 		filterAmount: number | undefined;
	// 	};
	// 	securityFilter: {
	// 		items: { text: string; value: number }[];
	// 		selectedValue: number;
	// 	};
	// 	searchString: string;
	// 	receiptChoiceModal: boolean;
	// }

	// interface iAccountsMethods2 {
	// 	ui: iAccountsMethods2UI;
	// 	objects: iAccountsMethods2Objects;
	// 	modals: {
	// 		NFTModal: {
	// 			modalOpen: boolean;
	// 			nftIndex: number;
	// 		};
	// 		modifyNFTPayments: {
	// 			open: boolean;
	// 			selectedID: number;
	// 			forwardToID: number;
	// 			owners: iNFTOwner[];
	// 			message: string;
	// 		};
	// 		HelpDeskModal: {
	// 			open: boolean;
	// 			action: string | undefined;
	// 			Id: number | undefined;
	// 		};
	// 		receiptModal: {
	// 			open: boolean;
	// 			type: string;
	// 			data: {
	// 				externalPrivateInvoiceID?: string | undefined;
	// 				externalPrivateInvoiceDetails?: boolean | undefined;
	// 			};
	// 			id: number | undefined;
	// 		};
	// 		editAccountModal: {
	// 			open: boolean;
	// 			type: string;
	// 			editType: string;
	// 			data: undefined;
	// 		};
	// 	};
	// }

	interface iDashboardBalanceFilter extends iDashboardFilters {
		balanceFilter: boolean;
		balanceFilterMod: string;
		balanceFilterAmount: number | undefined;
	}

	interface iDashboardCollectBalances extends iAccountBalanceCoin {
		percentOfTotalRounded?: number;
		percentOfTotal?: number;
	}

	interface iCreateTransactionResult {
		authentication: iUserAuthenticationResult;
		errors: iDataItem[];
		transactionID: number;
		profile: iProfileViewFull;
		sourcewallet: string;
		blockchain: string;
		neededApprovals: ServerAPI.Transactions.processTransactionSignatureResponse[];
	}

	interface iCreateTransactionPayload {
		allowedSlippage: number | undefined;
		authentication_atempt: number;
		authentication: any;
		fromAccountID: number;
		toAccountID: number;
		toProfileID: number;
		toInvestOffer: Investments.InvestOfferView | undefined;
		toInvestPos: Investments.InvestPositionView1 | undefined;
		fromInvestPos: Investments.InvestPositionView1 | undefined;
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
		estimateID: string;
		direction: number;
		gurantee: boolean;
		fromAmount: number | undefined | null;
		toAmount: number | undefined | null;
		prefill: number | undefined;
		speed: number;
		fees: number;
		feeType: number | undefined;
		receipt: iInvoiceV2Item[];
		receiptID: number | null;
		invoicePublicURL: string;
		wireNote: string;
		frequency: number | undefined;
		executeDate: Date | undefined;
		exchangeProviderType: number;
		exchangeProviderAppID: number;

		allowedFiatLoss: number;
		allowedRetries: number;

		largeAmountDirective: eLargeAmountDirective;
		startRecovery: boolean;

		rule?: invoiceRule;

		_convertedSlippageToAmount: number;
		_fromAccount: iAccountView3;
		_toAccount: iAccountView3;
	}

	interface invoiceRule {
		ruleID: number;
		fromAmountFiat: number;
		nftInvoiceIDs: number[];
	}

	interface iSaveAppResult {
		// GlobalStaffing/Controller/Objects/Dto/SaveAppResult.vb
		errors: iDataItem[];
		app: AddressBook.app;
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
				transactions: Transactions.iTransactionView1[];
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

	type iContextItem = {
		// empty {} will be replace with HR as a context items separator
		text?: string;
		class?: string;
		value?: string | number;
		icon?: string;
		disabled?: boolean;
		pin?: boolean;
		items?: iContextItem[];
		onClick?: (e?) => void;
	} | null;

	interface iDataGridDynamicHeader {
		text?: string;
		class?: string;
		id?: string | number;
		col?: number;
		dataType?: 'datetime' | 'date' | 'timeAgo' | 'timeSince' | 'currency' | 'percentage' | 'currencyShort' | 'boolean' | 'boolean-graphic' | 'icon' | 'text' | 'number' | 'numberFormatted' | 'link';
		format?: string | '~x~ ~key~' | '~icon~';
		linkBindKey?: string;
		suffix?: string;
		prefix?: string;
		sortable?: boolean;
		sortDefault?: boolean;
		component?: string | SvelteComponent;
		visible?: boolean;
		pin?: boolean;
		width?: number | string;
		minWidth?: number | string;
		maxWidth?: number | string;
		mobileWidth?: number | string;
		_autoWidth?: number;
		_sort?: number;
		customCellID?: string;
		cellClass?: string;
		align?: 'start' | 'end' | 'center';
		mobile?: {
			class?: string;
			align?: 'start' | 'end' | 'center';
		};
		clipboard?: boolean;
		maxCharacters?: number;
		truncate?: 'end' | 'center';
		tooltip?: string;
		// alternativeBinds?: iDataGridDynamicHeader[];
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
		startDate?: string;
		endDate?: string;
		indexValue: number; // Me.kWused = Common.ConvertDecimal(R("indexValue"))
		indexValue2: number; // Me.hashrateUsed = Common.ConvertDecimal(R("indexValue2"))
		indexValue3: number; // Me.kwSpec = Common.ConvertDecimal(R("indexValue3"))
		indexValue4: number; // Me.hashrateSpec = Common.ConvertDecimal(R("indexValue4"))

		_total?: number;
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
		recipient: any;
		toCustomer: toCustomer;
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
		recipient: iAddress[];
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

	interface transactionsSaveInvoiceV2Input {
		invoice?: Partial<iInvoiceV2>;
		forcePayment?: Partial<iInvoicePaymentMapping>;
		nftInvoiceIDs?: number[];
	}

	interface transactionsSaveInvoiceV2Result {
		errors: iDataItem[];
		invoice: iInvoiceV2;
		paymentTransactionID: number;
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
			missingData: boolean;
			invoiceID: number;
			isNewInvoice: boolean;
			warnEditAwaitPayment: boolean;
			invoicePaid: boolean;
		};
		objects: {
			loadedInvoice: iGetInvoicesResult | undefined;
			loadedInvoiceTimeStamp: number;
			outgoingInvoices: iInvoiceV2[];
			incomingInvoices: iInvoiceV2[];
			paymentMethods: iInvoiceV2 | undefined;
			paymentMethod: {
				coinCode: string | undefined;
				network: string | undefined;
			};
			depositInfo: iInvoiceCurrency;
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
			selectedClient: number;
			recipient: iAddress;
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

	interface CustomView {
		id: number;
		name: string;
		viewType: eViewType;
		data: CustomViewDetail[];
		createDate: string;
		customerID: number;
	}

	interface GetCustomViewsInput {
		type: eViewType;
		customerID: number;
	}

	interface CustomViewDetail {
		type: eDetailType;
		target: string;
		value1: string;
		value2?: string;
		sort?: number;
		visible?: boolean;
	}

	interface GetCustomViewsResult {
		views: CustomView[];
	}

	namespace Investments {
		interface GetSwapLiquiditiyOffersResult {
			offers: SwapLiquiditiyOffer[];
			offersVersionKey: number;
			filters: Reports.ReportCriteria[];
		}

		interface SwapLiquiditiyOffer {
			id: number;
			provider: eOfferProviderType;
			name: string;
			coin1: string;
			coin2: string;
			protocol: string;
			feeTier: number;
			network: string;
			tvl: number;
			apy: number;
			rewardAPY: number;
			vol1: number;
			vol30: number;
			createDate: string;
			risk: eOfferRisk;
			poolKey: string;
		}

		interface getInvestOffers {
			typeID: eOfferType;
			providerID: eOfferProviderType;
			riskID: eOfferRisk;
			coinCodes: string[];
			networks: string[];
			tvlId: number;
		}

		interface GetInvestPositionsResult {
			positions: InvestPositionView1[];
			todayBalanceFiat: number;
			yesterdayBalanceFiat: number;
			monthBalanceFiat: number;
			todayEarnFiat: number;
			yesterdayEarnFiat: number;
			monthEarnFiat: number;
			prevMonthEarnFiat: number;
		}
		interface InvestPositionView1 {
			_1d: number;
			_30d: number;

			id: number;
			appID: number;
			apy: number;
			avgAPY: number;
			avgDPY: number;
			coin1: string;
			coin2: string;
			createDate: string;
			entries: InvestPositionEntryView[];
			feeTier: number;
			monthBalanceFiat: number;
			monthDepositFiat: number;
			monthWithdrawFiat: number;
			monthEarnFiat: number;

			name: string;
			offerID: number;
			protocol: string;
			providerAccountID: string;
			rewardAPY: number;
			todayBalanceFiat: number;
			todayDepositFiat: number;
			todayEarnFiat: number;
			todayWithdrawFiat: number;
			type: number;
			url: string;
		}

		interface InvestPositionEntryView {
			balance: number;
			coinCode: string;
			earned: number;
			updateDate: string;
			earnedFiat: number;
			balanceFiat: number;
		}

		interface GetInvestTimelineResult {
			type: eInvestChartType;
			positions: position[];
		}

		interface position {
			id: number;
			name: string;
			candles: candle[];
		}

		interface candle {
			label: string;
			principalFiat: number;
			earnFiat: number;
			totalFiat: number;
			dt: string;
		}

		interface InvestOfferView {
			id: number;
			provider: eOfferProviderType;
			name: string;
			coin1: string;
			coin2: string;
			protocol: string;
			feeTier: number;
			network: string;
			tvl: number;
			apy: number;
			rewardAPY: number;
			vol1: number;
			vol30: number;
			createDate: string;
			risk: eOfferRisk;
			poolKey: string;
		}
	}

	namespace Reports {
		interface Report {
			id: number;
			name: string;
			creterias: ReportCriteria[];
			actions: ReportAction[];
		}

		interface ReportCriteria {
			id: number;
			name: string;
			value: string | string[];
			group: string;
			dataType: eCriteriaDataType;
			dataValues: iLookupItem[];
			required: boolean;
			enum: eCriteriaDataType;
		}

		enum eCriteriaDataType {
			None = 0,
			Text = 1,
			Number = 2,
			Date = 3,
			SingleSelect = 4,
			MultiSelect = 5,
			Checkbox = 6
		}

		interface ReportAction {
			id: number;
			name: string;
		}
	}
}
