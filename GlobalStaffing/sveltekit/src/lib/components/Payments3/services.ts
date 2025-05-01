import { eDestinationTypes, eProfileSegments, eStatus, eNetworkProvider, eAccountType, eBankAccountType, eLargeAmountDirective, eExchangeProviderType } from '$lib/services/misc/types';
import { writable, get } from 'svelte/store';
import fetch, { refreshToken, purgeCacheByEndpoint } from '$lib/services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore, accountsIncludingSub, publicTokens, accountLocale, storeUpdate, route } from '$lib/services/utilities/stores';
import { isSafe, removeItemFromArray, windowOpen } from '$lib/services/utilities/general';
import { FormatString, round, number, numberPrepForUI } from '$lib/services/utilities/format';
import { Validate } from '$lib/services/utilities/validate';
import { Accounts, getApps } from '$lib/components/Accounts/services';
import { ModalCreate } from '$lib/components/modals/modalHandler';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { getAccounts, Transactions } from '$lib/components//Dashboard/services';
import { getSessionSettings } from '$lib/main-shared';
import { permissions } from '$lib/services/utilities/permissions';
import { InvoicesInterface, Invoices } from '$lib/components/Invoices/services';
import { deleteApp } from '$lib/components/Accounts/services';
import { Approvals } from '$lib/components/Header/services';
import { getAllParams, getParam } from '$lib/services/utilities/urls';
import { goto } from '$app/navigation';
import { bbaLoaderComponent } from '../loaders/BBALoader.svelte';
import { redirect } from '@sveltejs/kit';
import { page } from '$app/stores';
import { createWyreUser, profileSave, profileArchive, profileRemove, profileGet, recipientsGet, recipientGet, recipientRemove, profilesGet } from '$lib/components/AddressBook/services';
import { SpritzApp } from '$components/Payments/services';

const modal = new ModalCreate();
const recurringModals = new RecurringModals();
const invoicesClass = new Invoices();

export enum eWizardType {
	Transfer = 0,
	Pay = 1,
	Invoices = 2
}
export enum eDestinationsWizard {
	None = 0,
	New = 1,
	Edit = 2,
	View = 3
}

export enum eSpritzUI {
	None = 0,
	CreateApp = 1,
	SelectApp = 2,
	SelectProfile = 3,
	SelectSpritzPayType = 4,
	SpritzEnterAccount = 5,
	EditProfile = 6,
	EnterBankingInformation = 7,
	LinkAccountEnterCode = 8
}

class UI_Data {
	availableNetworks: tNetworks = [] as tNetworks;
	_availableNetworksLoading = false;

	allowedRetries = [
		{ text: 'No Retries', value: 1 },
		{ text: 1, value: 2 },
		{ text: 2, value: 3 },
		{ text: 3, value: 4 },
		{ text: 4, value: 5 },
		{ text: 5, value: 6 },
		{ text: 'Many', value: 600 }
	];

	exchange = {
		exchangeTypes: [] as Array<iLookupItem>,
		exchangeProviders: [] as Array<iLookupItem>,
		directRoute: false
	} as tAvailableExchangeProvidersResult;

	destinationWalletOrigins = [] as Array<iLookupItem>;

	transactionDirectiveConfirmationData = {
		label: 'Proceed With',
		choices: [
			{ text: 'Split transaction into multiple smaller transactions', value: eLargeAmountDirective.Split }, // Assuming eLargeAmountDirective.Split is 'Split'
			{ text: 'Force push transaction as a single transaction', value: eLargeAmountDirective.Bulk } // Assuming eLargeAmountDirective.Bulk is 'Bulk'
		]
	};
}

export class UI {
	wizardType: eWizardType = eWizardType.Transfer;
	wizardTypeLoading: boolean = false;
	// wizardStep: eWizardStep = eWizardStep.Source;
	wizardStepsBar = {
		initial: [
			{ text: 'Transfer', value: eWizardType.Transfer, icon: 'exchange', title: 'Transfer' },
			{ text: 'Pay', value: eWizardType.Pay, icon: 'bolt', title: 'Pay Someone' },
			{ text: 'Invoices', value: eWizardType.Invoices, icon: 'bank', title: 'Invoices' }
		],
		transfer: [
			{ text: 'Sending Amount', value: 1 },
			{ text: 'Receiving Amount', value: 2 }
		]
	};

	settings = {
		isSpritz: false,
		allowEstimate: false,
		allowCreateTransaction: false,
		enableModifyDirection: true,
		amountFormat: '',
		availableAssets: [] as Array<{ text: string; value: string; value2: string }>,
		balanceConvertedToWorkingCoin: '',
		allowedRetries: 1,
		accountsNeedsReloading: false,
		transactionSuccess: false,

		paymentWizard: {
			ignoreRecipient: false,
			offerExistingProfile: undefined as iProfileViewFull | undefined,
			dynamicAddress: false,
			newRecipient: false,
			warnAutomaticNetworkSelect: false
		},

		recipient: {
			modalOpen: false,
			editMode: false,
			details: false,
			banking: false,
			accounting: false
		},

		destinations: {
			modalOpen: false,
			mode: eDestinationsWizard.None,
			type: eDestinationTypes.Wallet
		},

		apps: [] as AddressBook.app[],
		selectedApp: {} as AddressBook.app
	};

	authOpen = false;
}
class SpritzAppObject {
	ui = {
		step: 0 as eSpritzUI,
		stepModal: false,
		newBillAccount: true,
		kyc: {
			showNotification: false,
			kycURL: '',
			appID: 0
		}
	};
	id: number = 0;
	userData: tSpritzAccountData = {} as tSpritzAccountData;
	spritzApps: AddressBook.app[] = [] as AddressBook.app[];
	spritzConstructor = {
		accountEmail: '',
		billTypes: [] as Array<iDataItem>,
		billTypeID: -1,
		billTypeName: '',
		searchPhrase: '',
		searchedPhrase: '',
		billAccounts: [] as Array<iDataItem>,
		billAccountID: -1,
		institutions: [] as Array<iDataItem>,
		institutiontID: '',
		institutionSelected: {} as iDataItem,
		toAddress: '',
		destinationName: '',
		bankInformation: {
			accountNumber: '',
			routingNumber: '',
			subType: eBankAccountType.Checking as eBankAccountType,
			holder: '',
			ownedByUser: false
		},
		linkExisting: false,
		linkExistingCode: ''
	};
}
class Modals extends UI_Data {
	transactionDirectiveConfirmation = {
		modalOpen: false,
		modalKind: 'warning',
		modalTitle: 'Large Amount Directive',
		modalText: '',
		modalData: this.transactionDirectiveConfirmationData
	} as UI.ModalInterface<typeof this.transactionDirectiveConfirmationData>;
	defiDustingDirective = {
		modalOpen: false,
		modalKind: 'warning',
		modalTitle: 'Dusting Not Allowed on DeFi',
		modalText: 'The amount will be adjusted to be as close to zero as possible for sending.',
		modalData: {} as { newFromAmountCoin: number; newFromAmountFiat: number }
	} as UI.ModalInterface<{ newFromAmountCoin: number; newFromAmountFiat: number }>;
}
class InvoicesClass {
	invoices: iGetInvoicesResult | undefined = undefined;
	incomingInvoices: iInvoiceV2[] = [] as iInvoiceV2[];
	selectedInvoice: iInvoiceV2 | undefined = undefined;
	// payInvoicePaymentMethods: iInvoiceCoin[] = [] as iInvoiceCoin[];
	// invoiceAcceptableSourceWallets: iAccountView3[] = [] as iAccountView3[];

	loadInvoices = async (config: { state?: Payments; purgeCache?: boolean } = {}) => {
		let { state = get(PaymentsInterface), purgeCache = false } = config;
		const invoices = await invoicesClass.loadInvoices({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: purgeCache });
		if (invoices) {
			state.invoices.invoices = invoices;
			// state.invoices.incomingInvoices = invoices.invoices.filter((i: any) => !i.isOwner && (i.invoiceStatus === 2 || i.invoiceStatus === 4)) ?? [];
			state.invoices.incomingInvoices = invoices.invoices.filter((i: any) => !i.isOwner && i.invoiceStatus === 2).sort((a, b) => b.id - a.id) ?? [];
		}
		if (!config.state) {
			await storeUpdate(PaymentsInterface, state, { replace: true });
		}
		return state;
	};

	loadInvoice = async (config: { state?: Payments } = {}) => {
		let { state = get(PaymentsInterface) } = config;

		const _microUI = get(PaymentsUIMicro);
		_microUI.invoicePreparingLoading = true;
		await storeUpdate(PaymentsUIMicro, _microUI, { replace: true });

		const _Payments = new Payments();
		const invoice = state.invoices.incomingInvoices.find((i: any) => i.publicURL === state.transaction.invoicePublicURL);
		if (invoice) {
			state = await this.INVOICE_profileHandle({ state: state, invoice: invoice });
		}
		const r = await _Payments.estimateAmount({ state: state });
		state = r.state;
		const estimate = state.estimate;
		if (!config.state) {
			await storeUpdate(PaymentsInterface, state, { replace: true });
		}

		_microUI.invoicePreparingLoading = false;
		await storeUpdate(PaymentsUIMicro, _microUI, { replace: true });

		return { state, estimate };
	};

	INVOICE_profileHandle = async (config: { state?: Payments; invoice: iInvoiceV2 }) => {
		let { state = get(PaymentsInterface), invoice = undefined } = config;
		const _Payments = new Payments();
		const recipients = await recipientsGet({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: true, purgeEndpointCache: true });
		state.recipients = recipients.recipients;
		let findRecipient = recipients.recipients.find((i) => i.company === invoice?.toCustomer.company) ?? undefined;
		let matchedProfile: iProfileViewFull | undefined = undefined;

		if (!findRecipient) {
			const r = await _Payments.recipientSave({ state: state, invoice: invoice });
			state = r.state;
			findRecipient = state.recipients.find((i) => i.name === invoice?.toCustomer.company) ?? undefined;
		}
		if (!findRecipient || !invoice) {
			return state;
		}
		state.recipient = findRecipient;

		matchedProfile = findRecipient?.profilesFull?.find((i) => i.toAddress === invoice?.toWalletAddress) || undefined;
		if (matchedProfile) {
			state.transaction.toProfileID = matchedProfile.id;
			state.transaction._profile = matchedProfile;
		} else {
			const _NewProfile = get(NewProfile);
			_NewProfile.toAddress = invoice.toWalletAddress;
			_NewProfile.name = invoice.toCustomer.company ? invoice?.toCustomer.company : invoice?.toCustomer.name;
			_NewProfile.type = eDestinationTypes.Wallet;
			_NewProfile.toCoinCode = invoice?.toCoinCode;
			_NewProfile.preferredNetwork = invoice?.toNetwork;
			_NewProfile.addressID = findRecipient.id;
			_NewProfile.status = eStatus.NewAdded;
			console.log(_NewProfile);

			const pmRecipient: tPaymentMethodsRecipient = {
				id: state.recipient.id,
				name: state.recipient.name,
				data: state.recipientDetails ?? ({} as iGetRecipientsResult & { receipt?: any[] })
			};

			const newProfile = await profileSave({
				recipient: pmRecipient,
				profile: _NewProfile,
				editProfile: false
				// withdrawAppID: state.objects.withdrawAppID
			});
			if (newProfile?.profile?.id) {
				state.transaction.toProfileID = newProfile.profile.id;
				state.transaction._profile = newProfile.profile;
			} else {
				return state;
			}
		}

		let _Invoices = new Invoices();
		// let loadInvoice = await _Invoices.loadInvoiceByPublicID(state.transaction.invoicePublicURL ?? '');
		// if (!loadInvoice) return state;

		let payInvoicePayment = await _Invoices.payInvoicePaymentByInvoice(state.invoices.selectedInvoice, false);

		// state.invoices.payInvoicePaymentMethods = payInvoicePayment ?? [];
		// state.invoices.invoiceAcceptableSourceWallets = structuredClone(state.accounts.fromList);
		// const acceptableCoins: string[] = [];
		// if (payInvoicePayment) {
		// 	state.invoices.invoiceAcceptableSourceWallets.reduce((acc, curr) => {
		// 		if (payInvoicePayment.some((i) => i.coinCode === curr.coins[0]?.coinCode && i.currencies.some((j) => j.network === curr.coins[0]?.network))) {
		// 			acc.push(curr);
		// 		}
		// 		return acc;
		// 	}, [] as iAccountView3[]);
		// }

		// let matchedPaymentMethodCoin = payInvoicePayment?.find((i) => i.coinCode === state.transaction.fromCoin.coinCode) ?? undefined;
		// let matchedPaymentMethod: iInvoiceCurrency | undefined = undefined;
		// if (matchedPaymentMethodCoin) {
		// 	matchedPaymentMethod = matchedPaymentMethodCoin.currencies.find((i) => i.network === state.transaction._invoice?.toNetwork);
		// 	if (matchedPaymentMethod) {
		// 		state.transaction.fromAmount = matchedPaymentMethod.amountFormatted;
		// 		state.transaction.direction = 2;
		// 		state.transaction.coinCurrency.coinCode = matchedPaymentMethod.coinCode;
		// 		state.transaction.coinCurrency.network = matchedPaymentMethod.network;
		// 		// _PaymentsInterface = await this.wizardPayAccountsSetup(_PaymentsInterface);
		// 	}
		// }

		let matchedPaymentMethodCoin = payInvoicePayment?.find((i) => i.coinCode === invoice.toCoinCode);
		let matchedPaymentMethod: iInvoiceCurrency | undefined = undefined;
		if (matchedPaymentMethodCoin) {
			matchedPaymentMethod = matchedPaymentMethodCoin.currencies.find((i) => i.network === invoice.toNetwork);
			if (matchedPaymentMethod) {
				state.transaction.fromAmount = matchedPaymentMethod.amountFormatted;
				state.transaction.coinCurrency.coinCode = invoice.toCoinCode;
				state.transaction.coinCurrency.network = invoice.toNetwork;
				state.transaction.toCoin.coinCode = invoice.toCoinCode;
				state.transaction.toCoin.network = invoice.toNetwork;
				state.transaction.direction = 2;
				state = await state.accountsInit(1, state);
			}
		}
		if (!config.state) {
			await storeUpdate(PaymentsInterface, state, { replace: true });
		}
		return state;
	};

	invoiceReset = async (invoice: iInvoiceV2) => {
		const _Invoices = new Invoices();
		const r = await _Invoices.payInvoicePaymentByInvoice(invoice, true);
		return r;
	};

	// invoiceSelectSourceWallet = async () => {
	// 	let state = get(PaymentsInterface);
	// 	const sourceWallet = state.accounts.fromList.find((i) => i.id === state.transaction.fromAccountID) ?? undefined;
	// 	if (!sourceWallet) return;
	// 	const matchedPaymentMethod = state.invoices.payInvoicePaymentMethods.find(
	// 		(i) => i.coinCode === sourceWallet.coins[0]?.coinCode && i.currencies.some((j) => j.network === sourceWallet.coins[0]?.network)
	// 	);
	// 	if (!matchedPaymentMethod) return;
	// 	state.transaction.fromAmount = matchedPaymentMethod.currencies[0].amountFormatted;
	// 	state.transaction.direction = 2;
	// 	// state.transaction.coinCurrency.coinCode = matchedPaymentMethod.coinCode;
	// 	// state.transaction.coinCurrency.network = matchedPaymentMethod.currencies[0].network;
	// 	// state.transaction.direction = 2;
	// 	state = await state.accountsInit(1, state);
	// 	// const r = await state.estimateAmount({ state: state });
	// 	// state = r.state;
	// 	await storeUpdate(PaymentsInterface, state, { replace: true });
	// 	return state;
	// };
}

class Transaction implements iCreateTransactionPayload {
	allowedSlippage = 0.1;
	authentication_atempt = 0;
	authentication = {};
	fromAccountID = 0;
	toAccountID = 0;
	toProfileID = 0;
	toAddress = '';
	toNetwork = ''; // alternative networks (override in case of destination wallets)
	coinCurrency = {
		coinCode: '',
		network: ''
	};
	fromCoin = {
		coinCode: '',
		network: ''
	};
	toCoin = {
		coinCode: '',
		network: ''
	};
	estimateID = '';
	direction = 1;
	gurantee = false;
	fromAmount: number | null = null;
	toAmount: number | null = null;
	prefill: number | undefined = undefined;
	speed = 3;
	fees = 0;
	feeType = undefined;
	receipt = [] as iInvoiceV2Item[];
	invoicePublicURL = '';
	wireNote = '';
	frequency = undefined;
	executeDate = undefined;
	exchangeProviderType = 0;
	exchangeProviderAppID = 0;

	allowedFiatLoss = 0; // given loss from server + slippage $ amount
	allowedRetries = 1;
	largeAmountDirective = eLargeAmountDirective.None;
	startRecovery = false;

	_convertedSlippageToAmount = 0;
	_fromAccount = {} as iAccountView3;
	_toAccount = {} as iAccountView3;
	// _destinationProfile = undefined as iProfileViewFull | undefined;
	_wireNote = '';
	_profile = undefined as iProfileViewFull | undefined;
	_invoice = undefined as iInvoiceV2 | undefined;
}

export class Payments {
	ui: UI = new UI();
	uiData: UI_Data = new UI_Data();
	transaction: Transaction = new Transaction();
	transactionResults: (Transaction & iCreateTransactionResult) | undefined = undefined;
	spritz: SpritzAppObject = new SpritzAppObject();
	modals: Modals = new Modals();
	accounts = {
		available: [] as AddressBook.account[],
		fromList: [] as AddressBook.account[],
		toList: [] as AddressBook.account[]
	};
	estimate: tEstimateTransactionResult | undefined = undefined;
	recipients: iAddress[] = [] as iAddress[];
	recipient: iAddress = {} as iAddress;
	recipientDetails: iGetRecipientsResult | undefined = undefined;
	invoices = new InvoicesClass();

	accountsInit = async (source?: number, state?: Payments) => {
		let _state = state ?? get(PaymentsInterface);
		let _accounts: any = get(accountsIncludingSub);
		if (!_accounts || !_accounts.length) {
			_accounts = await getAccounts({ cache: true });
		}
		const pAccounts: Array<iAccountView3> = [];

		_state.accounts.fromList = [];
		_state.accounts.toList = [];

		const sourceIDURL = getParam('source');
		if (sourceIDURL) {
			_state.transaction.fromAccountID = parseInt(sourceIDURL);
		}

		for (const a of _accounts) {
			let isPush = false;
			if (
				(a.isTransferAllowed && (!a.nftStore || a.subAccount) && (a.typeAccount != 'apiconnector' || a.isTransferAllowed || a.isPaymentAllowed) && !a.isCreditAccount && !a.multiCoin) ||
				a.type === 6
			) {
				pAccounts.push(a);
				isPush = true;
			}
			if (!isPush) continue;
			if (a.balanceFiat > 0.01 && a.type !== 6) {
				// type 6 = debit card for fund card functionality
				_state.accounts.fromList.push(a);
			}

			if (_state.transaction.fromAccountID) {
				if (a.id !== _state.transaction.fromAccountID && a.isTransferToAllowed) {
					_state.accounts.toList.push(a);
				}
			} else if (a.isTransferToAllowed) {
				_state.accounts.toList.push(a);
			}

			// set coin currency
			if (_state.transaction.fromAccountID == a.id) {
				_state.transaction._fromAccount = a;

				if (_state.ui.wizardType !== eWizardType.Invoices) {
					_state.transaction.coinCurrency.coinCode = a.coins[0] ? a.coins[0].coinCode : undefined;
					_state.transaction.coinCurrency.network = a.coins[0] ? a.coins[0].network : undefined;
				}
				_state.transaction.fromCoin.coinCode = a.coins[0] ? a.coins[0].coinCode : '';
				_state.transaction.fromCoin.network = a.coins[0] ? a.coins[0].network : '';
			}

			if (source === 2 && _state.transaction.toAccountID == a.id) {
				_state.transaction._toAccount = a;
				_state.transaction.toCoin.coinCode = a.coins[0] ? a.coins[0].coinCode : '';
				_state.transaction.toCoin.network = a.coins[0] ? a.coins[0].network : '';
			}
		}
		// clear to wallet if from is the same
		if ((_state.transaction.fromAccountID || _state.transaction.toAccountID) && _state.transaction.toAccountID == _state.transaction.fromAccountID) {
			_state.transaction._toAccount = {} as iAccountView3;
			_state.transaction.toAccountID = 0;
		}

		_state.accounts.available = pAccounts;

		_state = await SourceDestinationProcess({ state: _state });
		if (!state) {
			await storeUpdate(PaymentsInterface, _state);
		}
		return _state;
	};

	payInit = async (config: { state?: Payments } = {}) => {
		let $NewProfile = get(NewProfile);
		let { state = get(PaymentsInterface) } = config;

		if (state.transaction.fromAccountID) {
			state = await this.accountsInit(1);
		}

		if (state.transaction.fromAccountID && state.transaction.toProfileID) {
			state.ui.settings.allowEstimate = true;
		} else {
			state.ui.settings.allowEstimate = false;
		}

		if (state.ui.settings.paymentWizard.ignoreRecipient) {
			if ($NewProfile.toCoinCode && $NewProfile.preferredNetwork && $NewProfile.toAddress && $NewProfile.name) {
				state = await this.payPrepareTransaction({ state: state });
				state.ui.settings.allowEstimate = true;
			}
			// state.ui.settings.paymentWizard.dynamicAddress = true;
			// if ($NewProfile.toAddress) {
			// 	state.ui.settings.allowEstimate = true;
			// 	if (state.ui.settings.paymentWizard.ignoreRecipient && state.recipient?.id) {
			// 		let genericProfiles = state.recipient.profilesFull.filter(
			// 			(i: any) => i.name?.startsWith('Generic') && i.toCoinCode === $NewProfile.toCoinCode && i.preferredNetwork === $NewProfile.preferredNetwork
			// 		);
			// 		let genericProfile: iProfileViewFull | undefined = undefined;
			// 		if (genericProfiles.length === 1) {
			// 			genericProfile = genericProfiles[0];
			// 		} else if (genericProfiles.length > 1) {
			// 			genericProfile = genericProfiles.find((i: any) => i.id === state.transaction._profile?.id);
			// 			if (!genericProfile) {
			// 				genericProfile = genericProfiles[0];
			// 			}
			// 		}
			// 		let requiresProfileSave = true;
			// 		let overrideProfile = false;
			// 		if (genericProfile) {
			// 			if (genericProfile.toAddress === $NewProfile.toAddress) {
			// 				requiresProfileSave = false;
			// 				state.transaction.toProfileID = genericProfile.id;
			// 				state.transaction._profile = genericProfile;
			// 			} else {
			// 				requiresProfileSave = true;
			// 				overrideProfile = true;
			// 				$NewProfile = { ...genericProfile, toAddress: $NewProfile.toAddress, _dynamicWallet: $NewProfile._dynamicWallet, status: eStatus.Updated };
			// 			}
			// 		}
			// 		if (requiresProfileSave) {
			// 			const pmRecipient: tPaymentMethodsRecipient = {
			// 				id: state.recipient.id,
			// 				name: state.recipient.name,
			// 				data: state.recipientDetails ?? ({} as iGetRecipientsResult & { receipt?: any[] })
			// 			};
			// 			const profile = await profileSave({ recipient: pmRecipient, profile: $NewProfile, editProfile: overrideProfile });
			// 			if (profile?.profile?.id) {
			// 				state.transaction.toProfileID = profile.profile?.id ?? 0;
			// 				state.transaction._profile = profile?.profile ?? undefined;
			// 				state = await this.recipientSelect({ state: state, cache: true, cacheMaxAgeSeconds: 60 * 3, forceNewCache: true });
			// 			}
			// 		}
			// 	}
			// } else {
			// 	state.ui.settings.allowEstimate = false;
			// }
		} else {
			if (state.transaction.toProfileID && state.transaction.toProfileID > 0) {
				const profile = state.recipient?.profilesFull?.find((i) => i.id === state.transaction.toProfileID) ?? undefined;
				if (!profile) {
					state.transaction.toProfileID = 0;
					state.transaction._profile = undefined;
				}
				state.transaction._profile = profile;
				if (profile) {
					if ((profile.type === eDestinationTypes.Wallet || profile.type === eDestinationTypes.Withdraw) && profile.toAddress == '') {
						state.ui.settings.paymentWizard.dynamicAddress = true;
						if ($NewProfile.toAddress == '') {
							state.ui.settings.allowEstimate = false;
						} else {
							state.ui.settings.allowEstimate = true;
						}
					} else {
						state.ui.settings.paymentWizard.dynamicAddress = false;
						state.ui.settings.allowEstimate = true;
					}
				} else {
					state.ui.settings.paymentWizard.dynamicAddress = false;
				}
			} else {
				state.ui.settings.paymentWizard.dynamicAddress = false;
				$NewProfile.toAddress = '';
				await storeUpdate(NewProfile, $NewProfile, { replace: true });
			}
		}
		if (state.ui.settings.allowEstimate) {
			if (state.transaction.toProfileID && state.transaction.toProfileID > 0) {
				state = await this.payPrepareTransaction({ state: state, profileID: state.transaction.toProfileID });
			} else {
				if (state.ui.settings.allowEstimate && state.ui.settings.paymentWizard.ignoreRecipient) {
					state.ui.settings.allowEstimate = true;
				} else {
					state.ui.settings.allowEstimate = false;
				}
			}
		}

		if (!config.state) {
			await storeUpdate(PaymentsInterface, state, { replace: true });
		}
		return state;
	};

	payInitQuickPay = async (config: { state?: Payments } = {}) => {
		let $NewProfile = get(NewProfile);
		let { state = get(PaymentsInterface) } = config;
		let profile: iProfileViewFull | undefined = undefined;
		state.ui.settings.paymentWizard.dynamicAddress = true;

		if ($NewProfile.toAddress && state.recipient?.id) {
			let matchedProfiles = state.recipient.profilesFull.filter(
				(i: any) =>
					i.toCoinCode === $NewProfile.toCoinCode &&
					i.preferredNetwork === $NewProfile.preferredNetwork &&
					i.toAddress === $NewProfile.toAddress &&
					i.type === $NewProfile.type &&
					i.preferredExchangeProviderType === $NewProfile.preferredExchangeProviderType &&
					i.preferredExchangeProviderAppID === $NewProfile.preferredExchangeProviderAppID
			);
			let matchedProfile: iProfileViewFull | undefined = undefined;
			if (matchedProfiles.length === 1) {
				matchedProfile = matchedProfiles[0];
			} else if (matchedProfiles.length > 1) {
				matchedProfile = matchedProfiles.find((i: any) => i.id === state.transaction._profile?.id);
				if (!matchedProfile) {
					matchedProfile = matchedProfiles[0];
				}
			}
			let requiresProfileSave = true;
			let overrideProfile = false;
			if (matchedProfile) {
				if (String(matchedProfile.name).toLowerCase() === String($NewProfile.name).toLowerCase()) {
					requiresProfileSave = false;
					state.transaction.toProfileID = matchedProfile.id;
					state.transaction._profile = matchedProfile;
					profile = matchedProfile;
				} else {
					requiresProfileSave = true;
					overrideProfile = true;
					$NewProfile = { ...matchedProfile, ...$NewProfile, _dynamicWallet: $NewProfile._dynamicWallet, status: eStatus.Updated };
				}
			}
			if (requiresProfileSave) {
				const pmRecipient: tPaymentMethodsRecipient = {
					id: state.recipient.id,
					name: state.recipient.name,
					data: state.recipientDetails ?? ({} as iGetRecipientsResult & { receipt?: any[] })
				};
				const p = await profileSave({ recipient: pmRecipient, profile: $NewProfile, editProfile: overrideProfile });
				if (p?.profile?.id) {
					state.transaction.toProfileID = p.profile?.id ?? 0;
					state.transaction._profile = p.profile ?? undefined;
					profile = p.profile;
					state = await this.recipientSelect({ state: state, cache: true, cacheMaxAgeSeconds: 60 * 3, forceNewCache: true });
				} else {
					state.ui.settings.allowEstimate = false;
				}
			}
		}

		if (!config.state) {
			await storeUpdate(PaymentsInterface, state, { replace: true });
		}
		return { state: state, profile: profile };
	};

	payPrepareTransaction = async (config: { state?: Payments; profileID?: number; newProfile?: iProfileViewFull } = {}) => {
		let { state = get(PaymentsInterface), profileID = state.transaction.toProfileID, newProfile = get(NewProfile) } = config;
		let selectedProfile = state.recipient?.profilesFull?.find((i) => i.id === profileID) ?? undefined;

		if (state.ui.settings.paymentWizard.ignoreRecipient && newProfile) {
			selectedProfile = newProfile;
		} else {
			if (!selectedProfile && profileID && profileID > 0) {
				const get = await profileGet(profileID);
				selectedProfile = Array.isArray(get) ? get[0] : undefined;
			}
		}

		if (!selectedProfile) {
			return state;
		}

		if (!selectedProfile.preferredNetwork) {
			const toCoinCode = selectedProfile.toCoinCode;
			const _publickTokens = get(publicTokens);
			if (_publickTokens) {
				const findToken = _publickTokens.filter((i: any) => i.coinCode == toCoinCode);
				if (findToken.length) {
					selectedProfile.preferredNetwork = findToken[0].network;
					state.ui.settings.paymentWizard.warnAutomaticNetworkSelect = true;
				}
			}
		}
		let profileToAddress = '';
		if (selectedProfile.toCoinCode) {
			state.transaction.coinCurrency.coinCode = selectedProfile.toCoinCode;
			state.transaction.coinCurrency.network = selectedProfile.preferredNetwork;
		} else {
			state.transaction.coinCurrency.coinCode = state.transaction._fromAccount?.coins?.[0]?.coinCode ?? '';
			state.transaction.coinCurrency.network = state.transaction._fromAccount?.coins?.[0]?.network ?? '';
		}

		state.transaction.toProfileID = selectedProfile.id;
		state.transaction._profile = selectedProfile;
		state.transaction.toCoin.coinCode = selectedProfile.toCoinCode;
		state.transaction.toCoin.network = selectedProfile.preferredNetwork;

		profileToAddress = selectedProfile.toAddress;
		if ((selectedProfile.type === eDestinationTypes.Wallet || selectedProfile.type === eDestinationTypes.Withdraw) && !profileToAddress && state.ui.settings.paymentWizard.ignoreRecipient) {
			// INSERT DYNAMIC WALLET ADDRESS CASE
			const newProfile = get(NewProfile);
			profileToAddress = newProfile.toAddress;
		}
		state.transaction.toNetwork = selectedProfile.preferredNetwork;
		state.transaction.toAddress = profileToAddress;

		const coin = state.transaction.coinCurrency.coinCode;
		if (coin) {
			state.ui.settings.amountFormat = `currency-${coin}`;
		}

		state.ui.settings.availableAssets = await this.extractAssets();
		state = await this.availableExchangeProviders({ state: state });
		state = await this.changeCoinCurrency({ state: state, clearAmount: true });
		return state;
	};

	changeDirection = async (config: { clearAmount?: boolean; state?: Payments } = {}) => {
		let { clearAmount = true, state = get(PaymentsInterface) } = config;

		await storeUpdate(PaymentsUIMicro, { changeDirectionLoading: true }, { replace: false });

		state.transaction.prefill = undefined;

		const direction = state.transaction.direction; // sending 1, receiving 2
		const from = state.transaction.fromCoin;
		const to = state.transaction.toCoin;

		// _PaymentsInterface.transactionInput.exchangeProviderType = 0;

		if (direction == 1 || !to.coinCode) {
			state.transaction.coinCurrency.coinCode = from.coinCode;
			state.transaction.coinCurrency.network = from.network;
		} else {
			state.transaction.coinCurrency.coinCode = to.coinCode;
			state.transaction.coinCurrency.network = to.network;
		}
		state = await this.clearEstimate({ state: state });
		state = await this.availableExchangeProviders({ state: state });
		state = await this.changeCoinCurrency({ state: state, clearAmount: clearAmount });

		await storeUpdate(PaymentsUIMicro, { changeDirectionLoading: false }, { replace: false });

		if (!config.state) {
			await storeUpdate(PaymentsInterface, state, { replace: true });
		}
		return state;
	};

	clearPrefill = async () => {
		const $payments = get(PaymentsInterface);
		$payments.transaction.prefill = undefined;
		await storeUpdate(PaymentsInterface, $payments, { replace: true });
	};

	extractAssets = async () => {
		const $payments = get(PaymentsInterface);
		const _accountLocale: any = get(accountLocale);
		let localCurrency = _accountLocale.currency;
		if (localCurrency.split('-').length > 1) localCurrency = localCurrency.split('-')[0];
		let assets: any[] = [];
		assets = [localCurrency];

		if ($payments.transaction.fromCoin.coinCode) {
			assets.push($payments.transaction.fromCoin.coinCode + '-' + $payments.transaction.fromCoin.network);
		}
		if ($payments.transaction.toCoin.coinCode) {
			assets.push($payments.transaction.toCoin.coinCode + '-' + $payments.transaction.toCoin.network);
		}

		const uniqueAssets = [...new Set(assets)];

		const assetItems: any[] = [];
		for (const ua of uniqueAssets) {
			const coin = ua.split('-')[0];
			const network = ua.split('-')[1];

			if (coin == 'USD') {
				if (uniqueAssets.filter((c) => c.split('-')[0] == 'USDC' || c.split('-')[0] == 'USDT').length > 0) continue; // skip USD if USDC,USDT in array
			}
			assetItems.push({ text: coin, value: coin, value2: network });
		}
		return assetItems;
	};

	prefillAmount = async (prefill: number) => {
		let state = get(PaymentsInterface);
		if (prefill === 100) {
			state.transaction.prefill = prefill;
		} else {
			state.transaction.prefill = 0;
		}
		state.transaction.fromAmount = null;

		await storeUpdate(PaymentsInterface, state, { replace: true });
		const res: tEstimateTransactionResult | undefined = (await this.estimateAmount({ state: state, initial: true, allowEmpty: true }))?.response;
		if (res) {
			const decimals = res && res.CoinCurrency && res.CoinCurrency.decimals ? res.CoinCurrency.decimals : 2;
			const maxInWallet = res.maxCoinCurrency;
			const prefilled = Number((maxInWallet * prefill) / 100);
			state.transaction.fromAmount = round(prefilled, decimals);
			state = (await this.estimateAmount({ state: state, initial: true, allowEmpty: true }))?.state; // update estimate with new from amount
		}
		await storeUpdate(PaymentsInterface, state, { replace: true });
	};

	changeCoinCurrency = async (config: { clearAmount?: boolean; state?: Payments } = {}) => {
		const { clearAmount = true, state = get(PaymentsInterface) } = config;
		await storeUpdate(PaymentsUIMicro, { changeDirectionLoading: true }, { replace: false });
		if (clearAmount && state.ui.wizardType !== eWizardType.Invoices) {
			state.transaction.fromAmount = null;
		}
		state.ui.settings.amountFormat = `currency-${state.transaction.coinCurrency.coinCode}`;
		if (!state.transaction.coinCurrency.coinCode) return state;

		if (!state.transaction.coinCurrency.coinCode.startsWith('USD')) {
			const fromAmount = state.transaction._fromAccount?.coins?.[0]?.balanceCoin ?? 0;
			const convAmount: any = await this.convertAmount(
				fromAmount,
				state.transaction.fromCoin.coinCode,
				state.transaction.fromCoin.network,
				state.transaction.coinCurrency.coinCode,
				state.transaction.coinCurrency.network
			);
			if (convAmount && convAmount.amountCoin) {
				state.ui.settings.balanceConvertedToWorkingCoin = convAmount.amountCoin;
			}
		} else {
			state.ui.settings.balanceConvertedToWorkingCoin = '';
		}

		if (!config.state) {
			await storeUpdate(PaymentsInterface, state, { replace: true });
		}

		await storeUpdate(PaymentsUIMicro, { changeDirectionLoading: false }, { replace: false });
		return state;
	};

	convertAmount = async (fromAmount: string | number, fromCoinCode: string | number, fromNetwork: string | number, toCoinCode: string | number, toNetwork: string | number) => {
		let res = undefined;
		const response = await fetch.POSTJSONSILENT('convertAmount', { fromAmount, fromCoinCode, fromNetwork, toCoinCode, toNetwork });
		if (response.ok) {
			res = await response.json();
		}
		return res;
	};

	clearEstimate = async (config: { state?: Payments } = {}) => {
		let { state = get(PaymentsInterface) } = config;
		state.estimate = undefined;
		if (!config.state) {
			await storeUpdate(PaymentsInterface, state, { replace: true });
		}
		return state;
	};

	clearTransaction = async () => {
		const $payments = get(PaymentsInterface);
		$payments.transaction = new Transaction();
		await storeUpdate(PaymentsInterface, $payments, { replace: true });
	};

	eaMsgTmr;
	estimateAmount = async (config: { state?: Payments; initial?: boolean; allowEmpty?: boolean } = {}) => {
		let { state = get(PaymentsInterface), initial = false, allowEmpty = false } = config;
		if (!state.transaction.fromAmount && !allowEmpty) {
			return { state: state, response: undefined };
		}
		let passProfile: iProfileViewFull | undefined = undefined;

		if (state.ui.wizardType === eWizardType.Invoices) {
			state.transaction.exchangeProviderType = eExchangeProviderType.SystemExchange;
		} else if (state.ui.wizardType === eWizardType.Pay) {
			if (state.recipient?.tag == 'spritz') {
				state.estimate = {} as tEstimateTransactionResult;
				return { state: state, response: undefined };
			} else if (state.ui.settings.paymentWizard.ignoreRecipient) {
				state.transaction.toProfileID = -1;
				const _NewProfile = get(NewProfile);
				passProfile = _NewProfile;
			}
		}

		state.estimate = {} as tEstimateTransactionResult;
		state.estimate._loading = true;
		await storeUpdate(PaymentsInterface, state, { replace: true });

		let res = {} as tEstimateTransactionResult;
		clearTimeout(this.eaMsgTmr);
		this.eaMsgTmr = setTimeout(async () => {
			const _microUI = get(PaymentsUIMicro);
			_microUI.estimateLongLoadMessageShown = true;
			await storeUpdate(PaymentsUIMicro, _microUI, { replace: true });
		}, 8000);
		const response = await fetch.POSTJSON('EstimateTransaction', { transaction: state.transaction, profile: passProfile }, { singleInstance: true, silent: true });
		if (response.ok) {
			res = await response.json();
			state.estimate = res;
			if (state.estimate._loading) {
				state.estimate._loading = false;
			}

			state.ui.settings.allowCreateTransaction = true;
			if (state.estimate?.fromAmount && state.transaction._fromAccount?.coins?.[0] && number(state.estimate.fromAmount) > state.transaction._fromAccount.coins[0].balanceCoin) {
				state.ui.settings.allowCreateTransaction = false;
			}

			state.transaction.largeAmountDirective = eLargeAmountDirective.None;
			state.transaction.estimateID = res.estimateID;
			state.estimate._key = new Date();

			const _accountsIncludingSub = get(accountsIncludingSub);
			const fromAccount = _accountsIncludingSub.find((i) => i.id === state.transaction.fromAccountID);
			if (fromAccount?.autoReplenish && initial && state.ui.wizardType !== eWizardType.Invoices && state.transaction.exchangeProviderType === eExchangeProviderType.Defi) {
				// Auto Replenish wallet type will get defaulted to defi, 0.5% fees and immediate speed
				state.transaction.allowedSlippage = 0.5;
				state.transaction.speed = 10;
				state.transaction.exchangeProviderType = eExchangeProviderType.Defi;
			}

			if (state.transaction.fromAmount && res.newFromAmount && res.newFromAmount > state.transaction.fromAmount) {
				state.transaction.fromAmount = res.newFromAmount;
			}

			if (!config.state) {
				state.transaction.fees = res.fromFeesFiat;
				await storeUpdate(PaymentsInterface, state, { replace: true });
			}
			// else {
			// 	await storeUpdate(PaymentsInterface, {ui: state.ui} as Payments, { replace: false });
			// }
		} else {
			state.ui.settings.allowCreateTransaction = false;
			if (response.status !== 499 && state.estimate._loading) {
				state.estimate._loading = false;
			}
			if (!config.state) {
				await storeUpdate(PaymentsInterface, state, { replace: true });
			}
		}
		clearTimeout(this.eaMsgTmr);
		const _microUI = get(PaymentsUIMicro);
		_microUI.estimateLongLoadMessageShown = false;
		await storeUpdate(PaymentsUIMicro, _microUI, { replace: true });
		return { state: state, response: res };
	};

	estimateAmountWithLoader = async (updateStore = false, initial = false) => {
		// await this.wizardLoading(true, false);
		const res = await this.estimateAmount({ initial: initial });
		// await this.wizardLoading(false);
		return res;
	};

	createTransaction = async (authed: boolean, config = new CreateTransactionConfig()) => {
		config = { ...new CreateTransactionConfig(), ...config };
		let $payments = get(PaymentsInterface);
		const $NewProfile = get(NewProfile);
		debugger;
		if (!authed && $payments.ui.wizardType === eWizardType.Invoices && $payments.transaction.invoicePublicURL && $payments.invoices.selectedInvoice) {
			const r = await $payments.invoices.loadInvoice({ state: $payments });
			if (r?.estimate && r.estimate.estimateID) {
				$payments = r.state;
				$payments.transaction.exchangeProviderType = eExchangeProviderType.SystemExchange;
				$payments.transaction.receipt = $payments.invoices.selectedInvoice?.items ?? [];
			} else {
				await $payments.invoices.invoiceReset($payments.invoices.selectedInvoice);
				return recurringModals.error({ title: 'Invoice Payment Failed', text: 'Please verify that the invoice is still valid and the source wallet has enough funds.' });
			}
		}

		if (!$payments.ui.settings.allowCreateTransaction || !$payments.estimate) {
			recurringModals.error({ title: 'Transaction Not Allowed', text: 'Please verify that sending and receiving amounts and exchange routes are correct.' });
			return;
		}

		if (config.resetPrefill) {
			$payments.transaction.prefill = undefined;
		}

		$payments.transaction.toAmount = $payments.estimate.toAmount;

		if (config.confirmedCoinAmountByUser) {
			$payments.transaction.fromAmount = config.confirmedCoinAmountByUser;
		}

		if (!authed) {
			$payments.transaction.authentication = {};
		}

		if ($payments.ui.settings.paymentWizard.ignoreRecipient) {
			const r = await this.payInitQuickPay({ state: $payments });
			if (r?.state) {
				$payments = r.state;
			}
		} else if (!$payments.transaction.toAddress && $payments.ui.settings.paymentWizard.dynamicAddress) {
			// UPDATE: dynamic just populates toAddress now....
			// INSERT DYNAMIC WALLET ADDRESS CASE
			$payments.transaction.toAddress = $NewProfile.toAddress;
		}

		if ($payments.transaction.direction === 2 && $payments.transaction.prefill) {
			// PREFILL CAN'T EXIST ON RECEIVING AMOUNT DIRECTION
			$payments.transaction.prefill = undefined;
		}

		if ($payments.transaction.exchangeProviderType === eExchangeProviderType.Defi && $payments.estimate) {
			// given loss from server + slippage $ amount
			let lossAmountServer = $payments.estimate.lossAmountFiat;
			if (lossAmountServer > 0) lossAmountServer = 0; // only care about negative numbers, positive means gain on cex/dex
			$payments.transaction.allowedFiatLoss = Math.abs(lossAmountServer - $payments.transaction._convertedSlippageToAmount);

			// Prevent Dusting if DEFI
			if ($payments.transaction.prefill === 100 && $payments.estimate.CoinFrom.isNative) {
				if ($payments.transaction.fromAmount) {
					const rate = $payments.estimate.fromAmountFiat / $payments.estimate.fromAmount;
					debugger;
					let suggestDeFiAmount = number($payments.estimate.fromAmount) - $payments.estimate.fromFeesCoin * 2;
					if (suggestDeFiAmount < 0) suggestDeFiAmount = 0;
					const suggestDeFiAmountFiat = suggestDeFiAmount * rate;

					if (suggestDeFiAmountFiat > 0) {
						$payments.modals.defiDustingDirective.modalOpen = true;
						$payments.modals.defiDustingDirective.modalData = { newFromAmountCoin: suggestDeFiAmount, newFromAmountFiat: suggestDeFiAmountFiat };
						$payments.modals.defiDustingDirective.modalOnSubmit = async () => {
							await this.prefillAmount(0);
							$payments.transaction.fromAmount = suggestDeFiAmount;
							await storeUpdate(PaymentsInterface, $payments, { replace: true });
							await this.estimateAmountWithLoader(true);
							await this.createTransaction(false);
						};
					} else {
						await recurringModals.error({ title: 'Dusting Not Possible', text: 'The account balance is insufficient to cover the estimated fees.' });
					}

					await storeUpdate(PaymentsInterface, $payments, { replace: true });
					return false;
				} else {
					return recurringModals.error({ title: 'Dusting Not Possible', text: 'Dusting is not allowed when using DeFi. Please enter an exact amount to transfer.' });
				}
			}
		}

		if (!$payments.transaction.fromAmount || !$payments.transaction.toAmount) {
			if (!$payments.transaction.startRecovery) {
				// recovery gets prefill 100
				return recurringModals.error({ title: 'Amount not set', text: 'Please verify that sending and receiving amounts are correct' });
			}
		}
		// await this.wizardLoading();
		const response = await fetch.POSTJSON('CreateTransaction', $payments.transaction, { cache: false, errorHandler: { customErrorHandler: true } });
		let success = false;

		try {
			if (response?.ok) {
				const res: iCreateTransactionResult = await response.json();
				const _ui = $payments.ui;

				$payments.transaction.authentication = res.authentication;
				$payments.transactionResults = { ...$payments.transaction, ...res };

				await bbaLoaderComponent({ open: true, identifier: 'createTransaction' });

				if (res && res.authentication && res.authentication.success) {
					success = true;
					// _ui.transactionSuccess = true;
					// _ui.wizardCloseText = 'Close';
					// _ui.accountsNeedsReloading = true;

					// _PaymentsInterface.ui = _ui;
					// _PaymentsInterface.objects.transactionConfirmationData = { ..._PaymentsInterface.objects.transactionSettings, ...res };
					// await storeUpdate(PaymentsInterface, _PaymentsInterface, { replace: true });

					if ($payments.ui.wizardType === eWizardType.Invoices) {
						let _Invoices = new Invoices();
						await _Invoices.sendSelectedPaymentMethod({
							publicID: $payments.transaction.invoicePublicURL,
							coinCode: $payments.transaction.coinCurrency.coinCode,
							network: $payments.transaction.coinCurrency.network,
							walletAddress: $payments.transaction.toAddress
						});
						$payments = await $payments.invoices.loadInvoices({ state: $payments, purgeCache: true });
						// await _Invoices.loadInvoiceByPublicID($payments.transaction.invoicePublicURL);
					}

					// if ($payments.ui.settings.accountsNeedsReloading) {
					// 	const approvals = new Approvals();
					// 	const _Transactions = new Transactions();
					// 	await _Transactions.dashboardRecentTransactions({ clearCache: true });
					// 	const _accounts = await getAccounts({ forceRerender: true, loader: true, cache: true, forceNewCache: true });
					// 	await getSessionSettings({ notifications: true });
					// 	setTimeout(async () => {
					// 		await approvals.getApprovals(true);
					// 	}, 500);
					// }
				} else {
					success = false;
					$payments.ui.settings.transactionSuccess = false;
				}

				// await this.wizardLoading(false);
				const _PaymentsMethods = new PaymentMethods();

				$payments.ui.authOpen = true;
				if (success) {
					$payments.ui.authOpen = false;
				}

				// multiUpdateStore.store = PaymentsInterface;
				// multiUpdateStore.set = [
				// 	success ? { object: 'objects.transactionConfirmationData', value: { ..._PaymentsInterface.objects.transactionSettings, ...res } } : null,
				// 	success ? { object: 'transactionInput', value: _PaymentsMethods.transactionInput } : null,
				// 	success ? { object: 'objects', key: 'transactionSettings', value: _PaymentsMethods.objects.transactionSettings } : null,
				// 	success ? { object: 'ui', value: _ui } : null,
				// 	!success && res.authentication ? { object: 'transactionInput', key: 'authentication', value: res.authentication } : null,
				// 	{ object: 'objects', key: 'authOpen', value: authOpen }
				// ];
				// await multiUpdateStore.update();
				// await bbaLoaderComponent({open:false, identifier: 'createTransaction' });
				// await storeUpdate(PaymentsInterface, $payments, {replace:true});
			} else if (response !== undefined) {
				const res: iCreateTransactionResult = await response?.json();
				if (res.errors && Array.isArray(res.errors) && res.errors[0]?.ID === 'confirmation') {
					const warningModal = $payments.modals.transactionDirectiveConfirmation;
					warningModal.modalOpen = true;
					if (res.errors[0]?.Value) {
						warningModal.modalText = res.errors[0]?.Value;
					}
					$payments.modals.transactionDirectiveConfirmation = warningModal;
					// await storeUpdate(PaymentsInterface, $payments, { replace: true });
				} else if (response.status >= 200 && response.status <= 300) {
					if (res.errors?.length) {
						let title = res.errors[0].Value ?? 'Error';
						let text = (res.errors[0].Value2 ?? res.errors[0].Value) ? '' : 'An error occurred while processing the transaction. Please try again.';
						await recurringModals.error({ title: title, text: text });
					} else if (Array.isArray(res) && res[0]?.ID) {
						const errorTextLong = res[0].Value.length > 80 ? true : false;
						let title = res[0].Value && !errorTextLong ? res[0].Value : 'Error';
						let text = errorTextLong ? res[0]?.Value : (res[0]?.Value2 ?? res[0]?.Value) ? '' : 'An error occurred while processing the transaction. Please try again.';
						await recurringModals.error({ title: title, text: text });
					}
				} else if (Array.isArray(res) && res[0]?.ID === 'abort') {
					const errorTextLong = res[0].Value.length > 80 ? true : false;
					let title = res[0].Value && !errorTextLong ? res[0].Value : 'Error';
					let text = errorTextLong ? res[0].Value : (res.errors[0].Value2 ?? res.errors[0].Value) ? '' : 'An error occurred while processing the transaction. Please try again.';
					await recurringModals.error({ title: title, text: text });
				} else {
					await recurringModals.hellobar_success({ open: true, type: 'error', title: 'Transaction Error', message: 'An error occurred while processing the transaction. Please try again.' });
				}
			}
		} catch (error) {
			if ($payments.ui.wizardType === eWizardType.Invoices && $payments.invoices.selectedInvoice) {
				await $payments.invoices.invoiceReset($payments.invoices.selectedInvoice);
			}
			await storeUpdate(PaymentsInterface, $payments, { replace: true });
			await bbaLoaderComponent({ open: false, identifier: 'createTransaction' });
			throw new Error(`Error creating transaction: ${error}`);
		}

		await storeUpdate(PaymentsInterface, $payments, { replace: true });

		return success;
	};

	availableExchangeProviders = async (config: { state?: Payments; availableExchangeProvidersInput?: availableExchangeProvidersInput; forceNewCache?: boolean } = {}) => {
		let { state = get(PaymentsInterface), availableExchangeProvidersInput = {} as availableExchangeProvidersInput, forceNewCache = false } = config;
		const exchangeTypes: tAvailableExchangeProvidersResult = {
			exchangeTypes: [] as Array<iLookupItem>,
			exchangeProviders: [] as Array<iLookupItem>,
			directRoute: false
		};

		availableExchangeProvidersInput = config.availableExchangeProvidersInput ?? {
			fromCoinCode: state.transaction.fromCoin.coinCode,
			fromNetwork: state.transaction.fromCoin.network,
			toCoinCode: state.transaction.toCoin.coinCode,
			toNetwork: state.transaction.toCoin.network,
			fromAccountID: state.transaction.fromAccountID,
			toAccountID: state.transaction.toAccountID,
			profileID: state.transaction.toProfileID ?? undefined,
			direction: state.transaction.direction
		};

		if (state.transaction.fromAccountID) {
			let accountCoins = state.accounts.available.find((i) => i.id == state.transaction.fromAccountID);
			let fromAccountCoin = accountCoins ? accountCoins.coins[0] : undefined;
			if (fromAccountCoin) {
				availableExchangeProvidersInput.fromCoinCode = fromAccountCoin.coinCode;
				availableExchangeProvidersInput.fromNetwork = fromAccountCoin.network;
			}
		}

		availableExchangeProvidersInput.direction = state.transaction.direction;

		const response = await fetch.POSTJSONSILENT('AvailableExchangeProviders', availableExchangeProvidersInput, {
			cache: true,
			forceNewCache: forceNewCache,
			cacheMaxAgeSeconds: 60,
			singleInstance: true
		});
		let res = {} as tAvailableExchangeProvidersResult;
		if (response.ok) {
			res = await response.json();

			exchangeTypes.exchangeTypes = res.exchangeTypes;
			exchangeTypes.exchangeProviders = res.exchangeProviders;
			exchangeTypes.directRoute = res.directRoute;

			const exchangeTypeSelected = (res.exchangeTypes.find((i) => i.Selected)?.ID as number) ?? 0;
			const exchangeProviderSelected = (res.exchangeProviders.find((i) => i.Selected)?.ID as number) ?? 0;

			state.uiData.exchange = exchangeTypes;
			state.transaction.exchangeProviderType = exchangeTypeSelected;
			state.transaction.exchangeProviderAppID = exchangeProviderSelected;

			if (!config.state) {
				await storeUpdate(PaymentsInterface, state, { replace: true });
			}
		}
		return state;
	};

	/////////////            /////////////
	///////////// RECIPIENTS /////////////
	/////////////            /////////////

	recipientSelect = async (config: { state?: Payments; cache?: boolean; cacheMaxAgeSeconds?: number; forceNewCache?: boolean } = {}) => {
		let { state = get(PaymentsInterface), cache = true, cacheMaxAgeSeconds = 60 * 3, forceNewCache = false } = config;
		const $NewProfile = get(NewProfile);
		const recipient = await recipientGet(state.recipient.id, { cache, cacheMaxAgeSeconds, forceNewCache });
		if (recipient && recipient?.recipients?.length) {
			state.recipient = recipient.recipients[0];
			state.recipientDetails = recipient;
			if (state.transaction.toProfileID && state.transaction.toProfileID > 0) {
				const profileExists = state.recipient?.profilesFull?.find((i) => i.id === state.transaction.toProfileID) ?? undefined;
				if (!profileExists) {
					state.transaction.toProfileID = 0;
					state.transaction._profile = undefined;
					state.ui.settings.allowEstimate = false;
					state.ui.settings.paymentWizard.dynamicAddress = false;
					$NewProfile.toAddress = '';
					await storeUpdate(NewProfile, $NewProfile, { replace: true });
				} else {
					state.ui.settings.allowEstimate = true;
				}
			}
			if (!config.state) {
				await storeUpdate(PaymentsInterface, state, { replace: true });
			}
		}
		return state;
	};
	recipientNew = async () => {
		const $payments = get(PaymentsInterface);
		const newRecipient = await recipientGet(-1);
		const settingsRecipientNew = new Payments().ui.settings.recipient;
		$payments.ui.settings.recipient = settingsRecipientNew;
		$payments.ui.settings.recipient.modalOpen = true;
		$payments.recipientDetails = newRecipient;
		await storeUpdate(NewRecipient, new newRecipientClass(), { replace: true });
		await storeUpdate(PaymentsInterface, $payments, { replace: true });
	};
	recipientEdit = async (id: number) => {
		const $payments = get(PaymentsInterface);
		const recipient = await recipientGet(id);
		if (recipient && recipient?.recipients?.length) {
			$payments.recipient = recipient.recipients[0];
			$payments.recipientDetails = recipient;
			$payments.ui.settings.recipient.editMode = true;

			if ($payments.recipientDetails.qboExists) {
				$payments.ui.settings.recipient.accounting = true;
			}
			if ($payments.recipient?.profilesFull?.length && $payments.recipient.profilesFull.filter((i: any) => i.type == 5 && i.active).length) {
				$payments.ui.settings.recipient.details = true;
			} else {
				if (
					$payments.recipient.bankCompanyType == 1 ||
					$payments.recipient.address1 ||
					$payments.recipient.emailAddress ||
					$payments.recipient.bankAccountNum ||
					$payments.recipient.accountingCategory ||
					$payments.recipient.accountingVendor
				) {
					$payments.ui.settings.recipient.details = true;
				}
			}
			if ($payments.recipient.bankAccountNum) {
				$payments.ui.settings.recipient.banking = true;
			}
			if ($payments.recipient.categoryID) {
				$payments.ui.settings.recipient.accounting = true;
			}

			$payments.ui.settings.recipient.modalOpen = true;
			await storeUpdate(NewRecipient, $payments.recipient, { replace: true });
			await storeUpdate(PaymentsInterface, $payments, { replace: true });
		}
	};

	recipientSave = async (config: { state?: Payments; generic?: boolean; newDestination?: boolean; invoice?: iInvoiceV2 } = {}) => {
		let { state = get(PaymentsInterface), generic = false, newDestination = false, invoice = undefined } = config;

		const newRecipient = get(NewRecipient);

		if (invoice) {
			newRecipient.name = invoice.toCustomer.company;
			newRecipient.company = invoice.toCustomer.company;
			newRecipient.emailAddress = invoice.toCustomer.email;
			newRecipient.address1 = invoice.toCustomer.address1;
			newRecipient.address2 = invoice.toCustomer.address2;
			newRecipient.city = invoice.toCustomer.city;
			newRecipient.state = invoice.toCustomer.state;
			newRecipient.zip = invoice.toCustomer.zip;
			newRecipient.country = invoice.toCustomer.country;
			newRecipient.phone = invoice.toCustomer.phone;
		}

		if (state.ui.settings.recipient.editMode) {
			newRecipient.status = eStatus.Updated;
		} else {
			newRecipient.status = eStatus.NewAdded;
		}

		if (!generic) {
			if (!newRecipient.company) {
				newRecipient.company = newRecipient.name;
			}
		} else {
			newRecipient.name = 'Generic';
			newRecipient.company = 'Generic';
			newRecipient.emailAddress = '';
		}
		const response = await fetch.POSTJSON('recipientSave', newRecipient);
		let res: AddressBook.SaveRecipientResult | undefined = undefined;
		if (response.ok) {
			res = await response.json();
			if (res && res.recipient.profilesFull === undefined) {
				res.recipient.profilesFull = [];
			}
			const recipients = await recipientsGet({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: true, purgeEndpointCache: true });
			state.recipients = recipients.recipients;
			state.recipient = res?.recipient ?? ({} as iAddress);
			if (!config.state) {
				await storeUpdate(PaymentsInterface, state, { replace: true });
			}
			await storeUpdate(NewRecipient, new newRecipientClass(), { replace: true });

			if (newDestination) {
				await this.recipientDestinationsNew(state.recipient.id);
			}
		}
		return { state: state, response: res };
	};
	recipientRemove = async (id: number) => {
		let $payments = get(PaymentsInterface);
		const remove = await recipientRemove(id);
		if (remove) {
			const recipients = await recipientsGet({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: true, purgeEndpointCache: true });
			$payments.recipients = recipients.recipients;
			if ($payments.recipient.id === id) {
				$payments = await this.recipientSelectClear(false);
				$payments = await this.recipientDestinationSelectClear(false);
				$payments.ui.settings.recipient.modalOpen = false;
			}
			await storeUpdate(PaymentsInterface, $payments, { replace: true });
		}
		return $payments;
	};

	recipientSelectClear = async (updateStore = true) => {
		const $payments = get(PaymentsInterface);
		$payments.recipient = {} as iAddress;
		$payments.recipientDetails = {} as iGetRecipientsResult;
		if (updateStore) {
			await storeUpdate(PaymentsInterface, $payments, { replace: true });
		}
		return $payments;
	};

	/////////////              /////////////
	///////////// DESTINATIONS /////////////
	/////////////              /////////////
	recipientDestinationsView = async (recipientID: number) => {
		const $payments = get(PaymentsInterface);
		$payments.ui.settings.destinations.modalOpen = true;
		$payments.ui.settings.destinations.mode = eDestinationsWizard.View;
		await storeUpdate(PaymentsInterface, $payments, { replace: true });
	};
	recipientDestinationsNew = async (recipientID: number) => {
		let state = get(PaymentsInterface);
		state.ui.settings.destinations.modalOpen = true;
		state.ui.settings.destinations.mode = eDestinationsWizard.New;
		await this.recipientDestinationFormClear();
		await storeUpdate(PaymentsInterface, state, { replace: true });
	};
	recipientDestinationsNewTypeInit = async (config: { state?: Payments } = {}) => {
		let { state = get(PaymentsInterface) } = config;
		if (
			state.ui.settings.destinations.type === eDestinationTypes._SpritzUniversal ||
			state.ui.settings.destinations.type === eDestinationTypes.SpritzBank ||
			state.ui.settings.destinations.type === eDestinationTypes.SpritzCard ||
			state.ui.settings.destinations.type === eDestinationTypes.SpritzBill
		) {
			state.spritz.ui.step = eSpritzUI.SelectApp;
			const apps = await getSpritzApps({ apps: undefined, forcePull: true });
			state.spritz.spritzApps = apps;
		} else if (state.ui.settings.destinations.type === eDestinationTypes.Wallet) {
			state = await this.availableExchangeProviders({ state: state, forceNewCache: true });
			const origins = await this.getDestinationWalletOrigins({ state: state });
			state = origins.state;
			state.uiData.destinationWalletOrigins = origins.response;
		}
		if (!config.state) {
			await storeUpdate(PaymentsInterface, state, { replace: true });
		}
		return state;
	};
	recipientDestinationsEdit = async (profileID: number) => {
		const $payments = get(PaymentsInterface);
		let $NewProfile = get(NewProfile);
		const profile = await profileGet(profileID);
		let res: iProfileViewFull | undefined = undefined;
		if (Array.isArray(profile) && profile.length) {
			await this.recipientDestinationEditInit(profile[0]);
			$payments.transaction.toProfileID = profile[0].id;
			$payments.transaction._profile = profile[0];
			$NewProfile = { ...$NewProfile, ...profile[0] };
			$payments.ui.settings.destinations.modalOpen = true;
			$payments.ui.settings.destinations.mode = eDestinationsWizard.Edit;
			$payments.ui.settings.destinations.type = profile[0].type;
			await storeUpdate(NewProfile, $NewProfile, { replace: true });
			debugger;
			await storeUpdate(PaymentsInterface, $payments, { replace: true });
			res = profile[0];
		}
		return res;
	};
	recipientDestinationsSave = async () => {
		let $payments = get(PaymentsInterface);
		let res: SaveProfileResult | undefined = undefined;
		const profile = get(NewProfile);
		const recipientObject: tPaymentMethodsRecipient = {
			name: $payments.recipient.name,
			id: $payments.recipient.id,
			data: $payments.recipientDetails as iGetRecipientsResult & { receipt?: any[] }
		};

		const valid = await this.recipientDestinationsValidate({ profile: profile, recipient: recipientObject });

		if (!valid) {
			return await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Invalid Destination', message: 'Please fill out all required fields.' });
		}

		const save = await profileSave({ recipient: recipientObject, profile: profile, editProfile: $payments.ui.settings.destinations.mode === eDestinationsWizard.Edit ? true : false });
		if (save) {
			if (save.existingAccount) {
				await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Destination Already Exists', message: 'Destination with matching wallet address, coin and network already exists.' });
				res = undefined;
			} else {
				const recipients = await recipientsGet({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: true, purgeEndpointCache: true });
				await purgeCacheByEndpoint('getProfiles');
				const affectedRecipientID = save.profile?.addressID ?? 0;
				let matchRecipient = $payments.recipient.id === affectedRecipientID || false;

				if ($payments.transaction.toProfileID === save.profile.id || matchRecipient) {
					$payments.transaction.toProfileID = save.profile.id;
					$payments.transaction._profile = save.profile;
					if (matchRecipient) {
						const recipientFilter = recipients.recipients.filter((i: any) => i.id === $payments.recipient.id);
						recipients.recipients = recipientFilter;
						$payments.recipient = recipients.recipients.find((i: any) => i.id == $payments.recipient.id) ?? ($payments.recipient as iAddress);
						$payments.recipientDetails = recipients;
					}
				}
				$payments.recipients = recipients.recipients;
				$payments.ui.settings.destinations.modalOpen = false;
				await storeUpdate(PaymentsInterface, $payments, { replace: true });
				await this.payInit();
			}
		}
		res = save;
		return res;
	};
	recipientDestinationsValidate = async (config: { profile: NewProfileMethod; recipient: tPaymentMethodsRecipient }) => {
		let { profile, recipient } = config;
		const $payments = get(PaymentsInterface);
		debugger;
		if ($payments.ui.settings.destinations.type === eDestinationTypes.Wallet || $payments.ui.settings.destinations.type === eDestinationTypes.Withdraw) {
			// not really withdrawal but CLASSIFICATION of withdrawal
			if (profile._dynamicWallet) {
				if (profile.toAddress === '' && profile.toCoinCode && profile.preferredNetwork && profile.name) {
					return true;
				}
			} else {
				if (profile.toAddress && profile.toCoinCode && profile.preferredNetwork && profile.name) {
					return true;
				}
			}
		} else if ($payments.ui.settings.destinations.type === eDestinationTypes._SpritzUniversal) {
			if ($payments.spritz.id && $payments.spritz.spritzConstructor.billTypeID && $payments.spritz.spritzConstructor.institutiontID && $payments.spritz.spritzConstructor.toAddress) {
				return true;
			}
		}
		return false;
	};

	recipientDestinationsRemove = async (profile: iProfileViewFull, confirm = false) => {
		let $payments = get(PaymentsInterface);
		if (confirm) {
			const remove = await profileRemove(profile);
			if (remove) {
				const recipients = await recipientsGet({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: true, purgeEndpointCache: true });
				$payments.recipients = recipients.recipients;
				const matchProfile = $payments.recipient.profilesFull.find((i: any) => i.id == profile.id);
				if (matchProfile) {
					$payments.recipient = recipients.recipients.find((i: any) => i.id == $payments.recipient.id) ?? ($payments.recipient as iAddress);
					const recipientFilter = recipients.recipients.filter((i: any) => i.id === $payments.recipient.id);
					recipients.recipients = recipientFilter;
					$payments.recipientDetails = recipients;
					$payments.transaction.toProfileID = 0;
					$payments.transaction._profile = undefined;
					$payments.ui.settings.allowEstimate = false;
				}
				await storeUpdate(PaymentsInterface, $payments, { replace: true });
			}
			return $payments;
		} else {
			modal.modalKind = 'warning';
			modal.modalOpen = true;
			modal.modalTitle = 'Remove Destination';
			modal.modalText = 'Are you sure you want to remove this destination?';
			modal.modalActionText = 'Remove';
			modal.modalCloseOnSubmit = true;
			modal.modalOnSubmit = async () => {
				await this.recipientDestinationsRemove(profile, true);
			};
			modal.create();
		}
	};
	recipientDestinationsArchive = async (profile: iProfileViewFull) => {
		const r = await profileArchive(profile);
		let $payments = get(PaymentsInterface);
		if (r) {
			const recipients = await recipientsGet({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: true, purgeEndpointCache: true });
			$payments.recipients = recipients.recipients;
			await storeUpdate(PaymentsInterface, $payments, { replace: true });
		}
	};
	recipientDestinationEditInit = async (profile: iProfileViewFull) => {
		await storeUpdate(NewProfile, profile, { replace: true });
	};
	recipientDestinationFormClear = async () => {
		await storeUpdate(NewProfile, new NewProfileMethod(), { replace: true });
	};
	recipientDestinationGenericInit = async (config: { state?: Payments } = {}) => {
		let { state = get(PaymentsInterface) } = config;
		const _microUI = get(PaymentsUIMicro);
		_microUI.quickPay.allowEnterDestinationName = false;
		await storeUpdate(PaymentsUIMicro, _microUI, { replace: true });

		const recipients =
			Array.isArray(state.recipients) && state.recipients.length ? state.recipients : ((await recipientsGet({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: false }))?.recipients ?? []);
		const genericRecipient = recipients.find((i: any) => i.name === 'Generic');
		if (!genericRecipient) {
			const res = await this.recipientSave({ state: state, generic: true, newDestination: false });
			state = res.state;
		} else {
			state.recipient = genericRecipient;
		}
		if (state.recipient?.id) {
			state = await this.recipientSelect({ state: state });
		}

		const genericRecipientID = state.recipient.id;
		const $NewProfile = get(NewProfile);
		if ($NewProfile.toAddress && $NewProfile.toCoinCode && $NewProfile.preferredNetwork) {
			const getProfiles = await profilesGet();
			const profile = getProfiles.find((i: any) => i.toAddress === $NewProfile.toAddress && i.addressID !== genericRecipientID && i.name?.toLowerCase() !== 'generic');
			if (profile) {
				state.ui.settings.paymentWizard.offerExistingProfile = profile;
			} else {
				state.ui.settings.paymentWizard.offerExistingProfile = undefined;
			}
		} else {
			state.ui.settings.paymentWizard.offerExistingProfile = undefined;
		}

		if (!config.state) {
			await storeUpdate(PaymentsInterface, state, { replace: true });
		}

		await this.payInit();

		_microUI.quickPay.allowEnterDestinationName = true;
		await storeUpdate(PaymentsUIMicro, _microUI, { replace: true });

		return state;
	};
	recipientDestinationGenericSwitchToExisting = async (profile: iProfileViewFull | undefined) => {
		let state = get(PaymentsInterface);
		if (profile) {
			const matchRecipient = state.recipients.find((i: any) => i.id === profile.addressID);
			if (!matchRecipient) return;
			state.recipient = matchRecipient;
			state = await this.recipientSelect({ state: state });
			state.transaction.toProfileID = profile.id;
			state.transaction._profile = profile;
			state.ui.settings.paymentWizard.ignoreRecipient = false;
			state = await this.payInit({ state: state });
			await storeUpdate(PaymentsInterface, state, { replace: true });

			// state.ui.settings.paymentWizard.offerExistingProfile = undefined;
			// state.recipient = rememberSwitched.recipient;
			// state.recipientDetails = rememberSwitched.recipientDetails as iGetRecipientsResult;
			// state = await this.recipientSelect({state: state});
			// state.transaction.toProfileID = rememberSwitched.profile.id;
			// state.transaction._profile = rememberSwitched.profile;
			// await storeUpdate(PaymentsInterface, state, {replace:true});
		}
	};
	// recipientDestinationSelect = async (profile:iProfileViewFull, updateStore = true) => {
	// 	const $payments = get(PaymentsInterface);
	// 	$payments.transaction.toProfileID = profile.id;
	// 	$payments.transaction._profile = profile;
	// 	if (updateStore) {
	// 		await storeUpdate(PaymentsInterface, $payments, {replace:true});
	// 		await this.payInit();
	// 	}
	// 	return $payments;
	// }
	recipientDestinationSelectClear = async (updateStore = true) => {
		const $payments = get(PaymentsInterface);
		$payments.transaction.toProfileID = 0;
		$payments.transaction._profile = undefined;
		$payments.ui.settings.allowEstimate = false;
		if (updateStore) {
			await storeUpdate(PaymentsInterface, $payments, { replace: true });
		}
		return $payments;
	};
	getDestinationWalletOrigins = async (config: { state?: Payments } = {}) => {
		let { state = get(PaymentsInterface) } = config;
		if (state.uiData.destinationWalletOrigins.length) return { state: state, response: state.uiData.destinationWalletOrigins };
		const response = await fetch.POSTJSONSILENT('getDestinationWalletOrigins', {}, { cache: true, cacheMaxAgeSeconds: 60 * 60 });
		let r: iLookupItem[] = [] as iLookupItem[];
		if (response.ok) {
			const res = await response.json();
			r = res as iLookupItem[];
		}

		if (!config.state) {
			await storeUpdate(PaymentsInterface, state, { replace: true });
		}

		return { state: state, response: r };
	};

	// SPRITZ
	spritzStepModalInit = async () => {
		let state = get(PaymentsInterface);
		state.spritz.ui.stepModal = true;
		state = await this.recipientDestinationsNewTypeInit({ state: state });
		await storeUpdate(PaymentsInterface, state, { replace: true });
	};
	spritzConstruct = async () => {
		await spritzConstruct();
	};
	spritzInstitutionsSearch = async () => {
		await spritzInstitutionsSearch();
	};
	createSpritzUser = async () => {
		let state = get(PaymentsInterface);
		const user = await createSpritzUser();
		if (user && (user.errors === null || user.errors?.length === 0)) {
			// if (String(user.app?.approveDate).startsWith('000')) {
			// 	await recurringModals.message({title: 'Spritz Account Pending Admin Approval', text: 'Your Spritz account is pending approval. Once approved, you will be able to use it as a payment destination.'});
			// }
			await recurringModals.hellobar_success({ open: true, type: 'success', message: 'Your Spritz account is set up, and you can now choose it as your payment destination.' });
			state = await this.recipientDestinationsNewTypeInit({ state: state });
			state.spritz.ui.stepModal = false;
			await storeUpdate(PaymentsInterface, state, { replace: true });
		}
	};
	refreshSpritzUser = async (config: { appID?: number; purgeCache?: boolean } = {}) => {
		let { appID = 0, purgeCache = false } = config;
		await refreshSpritzUser({ AppId: appID, slientRefresh: true, purgeCache: purgeCache });
	};
	spritzDestinationName = async () => {
		const ss = await spritzDestinationName();
	};
	spritzInstitutionSelected = async () => {
		const $payments = get(PaymentsInterface);
		const institutionObject = $payments.spritz.spritzConstructor.institutions.find((i) => i.ID == $payments.spritz.spritzConstructor.institutiontID) ?? ({} as iDataItem);
		$payments.spritz.spritzConstructor.institutionSelected = institutionObject;
		await storeUpdate(PaymentsInterface, $payments, { replace: true });
	};

	// MISCELLANEOUS
	availableNetworks = async (coinCode: string) => {
		if (!coinCode) return;
		const _Accounts = new Accounts();
		const $payments = get(PaymentsInterface);
		$payments.uiData._availableNetworksLoading = true;
		await storeUpdate(PaymentsInterface, $payments, { replace: true });
		const response = await _Accounts.availableNetworks(coinCode, false);
		if (response) {
			response.sort((a, b) => {
				const aIsDefault = a.isDefault ?? false;
				const bIsDefault = b.isDefault ?? false;

				if (aIsDefault && !bIsDefault) return -1;
				if (!aIsDefault && bIsDefault) return 1;
				return a.title.localeCompare(b.title);
			});
			$payments.uiData.availableNetworks = response;
		}
		$payments.uiData._availableNetworksLoading = false;
		await storeUpdate(PaymentsInterface, $payments, { replace: true });
		return response;
	};
}
export const PaymentsInterface = writable(new Payments());

export const SourceDestinationProcess = async (config: { state?: Payments } = {}) => {
	let { state = get(PaymentsInterface) } = config;
	const payments = new Payments();

	if (state.ui.wizardType === eWizardType.Transfer) {
		if (state.transaction.fromAccountID && state.transaction.toAccountID) {
			state.ui.settings.allowEstimate = true;
			state.ui.settings.availableAssets = await payments.extractAssets();
			state = await payments.availableExchangeProviders({ state: state });
			state = await payments.changeCoinCurrency({ state: state });

			if (state.transaction.fromAmount !== null) {
				state = (await payments.estimateAmount({ state: state, initial: true, allowEmpty: false }))?.state;
			}
		}
	} else if (state.ui.wizardType === eWizardType.Pay) {
		const recipients = await recipientsGet({ cache: true, cacheMaxAgeSeconds: 60 * 3, forceNewCache: false });
		state.recipients = recipients.recipients;
	} else if (state.ui.wizardType === eWizardType.Invoices) {
		if (state.recipient.id && state.transaction.toProfileID) {
			const r = await payments.estimateAmount({ state: state });
			state = r.state;
		}
	}

	if (!config.state) {
		await storeUpdate(PaymentsInterface, state, { replace: true });
	}
	return state;
};

export const initWizardType = async (config: { fresh?: boolean; type?: eWizardType } = {}) => {
	let { fresh = true } = config;
	console.log('init wizard type');
	const payments = new Payments();
	await payments.recipientDestinationFormClear();
	const $payments = get(PaymentsInterface);
	let freshPayments = fresh ? new Payments() : $payments;
	freshPayments.ui.wizardType = config.type ?? $payments.ui.wizardType;
	freshPayments.ui.wizardTypeLoading = true;
	await storeUpdate(PaymentsInterface, freshPayments, { replace: true });

	if (freshPayments.ui.wizardType === eWizardType.Invoices) {
		const invoiceID = getParam('id');
		if (invoiceID) {
			freshPayments.transaction.invoicePublicURL = invoiceID;
		}
		freshPayments = await $payments.invoices.loadInvoices({ state: freshPayments, purgeCache: true });
		freshPayments.transaction.fromAccountID = 0;
		freshPayments.ui.settings.paymentWizard.ignoreRecipient = false;
	} else {
		freshPayments.transaction.fromAccountID = $payments.transaction.fromAccountID;
		freshPayments.ui.settings.paymentWizard.ignoreRecipient = $payments.ui.settings.paymentWizard.ignoreRecipient;
	}

	freshPayments = await payments.accountsInit(undefined, freshPayments);

	freshPayments.ui.wizardTypeLoading = false;
	await storeUpdate(PaymentsInterface, freshPayments, { replace: true });
};

export const PaymentsIntefraceClear = async () => {
	await storeUpdate(PaymentsInterface, new Payments(), { replace: true });
};

export class PaymentsUIMicroClass {
	changeDirectionLoading = false;
	estimateLongLoadMessageShown = false;
	invoicePreparingLoading = false;

	quickPay = {
		allowEnterDestinationName: false
	};
}
export const PaymentsUIMicro = writable(new PaymentsUIMicroClass());

class newRecipientClass implements iAddress {
	id = -1;
	name = '';
	company = '';
	address1 = '';
	address2 = '';
	city = '';
	state = '';
	zip = '';
	country = '';
	phone = '';
	accountingVendor = '';
	accountingCategory = ''; // -1 new record
	emailAddress = '';
	ein = '';
	bankCompanyType = 0;
	bankAccountType = 0;
	bankCurrency = 'USD';
	bankFirstName = '';
	bankLastName = '';
	bankAccountNum = '';
	bankRoutingNum = '';
	bankSwiftBic = '';
	bankCountry = '';
	categoryID = 0;
	typeID = 1;
	triggerID = 0;
	linkedCustomerID = 0;
	status = 2;
	accountingVendorNewName = '';
	accountingCategoryNewName = '';
	lastTransactionDt = '';
	profiles = [];
	profilesFull = [];
	receipt = [];
	tag = '';
}

export const NewRecipient = writable(new newRecipientClass());

class NewProfileMethod implements iProfileViewFull {
	id = -1;
	type = 1; // None = 0 Wallet = 1 Exchange = 2 BitPay = 4 Withdraw = 5 BitRefill = 6
	segment = 1; // None = 0 Vendor = 1 Income = 2 Bank = 3 Wire = 4 GiftCard = 5 DebitCard = 6
	name = '';
	toAddress = '';
	description = '';
	addressID = 0;
	publicAddressID = 0;
	withdrawApiKey = '';
	withdrawBankName = '';
	withdrawAppID = 0;
	lastTransaction = '';
	lastAmount = 0;
	addressName = '';
	publicAddressName = '';
	withdrawExchangeID = 0;
	withdrawBankID = '';
	withdrawProxy = '';
	createDate = new Date().toUTCString();
	locked = false;
	bankSettings = {} as iBankSettings;
	withdrawSecretKeyID = '';
	isClone = false;
	recipient = {} as iAddress;
	availableExchangeProviderType = {} as iLookupItem2;
	destinationTransactionNote = '';
	toCoinCode = '';
	preferredNetwork = '';
	fiatLimit7Day = 0;
	fiatLimit30Day = 0;
	Anonymous = 0;
	exchangeDelay = 0;
	exchangeSplit = 0;
	accountingCompanySale = '';
	accountingCompanySaleProxyID = 0;
	preferredExchangeProviderAppID = 0;
	preferredExchangeProviderType = 0;
	destinationWalletOriginID = 0;
	incomingWallet = ''; // customer mapping (manual mapping from transactions, not used in wizard)
	status = eStatus.NewAdded;
	active = true; // will make profile active // 0 is deactivated
	_dynamicWallet = false;
}

export const NewProfile = writable(new NewProfileMethod());

const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();

const PMO_transactionSettings = {
	transferEstimate: {} as tEstimateTransactionResult,
	fromAccount: {} as iAccountView3,
	toAccount: {} as iAccountView3,
	feesConfirmed: false
};

class CreateTransactionConfig {
	resetPrefill? = false;
	confirmedFiatAmountByUser? = 0;
	confirmedCoinAmountByUser? = 0;
}

class PaymentMethodsObjects {
	objects = {
		transactionSettings: PMO_transactionSettings,
		estimate: {
			includeETA: false,
			includeNetworks: false
		},
		accounts: [] as AddressBook.account[],
		fromAccounts: [] as AddressBook.account[],
		toAccounts: [] as AddressBook.account[],
		availableAssets: [] as Array<{ text: string; value: string; value2: string }>,
		recipients: [] as iAddress[],
		modal: {
			open: false,
			title: '',
			text: '',
			type: 'success'
		},
		authOpen: false,
		transactionConfirmationData: {} as iCreateTransactionResult & typeof PMO_transactionSettings,
		apps: [] as AddressBook.app[],
		selectedApp: {} as AddressBook.app,
		withdrawAppID: 0,
		withdrawalApps: [] as AddressBook.app[],
		wireApps: [] as AddressBook.app[],
		exchangeTypes: {
			exchangeTypes: [] as Array<iLookupItem>,
			exchangeProviders: [] as Array<iLookupItem>,
			directRoute: false
		} as tAvailableExchangeProvidersResult,
		destinationWalletOrigins: [] as iDataItem[]
	};
}

class PaymentMethods extends PaymentMethodsObjects {
	_permissions = get(permissions);
	// ui = {
	// 	startingType: 0,
	// 	wizardType: eWizardType.Transfer,
	// 	wizardStep: 1,
	// 	wizardSkipSteps: [] as number[],
	// 	wizardGlobalStepsBar: 1, // used for visual step bar on wizard top, steps are slightly altered
	// 	transactionSuccess: false,
	// 	wizardTitle: '',
	// 	wizardSubtitle: '',
	// 	wizardActionText: 'Continue',
	// 	wizardCloseText: 'Cancel',
	// 	wizardStepsBar: {
	// 		initial: [
	// 			{ text: 'Transfer', value: eWizardType.Transfer, icon: 'exchange', title: 'Transfer' },
	// 			{ text: 'Pay', value: eWizardType.Pay, icon: 'bolt', title: 'Pay Someone' },
	// 			{ text: 'Withdraw', value: eWizardType.Withdraw, icon: 'bank', title: 'Withdraw', visibility: false }
	// 		],
	// 		transfer: [
	// 			{ text: 'Sending Amount', value: 1 },
	// 			{ text: 'Receiving Amount', value: 2 }
	// 		]
	// 	},
	// 	enableModifyDirection: true,
	// 	showDoneButton: false, // used to save recipient or profile and not continue wizard steps (appears top right of wizard)
	// 	doneButtonFunction: undefined as (() => Promise<void>) | undefined,
	// 	amountFormat: '',
	// 	selectDestination: false,
	// 	editFromDestination: false,
	// 	newRecipient: false,
	// 	editRecipient: false,
	// 	editRecipientBank: false,
	// 	newRecipientBank: false,
	// 	newRecipientAccounting: false,
	// 	newRecipientDetails: false,
	// 	allowAccounting: false,
	// 	profileSetRecipientUpdate: false,
	// 	ignoreRecipient: false, // one-time payment
	// 	warnAutomaticNetworkSelect: false,
	// 	newProfile: false,
	// 	editProfile: false,
	// 	newProfileAdvanced: false,
	// 	profileAvailableNetworks: [],
	// 	profileLimitType: 0,
	// 	balanceConvertedToWorkingCoin: '',
	// 	enterDynamicWalletAddress: false,
	// 	dynamicWalletAddress: '',
	// 	accountsNeedsReloading: false,
	// 	isInvoice: false,
	// 	isSpritz: false,
	// 	allowCreateTransaction: false,

	// 	transactionSettings: {
	// 		allowedRetries: [
	// 			{ text: 'No Retries', value: 1 },
	// 			{ text: 1, value: 2 },
	// 			{ text: 2, value: 3 },
	// 			{ text: 3, value: 4 },
	// 			{ text: 4, value: 5 },
	// 			{ text: 5, value: 6 },
	// 			{ text: 'Many (retry for 5 hours)', value: 600 }
	// 		]
	// 	}
	// };

	transactionInput: iCreateTransactionPayload = {
		allowedSlippage: 0.1,
		authentication_atempt: 0,
		authentication: {},
		fromAccountID: 0,
		toAccountID: 0,
		toProfileID: 0,
		toAddress: '',
		toNetwork: '', // alternative networks (override in case of destination wallets)
		coinCurrency: {
			coinCode: '',
			network: ''
		},
		fromCoin: {
			coinCode: '',
			network: ''
		},
		toCoin: {
			coinCode: '',
			network: ''
		},
		estimateID: '',
		direction: 1,
		gurantee: false,
		fromAmount: null,
		toAmount: null,
		prefill: undefined,
		speed: 3,
		fees: 0,
		feeType: undefined,
		receipt: [] as iInvoiceV2Item[],
		invoicePublicURL: '',
		wireNote: '',
		frequency: undefined,
		executeDate: undefined,
		exchangeProviderType: 0,
		exchangeProviderAppID: 0,

		allowedFiatLoss: 0, // given loss from server + slippage $ amount
		allowedRetries: 1,
		largeAmountDirective: eLargeAmountDirective.None,
		startRecovery: false,

		_convertedSlippageToAmount: 0
	};

	recipient = {
		name: '',
		id: -1,
		data: {} as iGetRecipientsResult & { receipt?: any[] }
	} satisfies tPaymentMethodsRecipient;

	profile = {
		data: {} as iProfileViewFull,
		id: 0
	};
}

const getWizardApps = async (forcePull = false) => {
	const $payments = get(PaymentsInterface);
	const apps = await getApps(forcePull);
	if (!apps.length) return undefined;
	const bankWithdrawalApps = apps.filter((i: any) => i.withdrawAvailable);
	const wireApps = apps.filter((i: any) => i.wireAvailable);
	// multiUpdateStore.store = PaymentsInterface;
	// multiUpdateStore.set = [
	// 	{ object: 'ui.settings.apps', value: apps },
	// 	// { object: 'objects.withdrawalApps', value: bankWithdrawalApps },
	// 	// { object: 'objects.wireApps', value: wireApps }
	// ];
	// await multiUpdateStore.update();
	$payments.ui.settings.apps = apps;
	await storeUpdate(PaymentsInterface, $payments, { replace: true });
	return { apps, bankWithdrawalApps, wireApps };
};

const createSpritzUser = async () => {
	// const _SpritzApp = get(SpritzApp);
	const $payments = get(PaymentsInterface);
	const _SpritzApp = $payments.spritz;
	// const _accountInformation = get(accountInformation);
	// _accountInformation.emailAddress = 'xishnik19+3@yahoo.com';

	let payload = {
		Email: _SpritzApp.spritzConstructor.accountEmail
	};
	if (_SpritzApp.spritzConstructor.linkExisting && _SpritzApp.spritzConstructor.linkExistingCode) {
		payload['useExisting'] = true;
		payload['otp'] = _SpritzApp.spritzConstructor.linkExistingCode.trim();
	}

	const response = await fetch.POSTJSONSILENT('createSpritzUser', payload, { cache: true, cacheMaxAgeSeconds: 10 });
	let spritzRes: iSaveAppResult | undefined = undefined;
	if (response.ok) {
		const res: iSaveAppResult = await response.json();
		spritzRes = res;
	}
	return spritzRes;
};

const getSpritzApps = async (config: { apps?: AddressBook.app[]; forcePull?: boolean } = {}) => {
	const { apps = config.apps ?? (await getWizardApps(config.forcePull)), forcePull = false } = config;

	const spritzApps = Array.isArray(apps) ? (apps?.filter((i) => i.provider === eNetworkProvider.Spritz) ?? []) : (apps?.apps?.filter((i) => i.provider === eNetworkProvider.Spritz) ?? []);
	for (let i in spritzApps) {
		if (spritzApps[i].providerSpritzData?.id) {
			spritzApps[i]['_providerSpritzDataID'] = spritzApps[i].providerSpritzData.id;
			spritzApps[i]['_providerSpritzDataEmail'] = spritzApps[i].providerSpritzData.email;
		}
	}
	return spritzApps;
};

// lastKYCCheckDate: Record<number, Date> = {};

const refreshSpritzUser = async (config: { AppId?: number; slientRefresh?: boolean; purgeCache?: boolean } = {}) => {
	let { AppId = 0, slientRefresh = false, purgeCache = false } = config;
	const response = await fetch.POSTJSONSILENT('RefreshSpritzUser', { AppId: AppId }, { cache: true, cacheMaxAgeSeconds: 15, forceNewCache: purgeCache });
	if (response.ok) {
		const $payments = get(PaymentsInterface);
		const res = await response.json();
		const apps = await getSpritzApps({ forcePull: true });
		const timeNow = new Date();
		const _spritzApp = $payments.spritz;
		// this.lastKYCCheckDate[AppId] = timeNow;
		if (res && res.app?.providerSpritzData?.kycComplete) {
			// await getApps(true);
		} else {
			if (!slientRefresh) {
				_spritzApp.ui.kyc.showNotification = true;
				_spritzApp.ui.kyc.kycURL = res.app.providerSpritzData.kycUrl;
				_spritzApp.ui.kyc.appID = AppId;
				windowOpen(res.app.providerSpritzData.kycUrl, '_blank');
				await storeUpdate(PaymentsInterface, $payments, { replace: true });
			}
		}
		return res;
	}
};

const getSpritzBillTypes = async () => {
	const response = await fetch.POSTJSONSILENT('getSpritzBillTypes', {}, { cache: true, cacheMaxAgeSeconds: 60 * 10 });
	if (response.ok) {
		const res = await response.json();
		// for each of list find item and look for Value and captialize letters in the string and put space between words example  Value: "AutoLoan" -> Value: "Auto Loan"
		const billTypes = res.map((item: any) => {
			return {
				...item,
				Value: item.Value.replace(/([A-Z])/g, ' $1').trim()
			};
		});
		return billTypes;
	}
};

const spritzConstruct = async () => {
	const $payments = get(PaymentsInterface);
	const _SpritzApp = $payments.spritz;

	if (!$payments.ui.settings?.apps?.length) {
		const apps = await getSpritzApps();
		$payments.ui.settings.apps = apps ?? ([] as AddressBook.app[]);
	}
	const spritzApps = await getSpritzApps({ apps: $payments.ui.settings.apps });
	_SpritzApp.userData = spritzApps.find((i) => i.id === _SpritzApp.id)?.providerSpritzData ?? ({} as tSpritzAccountData);

	if (!_SpritzApp.spritzConstructor.billTypes.length) {
		_SpritzApp.spritzConstructor.billTypes = await getSpritzBillTypes();
	}
	await storeUpdate(PaymentsInterface, $payments, { replace: true });
	return _SpritzApp;
};

const getSpritzInstitutions = async (searchPhrase: string, billTypeID?: number) => {
	// const _spritzApp = get(SpritzApp);
	const $payments = get(PaymentsInterface);
	const _SpritzApp = $payments.spritz;
	let payload = {
		Keyword: searchPhrase,
		BillType: Number(billTypeID) ?? undefined
	};
	let institutions: Array<iDataItem> = [] as Array<iDataItem>;
	const response = await fetch.POSTJSONSILENT('getSpritzInstitutions', payload, { cache: true, cacheMaxAgeSeconds: 10 });
	if (response.ok) {
		const res = await response.json();
		institutions = res;
	}
	$payments.spritz.spritzConstructor.institutions = institutions;
	$payments.spritz.spritzConstructor.searchedPhrase = searchPhrase;
	await storeUpdate(PaymentsInterface, $payments, { replace: true });
	return institutions;
};

const spritzInstitutionsSearch = async () => {
	const $payments = get(PaymentsInterface);
	const _SpritzApp = $payments.spritz;
	if (_SpritzApp.spritzConstructor.searchPhrase) {
		await getSpritzInstitutions(_SpritzApp.spritzConstructor.searchPhrase, _SpritzApp.spritzConstructor.billTypeID);
	}
};

const getSpritzBillAccounts = async (appID) => {
	const response = await fetch.POSTJSONSILENT('getSpritzBillAccounts', { AppId: appID }, { cache: true, cacheMaxAgeSeconds: 60 * 5 });
	let billAccounts = [];
	if (response.ok) {
		const res = await response.json();
		billAccounts = res;
		await storeUpdate(SpritzApp, { 'spritzConstructor.billAccounts': res }, { replace: false });
	}
	return billAccounts;
};

const spritzSaveProfile = async (_SpritzApp: SpritzAppObject) => {
	const _NewProfile = get(NewProfile);
	_NewProfile.name = _SpritzApp.spritzConstructor.destinationName;
	_NewProfile.status = eStatus.Updated;
	let res;
	const response: Response = await fetch.POSTJSON('saveProfile', {
		data: _NewProfile
	});
	if (response.ok) {
		res = response.json();
	}
	return res;
};

const spritzDestinationName = async () => {
	const $payments = get(PaymentsInterface);
	const _SpritzApp = $payments.spritz;
	const toAddress = _SpritzApp.spritzConstructor.toAddress;
	const toAddressProcess = toAddress ? toAddress.substring(toAddress.length - 4) : '';
	const destName = `${_SpritzApp.spritzConstructor.institutionSelected.Value}${toAddressProcess ? ' (' + toAddressProcess + ')' : ''}`;
	$payments.spritz.spritzConstructor.destinationName = destName;
	await storeUpdate(PaymentsInterface, $payments, { replace: true });
	return destName;
};

const wizardRemoveSpritzApp = async (spritzApp) => {
	const res = await deleteApp(spritzApp);
	let _spritzApps = await this.getSpritzApps(undefined, true);
	const _SpritzApp = get(SpritzApp);
	_SpritzApp.spritzApps = _spritzApps;
	if (!_spritzApps.length) {
		_SpritzApp.ui.step = eSpritzUI.CreateApp;
	} else {
		_SpritzApp.ui.step = eSpritzUI.SelectApp;
	}
	await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
	return res;
};

const spritzUINewApp = async (type) => {
	const _SpritzApp = get(SpritzApp);
	const _PaymentsInterface = get(PaymentsInterface);
	const SpritzDestintations = _PaymentsInterface.recipient.data.recipients[0].profilesFull.filter(
		(i) => i.type === eDestinationTypes.SpritzBill || i.type === eDestinationTypes.SpritzBank || i.type === eDestinationTypes.SpritzCard
	);
	const spritzApps = await this.getSpritzApps(undefined, true);
	_SpritzApp.spritzApps = spritzApps;

	if (spritzApps.length && type !== 'app') {
		_SpritzApp.ui.step = eSpritzUI.SelectApp;
	} else {
		_SpritzApp.ui.step = eSpritzUI.CreateApp;
	}

	await storeUpdate(SpritzApp, _SpritzApp, { replace: true });

	// $SpritzApp.ui.step = eSpritzUI.CreateApp;
};

const spritzBankMode = async () => {
	const _SpritzApp = get(SpritzApp);
	const _PaymentsInterface = get(PaymentsInterface);
	_SpritzApp.ui.step = eSpritzUI.EnterBankingInformation;
	await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
};

// const PaymentsMethods: any = {
// 	objects: {}
// };

export const PaymentsInterfaceOLD = writable(new PaymentMethods());
export const WizardLoading = writable(false);
export const WizardNavigatingInProgress = writable(false);

class invoicePaySupport {
	isInvoice = false;
}
export const InvoicePaySupport = writable(new invoicePaySupport());

export class Payments_OLD extends UI {
	isInvoice = false;
	invoiceInterface: iInvoicesInterface = {} as iInvoicesInterface;
	invoiceObject: iInvoiceV2 = {} as iInvoiceV2;
	invoiceObjectFull: iGetInvoicesResult = {} as iGetInvoicesResult;
	invoiceMatchedRecipient: iAddress = {} as iAddress;

	navigate = async (next = true) => {
		const wizardType = this.wizardType;
		let activeStep = this.wizardStep;

		if (next) {
			goto(`/payments/amount`);
		} else {
		}
	};
	wizardLoading = async (loading: boolean = true, navigating: boolean = false) => {
		await storeUpdate(WizardLoading, loading, { replace: true });
		await storeUpdate(WizardNavigatingInProgress, navigating, { replace: true });
	};

	init = async (keepSources = false, type = 0) => {
		await this.handleType(type, keepSources);
	};

	convertAmount = async (fromAmount: string | number, fromCoinCode: string | number, fromNetwork: string | number, toCoinCode: string | number, toNetwork: string | number) => {
		let res = undefined;
		const response = await fetch.POSTJSONSILENT('convertAmount', { fromAmount, fromCoinCode, fromNetwork, toCoinCode, toNetwork });
		if (response.ok) {
			res = await response.json();
		}
		return res;
	};

	prefillAmount = async (prefill: number) => {
		await this.wizardLoading(true, false);
		const _PaymentsInterface = get(PaymentsInterface);
		if (prefill === 100) {
			_PaymentsInterface.transactionInput.prefill = prefill;
		} else {
			_PaymentsInterface.transactionInput.prefill = 0;
		}
		_PaymentsInterface.transactionInput.fromAmount = null;
		const response = await fetch.POSTJSON('EstimateTransaction', { transaction: _PaymentsInterface.transactionInput });
		if (response.ok) {
			const res: tEstimateTransactionResult = await response.json();
			const decimals = res && res['CoinCurrency'] && res['CoinCurrency']['decimals'] ? res['CoinCurrency']['decimals'] : 2;

			const maxInWallet = res['maxCoinCurrency'];
			const prefilled = Number((maxInWallet * prefill) / 100);

			_PaymentsInterface.transactionInput.fromAmount = round(prefilled, decimals);

			updateStore.store = PaymentsInterface;
			updateStore.object = 'transactionInput';
			updateStore.value = _PaymentsInterface.transactionInput;
			await updateStore.update();
		}
		await this.wizardLoading(false);
	};

	clearPrefill = async () => {
		multiUpdateStore.store = PaymentsInterface;
		multiUpdateStore.set = [{ object: 'transactionInput.prefill', value: undefined }];
		await multiUpdateStore.update();
	};

	handleType = async (type?: number, keepSources = false) => {
		if (type != undefined) {
			await this.resetWizard(type, false, keepSources);
		}
		let _PaymentsInterface = get(PaymentsInterface);
		const _InvoicePaySupport = get(InvoicePaySupport);
		const wizardType = _PaymentsInterface.ui.wizardType;
		_PaymentsInterface.ui.wizardTitle = _PaymentsInterface.ui.wizardStepsBar.initial[wizardType].title;

		const paymentMethods = new PaymentMethods();

		if (keepSources) {
			// will keep source and desctination wallets selected, but only if the same wizard type, on switch it will force clear
			paymentMethods.transactionInput.fromAccountID = _PaymentsInterface.transactionInput.fromAccountID;
			paymentMethods.transactionInput.toAccountID = _PaymentsInterface.transactionInput.toAccountID;
			paymentMethods.recipient = _PaymentsInterface.recipient;
		}

		// reset on switch
		_PaymentsInterface.transactionInput = paymentMethods.transactionInput;
		// HANDLE TYPE REQUIREMENTS

		await storeUpdate(PaymentsInterface, _PaymentsInterface, { replace: true });
		await this.wizardAccounts();
		_PaymentsInterface = get(PaymentsInterface);

		if (wizardType == eWizardType.Transfer) {
			_PaymentsInterface.ui.wizardTitle = 'Transfer';
		} else if (wizardType == eWizardType.Withdraw) {
			_PaymentsInterface.ui.wizardTitle = 'Withdraw To Bank';
			_PaymentsInterface.ui.wizardSubtitle = '';
		} else if (wizardType == eWizardType.Pay) {
			_PaymentsInterface.ui.wizardTitle = 'Pay Someone';
			_PaymentsInterface.ui.wizardSubtitle = '';
			const recipients = await this.recipientsGet();

			// HANDLE INVOICE PAGE EXTRAS
			// const _page = get(page);
			// const params = await getAllParams(true, _page.url.search);

			if (_InvoicePaySupport.isInvoice) {
				this.isInvoice = true;

				this.invoiceInterface = get(InvoicesInterface);
				console.log(this.invoiceInterface);
				console.log(recipients);

				this.invoiceObject = this.invoiceInterface.objects.loadedInvoice?.invoices[0] ? this.invoiceInterface.objects.loadedInvoice?.invoices[0] : ({} as iInvoiceV2);
				this.invoiceObjectFull = this.invoiceInterface.objects.loadedInvoice as iGetInvoicesResult;
				if (Object.keys(this.invoiceObject).length) {
					this.invoiceMatchedRecipient = recipients.recipients.find(
						(i) =>
							i.id === this.invoiceObject.toCustomerID || i.company === this.invoiceObject.toCustomer.company || (this.invoiceObject.toCustomer.name && i.name === this.invoiceObject.toCustomer.name)
					);
					if (this.invoiceMatchedRecipient) {
						_PaymentsInterface.recipient.id = this.invoiceMatchedRecipient.id;
						_PaymentsInterface.recipient.name = this.invoiceMatchedRecipient.name;
					} else {
						_PaymentsInterface.recipient.name = this.invoiceObject.toCustomer.company ? this.invoiceObject.toCustomer.company : this.invoiceObject.toCustomer.name;
						_PaymentsInterface.recipient.id = -1;
						_PaymentsInterface.ui.newRecipient = true;
						let _NewRecipient = get(NewRecipient);
						_NewRecipient = { ..._NewRecipient, ...this.invoiceObject.toCustomer };
						await storeUpdate(NewRecipient, _NewRecipient, { replace: false });
					}
				}
			} else {
				this.isInvoice = false;
			}
			if (this.isInvoice) {
				_PaymentsInterface.ui.isInvoice = true;
				_PaymentsInterface.ui.enableModifyDirection = false;
			}
		}

		// UPDATE STORES
		multiUpdateStore.store = PaymentsInterface;
		multiUpdateStore.set = [
			{ object: 'ui', value: _PaymentsInterface.ui },
			{ object: 'recipient', value: paymentMethods.recipient }
		];
		await multiUpdateStore.update();
	};

	wizardHandleWording = async (_PaymentsInterface?: PaymentMethods) => {
		let savePaymentsInterfaceStore = false;
		if (_PaymentsInterface === undefined) {
			_PaymentsInterface = get(PaymentsInterface);
			savePaymentsInterfaceStore = true;
		}

		_PaymentsInterface.ui.wizardActionText = 'Continue';
		if (
			!_PaymentsInterface.ui.ignoreRecipient &&
			(_PaymentsInterface.ui.editProfile || _PaymentsInterface.ui.newProfile || _PaymentsInterface.ui.newRecipient || _PaymentsInterface.ui.editRecipient || _PaymentsInterface.ui.editRecipientBank)
		) {
			if (_PaymentsInterface.transactionInput.fromAccountID) {
				_PaymentsInterface.ui.wizardActionText = 'Save & Continue';
			} else {
				_PaymentsInterface.ui.wizardActionText = 'Save';
			}
		} else if (_PaymentsInterface.ui.wizardType == eWizardType.Transfer && _PaymentsInterface.ui.wizardStep == 3 && !_PaymentsInterface.ui.transactionSuccess) {
			_PaymentsInterface.ui.wizardActionText = 'Transfer Now';
		} else if (_PaymentsInterface.ui.wizardType == eWizardType.Pay && _PaymentsInterface.ui.wizardStep == 4 && !_PaymentsInterface.ui.transactionSuccess) {
			_PaymentsInterface.ui.wizardActionText = 'Pay Now';
		} else if (_PaymentsInterface.ui.wizardStep == 4 && !_PaymentsInterface.ui.transactionSuccess) {
			_PaymentsInterface.ui.wizardActionText = 'Continue';
		} else if (_PaymentsInterface.ui.transactionSuccess) {
			_PaymentsInterface.ui.wizardActionText = 'New Transaction';
			if (_PaymentsInterface.ui.isInvoice) {
				_PaymentsInterface.ui.wizardActionText = 'Close';
			}
		} else if (_PaymentsInterface.ui.isSpritz) {
			const _SpritzApp = get(SpritzApp);
			if (_SpritzApp.ui.step === eSpritzUI.EditProfile) {
				_PaymentsInterface.ui.wizardActionText = 'Save & Continue';
			} else {
				_PaymentsInterface.ui.wizardActionText = 'Continue';
			}
		} else {
			_PaymentsInterface.ui.wizardActionText = 'Continue';
		}

		if (savePaymentsInterfaceStore) {
			await storeUpdate(PaymentsInterface, _PaymentsInterface, { replace: true });
		}

		return _PaymentsInterface;
	};

	navigateOLD = async (next = true) => {
		let _PaymentsInterface: PaymentMethods = get(PaymentsInterface);
		const wizardType = _PaymentsInterface.ui.wizardType;
		let activeStep = _PaymentsInterface.ui.wizardStep;
		let proceed = true;
		let keepStep = false;
		let estimate: tEstimateTransactionResult = _PaymentsInterface.objects.transactionSettings.transferEstimate;

		await this.wizardLoading(true, true);

		_PaymentsInterface.ui.showDoneButton = false;
		_PaymentsInterface.ui.doneButtonFunction = undefined;
		_PaymentsInterface.ui.enterDynamicWalletAddress = false;
		_PaymentsInterface.ui.enableModifyDirection = true;

		_PaymentsInterface = await this.wizardHandleWording(_PaymentsInterface);

		debugger;
		if (next) {
			if (_PaymentsInterface.ui.transactionSuccess) {
				if (_PaymentsInterface.ui.isInvoice) {
					return await goto('/invoices');
				} else {
					await this.resetWizard(_PaymentsInterface.ui.wizardType);
					return await this.stopNavigate();
				}
			} else if (
				((wizardType === eWizardType.Transfer && activeStep === 3) || (wizardType === eWizardType.Pay && activeStep === 4)) &&
				!_PaymentsInterface.objects.exchangeTypes.directRoute &&
				!_PaymentsInterface.objects.exchangeTypes.exchangeTypes.length
			) {
				return await this.stopNavigate();
			}

			/* /////////////////////////////////// */
			/* DIRECTION SPECIFIC STEPS PROCESSING */
			/* /////////////////////////////////// */

			switch (wizardType) {
				case eWizardType.Transfer:
					// TRANSFER
					if (activeStep == 1) {
						//_PaymentsInterface.ui.wizardStep = 2;
						const coin = _PaymentsInterface.transactionInput.coinCurrency.coinCode;
						if (coin) {
							_PaymentsInterface.ui.amountFormat = `currency-${coin}`;
						}
						_PaymentsInterface.objects.availableAssets = await this.extractAssets();
					} else if (activeStep == 2) {
						debugger;
						await this.wizardLoading(true, true);
						const availableExchangeProvidersInput = {
							fromCoinCode: _PaymentsInterface.transactionInput.fromCoin.coinCode,
							fromNetwork: _PaymentsInterface.transactionInput.fromCoin.network,
							toCoinCode: _PaymentsInterface.transactionInput.toCoin.coinCode,
							toNetwork: _PaymentsInterface.transactionInput.toCoin.network,
							fromAccountID: _PaymentsInterface.transactionInput.fromAccountID,
							toAccountID: _PaymentsInterface.transactionInput.toAccountID,
							direction: _PaymentsInterface.transactionInput.direction
						};

						_PaymentsInterface = await this.availableExchangeProviders(availableExchangeProvidersInput);
						estimate = await this.estimateAmount(false, true);
						await this.wizardLoading(false);
						if (!estimate || !estimate.toAmount) return;

						_PaymentsInterface.objects.transactionSettings.transferEstimate = estimate;
						_PaymentsInterface.transactionInput.fees = estimate.fromFeesFiat;
						if (estimate && estimate.feeConfirmations && estimate.feeConfirmations.result == 'fail') {
							proceed = false;
							modal.modalKind = 'error';
							modal.modalOpen = true;
							modal.modalTitle = estimate.feeConfirmations.message;
							modal.create();
							return;
						}
					} else if (activeStep == 3) {
						await this.wizardLoading(true, true);
						const availableExchangeProvidersInput = {
							fromCoinCode: _PaymentsInterface.transactionInput.fromCoin.coinCode,
							fromNetwork: _PaymentsInterface.transactionInput.fromCoin.network,
							toCoinCode: _PaymentsInterface.transactionInput.toCoin.coinCode,
							toNetwork: _PaymentsInterface.transactionInput.toCoin.network,
							fromAccountID: _PaymentsInterface.transactionInput.fromAccountID,
							toAccountID: _PaymentsInterface.transactionInput.toAccountID,
							direction: _PaymentsInterface.transactionInput.direction
						};
						await this.wizardLoading(false);
						if (!estimate) {
							return await this.stopNavigate();
						}
						if (estimate && estimate.feeConfirmations && estimate.feeConfirmations.result == 'confirm' && !_PaymentsInterface.objects.transactionSettings.feesConfirmed) {
							proceed = false;
							modal.modalKind = 'warning';
							modal.modalOpen = true;
							modal.modalTitle = 'Fee Charge Confirmation';
							modal.modalText = `Please confirm a charge of ${FormatString.Currency(estimate.feeConfirmations.needed)} to replenish your Fees Account and complete this transaction.`;
							modal.modalOnSubmit = () => this.confirmFees();
							modal.modalCloseOnSubmit = true;
							modal.modalProps = { width: 450, actionText: 'Confirm & Transfer' };
							modal.create();
							return;
						}
						_PaymentsInterface.objects.transactionSettings.feesConfirmed = false; // reset
						const transfer = await this.createTransaction(false);
						if (!transfer) {
							return await this.stopNavigate();
						}
					}
					break;
				case eWizardType.Pay: {
					// PAY
					if (activeStep == 1) {
						if (!_PaymentsInterface.transactionInput.fromAccountID && !_PaymentsInterface.ui.editRecipient) {
							return await this.stopNavigate();
						}
						const step1 = await this.PAY_process_step1(_PaymentsInterface);
						_PaymentsInterface = step1._PaymentsInterface;
					} else if (activeStep == 2) {
						if (!_PaymentsInterface.transactionInput.fromAccountID) {
							await this.navigate(false);
							return await this.stopNavigate();
						}

						const step2 = await this.PAY_process_step2(_PaymentsInterface, proceed, keepStep);
						_PaymentsInterface = step2._PaymentsInterface;

						proceed = step2.proceed;
						keepStep = step2.keepStep;
					} else if (activeStep == 3) {
						await this.wizardLoading(true, true);
						const availableExchangeProvidersInput = {
							fromCoinCode: _PaymentsInterface.transactionInput.fromCoin.coinCode,
							fromNetwork: _PaymentsInterface.transactionInput.fromCoin.network,
							toCoinCode: _PaymentsInterface.transactionInput.toCoin.coinCode,
							toNetwork: _PaymentsInterface.transactionInput.toCoin.network,
							fromAccountID: _PaymentsInterface.transactionInput.fromAccountID,
							profileID: _PaymentsInterface.profile.id,
							direction: _PaymentsInterface.transactionInput.direction
						};
						_PaymentsInterface = await this.availableExchangeProviders(availableExchangeProvidersInput);
						estimate = await this.estimateAmount(false, true);
						await this.wizardLoading(false);
						if (!estimate || !estimate.toAmount) return await this.stopNavigate();

						const step3 = await this.PAY_process_step3(_PaymentsInterface, estimate, proceed);
						_PaymentsInterface = step3._PaymentsInterface;
						estimate = step3.estimate;
						proceed = step3.proceed;
					} else if (activeStep == 4) {
						_PaymentsInterface.transactionInput.largeAmountDirective = eLargeAmountDirective.None;
						if (!estimate || !estimate.toAmount) return await this.stopNavigate();
						const step4 = await this.PAY_process_step4(_PaymentsInterface, estimate, proceed);
						_PaymentsInterface = step4._PaymentsInterface;
						estimate = step4.estimate;
						proceed = step4.proceed;
					}
					break;
				}
				case eWizardType.Withdraw: {
					// WITHDRAW
					if (activeStep == 1) {
					} else if (activeStep == 2) {
						await this.WITHDRAW_process_step2(_PaymentsInterface);
					} else if (activeStep == 3) {
						await this.wizardLoading(true, true);
						const availableExchangeProvidersInput = {
							fromCoinCode: _PaymentsInterface.transactionInput.fromCoin.coinCode,
							fromNetwork: _PaymentsInterface.transactionInput.fromCoin.network,
							fromAccountID: _PaymentsInterface.transactionInput.fromAccountID,
							toAccountID: _PaymentsInterface.transactionInput.toAccountID,
							profileID: _PaymentsInterface.profile.id
						};
						_PaymentsInterface = await this.availableExchangeProviders(availableExchangeProvidersInput);
						_PaymentsInterface = (await this.WITHDRAW_prepare_step3(_PaymentsInterface))._PaymentsInterface;
						estimate = await this.estimateAmount(true, true);
						await this.wizardLoading(false);
						if (!estimate || !estimate.toAmount) return await this.stopNavigate();
					} else if (activeStep == 4) {
						const step4 = await this.PAY_process_step4(_PaymentsInterface, estimate, proceed);
						_PaymentsInterface = step4._PaymentsInterface;
						estimate = step4.estimate;
						proceed = step4.proceed;
					}
					break;
				}
			}
			if (!proceed) return await this.stopNavigate();
			if (!keepStep) {
				activeStep += 1;
				if (_PaymentsInterface.ui.wizardSkipSteps.includes(activeStep)) {
					activeStep = Math.max(..._PaymentsInterface.ui.wizardSkipSteps) + 1;
				}
			}
		} else {
			// BACK

			_PaymentsInterface.objects.withdrawAppID = 0;
			_PaymentsInterface.objects.withdrawalApps = [];
			_PaymentsInterface.objects.wireApps = [];

			switch (wizardType) {
				case eWizardType.Transfer: {
					if (activeStep == 1) {
						_PaymentsInterface.ui.balanceConvertedToWorkingCoin = '';
					} else if (activeStep === 2) {
						const _PaymentsInterfaceReset = await this.resetWizard(wizardType, true, false);
						_PaymentsInterface.objects = _PaymentsInterfaceReset.objects;
					}
					break;
				}
				case eWizardType.Pay: {
					if (activeStep == 1) {
						/* empty */
					} else if (activeStep == 2) {
						_PaymentsInterface.ui.dynamicWalletAddress = '';
						_PaymentsInterface.ui.profileSetRecipientUpdate = false;

						if (_PaymentsInterface.ui.isSpritz) {
							const existingDestinations = _PaymentsInterface.recipient.data.recipients[0].profilesFull?.filter((i) => i.active);
							const _SpritzApp = get(SpritzApp);
							if (_SpritzApp.ui.step !== eSpritzUI.SpritzEnterAccount) {
								_SpritzApp.spritzConstructor.billTypeID = -1;
								_SpritzApp.spritzConstructor.institutiontID = '';
								_SpritzApp.spritzConstructor.searchPhrase = '';
								_SpritzApp.spritzConstructor.searchedPhrase = '';
								_SpritzApp.spritzConstructor.institutions = [];
								_SpritzApp.spritzConstructor.institutionSelected = {} as iDataItem;
							}
							_SpritzApp.spritzConstructor.toAddress = '';
							_SpritzApp.spritzConstructor.linkExistingCode = '';

							if (_SpritzApp.ui.step === eSpritzUI.SelectApp && existingDestinations.length) {
								_SpritzApp.ui.step = eSpritzUI.SelectProfile;
								await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
								return await this.stopNavigate();
							} else if (_SpritzApp.ui.step === eSpritzUI.EditProfile) {
								_SpritzApp.ui.step = eSpritzUI.SelectProfile;
								await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
								await this.wizardHandleWording();
								return await this.stopNavigate();
							} else if (_SpritzApp.ui.step === eSpritzUI.CreateApp && _SpritzApp.spritzApps.length) {
								_SpritzApp.ui.step = eSpritzUI.SelectApp;
								await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
								return await this.stopNavigate();
							} else if (_SpritzApp.ui.step === eSpritzUI.SelectSpritzPayType) {
								_SpritzApp.ui.step = eSpritzUI.SelectApp;
								await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
								return await this.stopNavigate();
							} else if (_SpritzApp.ui.step === eSpritzUI.SpritzEnterAccount) {
								_SpritzApp.ui.step = eSpritzUI.SelectSpritzPayType;
								await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
								return await this.stopNavigate();
							} else if (_SpritzApp.ui.step === eSpritzUI.EnterBankingInformation) {
								_SpritzApp.ui.step = eSpritzUI.SelectSpritzPayType;
								await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
								return await this.stopNavigate();
							} else if (_SpritzApp.ui.step === eSpritzUI.LinkAccountEnterCode) {
								_SpritzApp.ui.step = eSpritzUI.CreateApp;
								await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
								return await this.stopNavigate();
							} else {
								await storeUpdate(SpritzApp, new SpritzAppObject(), { replace: true });
								_PaymentsInterface.ui.isSpritz = false;
							}
						}

						if (_PaymentsInterface.ui.editFromDestination) {
							// EDIT FROM SELECT DESTINATION
							_PaymentsInterface.ui.editFromDestination = false;
							if (_PaymentsInterface.ui.editRecipientBank) {
								// if (_PaymentsInterface.profile.data?.type == eDestinationTypes.Withdraw) {
								// 	const genericWire = await createWyreUser();
								// 	_PaymentsInterface.objects.withdrawalApps = genericWire;
								// }
								_PaymentsInterface.ui.editRecipient = false;
								_PaymentsInterface.ui.editRecipientBank = false;
							} else {
								_PaymentsInterface.ui.editRecipient = false;
								_PaymentsInterface.ui.newRecipient = false;
								_PaymentsInterface.ui.selectDestination = true;
								_PaymentsInterface.ui.newProfile = false;
								_PaymentsInterface.ui.editProfile = false;
								_PaymentsInterface.profile.id = 0;
								await this.resetNewProfile();
							}
							await this.recipientGet(_PaymentsInterface.recipient.id);
							keepStep = true;
						} else if (_PaymentsInterface.ui.editProfile) {
							//IF EDIT PROFILE
							_PaymentsInterface.ui.newProfile = false;
							_PaymentsInterface.ui.editProfile = false;
							_PaymentsInterface.ui.selectDestination = true;
							await this.resetNewProfile();
							keepStep = true;
						} else if (_PaymentsInterface.ui.enterDynamicWalletAddress) {
							_PaymentsInterface.ui.enterDynamicWalletAddress = false;
							_PaymentsInterface.ui.selectDestination = true;
							keepStep = true;
						} else {
							_PaymentsInterface.ui.wizardTitle = 'Pay Someone';
							_PaymentsInterface.ui.wizardSubtitle = '';
							await this.resetNewProfile();

							if (_PaymentsInterface.recipient.id == -1) {
								// NEW RECIPIENT CANCELLED
								_PaymentsInterface.recipient.name = '';
							}
							if (_PaymentsInterface.ui.ignoreRecipient) {
								// QUICK PAYMENT BACK
								_PaymentsInterface.recipient.name = '';
							}
							await this.resetNewRecipient();
							if (_PaymentsInterface.ui.newProfile && !_PaymentsInterface.ui.ignoreRecipient) {
								// GOES BACK TO PROFILE SELECT // if new profile screen
								if (!_PaymentsInterface.ui.ignoreRecipient && isSafe(() => _PaymentsInterface.recipient.data.recipients[0].profilesFull?.filter((i) => i.active).length)) {
									keepStep = true;
								}
								await this.resetNewProfile();
							}
							_PaymentsInterface.ui.selectDestination = _PaymentsInterface.ui.newProfile ? true : false;

							if (_PaymentsInterface.ui.selectDestination && !_PaymentsInterface.ui.ignoreRecipient) {
								await this.recipientGet(_PaymentsInterface.recipient.id);
							} else {
								await this.recipientsGet();
							}

							_PaymentsInterface.profile.id = 0;
							_PaymentsInterface.profile.data = {} as iProfileViewFull;
							_PaymentsInterface.ui.newProfile = false;
							_PaymentsInterface.ui.editProfile = false;
							_PaymentsInterface.ui.newProfileAdvanced = false;
							_PaymentsInterface.ui.profileAvailableNetworks = [];
							_PaymentsInterface.ui.newRecipient = false;
							_PaymentsInterface.ui.editRecipient = false;
							_PaymentsInterface.ui.newRecipientBank = false;
							_PaymentsInterface.ui.newRecipientAccounting = false;
							_PaymentsInterface.ui.newRecipientDetails = false;
							_PaymentsInterface.ui.ignoreRecipient = false;
						}
					} else if (activeStep == 3) {
						_PaymentsInterface.ui.dynamicWalletAddress = '';
						_PaymentsInterface.profile.id = _PaymentsInterface.profile.id ?? 0;
						_PaymentsInterface.profile.data = {} as iProfileViewFull;
						_PaymentsInterface.ui.newProfile = _PaymentsInterface.ui.ignoreRecipient;
						_PaymentsInterface.ui.newProfileAdvanced = false;
						_PaymentsInterface.ui.selectDestination = !_PaymentsInterface.ui.ignoreRecipient;
						_PaymentsInterface.ui.profileSetRecipientUpdate = false;

						if (_PaymentsInterface.ui.isSpritz) {
							const goToStep = eSpritzUI.SelectProfile;
							await storeUpdate(SpritzApp, { 'ui.step': goToStep }, { replace: false });
						}

						await this.resetTransactionInput(true);

						//let recipients = await this.recipientsGet();
						await this.recipientGet(_PaymentsInterface.recipient.id);
						// if (recipients) {
						//     _PaymentsInterface.objects.recipients = recipients.recipients;
						// }
					} else if (activeStep == 4) {
						// _PaymentsInterface.ui.wizardActionText = 'Continue';
					}
					break;
				}
			}

			if (!proceed) {
				return await this.stopNavigate();
			}
			if (!keepStep) {
				activeStep -= 1;
			}
			if (_PaymentsInterface.ui.wizardSkipSteps.includes(activeStep)) {
				_PaymentsInterface.ui.wizardSkipSteps = removeItemFromArray(_PaymentsInterface.ui.wizardSkipSteps, activeStep);
				activeStep = Math.max(..._PaymentsInterface.ui.wizardSkipSteps) - 1;
			}
			if (activeStep < 1) {
				activeStep = 1;
			}
		}

		_PaymentsInterface.ui.wizardStep = activeStep;

		let wizardGlobalStepsBar = activeStep;
		if (wizardGlobalStepsBar == 2 && _PaymentsInterface.ui.editRecipient) {
			wizardGlobalStepsBar = 1;
		}
		_PaymentsInterface.ui.wizardGlobalStepsBar = wizardGlobalStepsBar;
		console.log(_PaymentsInterface.objects);

		/* /////////////////////////////////////// */
		/* NON-DIRECTION SPECIFIC STEPS PROCESSING */
		/* /////////////////////////////////////// */

		switch (wizardType) {
			case eWizardType.Pay: {
				// PAY
				// PREPARE STEP 3
				if (activeStep === 3) {
					const selectedProfile = _PaymentsInterface.profile.data;
					if (selectedProfile.type === eDestinationTypes.Wallet || selectedProfile.type === eDestinationTypes.Withdraw) {
						_PaymentsInterface.transactionInput.direction = 1; // cryto wallet transactions to sending direction
					} else {
						let setPayDirection = 2;
						// if (selectedProfile.type === eDestinationTypes.Wire && selectedProfile.segment === eProfileSegments.Bank && _PaymentsInterface.transactionInput.fromCoin.coinCode !== 'USDC') {
						// 	// IF BANK WITHDRAWAL and not source USDC then force direction to "sending amount"
						// 	setPayDirection = 1;
						// 	_PaymentsInterface.ui.enableModifyDirection = false;
						// }
						_PaymentsInterface.transactionInput.direction = setPayDirection; // force default to "receiving amount" in Pay someone case
					}

					if (_PaymentsInterface.ui.isInvoice) {
						_PaymentsInterface.ui.enableModifyDirection = false;
						_PaymentsInterface.transactionInput.direction = 2;
					}
				}
				break;
			}
			case eWizardType.Withdraw: {
				// WITHDRAW
				// PREPARE STEP 2
				if (activeStep === 2) {
					await this.WITHDRAW_prepare_step2(_PaymentsInterface);
				}
				if (activeStep === 3) {
					await this.WITHDRAW_prepare_step3(_PaymentsInterface);
				}
			}
		}
		// AMOUNT SCREEN CHECK EXCHANGE TYPES BEFOREHAND
		if (wizardType !== eWizardType.Withdraw && activeStep === 2) {
			const availableExchangeProvidersInput: availableExchangeProvidersInput = {
				fromCoinCode: _PaymentsInterface.transactionInput.fromCoin.coinCode,
				fromNetwork: _PaymentsInterface.transactionInput.fromCoin.network,
				toCoinCode: _PaymentsInterface.transactionInput.toCoin.coinCode,
				toNetwork: _PaymentsInterface.transactionInput.toCoin.network,
				fromAccountID: _PaymentsInterface.transactionInput.fromAccountID
			};
			if (_PaymentsInterface.profile.id) {
				availableExchangeProvidersInput.profileID = _PaymentsInterface.profile.id;
			} else {
				availableExchangeProvidersInput.toAccountID = _PaymentsInterface.transactionInput.toAccountID;
			}
			_PaymentsInterface = await this.availableExchangeProviders(availableExchangeProvidersInput);
		}

		_PaymentsInterface = await this.wizardHandleWording(_PaymentsInterface);

		await this.wizardLoading(false, false);

		multiUpdateStore.store = PaymentsInterface;
		multiUpdateStore.set = [
			{ object: 'ui', value: _PaymentsInterface.ui },
			{ object: 'profile', value: _PaymentsInterface.profile },
			{ object: 'objects', value: _PaymentsInterface.objects }
		];
		await multiUpdateStore.update();
	};

	stopNavigate = async () => {
		const _PaymentsInterface = get(PaymentsInterface);
		await storeUpdate(PaymentsInterface, _PaymentsInterface, { replace: true });
		await this.wizardLoading(false, false);
		return false;
	};

	/* /////////////////////////// */
	/* INDIVIDUAL STEPS PROCESSING */
	/* /////////////////////////// */
	PAY_process_step1 = async (_PaymentsInterface: PaymentMethods) => {
		_PaymentsInterface.ui.wizardTitle = 'Payment to';
		if (_PaymentsInterface.recipient.name) {
			_PaymentsInterface.ui.wizardSubtitle = _PaymentsInterface.recipient.name;
		}

		_PaymentsInterface.profile.id = 0;
		_PaymentsInterface.profile.data = {} as iProfileViewFull;
		_PaymentsInterface.ui.newProfile = false;
		_PaymentsInterface.ui.newRecipientBank = false;
		_PaymentsInterface.ui.newRecipientAccounting = false;
		_PaymentsInterface.ui.selectDestination = false;

		_PaymentsInterface.ui.isSpritz = false;

		await this.getDestinationWalletOrigins();

		if (_PaymentsInterface.ui.ignoreRecipient) {
			_PaymentsInterface.ui.newProfile = true;
			_PaymentsInterface.ui.newRecipient = false;
			_PaymentsInterface.ui.wizardTitle = 'Quick Pay';
		} else {
			if (_PaymentsInterface.recipient.id == -1) {
				_PaymentsInterface.ui.newRecipient = true;
			}

			const recipient = await this.recipientGet(_PaymentsInterface.ui.newRecipient ? -1 : _PaymentsInterface.recipient.id);
			// const recipientExists = recipient && recipient.recipients && recipient.recipients.length;
			let activeProfiles: iProfileViewFull[] = [];
			if (recipient?.recipients?.length) {
				if (recipient.recipients[0].tag === 'spritz') {
					_PaymentsInterface.ui.isSpritz = true;
					await this.PAY_SPRITZ_process_step1(_PaymentsInterface, recipient);
				}

				activeProfiles = recipient.recipients[0].profilesFull.filter((i) => i.active);
				if (activeProfiles.length === 1) {
					_PaymentsInterface.profile.id = activeProfiles[0].id;
				}
			}

			if (this.isInvoice) {
				if (!_PaymentsInterface.ui.newRecipient && !_PaymentsInterface.ui.editRecipient) {
					const stepProfileHandle = await this.PAY_INVOICE_profileHandle(_PaymentsInterface, recipient);
					_PaymentsInterface = stepProfileHandle._PaymentsInterface;
				}
			}

			if (!_PaymentsInterface.ui.newRecipient && (!recipient || !recipient.recipients.length || (recipient && recipient.recipients[0] && !activeProfiles.length))) {
				if (!_PaymentsInterface.ui.isSpritz) {
					_PaymentsInterface.ui.newProfile = true;
				}
				if (isSafe(() => recipient.recipients[0].bankAccountNum) && recipient.recipients[0].bankAccountNum) {
					// DEFAULT TO NEW WIRE TRANSFER SCREEN INSTEAD OF NEW WALLET
					updateStore.store = NewProfile;
					updateStore.object = 'type';
					updateStore.value = 5;
					await updateStore.update();
				}
				await this.wizardGetApps();
			} else {
				_PaymentsInterface.ui.selectDestination = !_PaymentsInterface.ui.newRecipient;
			}

			if (_PaymentsInterface.ui.newRecipient) {
				updateStore.store = NewRecipient;
				updateStore.object = 'name';
				updateStore.value = _PaymentsInterface.recipient.name;
				await updateStore.update();
			} else if (_PaymentsInterface.ui.editRecipient) {
				await this.gotoStateEditRecipient();
			}
		}
		return { _PaymentsInterface };
	};
	PAY_SPRITZ_process_step1 = async (_PaymentsInterface: PaymentMethods, recipient: iGetRecipientsResult) => {
		const recipientProfiles = recipient && recipient.recipients.length ? recipient.recipients[0].profilesFull.filter((i) => i.active) : [];
		const _SpritzApp = get(SpritzApp);
		if (recipientProfiles.length) {
			_SpritzApp.ui.step = eSpritzUI.SelectProfile;
		} else {
			let spritzApps = await this.getSpritzApps();
			_SpritzApp.id = 0;
			if (!_SpritzApp.spritzConstructor.accountEmail && !spritzApps.length) {
				_SpritzApp.ui.step = eSpritzUI.CreateApp;
			} else {
				_SpritzApp.spritzApps = await this.initSpritzAppSelector();
				if (_SpritzApp.spritzApps.length) {
					_SpritzApp.ui.step = eSpritzUI.SelectApp;
				} else {
					_SpritzApp.ui.step = eSpritzUI.CreateApp;
				}
			}
		}

		await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
	};
	PAY_INVOICE_profileHandle = async (_PaymentsInterface: PaymentMethods, recipient: iGetRecipientsResult) => {
		// INVOICE MODE - FIND PROFILE WITH MATCHING WALLET ADDRESS OR MAKE A NEW ONE
		await this.wizardLoading(true, true);
		const matchedProfile = recipient.recipients.length
			? recipient.recipients[0].profilesFull.find((i) => i.toAddress === this.invoiceInterface.objects.loadedInvoice?.invoices[0].toWalletAddress)
			: undefined;
		if (matchedProfile) {
			_PaymentsInterface.profile.id = matchedProfile.id;
			_PaymentsInterface.profile.data = matchedProfile;
		} else {
			const _NewProfile = get(NewProfile);
			_NewProfile.toAddress = this.invoiceObject.toWalletAddress;
			_NewProfile.name = this.invoiceObject.toCustomer.company ? this.invoiceObject.toCustomer.company : this.invoiceObject.toCustomer.name;
			_NewProfile.type = eDestinationTypes.Wallet;
			_NewProfile.toCoinCode = this.invoiceObject.toCoinCode;
			_NewProfile.preferredNetwork = this.invoiceObject.toNetwork;
			_NewProfile.addressID = recipient.recipients[0].id;
			_NewProfile.status = eStatus.NewAdded;
			console.log(_NewProfile);

			await this.profileSave({
				recipient: _PaymentsInterface.recipient,
				profile: _NewProfile,
				editProfile: _PaymentsInterface.ui.editProfile,
				withdrawAppID: _PaymentsInterface.objects.withdrawAppID
			});
			await this.wizardLoading(true, true);
		}
		_PaymentsInterface.ui.wizardSkipSteps.push(2);

		let _Invoices = new Invoices();
		let payInvoicePayment = await _Invoices.payInvoicePayment(this.invoiceObjectFull, false);
		let matchedPaymentMethodCoin = payInvoicePayment.find((i) => i.coinCode === this.invoiceObject.toCoinCode);
		let matchedPaymentMethod: iInvoiceCurrency | undefined = undefined;
		if (matchedPaymentMethodCoin) {
			matchedPaymentMethod = matchedPaymentMethodCoin.currencies.find((i) => i.network === this.invoiceObject.toNetwork);
			if (matchedPaymentMethod) {
				_PaymentsInterface.transactionInput.fromAmount = matchedPaymentMethod.amountFormatted;
				_PaymentsInterface.transactionInput.direction = 2;
				_PaymentsInterface = await this.wizardPayAccountsSetup(_PaymentsInterface);
			}
		}
		await this.wizardLoading(false, false);
		return { _PaymentsInterface };
	};
	PAY_process_step2 = async (_PaymentsInterface: PaymentMethods, proceed: boolean, keepStep: boolean) => {
		let _NewRecipient = get(NewRecipient);
		debugger;
		if ((_NewRecipient && _NewRecipient.tag === 'spritz') || _PaymentsInterface.ui.isSpritz) {
			_PaymentsInterface.ui.isSpritz = true;
			const spritzStep2 = await this.PAY_SPRITZ_process_step2(_PaymentsInterface, proceed, keepStep);
			_PaymentsInterface = spritzStep2._PaymentsInterface;
			proceed = spritzStep2.proceed;
			keepStep = spritzStep2.keepStep;
			return { _PaymentsInterface, proceed, keepStep };
		}

		if (this.isInvoice && (_PaymentsInterface.ui.newRecipient || _PaymentsInterface.ui.editRecipient)) {
			const PaymentsInterfaceRecipient = (await this.recipientSave()).PaymentsInterfaceRecipient;
			const _recipient = PaymentsInterfaceRecipient.data;
			const stepProfileHandle = await this.PAY_INVOICE_profileHandle(_PaymentsInterface, _recipient);
			_PaymentsInterface = stepProfileHandle._PaymentsInterface;
			_PaymentsInterface.ui.newRecipient = false;
			return { _PaymentsInterface, proceed, keepStep };
		}

		const recipient = _PaymentsInterface.recipient.data;

		if (!this.isInvoice) {
			_PaymentsInterface.ui.enableModifyDirection = true;
		}

		const _NewProfile = get(NewProfile);
		if (_PaymentsInterface.ui.ignoreRecipient) {
			// QUICK PAY, SELECTES/CREATES GENERIC RECIPIENT AND PROFILE(s)
			const setupQuickPay = await this.handleGenericRecipient();
			if (!setupQuickPay) {
				proceed = false;
			}
		} else {
			if (_PaymentsInterface.ui.editRecipientBank && !_PaymentsInterface.ui.editFromDestination) {
				_PaymentsInterface.ui.editFromDestination = true;
				keepStep = true;
			} else if (
				(_PaymentsInterface.ui.editRecipient && !_PaymentsInterface.ui.editFromDestination) ||
				(!_PaymentsInterface.ui.selectDestination &&
					(_PaymentsInterface.ui.newRecipient || _PaymentsInterface.ui.editRecipient) &&
					(!_PaymentsInterface.ui.editRecipientBank || (_PaymentsInterface.ui.editRecipientBank && _PaymentsInterface.ui.editFromDestination)))
			) {
				// FROM INITIAL STEP 2, NOT FROM DESTINATION LIST->EDIT
				const saveRecipient = (await this.recipientSave()).res;
				await this.recipientGet(_PaymentsInterface.recipient.id);
				_PaymentsInterface.ui.wizardSubtitle = _PaymentsInterface.recipient.name;

				if (saveRecipient === undefined) {
					proceed = false;
				} else {
					const activeProfiles = saveRecipient?.recipient?.profilesFull.filter((i) => i.active) ?? [];
					if (activeProfiles.length) {
						_PaymentsInterface.ui.selectDestination = true;
						_PaymentsInterface.ui.newProfile = false;
					} else {
						_PaymentsInterface.ui.newProfile = true;
						if (saveRecipient.recipient.bankAccountNum && saveRecipient.recipient.bankAccountNum) {
							// DEFAULT TO NEW WIRE TRANSFER SCREEN INSTEAD OF NEW WALLET
							updateStore.store = NewProfile;
							updateStore.object = 'type';
							updateStore.value = 5;
							await updateStore.update();
						}
						await this.wizardGetApps();
					}
					_PaymentsInterface.ui.newRecipient = false;
					_PaymentsInterface.ui.editRecipient = false;

					if (_PaymentsInterface.ui.editRecipientBank && _PaymentsInterface.ui.editFromDestination) {
						// EDIT BANK INFORMATION FROM NEW/EDIT PROFILE
						_PaymentsInterface.ui.editRecipientBank = false;
						_PaymentsInterface.ui.editRecipient = false;
						_PaymentsInterface.ui.editProfile = true;
						_PaymentsInterface.ui.newProfile = false;
						_PaymentsInterface.ui.selectDestination = false;
					}

					_PaymentsInterface.ui.editFromDestination = false;
					keepStep = true;
				}
			} else if (_PaymentsInterface.ui.newProfile && !_PaymentsInterface.ui.editRecipientBank && !this.useExistingAccount) {
				// ADD NEW DESTINATION

				let allowSaveProfile = true;
				// BANK WITHDRAWAL PROFILE
				if (_NewProfile.type == eDestinationTypes.Exchange && _NewProfile.segment == eProfileSegments.Bank) {
					if (_PaymentsInterface.ui.profileSetRecipientUpdate) {
						//RECIPIENT DOESN'T HAVE BANK INFO YET - UPDATE BANKING + CREATE PROFILE
						const _NewRecipient = get(NewRecipient);
						const saveRecipient = await this.recipientUpdateDuringProfile(_NewRecipient);
						if (!saveRecipient) allowSaveProfile = false;
					}
				}

				if (allowSaveProfile) {
					const saveProfile: SaveProfileResult | undefined = await this.profileSave({
						recipient: _PaymentsInterface.recipient,
						editProfile: _PaymentsInterface.ui.editProfile,
						withdrawAppID: _PaymentsInterface.objects.withdrawAppID
					});
					if (saveProfile) {
						debugger;
						if (saveProfile.profile && (saveProfile.profile.type === eDestinationTypes.Wallet || saveProfile.profile.type === eDestinationTypes.Withdraw) && !saveProfile.profile.toAddress) {
							// NEW PROFILE IS DYNAMIC WALLET
							_PaymentsInterface.ui.selectDestination = false;
							_PaymentsInterface.ui.enterDynamicWalletAddress = true;
							keepStep = true;
						}
						_PaymentsInterface.ui.editFromDestination = false;
						_PaymentsInterface.ui.newProfile = false;
						_PaymentsInterface.ui.editProfile = false;
					}
					proceed = saveProfile == undefined ? false : true;
				}
			} else if (_PaymentsInterface.ui.selectDestination && _PaymentsInterface.ui.editRecipient) {
				// DESTINATION LIST->EDIT RECIPIENT BANK (FROM DESTINATION SCREEN)
				_PaymentsInterface.ui.selectDestination = false;
				_PaymentsInterface.ui.editFromDestination = true;
				await this.gotoStateEditRecipient();
				keepStep = true;
			} else if (_PaymentsInterface.ui.editProfile && _PaymentsInterface.ui.selectDestination) {
				// DESTINATION LIST->EDIT PROFILE
				const _NewProfile = get(NewProfile);
				let saveRecipient = false;
				_PaymentsInterface.ui.newProfile = true;
				_PaymentsInterface.ui.selectDestination = false;
				_PaymentsInterface.ui.editFromDestination = true;
				if ((_NewProfile.type === eDestinationTypes.Wallet || _NewProfile.type === eDestinationTypes.Withdraw) && _NewProfile.toAddress == '') {
					_NewProfile._dynamicWallet = true;
				}
				if (_PaymentsInterface.ui.profileSetRecipientUpdate) {
					saveRecipient = true;
				}

				_PaymentsInterface.ui.showDoneButton = true;
				_PaymentsInterface.ui.doneButtonFunction = async () => await this.profileEditDone(_PaymentsInterface.recipient, saveRecipient); // DONE BUTTON TO SAVE PROFILE/RECIPIENT INFO AND RETURN TO SELECT DESTINATION SCREEN instead of proceeding to next step
				keepStep = true;
			} else if (_PaymentsInterface.ui.selectDestination && !_PaymentsInterface.ui.editProfile && !_PaymentsInterface.ui.editRecipient) {
				// PREVENT PROFILE SELECT THAT IS BANK LINKED PROFILE BUT USER HAS NO BANKING INFORMATION STORED // case can happen if recipient removed bank information after profile created
				const profileID = _PaymentsInterface.profile.id;
				let selectedProfileArray = [] as Array<iProfileViewFull>;
				let selectedProfile = undefined as iProfileViewFull | undefined;
				if (isSafe(() => _PaymentsInterface.recipient.data.recipients[0])) {
					selectedProfileArray = _PaymentsInterface.recipient.data.recipients[0].profilesFull.filter((i) => i.active).filter((i: iProfileViewFull) => i.id == profileID);
					if (selectedProfileArray && selectedProfileArray.length) {
						selectedProfile = selectedProfileArray[0];
						_PaymentsInterface.profile.data = selectedProfile; // GET PROFILE AND STORE INTO PROFILE DATA
					} else {
						selectedProfile = undefined;
					}
				}

				debugger;
				if (!selectedProfile) {
					// PROFILE NOT CLICKED, BUT !ONLY ONE! SO SYSTEM WILL AUTO SELECT PROFILE AND PROCEED
					const recipientProfiles = _PaymentsInterface.recipient.data.recipients[0].profilesFull ?? [];
					const activeProfiles = recipientProfiles.filter((i) => i.active);
					if (activeProfiles.length) {
						_PaymentsInterface.profile.id = recipientProfiles[0].id;
						selectedProfile = recipientProfiles[0];
						if (selectedProfile && selectedProfile.type == 1 && !selectedProfile.toAddress) {
							_PaymentsInterface.ui.enterDynamicWalletAddress = true;
							keepStep = true;
						}
					}
				}

				if (selectedProfile) {
					//BANK WITHDRAWAL
					if (selectedProfile.type === eDestinationTypes.Exchange && selectedProfile.segment == eProfileSegments.Bank) {
						const rInfo = _PaymentsInterface.recipient.data.recipients[0];
						if (
							!rInfo.bankAccountNum ||
							(!rInfo.bankRoutingNum && !rInfo.bankSwiftBic) ||
							!rInfo.bankCountry ||
							!rInfo.address1 ||
							!rInfo.emailAddress ||
							!rInfo.country ||
							!rInfo.company ||
							!rInfo.zip
						) {
							// MISSING RECIPIENT BANK DATA
							keepStep = true;
							await this.wizardEditProfile(selectedProfile.id);
						} else if (!selectedProfile.withdrawAppID) {
							// CHECK PROFILE withdrawAppID
							const genericWire = await createWyreUser();
							if (genericWire == undefined || !Array.isArray(genericWire) || (Array.isArray(genericWire) && !genericWire.length)) {
								proceed = false;
							} else if (Array.isArray(genericWire) && genericWire.length == 1 && genericWire[0].id) {
								selectedProfile.withdrawAppID = genericWire[0].id;
								_PaymentsInterface.objects.withdrawalApps = genericWire;
								await this.profileUpdateWithdrawalAppID(selectedProfile.id, genericWire[0].id);
							} else if (Array.isArray(genericWire) && genericWire.length > 1) {
								_PaymentsInterface.objects.withdrawalApps = genericWire;
								await this.wizardEditProfile(selectedProfile.id); // FORCE PROFILE EDIT IF WIRE TRANSFER APP ID IS NOT SET AND THERE MULTIPLE APPS FROM CREATEWYREUSER API
								proceed = false;
							}
						}
					} else if (
						_PaymentsInterface.ui.selectDestination &&
						_PaymentsInterface.profile &&
						_PaymentsInterface.profile.data &&
						(_PaymentsInterface.profile.data.type === eDestinationTypes.Wallet || _PaymentsInterface.profile.data.type === eDestinationTypes.Withdraw) &&
						!_PaymentsInterface.profile.data.toAddress
					) {
						// DYNAMIC WALLET GO TO WALLET ADDRESS INPUT SCREEN
						_PaymentsInterface.ui.selectDestination = false;
						_PaymentsInterface.ui.enterDynamicWalletAddress = true;
						keepStep = true;
					}
				}
			} else if (_PaymentsInterface.ui.enterDynamicWalletAddress) {
				keepStep = true;
			}

			if (proceed && !keepStep) {
				_PaymentsInterface = await this.wizardPayAccountsSetup(_PaymentsInterface);
				const availableExchangeProvidersInput = {
					fromCoinCode: _PaymentsInterface.transactionInput.fromCoin.coinCode,
					fromNetwork: _PaymentsInterface.transactionInput.fromCoin.network,
					toCoinCode: _PaymentsInterface.transactionInput.toCoin.coinCode,
					toNetwork: _PaymentsInterface.transactionInput.toCoin.network,
					profileID: _PaymentsInterface.profile.id,
					fromAccountID: _PaymentsInterface.transactionInput.fromAccountID
				};
				_PaymentsInterface = await this.availableExchangeProviders(availableExchangeProvidersInput);

				_PaymentsInterface = await this.wizardPayAccountsSetup(_PaymentsInterface);
			}
		}

		return { _PaymentsInterface, proceed, keepStep };
	};
	PAY_INVOICE_process_step2 = async (_PaymentsInterface: PaymentMethods, proceed: boolean, keepStep: boolean) => {
		const profiles = await this.profilesGet();
		console.log(profiles);
	};
	PAY_SPRITZ_process_step2 = async (_PaymentsInterface: PaymentMethods, proceed: boolean, keepStep: boolean) => {
		let _SpritzApp = get(SpritzApp);

		const prepareDestinationForTransaction = async (_PaymentsInterface) => {
			const matchedProfile = _PaymentsInterface.recipient.data.recipients[0].profilesFull.filter((i) => i.active).find((i) => i.id == _PaymentsInterface.profile.id);
			if (matchedProfile) {
				_PaymentsInterface.profile.data = matchedProfile;
			}

			_PaymentsInterface.ui.enableModifyDirection = true;
			_PaymentsInterface.transactionInput.direction = 2; // RECEIVING AMOUNT

			_PaymentsInterface = await this.wizardPayAccountsSetup(_PaymentsInterface);
		};

		if (_SpritzApp.ui.step === eSpritzUI.SelectApp) {
			if (_SpritzApp.id <= 0 && _SpritzApp.spritzApps.length) {
				const firstSpritzApp = _SpritzApp.spritzApps[0];
				if (firstSpritzApp) {
					_SpritzApp.id = firstSpritzApp.id;
				}
			} else {
				proceed = false;
				keepStep = true;
			}
		}

		if (_PaymentsInterface.ui.newRecipient || _PaymentsInterface.ui.editRecipient) {
			// FROM INITIAL STEP 2, NOT FROM DESTINATION LIST->EDIT
			const saveRecipient = (await this.recipientSave()).res;
			const recipient = await this.recipientGet(_PaymentsInterface.recipient.id);
			_PaymentsInterface.ui.wizardSubtitle = _PaymentsInterface.recipient.name;
			const activeProfiles = recipient?.recipients[0].profilesFull.filter((i) => i.active) ?? [];
			if (recipient && recipient.recipients.length && activeProfiles.length) {
				_SpritzApp.ui.step = eSpritzUI.SelectProfile;
			} else {
				const spritzApps = await this.initSpritzAppSelector();
				_SpritzApp.id = 0;
				_SpritzApp.spritzApps = spritzApps;
				if (_SpritzApp.spritzApps.length) {
					_SpritzApp.ui.step = eSpritzUI.SelectApp;
				} else {
					_SpritzApp.ui.step = eSpritzUI.CreateApp;
				}
			}

			proceed = true;
			keepStep = true;
		} else if ((_SpritzApp.ui.step === eSpritzUI.CreateApp || _SpritzApp.ui.step === eSpritzUI.LinkAccountEnterCode) && _SpritzApp.spritzConstructor.accountEmail) {
			if (_SpritzApp.spritzConstructor.linkExisting && !_SpritzApp.spritzConstructor.linkExistingCode) {
				await fetch.POSTJSON('requestSpritzUserKey', { email: _SpritzApp.spritzConstructor.accountEmail });
				_SpritzApp.ui.step = eSpritzUI.LinkAccountEnterCode;
			} else {
				const createSpritz = await this.createSpritzUser();
				if (createSpritz) {
					const spritzApps = await this.getSpritzApps(undefined, true);
					_SpritzApp.spritzApps = spritzApps;
					_SpritzApp.ui.step = eSpritzUI.SelectApp;
					_SpritzApp.spritzConstructor.linkExistingCode = '';
				} else {
					await this.stopNavigate();
					return { _PaymentsInterface, proceed: false, keepStep: false };
				}
			}
			proceed = true;
			keepStep = true;
		} else if (_SpritzApp.id && _SpritzApp.ui.step === eSpritzUI.SelectApp) {
			_SpritzApp = await this.spritzConstruct();
			_SpritzApp.ui.step = eSpritzUI.SelectSpritzPayType;
			proceed = true;
			keepStep = true;
		} else if (_SpritzApp.ui.step === eSpritzUI.SelectSpritzPayType) {
			if (!_SpritzApp.spritzConstructor.institutiontID) {
				// TODO: check "Unknown again and make sure it's handeled properly"
				await this.getSpritzInstitutions(_SpritzApp.spritzConstructor.searchPhrase, _SpritzApp.spritzConstructor.billTypeID);
				proceed = true;
				keepStep = true;
			} else {
				const institutionObject = _SpritzApp.spritzConstructor.institutions.find((i) => i.ID == _SpritzApp.spritzConstructor.institutiontID) ?? ({} as iDataItem);
				_SpritzApp.spritzConstructor.institutionSelected = institutionObject;
				_SpritzApp.ui.step = eSpritzUI.SpritzEnterAccount;
				proceed = true;
				keepStep = true;
			}
		} else if (_SpritzApp.ui.step === eSpritzUI.SpritzEnterAccount || _SpritzApp.ui.step === eSpritzUI.EnterBankingInformation) {
			const _NewProfile = get(NewProfile);

			let spritzPayload = {};
			if (_SpritzApp.ui.step === eSpritzUI.SpritzEnterAccount) {
				spritzPayload = {
					institutionId: _SpritzApp.spritzConstructor.institutiontID,
					accountNumber: _SpritzApp.spritzConstructor.toAddress
				};
				_NewProfile.type = eDestinationTypes.SpritzBill; // BILLS PAY. BANK AND CARD SUPPORT WILL BE ADDED LATER
				_NewProfile.name = _SpritzApp.spritzConstructor.destinationName; // SAVES ACCOUNT NUMBER TO DISPLAY ON SELECT
				_NewProfile.description = `${_SpritzApp.spritzConstructor.institutiontID}`;
			} else {
				spritzPayload = {
					accountNumber: _SpritzApp.spritzConstructor.bankInformation.accountNumber,
					holder: _SpritzApp.spritzConstructor.bankInformation.holder,
					subType: _SpritzApp.spritzConstructor.bankInformation.subType,
					routingNumber: _SpritzApp.spritzConstructor.bankInformation.routingNumber,
					ownedByUser: _SpritzApp.spritzConstructor.bankInformation.ownedByUser
				};
				_NewProfile.type = eDestinationTypes.SpritzBank;
				_NewProfile.name =
					_SpritzApp.spritzConstructor.bankInformation.holder +
					` (${_SpritzApp.spritzConstructor.bankInformation.accountNumber?.substring(_SpritzApp.spritzConstructor.bankInformation.accountNumber.length - 4)})`;
				_NewProfile.description = 'Bank Transaction';
			}

			_NewProfile.withdrawAppID = _SpritzApp.id;
			_NewProfile.addressID = _PaymentsInterface.recipient.id;
			_NewProfile.toCoinCode = 'USDC'; // TEMP - TODO: CHECK WHAT WE NEED LATER
			_NewProfile.preferredNetwork = 'ETH'; // TEMP - TODO: CHECK WHAT WE NEED LATER
			_NewProfile.status = eStatus.NewAdded;

			const response: Response = await fetch.POSTJSON('saveProfile', {
				data: _NewProfile,
				spritz: spritzPayload
			});

			if (response.ok) {
				let res: SaveProfileResult = (await response.json()) ?? ({} as SaveProfileResult);
				_PaymentsInterface.profile.data = res.profile;
				_PaymentsInterface.profile.id = res.profile.id;
			}
			await prepareDestinationForTransaction(_PaymentsInterface);

			proceed = response.ok;
			keepStep = !response.ok;
		} else if (_SpritzApp.ui.step === eSpritzUI.EditProfile) {
			const save = await this.spritzSaveProfile(_SpritzApp);
			if (save) {
				await this.recipientGet(_PaymentsInterface.recipient.id);
				await prepareDestinationForTransaction(_PaymentsInterface);
				proceed = true;
				keepStep = false;
			} else {
				proceed = true;
				keepStep = true;
			}
		} else if (_SpritzApp.ui.step === eSpritzUI.SelectProfile) {
			await prepareDestinationForTransaction(_PaymentsInterface);

			proceed = true;
			keepStep = false;
		}

		await storeUpdate(SpritzApp, _SpritzApp, { replace: true });

		_PaymentsInterface.ui.newRecipient = false;
		_PaymentsInterface.ui.editRecipient = false;
		_PaymentsInterface.ui.selectDestination = false;
		_PaymentsInterface.ui.newProfile = false;

		return { _PaymentsInterface, proceed, keepStep };
	};
	PAY_process_step3 = async (_PaymentsInterface: PaymentMethods, estimate: tEstimateTransactionResult, proceed: boolean) => {
		const availableExchangeProvidersInput = {
			fromCoinCode: _PaymentsInterface.transactionInput.fromCoin.coinCode,
			fromNetwork: _PaymentsInterface.transactionInput.fromCoin.network,
			toCoinCode: _PaymentsInterface.transactionInput.toCoin.coinCode,
			toNetwork: _PaymentsInterface.transactionInput.toCoin.network,
			profileID: _PaymentsInterface.profile.id,
			fromAccountID: _PaymentsInterface.transactionInput.fromAccountID
		};

		//TODO: get all exchange types ids and appids from availableExchangeProviders and don't rely on profiles or anything!!!!
		_PaymentsInterface = await this.availableExchangeProviders(availableExchangeProvidersInput);
		// if (_PaymentsInterface.profile.data) {
		// 	// _PaymentsInterface.transactionInput.exchangeProviderType = _PaymentsInterface.profile.data.preferredExchangeProviderType;
		// 	_PaymentsInterface.transactionInput.exchangeProviderAppID = _PaymentsInterface.profile.data.preferredExchangeProviderAppID;
		// }

		_PaymentsInterface.objects.transactionSettings.transferEstimate = estimate;
		_PaymentsInterface.transactionInput.fees = estimate.fromFeesFiat;
		if (estimate && estimate.feeConfirmations && estimate.feeConfirmations.result == 'fail') {
			modal.modalKind = 'error';
			modal.modalOpen = true;
			modal.modalTitle = estimate.feeConfirmations.message;
			modal.create();
			proceed = false;
		} else if (!estimate) {
			proceed = false;
		}
		return { _PaymentsInterface, estimate, proceed };
	};
	PAY_process_step4 = async (_PaymentsInterface: PaymentMethods, estimate: tEstimateTransactionResult, proceed: boolean) => {
		if (!estimate) {
			proceed = false;
		}
		if (proceed) {
			if (estimate && estimate.feeConfirmations && estimate.feeConfirmations.result == 'confirm' && !_PaymentsInterface.objects.transactionSettings.feesConfirmed) {
				proceed = false;
				modal.modalKind = 'warning';
				modal.modalOpen = true;
				modal.modalTitle = 'Fee Charge Confirmation';
				modal.modalText = `Please confirm a charge of ${FormatString.Currency(estimate.feeConfirmations.needed)} to replenish your Fees Account and complete this transaction.`;
				modal.modalOnSubmit = () => this.confirmFees();
				modal.modalCloseOnSubmit = true;
				modal.modalProps = { width: 450, actionText: 'Confirm & Transfer' };
				modal.create();
				proceed = false;
			}
		}
		if (proceed) {
			_PaymentsInterface.objects.transactionSettings.feesConfirmed = false; // reset
			await storeUpdate(PaymentsInterface, _PaymentsInterface, { replace: true });
			const transfer = await this.createTransaction(false);
			_PaymentsInterface = get(PaymentsInterface); // get updated object after
			if (!transfer) {
				proceed = false;
			}
		}

		return { _PaymentsInterface, estimate, proceed };
	};

	WITHDRAW_prepare_step2 = async (_PaymentsInterface: PaymentMethods) => {
		const apps = await this.wizardGetApps();
		_PaymentsInterface = await this.wizardPayAccountsSetup();
		return { _PaymentsInterface };
	};
	WITHDRAW_process_step2 = async (_PaymentsInterface: PaymentMethods) => {
		_PaymentsInterface = await this.wizardPayAccountsSetup();
		return { _PaymentsInterface };
	};

	// WITHDRAW_process_step3 = async (_PaymentsInterface: PaymentMethods) => {
	// 	return { _PaymentsInterface}
	// }

	WITHDRAW_prepare_step3 = async (_PaymentsInterface: PaymentMethods) => {
		_PaymentsInterface.transactionInput.toProfileID = _PaymentsInterface.profile.id;

		return { _PaymentsInterface };
	};

	estimateAmount = async (updateStore = false, initial = false) => {
		const _PaymentsInterface = get(PaymentsInterface);
		const response = await fetch.POSTJSON('EstimateTransaction', { transaction: _PaymentsInterface.transactionInput });
		let res = {} as tEstimateTransactionResult;
		if (response.ok) {
			res = await response.json();

			_PaymentsInterface.ui.allowCreateTransaction = true;
			_PaymentsInterface.transactionInput.largeAmountDirective = eLargeAmountDirective.None;
			_PaymentsInterface.transactionInput.estimateID = res.estimateID;

			const _accountsIncludingSub = get(accountsIncludingSub);
			const fromAccount = _accountsIncludingSub.find((i) => i.id === _PaymentsInterface.transactionInput.fromAccountID);
			if (fromAccount?.autoReplenish && initial) {
				// Auto Replenish wallet type will get defaulted to defi, 0.5% fees and immediate speed
				_PaymentsInterface.transactionInput.allowedSlippage = 0.5;
				_PaymentsInterface.transactionInput.speed = 10;
				_PaymentsInterface.transactionInput.exchangeProviderType = eExchangeProviderType.Defi;
			}

			if (_PaymentsInterface.transactionInput.fromAmount && res.newFromAmount && res.newFromAmount > _PaymentsInterface.transactionInput.fromAmount) {
				_PaymentsInterface.transactionInput.fromAmount = res.newFromAmount;
			}

			if (updateStore) {
				_PaymentsInterface.transactionInput.fees = res.fromFeesFiat;

				multiUpdateStore.store = PaymentsInterface;
				multiUpdateStore.set = [
					{ object: 'objects.transactionSettings.transferEstimate', value: res },
					{ object: 'transactionInput', value: _PaymentsInterface.transactionInput },
					{ object: 'ui', value: _PaymentsInterface.ui }
				];
				await multiUpdateStore.update();
			} else {
				multiUpdateStore.store = PaymentsInterface;
				multiUpdateStore.set = [{ object: 'ui', value: _PaymentsInterface.ui }];
				await multiUpdateStore.update();
			}
		} else {
			_PaymentsInterface.ui.allowCreateTransaction = false;
			await storeUpdate(PaymentsInterface, _PaymentsInterface, { replace: true });
		}
		return res;
	};

	estimateAmountWithLoader = async (updateStore = false, initial = false) => {
		debugger;
		await this.wizardLoading(true, false);
		const res = await this.estimateAmount(updateStore, initial);
		await this.wizardLoading(false);
		return res;
	};

	confirmFees = async () => {
		updateStore.store = PaymentsInterface;
		updateStore.object = 'objects.transactionSettings.feesConfirmed';
		updateStore.value = true;
		await updateStore.update();
		await this.navigate(true);
	};

	createTransaction = async (authed: boolean, config = new CreateTransactionConfig()) => {
		config = { ...new CreateTransactionConfig(), ...config };
		const _PaymentsInterface = get(PaymentsInterface);

		if (!_PaymentsInterface.ui.allowCreateTransaction) {
			recurringModals.error({ title: 'Transaction Not Allowed', text: 'The requested transaction route is not supported at this time.' });
			return;
		}

		if (config.resetPrefill) {
			_PaymentsInterface.transactionInput.prefill = undefined;
		}

		_PaymentsInterface.transactionInput.toAmount = _PaymentsInterface.objects.transactionSettings.transferEstimate.toAmount;

		if (config.confirmedCoinAmountByUser) {
			_PaymentsInterface.transactionInput.fromAmount = config.confirmedCoinAmountByUser;
		}

		if (!authed) {
			_PaymentsInterface.transactionInput.authentication = {};
		}

		if (!_PaymentsInterface.transactionInput.toAddress && _PaymentsInterface.ui.dynamicWalletAddress) {
			// INSERT DYNAMIC WALLET ADDRESS CASE
			_PaymentsInterface.transactionInput.toAddress = _PaymentsInterface.ui.dynamicWalletAddress;
		}

		if (_PaymentsInterface.ui.isInvoice) {
			_PaymentsInterface.transactionInput.receipt = this.invoiceObject.items;
			_PaymentsInterface.transactionInput.invoicePublicURL = this.invoiceObject.publicURL;
		}

		if (_PaymentsInterface.transactionInput.direction === 2 && _PaymentsInterface.transactionInput.prefill) {
			// PREFILL CAN'T EXIST ON RECEIVING AMOUNT DIRECTION
			_PaymentsInterface.transactionInput.prefill = undefined;
		}

		if (_PaymentsInterface.transactionInput.exchangeProviderType === eExchangeProviderType.Defi) {
			// given loss from server + slippage $ amount
			let lossAmountServer = _PaymentsInterface.objects.transactionSettings.transferEstimate.lossAmountFiat;
			if (lossAmountServer > 0) lossAmountServer = 0; // only care about negative numbers, positive means gain on cex/dex
			_PaymentsInterface.transactionInput.allowedFiatLoss = Math.abs(lossAmountServer - _PaymentsInterface.transactionInput._convertedSlippageToAmount);

			// Prevent Dusting if DEFI
			if (_PaymentsInterface.transactionInput.prefill === 100 && _PaymentsInterface.objects.transactionSettings.transferEstimate.CoinFrom.isNative) {
				if (_PaymentsInterface.transactionInput.fromAmount) {
					const rate = _PaymentsInterface.objects.transactionSettings.transferEstimate.fromAmountFiat / _PaymentsInterface.objects.transactionSettings.transferEstimate.fromAmount;
					debugger;
					let suggestDeFiAmount = number(_PaymentsInterface.objects.transactionSettings.transferEstimate.fromAmount) - _PaymentsInterface.objects.transactionSettings.transferEstimate.fromFeesCoin * 2;
					if (suggestDeFiAmount < 0) suggestDeFiAmount = 0;
					const suggestDeFiAmountFiat = suggestDeFiAmount * rate;

					if (suggestDeFiAmountFiat > 0) {
						_PaymentsInterface.modals.defiDustingDirective.modalOpen = true;
						_PaymentsInterface.modals.defiDustingDirective.modalData = { newFromAmountCoin: suggestDeFiAmount, newFromAmountFiat: suggestDeFiAmountFiat };
						_PaymentsInterface.modals.defiDustingDirective.modalOnSubmit = async () => {
							await this.prefillAmount(0);
							const _PaymentsInterface = get(PaymentsInterface);
							_PaymentsInterface.transactionInput.fromAmount = suggestDeFiAmount;
							await storeUpdate(PaymentsInterface, _PaymentsInterface, { replace: true });
							await this.estimateAmountWithLoader(true);
							await this.createTransaction(false);
						};
					} else {
						await recurringModals.error({ title: 'Dusting Not Possible', text: 'The account balance is insufficient to cover the estimated fees.' });
					}

					await storeUpdate(PaymentsInterface, _PaymentsInterface, { replace: true });
					return false;
				} else {
					return recurringModals.error({ title: 'Dusting Not Possible', text: 'Dusting is not allowed when using DeFi. Please enter an exact amount to transfer.' });
				}
			}
		}

		if (!_PaymentsInterface.transactionInput.fromAmount || !_PaymentsInterface.transactionInput.toAmount) {
			if (!_PaymentsInterface.transactionInput.startRecovery) {
				// recovery gets prefill 100
				return recurringModals.error({ title: 'Amount not set', text: 'Please verify that sending and receiving amounts are correct' });
			}
		}
		await this.wizardLoading();
		const response = await fetch.POSTJSON('CreateTransaction', _PaymentsInterface.transactionInput, { cache: false, errorHandler: { customErrorHandler: true } });
		let success = false;

		try {
			if (response?.ok) {
				const res: iCreateTransactionResult = await response.json();
				const _ui = _PaymentsInterface.ui;

				await bbaLoaderComponent({ open: true, identifier: 'createTransaction' });

				if (res && res.authentication && res.authentication.success) {
					success = true;
					_ui.transactionSuccess = true;
					_ui.wizardCloseText = 'Close';
					_ui.accountsNeedsReloading = true;

					_PaymentsInterface.ui = _ui;
					_PaymentsInterface.objects.transactionConfirmationData = { ..._PaymentsInterface.objects.transactionSettings, ...res };
					await storeUpdate(PaymentsInterface, _PaymentsInterface, { replace: true });

					if (this.isInvoice) {
						let _Invoices = new Invoices();
						await _Invoices.sendSelectedPaymentMethod({
							publicID: this.invoiceObject.publicURL,
							coinCode: _PaymentsInterface.transactionInput.coinCurrency.coinCode,
							network: _PaymentsInterface.transactionInput.coinCurrency.network,
							walletAddress: _PaymentsInterface.transactionInput.toAddress
						});
						await _Invoices.loadInvoiceByPublicID(this.invoiceObject.publicURL);
					}

					if (_PaymentsInterface.ui.accountsNeedsReloading) {
						const approvals = new Approvals();
						const _Transactions = new Transactions();
						await _Transactions.dashboardRecentTransactions({ clearCache: true });
						const _accounts = await getAccounts({ forceRerender: true, loader: true, cache: true, forceNewCache: true });
						await getSessionSettings({ notifications: true });
						setTimeout(async () => {
							await approvals.getApprovals(true);
						}, 500);
					}
				} else {
					success = false;
					_ui.transactionSuccess = false;
				}

				await this.wizardLoading(false);
				const _PaymentsMethods = new PaymentMethods();

				let authOpen = true;
				if (success) {
					authOpen = false;
				}

				// _PaymentsInterface.transactionInput.largeAmountDirective = eLargeAmountDirective.None;

				multiUpdateStore.store = PaymentsInterface;
				multiUpdateStore.set = [
					success ? { object: 'objects.transactionConfirmationData', value: { ..._PaymentsInterface.objects.transactionSettings, ...res } } : null,
					success ? { object: 'transactionInput', value: _PaymentsMethods.transactionInput } : null,
					success ? { object: 'objects', key: 'transactionSettings', value: _PaymentsMethods.objects.transactionSettings } : null,
					success ? { object: 'ui', value: _ui } : null,
					!success && res.authentication ? { object: 'transactionInput', key: 'authentication', value: res.authentication } : null,
					{ object: 'objects', key: 'authOpen', value: authOpen }
				];
				await multiUpdateStore.update();
				await bbaLoaderComponent({ open: false, identifier: 'createTransaction' });
			} else if (response !== undefined) {
				const res: iCreateTransactionResult = await response?.json();
				if (res.errors && Array.isArray(res.errors) && res.errors[0]?.ID === 'confirmation') {
					const warningModal = _PaymentsInterface.modals.transactionDirectiveConfirmation;
					warningModal.modalOpen = true;
					if (res.errors[0]?.Value) {
						warningModal.modalText = res.errors[0]?.Value;
					}
					_PaymentsInterface.modals.transactionDirectiveConfirmation = warningModal;
					await storeUpdate(PaymentsInterface, _PaymentsInterface, { replace: true });
				} else if (response.status >= 200 && response.status <= 300) {
					if (res.errors?.length) {
						let title = res.errors[0].Value ?? 'Error';
						let text = (res.errors[0].Value2 ?? res.errors[0].Value) ? '' : 'An error occurred while processing the transaction. Please try again.';
						await recurringModals.error({ title: title, text: text });
					} else if (Array.isArray(res) && res[0]?.ID) {
						const errorTextLong = res[0].Value.length > 80 ? true : false;
						let title = res[0].Value && !errorTextLong ? res[0].Value : 'Error';
						let text = errorTextLong ? res[0]?.Value : (res[0]?.Value2 ?? res[0]?.Value) ? '' : 'An error occurred while processing the transaction. Please try again.';
						await recurringModals.error({ title: title, text: text });
					}
				} else if (Array.isArray(res) && res[0]?.ID === 'abort') {
					const errorTextLong = res[0].Value.length > 80 ? true : false;
					let title = res[0].Value && !errorTextLong ? res[0].Value : 'Error';
					let text = errorTextLong ? res[0].Value : (res.errors[0].Value2 ?? res.errors[0].Value) ? '' : 'An error occurred while processing the transaction. Please try again.';
					await recurringModals.error({ title: title, text: text });
				} else {
					await recurringModals.hellobar_success({ open: true, type: 'error', title: 'Transaction Error', message: 'An error occurred while processing the transaction. Please try again.' });
				}
				if (Array.isArray(res) && res.length) {
					// SERVER ERRORED (ERRORS LIKE CODE ALREADY USED ETC)
					multiUpdateStore.store = PaymentsInterface;
					multiUpdateStore.set = [{ object: 'transactionInput', key: 'authentication', value: {} }];
					await multiUpdateStore.update();
				}
			}
		} catch (error) {
			await bbaLoaderComponent({ open: false, identifier: 'createTransaction' });
			throw new Error(`Error creating transaction: ${error}`);
		}

		const _PaymentsInterface_afterUpdate = get(PaymentsInterface);
		await this.wizardHandleWording(_PaymentsInterface_afterUpdate);
		await this.wizardLoading(false);

		await storeUpdate(PaymentsInterface, _PaymentsInterface_afterUpdate, { replace: true });

		return success;
	};

	resetWizard = async (type?: number, reinit = true, keepSources = false) => {
		const _PaymentsMethods = new PaymentMethods();
		if (type != undefined) {
			_PaymentsMethods.ui.wizardType = type;
			_PaymentsMethods.ui.wizardTitle = _PaymentsMethods.ui.wizardStepsBar.initial[type].title;
		}

		if (keepSources) {
			let _PaymentsInterface = get(PaymentsInterface);
			_PaymentsMethods.transactionInput.fromAccountID = _PaymentsInterface.transactionInput.fromAccountID;
			_PaymentsMethods.transactionInput.toAccountID = _PaymentsInterface.transactionInput.toAccountID;
			_PaymentsMethods.recipient = _PaymentsInterface.recipient;
			await storeUpdate(PaymentsInterface, _PaymentsInterface, { replace: true });
			await this.wizardAccounts(2); // make sure to reselect toCoin | needs refresh because from/to accounts lists are updated dynamically preventing from/to acc to be equal
			_PaymentsInterface = get(PaymentsInterface);
		}

		await storeUpdate(PaymentsInterface, _PaymentsMethods, { replace: true });
		if (reinit) {
			await getSessionSettings({ notifications: true });
			await this.init(keepSources, type);
		}
		await this.wizardLoading(false);
		return _PaymentsMethods;
	};

	wizardAccounts = async (source?: number) => {
		// source 1 = FROM ACCOUNT, source 2 = TO ACCOUNT
		const _PaymentsInterface = get(PaymentsInterface);
		let _accounts: any = get(accountsIncludingSub);

		if (!_accounts || !_accounts.length) {
			_accounts = await getAccounts({ cache: true });
		}
		const pAccounts: Array<iAccountView3> = [];

		_PaymentsInterface.objects.fromAccounts = [];
		_PaymentsInterface.objects.toAccounts = [];

		for (const a of _accounts) {
			let isPush = false;
			if (
				(a.isTransferAllowed && (!a.nftStore || a.subAccount) && (a.typeAccount != 'apiconnector' || a.isTransferAllowed || a.isPaymentAllowed) && !a.isCreditAccount && !a.multiCoin) ||
				a.type === 6
			) {
				pAccounts.push(a);
				isPush = true;
			}
			if (!isPush) continue;
			if (a.balanceFiat > 0.01 && a.type !== 6) {
				// type 6 = debit card for fund card functionality
				_PaymentsInterface.objects.fromAccounts.push(a);
			}

			if (_PaymentsInterface.transactionInput.fromAccountID) {
				if (a.id != _PaymentsInterface.transactionInput.fromAccountID && a.isTransferToAllowed) {
					_PaymentsInterface.objects.toAccounts.push(a);
				}
			} else if (a.isTransferToAllowed) {
				_PaymentsInterface.objects.toAccounts.push(a);
			}

			// set coin currency
			if (_PaymentsInterface.transactionInput.fromAccountID == a.id) {
				_PaymentsInterface.objects.transactionSettings.fromAccount = a;

				_PaymentsInterface.transactionInput.coinCurrency.coinCode = a.coins[0] ? a.coins[0].coinCode : undefined;
				_PaymentsInterface.transactionInput.coinCurrency.network = a.coins[0] ? a.coins[0].network : undefined;
				_PaymentsInterface.transactionInput.fromCoin.coinCode = a.coins[0] ? a.coins[0].coinCode : '';
				_PaymentsInterface.transactionInput.fromCoin.network = a.coins[0] ? a.coins[0].network : '';
			}

			if (source === 2 && _PaymentsInterface.transactionInput.toAccountID == a.id) {
				_PaymentsInterface.objects.transactionSettings.toAccount = a;
				_PaymentsInterface.transactionInput.toCoin.coinCode = a.coins[0] ? a.coins[0].coinCode : '';
				_PaymentsInterface.transactionInput.toCoin.network = a.coins[0] ? a.coins[0].network : '';
			}
		}
		// clear to wallet if from is the same
		if (
			(_PaymentsInterface.transactionInput.fromAccountID || _PaymentsInterface.transactionInput.toAccountID) &&
			_PaymentsInterface.transactionInput.toAccountID == _PaymentsInterface.transactionInput.fromAccountID
		) {
			_PaymentsInterface.objects.transactionSettings.toAccount = {} as iAccountView3;
			_PaymentsInterface.transactionInput.toAccountID = 0;
		}

		_PaymentsInterface.objects.accounts = pAccounts;

		multiUpdateStore.store = PaymentsInterface;
		multiUpdateStore.set = [
			{ object: 'objects', key: 'accounts', value: _PaymentsInterface.objects.accounts },
			{ object: 'objects.fromAccounts', value: _PaymentsInterface.objects.fromAccounts },
			{ object: 'objects.toAccounts', value: _PaymentsInterface.objects.toAccounts },
			source != undefined ? { object: 'objects.transactionSettings.fromAccount', value: _PaymentsInterface.objects.transactionSettings.fromAccount } : null,
			source != undefined ? { object: 'transactionInput', value: _PaymentsInterface.transactionInput } : null
		];
		await multiUpdateStore.update();
		return pAccounts;
	};

	wizardPayAccountsSetup = async (paymentsInterface?) => {
		const _PaymentsInterface = paymentsInterface ? paymentsInterface : get(PaymentsInterface);
		let _accounts: any = get(accountsIncludingSub);

		if (!_accounts || _accounts.length == 0) {
			_accounts = await getAccounts({ cache: true });
		}

		let fromAccountArray = [] as Array<iAccountView3>;
		let fromAccount = {} as iAccountView3;
		const fromAccountID = _PaymentsInterface.transactionInput.fromAccountID;
		fromAccountArray = _accounts.filter((i: any) => i.id == fromAccountID);
		fromAccount = fromAccountArray && fromAccountArray.length ? fromAccountArray[0] : ({} as iAccountView3);

		if (!fromAccount) return;

		_PaymentsInterface.objects.transactionSettings.fromAccount = fromAccount;
		_PaymentsInterface.transactionInput.fromAccountID = fromAccount.id;
		_PaymentsInterface.transactionInput.fromCoin.coinCode = fromAccount.coins[0].coinCode;
		_PaymentsInterface.transactionInput.fromCoin.network = fromAccount.coins[0].network;

		if (_PaymentsInterface.ui.wizardType === eWizardType.Pay) {
			let profile: Record<string, any> = _PaymentsInterface.profile;
			if (profile && !profile.data) {
				profile.data = await this.profileGet(profile.id);
				if (profile.data && profile.data.length) {
					profile = profile[0];
					updateStore.store = PaymentsInterface;
					updateStore.object = 'profile.data';
					updateStore.value = profile;
					await updateStore.update();
				}
			}
			if (profile && profile.data && !profile.data.preferredNetwork) {
				const toCoinCode = profile.data.toCoinCode;
				const _publickTokens = get(publicTokens);
				if (_publickTokens) {
					const findToken = _publickTokens.filter((i: any) => i.coinCode == toCoinCode);
					if (findToken.length) {
						profile.data.preferredNetwork = findToken[0].network;
						_PaymentsInterface.ui.warnAutomaticNetworkSelect = true;
					}
				}
			}
			let profileToAddress = '';
			if (profile) {
				if (profile.data && profile.data.toCoinCode) {
					_PaymentsInterface.transactionInput.coinCurrency.coinCode = profile.data.toCoinCode;
					_PaymentsInterface.transactionInput.coinCurrency.network = profile.data.preferredNetwork;
				} else {
					_PaymentsInterface.transactionInput.coinCurrency.coinCode = fromAccount.coins[0].coinCode;
					_PaymentsInterface.transactionInput.coinCurrency.network = fromAccount.coins[0].network;
				}

				_PaymentsInterface.transactionInput.toProfileID = profile.id;
				_PaymentsInterface.transactionInput.toCoin.coinCode = profile.data.toCoinCode;
				_PaymentsInterface.transactionInput.toCoin.network = profile.data.preferredNetwork;
				//TODO
				profileToAddress = profile.data.toAddress;
				if (
					(profile.data.type === eDestinationTypes.Wallet || profile.data.type === eDestinationTypes.Withdraw) &&
					!profileToAddress &&
					(_PaymentsInterface.ui.dynamicWalletAddress || _PaymentsInterface.ui.ignoreRecipient)
				) {
					// INSERT DYNAMIC WALLET ADDRESS CASE
					profileToAddress = _PaymentsInterface.ui.dynamicWalletAddress;
				}
				_PaymentsInterface.transactionInput.toNetwork = profile.data.preferredNetwork;
			}
			_PaymentsInterface.transactionInput.toAddress = profileToAddress;

			const coin = _PaymentsInterface.transactionInput.coinCurrency.coinCode;
			if (coin) {
				_PaymentsInterface.ui.amountFormat = `currency-${coin}`;
			}

			_PaymentsInterface.objects.availableAssets = await this.extractAssets();
			multiUpdateStore.store = PaymentsInterface;
			multiUpdateStore.set = [
				{ object: 'objects', key: 'fromAccount', value: _PaymentsInterface.objects.transactionSettings.fromAccount },
				{ object: 'objects.availableAssets', value: _PaymentsInterface.objects.availableAssets },
				{ object: 'transactionInput', value: _PaymentsInterface.transactionInput },
				{ object: 'ui', value: _PaymentsInterface.ui }
			];
			await multiUpdateStore.update();
		} else if (_PaymentsInterface.ui.wizardType === eWizardType.Withdraw) {
		}

		await this.changeDirection(this.isInvoice ? false : true);

		return _PaymentsInterface;
	};

	changeDirection = async (clearAmount = true) => {
		const _PaymentsInterface = get(PaymentsInterface);

		_PaymentsInterface.transactionInput.prefill = undefined;

		const direction = _PaymentsInterface.transactionInput.direction; // sending 1, receiving 2
		const from = _PaymentsInterface.transactionInput.fromCoin;
		const to = _PaymentsInterface.transactionInput.toCoin;

		// _PaymentsInterface.transactionInput.exchangeProviderType = 0;

		if (direction == 1 || !to.coinCode) {
			_PaymentsInterface.transactionInput.coinCurrency.coinCode = from.coinCode;
			_PaymentsInterface.transactionInput.coinCurrency.network = from.network;
		} else {
			_PaymentsInterface.transactionInput.coinCurrency.coinCode = to.coinCode;
			_PaymentsInterface.transactionInput.coinCurrency.network = to.network;
		}

		await storeUpdate(PaymentsInterface, _PaymentsInterface, { replace: true });

		await this.changeCoinCurrency(clearAmount);
		this.focusAmountInput();
	};

	focusAmountInput = () => {
		const el_wiz_amount = document.getElementById('wiz_amount');
		if (el_wiz_amount) el_wiz_amount.focus();
	};

	extractAssets = async () => {
		const _PaymentsInterface = get(PaymentsInterface);
		const _accountLocale: any = get(accountLocale);
		let localCurrency = _accountLocale.currency;
		if (localCurrency.split('-').length > 1) localCurrency = localCurrency.split('-')[0];
		let assets: any[] = [];
		assets = [localCurrency];

		if (_PaymentsInterface.transactionInput.fromCoin.coinCode) {
			assets.push(_PaymentsInterface.transactionInput.fromCoin.coinCode + '-' + _PaymentsInterface.transactionInput.fromCoin.network);
		}
		if (_PaymentsInterface.transactionInput.toCoin.coinCode) {
			assets.push(_PaymentsInterface.transactionInput.toCoin.coinCode + '-' + _PaymentsInterface.transactionInput.toCoin.network);
		}

		const uniqueAssets = [...new Set(assets)];

		const assetItems: any[] = [];
		for (const ua of uniqueAssets) {
			const coin = ua.split('-')[0];
			const network = ua.split('-')[1];

			if (coin == 'USD') {
				if (uniqueAssets.filter((c) => c.split('-')[0] == 'USDC' || c.split('-')[0] == 'USDT').length > 0) continue; // skip USD if USDC,USDT in array
			}
			assetItems.push({ text: coin, value: coin, value2: network });
		}
		return assetItems;
	};

	changeCoinCurrency = async (clearAmount = true) => {
		const _PaymentsInterface = get(PaymentsInterface);
		if (clearAmount) {
			_PaymentsInterface.transactionInput.fromAmount = null;
		}
		_PaymentsInterface.ui.amountFormat = `currency-${_PaymentsInterface.transactionInput.coinCurrency.coinCode}`;

		if (!_PaymentsInterface.transactionInput.coinCurrency.coinCode) return;

		if (!_PaymentsInterface.transactionInput.coinCurrency.coinCode.startsWith('USD')) {
			const fromAmount = _PaymentsInterface.objects.transactionSettings.fromAccount.coins[0].balanceCoin;
			const convAmount: any = await this.convertAmount(
				fromAmount,
				_PaymentsInterface.transactionInput.fromCoin.coinCode,
				_PaymentsInterface.transactionInput.fromCoin.network,
				_PaymentsInterface.transactionInput.coinCurrency.coinCode,
				_PaymentsInterface.transactionInput.coinCurrency.network
			);
			if (convAmount && convAmount.amountCoin) {
				_PaymentsInterface.ui.balanceConvertedToWorkingCoin = convAmount.amountCoin + ' ' + _PaymentsInterface.transactionInput.coinCurrency.coinCode;
			}
		} else {
			_PaymentsInterface.ui.balanceConvertedToWorkingCoin = '';
		}

		// let coinCurrencyNetwork = "";
		// _PaymentsInterface.transactionInput.coinCurrency.network = coinCurrencyNetwork
		multiUpdateStore.store = PaymentsInterface;
		multiUpdateStore.set = [
			{ object: 'ui', key: 'amountFormat', value: _PaymentsInterface.ui.amountFormat },
			{ object: 'ui', key: 'balanceConvertedToWorkingCoin', value: _PaymentsInterface.ui.balanceConvertedToWorkingCoin },
			{ object: 'transactionInput', key: 'amount', value: _PaymentsInterface.transactionInput.fromAmount },
			{ object: 'transactionInput', key: 'coinCurrency', value: _PaymentsInterface.transactionInput.coinCurrency }
		];
		await multiUpdateStore.update();
	};

	recipientsGet = async () => {
		const response = await fetch.POSTJSONSILENT('recipientsGet', { details: true }, { cache: true, cacheMaxAgeSeconds: 1 });
		let r;
		if (response.ok) {
			const res: iGetRecipientsResult = await response.json();
			if (res && Array.isArray(res.recipients)) {
				for (const recipient of res.recipients) {
					if (!recipient) continue;
					if (recipient.profiles && Array.isArray(recipient.profilesFull)) {
						recipient._addresses = recipient.profilesFull.map((i: any) => i.toAddress).join(' ');
					}
					if (recipient.name === 'Generic') {
						recipient._hidden = true;
					}
				}
			}
			updateStore.store = PaymentsInterface;
			updateStore.object = 'objects.recipients';
			updateStore.value = res.recipients;
			await updateStore.update();
			r = res;
		}
		return r;
	};

	recipientGetSettings = async () => {
		const response = await fetch.POSTJSONSILENT('recipientsGet', { id: -1, details: true });
		let res;
		if (response.ok) {
			res = await response.json();
			delete res['recipients'];
		}
		return res;
	};

	recipientGet = async (id: string | number) => {
		const response = await fetch.POSTJSONSILENT('recipientsGet', { id, details: true }, { cache: true, cacheMaxAgeSeconds: 1 });
		let r: iGetRecipientsResult = {} as iGetRecipientsResult;
		if (response.ok) {
			const res = await response.json();
			let recipientData: any = undefined;
			if (id === -1) {
				res.recipients = [];
			} else {
				res.recipients = res.recipients.filter((i: any) => i.id == id);
			}

			if (Array.isArray(res.recipients) && res.recipients.length) {
				for (const recipient of res.recipients) {
					if (recipient.profiles && Array.isArray(recipient.profilesFull)) {
						recipient['_addresses'] = recipient.profilesFull.map((i: any) => i.toAddress).join(' ');
					}
				}
			}
			recipientData = res;
			multiUpdateStore.store = PaymentsInterface;
			multiUpdateStore.set = [
				id !== -1 ? { object: 'recipient.name', value: recipientData && recipientData.recipients.length ? recipientData.recipients[0].name : '' } : null,
				{ object: 'recipient.id', value: id },
				{ object: 'recipient.data', value: recipientData }
			];
			await multiUpdateStore.update();
			r = res;
		}
		return r;
	};

	recipientSave = async (generic = false) => {
		let res = {} as { recipient: iAddress } & { errors?: iDataItem[] };
		if (Validate('wiz_transfer')) {
			const _NewRecipient = get(NewRecipient);
			const _PaymentsInterface = get(PaymentsInterface);
			const _newRecipientMethod: any = clone(newRecipientMethod);

			let mergeRecipientData = false;
			if (!_PaymentsInterface.ui.newRecipientDetails) {
				delete _newRecipientMethod.id;
				delete _newRecipientMethod.typeID;
				delete _newRecipientMethod.status;
				delete _newRecipientMethod.name;
				delete _newRecipientMethod.company;
				delete _newRecipientMethod.receipt;
				mergeRecipientData = true;
			}
			if (_NewRecipient.status !== eStatus.NewAdded) {
				delete _newRecipientMethod.id;
				mergeRecipientData = true;
			}
			if (!generic) {
				if (!_NewRecipient.company) {
					_NewRecipient.company = _NewRecipient.name;
				}
			} else {
				_NewRecipient.name = 'Generic';
				_NewRecipient.company = 'Generic';
				_NewRecipient.emailAddress = ''; //email not needed unless outgoing agreement -> special cases for later
			}

			await this.wizardLoading();
			const response = await fetch.POSTJSON('recipientSave', _NewRecipient);
			if (response.ok) {
				res = await response.json();
				if (res.recipient.profilesFull === undefined) {
					res.recipient.profilesFull = []; // server doesn't bring profiles key, adding jic
				}

				const dataObj = { ..._PaymentsInterface.recipient.data, recipients: [res.recipient] };
				multiUpdateStore.store = PaymentsInterface;
				multiUpdateStore.set = [
					{ object: 'recipient.id', value: res.recipient.id },
					{ object: 'recipient.name', value: res.recipient.name },
					{ object: 'recipient.data', value: dataObj }
				];
				await multiUpdateStore.update();
			}
			await this.wizardLoading(false);
		}
		const PaymentsInterfaceRecipient = get(PaymentsInterface).recipient;
		return { res, PaymentsInterfaceRecipient };
	};

	recipientUpdateDuringProfile = async (recipientData: any) => {
		const _PaymentsInterface = get(PaymentsInterface);
		let savedRecipient = undefined;

		if (isSafe(() => _PaymentsInterface.recipient.data.recipients[0])) {
			let selRec = _PaymentsInterface.recipient.data.recipients[0];
			selRec = recipientData;
			selRec.status = 3;
			await this.wizardLoading();
			const response = await fetch.POSTJSON('recipientSave', selRec);
			let res: any = undefined;
			if (response.ok) {
				res = await response.json();
				savedRecipient = res;
				if (res && res.recipient) {
					if (isSafe(() => _PaymentsInterface.recipient.data.recipients[0])) {
						_PaymentsInterface.recipient.data.recipients[0] = res.recipient;
						updateStore.store = PaymentsInterface;
						updateStore.object = 'recipient.data';
						updateStore.value = _PaymentsInterface.recipient.data;
						await updateStore.update();
					}
				}
			}
			await this.wizardLoading(false);
		}
		return savedRecipient;
	};

	wizardGetApps = async () => {
		const apps = await getApps();
		if (!apps.length) return undefined;
		const bankWithdrawalApps = apps.filter((i: any) => i.withdrawAvailable); // i.exchangeID == 3 && check why it was limited to exchangeID == 3 (SendWyre)
		const wireApps = apps.filter((i: any) => i.wireAvailable);
		// if (!bankWithdrawalApps.length) await this.createWyreUser();
		multiUpdateStore.store = PaymentsInterface;
		multiUpdateStore.set = [
			{ object: 'objects.apps', value: apps },
			{ object: 'objects.withdrawalApps', value: bankWithdrawalApps },
			{ object: 'objects.wireApps', value: wireApps }
		];
		await multiUpdateStore.update();
		return { apps, bankWithdrawalApps, wireApps };
	};

	getSelectedAppDetails = async (id) => {
		const _PaymentsInterface = get(PaymentsInterface);
		const apps = await getApps();
		console.log('getSelectedAppDetails');

		const app: AddressBook.app | undefined = apps.find((i: any) => i.id === id);
		if (app !== undefined) {
			await storeUpdate(PaymentsInterface, { 'objects.selectedApp': app });
		}
	};

	loadRecipient = async (id) => {
		const _PaymentsInterface = get(PaymentsInterface);
		if (_PaymentsInterface.recipient.id === id) return;
		const recipient = await this.recipientGet(id);
		return recipient;
	};

	recipientEdit = async (id: number, bank = false) => {
		await this.loadRecipient(id);
		// eslint-disable-next-line no-self-assign
		id = id;
		let apps: any = undefined;
		if (bank) {
			const recipient = await this.gotoStateEditRecipient(true); // will populate edit bank fields
			multiUpdateStore.store = PaymentsInterface;
			multiUpdateStore.set = [
				{ object: 'ui.editRecipientBank', value: true },
				{ object: 'ui.editFromDestination', value: false }
			];
			await multiUpdateStore.update();

			updateStore.store = NewRecipient;
			updateStore.value = recipient;
			await updateStore.update();
			apps = await this.wizardGetApps();
		}
		if (!bank || (bank && apps.apps)) {
			multiUpdateStore.store = PaymentsInterface;
			multiUpdateStore.set = [
				{ object: 'ui.editRecipient', value: true },
				{ object: 'ui.editRecipientBank', value: bank }
			];
			await multiUpdateStore.update();
			await this.navigate(true);
		}
	};

	recipientRemove = async (event: any) => {
		if (!event && !event.id) return;
		await this.wizardLoading();
		const response = await fetch.POSTJSON('recipientSave', { id: event.id, status: 4 });
		let res = undefined;
		if (response.ok) {
			res = await response.json();
		}
		await this.recipientsGet();
		await this.wizardLoading(false);
		return res;
	};

	recipientEditDone = async () => {
		await this.wizardLoading();
		const recSave = (await this.recipientSave(false)).res;
		if (recSave && Object.keys(recSave).length && !recSave.errors) {
			await this.navigate(false);
		}
		await this.wizardLoading(false);
	};

	gotoStateEditRecipient = async (onlyGetRecipient = false, clearSteps = false) => {
		const _PaymentsInterface = get(PaymentsInterface);
		let showRecipientsDetails = false;
		let allowAccounting = false;
		const recipientData = _PaymentsInterface.recipient.data.recipients[0];
		if (_PaymentsInterface.recipient.data.qboExists) {
			allowAccounting = true;
		}
		recipientData.status = 3; // update status
		if (recipientData.profilesFull && recipientData.profilesFull.length && recipientData.profilesFull.filter((i: any) => i.type == 5 && i.active).length) {
			showRecipientsDetails = true;
		} else {
			if (
				recipientData.bankCompanyType == 1 ||
				recipientData.address1 ||
				recipientData.emailAddress ||
				recipientData.bankAccountNum ||
				recipientData.accountingCategory ||
				recipientData.accountingVendor
			) {
				showRecipientsDetails = true;
			}
		}
		if (!onlyGetRecipient) {
			_PaymentsInterface.ui.newProfile = false;
			_PaymentsInterface.ui.newRecipient = false;
			_PaymentsInterface.ui.editRecipient = true;
			_PaymentsInterface.ui.allowAccounting = allowAccounting;
			_PaymentsInterface.ui.newRecipientDetails = showRecipientsDetails;
			_PaymentsInterface.ui.newRecipientBank = recipientData && recipientData.bankAccountNum ? true : false;
			_PaymentsInterface.ui.newRecipientAccounting = recipientData && recipientData.categoryID ? true : false;
			_PaymentsInterface.ui.showDoneButton = true;
			_PaymentsInterface.ui.doneButtonFunction = () => this.recipientEditDone();
			updateStore.store = NewRecipient;
			updateStore.value = recipientData;
			await updateStore.update();
		}

		return recipientData;
	};

	paySomeoneNew = async () => {
		if (Validate('wiz_transfer')) {
			await this.navigate(true);
		}
	};

	profilesGet = async (passObj?: any) => {
		const pass = passObj ? passObj : {};
		const response = await fetch.POSTJSONSILENT('getProfiles', pass);
		let r = [] as Array<iProfileViewFull>;
		if (response.ok) {
			const res = await response.json();
			r = res.profiles;
		}
		return r;
	};

	profileGet = async (id: number | string = -1) => {
		let profile = [] as Array<iProfileViewFull>;
		const response: Response = await fetch.POSTJSONSILENT('getProfiles', { id: id });
		if (response.ok) {
			const res = await response.json();
			profile = res.profiles;
		}
		return profile;
	};

	useExistingAccount = false;
	profileSave = async (config: { recipient: tPaymentMethodsRecipient; profile?: iProfileViewFull & { _dynamicWallet: boolean }; editProfile: boolean; withdrawAppID?: number }) => {
		let res: SaveProfileResult | undefined = undefined;
		if (Validate('wiz_transfer')) {
			await this.wizardLoading();
			config.profile = config.profile ? config.profile : get(NewProfile);
			const save = await profileSave({ recipient: config.recipient, profile: config.profile, editProfile: config.editProfile, withdrawAppID: config.withdrawAppID });

			if (save?.useExistingAccount) {
				updateStore.store = PaymentsInterface;
				updateStore.object = 'profile.id';
				updateStore.value = save.profile.id; // set profile id so wizardPayAccountsSetup can find it if selection missing
				await updateStore.update();
				await this.navigate(true);
			} else if (save) {
				multiUpdateStore.store = PaymentsInterface;
				multiUpdateStore.set = [
					{ object: 'profile.id', value: save.profile.id },
					{ object: 'profile.data', value: save.profile },
					{ object: 'objects.withdrawalApps', value: [] },
					{ object: 'objects.wireApps', value: save?.wireApps && save.wireApps.length ? save.wireApps : [] }
				];
				await multiUpdateStore.update();
			}
			await this.wizardLoading(false);
			res = save;
		}
		return res;
	};

	profileUpdateWithdrawalAppID = async (profileID: string | number, withdrawAppID: string | number) => {
		let res = undefined;
		const profile: Array<iProfileViewFull> = await this.profileGet(profileID);
		if (profile && profile.length) {
			await this.wizardLoading();
			const response = await fetch.POSTJSON('saveProfile', { data: { ...profile[0], withdrawAppID: withdrawAppID, status: 3 } });
			if (response.ok) {
				res = await response.json();
			}
			await this.wizardLoading(false);
		}
		return res;
	};

	withdrawHandleProfile = async (withdrawAppID) => {
		const recipientsList = (await this.recipientsGet()) as iGetRecipientsResult;
		const recipientsWithProfiles = recipientsList.recipients.filter((i) => i.profilesFull.length);
		let matchedRecipient: iAddress = {} as iAddress;
		let matchedProfile: iProfileViewFull = {} as iProfileViewFull;

		let found = false;
		for (let recipient of recipientsWithProfiles) {
			for (let profile of recipient.profilesFull) {
				if (profile.withdrawAppID === withdrawAppID) {
					matchedProfile = profile;
					matchedRecipient = recipient;
					found = true;
					break;
				}
			}
			if (found) break;
		}
		if (found) {
			const _PaymentsInterface = get(PaymentsInterface);
			_PaymentsInterface.recipient.id = matchedRecipient.id;
			_PaymentsInterface.recipient.name = matchedRecipient.name;
			_PaymentsInterface.recipient.data = recipientsList;

			_PaymentsInterface.profile.id = matchedProfile.id;
			_PaymentsInterface.profile.data = matchedProfile;

			await storeUpdate(PaymentsInterface, _PaymentsInterface);
		} else {
		}
	};

	profileEditDone = async (recipient: tPaymentMethodsRecipient, saveRecipient: boolean = false) => {
		let allowSaveProfile = true;
		let _PaymentsInterface = get(PaymentsInterface);
		if (saveRecipient) {
			const _NewRecipient = get(NewRecipient);
			const rec = await this.recipientUpdateDuringProfile(_NewRecipient);
			if (!rec) allowSaveProfile = false;
		}
		if (allowSaveProfile) {
			const ps = await this.profileSave({ recipient: recipient, editProfile: true, withdrawAppID: _PaymentsInterface.objects.withdrawAppID });
			if (ps) {
				await this.navigate(false);
			}
		}
	};

	// profileRemove = async (profile: any) => {
	// 	const response = await fetch.POSTJSON('saveProfile', { data: { ...profile, status: 4, type: 1 } }); //harcoded type:1 until server code is fixed because it's brining type 0
	// 	let res = undefined;
	// 	if (response.ok) {
	// 		res = await response.json();
	// 	}
	// 	return res;
	// };

	// profileArchive = async (profile: iProfileViewFull) => {
	// 	profile.active = false;
	// 	const response = await fetch.POSTJSON('saveProfile', { data: { ...profile, status: eStatus.Updated } }); //harcoded type:1 until server code is fixed because it's brining type 0
	// 	let res = undefined;
	// 	if (response.ok) {
	// 		res = await response.json();
	// 	}
	// 	return res;
	// };

	// eslint-disable-next-line @typescript-eslint/no-empty-function
	wizardRemoveBank = async () => {};

	checkExchangeTypesRequirement = async (_PaymentsInterface: PaymentMethods) => {
		let requireET = true;
		const _transInput = _PaymentsInterface.transactionInput;
		const _ui = _PaymentsInterface.ui;
		const _transSettings = _PaymentsInterface.objects.transactionSettings;
		const walletToWallet =
			(_transSettings.fromAccount.type === eAccountType.IncomeWallet || _transSettings.fromAccount.type === eAccountType.StorageWallet) &&
			(_transSettings.toAccount.type === eAccountType.IncomeWallet || _transSettings.toAccount.type === eAccountType.StorageWallet || _transSettings.toAccount.type === eAccountType.Exchange)
				? true
				: false;
		console.log(walletToWallet);
		if (_transInput.fromCoin.coinCode && _transInput.fromCoin.coinCode === _transInput.toCoin.coinCode && walletToWallet) {
			requireET = false;
		} else if (_ui.wizardType === eWizardType.Transfer && !walletToWallet) {
			requireET = false;
		} else if (
			_ui.wizardType === eWizardType.Pay &&
			_PaymentsInterface.profile.data &&
			_PaymentsInterface.profile.data.type !== eDestinationTypes.Wallet &&
			_PaymentsInterface.profile.data.type !== eDestinationTypes.Withdraw
		) {
			requireET = false;
		}

		return requireET;
	};

	availableExchangeProviders = async (AvailableExchangeProvidersInput: availableExchangeProvidersInput, PI?: Writable<PaymentMethods>) => {
		const exchangeTypes: tAvailableExchangeProvidersResult = {
			exchangeTypes: [],
			exchangeProviders: [],
			directRoute: false
		};
		const _PaymentsInterface: PaymentMethods = PI ? get(PI) : get(PaymentsInterface);

		if (_PaymentsInterface.transactionInput.fromAccountID) {
			let accountCoins = _PaymentsInterface.objects.accounts.find((i) => i.id == _PaymentsInterface.transactionInput.fromAccountID);
			let fromAccountCoin = accountCoins ? accountCoins.coins[0] : undefined;
			if (fromAccountCoin) {
				AvailableExchangeProvidersInput.fromCoinCode = fromAccountCoin.coinCode;
				AvailableExchangeProvidersInput.fromNetwork = fromAccountCoin.network;
			}
		}

		AvailableExchangeProvidersInput.direction = _PaymentsInterface.transactionInput.direction;

		const response = await fetch.POSTJSONSILENT('AvailableExchangeProviders', AvailableExchangeProvidersInput, { cache: true, cacheMaxAgeSeconds: 3 });
		let res = {} as tAvailableExchangeProvidersResult;
		if (response.ok) {
			res = await response.json();

			exchangeTypes.exchangeTypes = res.exchangeTypes;
			exchangeTypes.exchangeProviders = res.exchangeProviders;
			exchangeTypes.directRoute = res.directRoute;

			const exchangeTypeSelected = (res.exchangeTypes.find((i) => i.Selected)?.ID as number) ?? 0;
			const exchangeProviderSelected = (res.exchangeProviders.find((i) => i.Selected)?.ID as number) ?? 0;

			_PaymentsInterface.objects.exchangeTypes = exchangeTypes;
			_PaymentsInterface.transactionInput.exchangeProviderType = exchangeTypeSelected;
			_PaymentsInterface.transactionInput.exchangeProviderAppID = exchangeProviderSelected;

			await storeUpdate(PaymentsInterface, _PaymentsInterface);
		}
		return _PaymentsInterface;
	};

	wizardEditProfile = async (profileID: number) => {
		const profileArray: Array<iProfileViewFull> = await this.profileGet(profileID);
		let profile = {} as iProfileViewFull;
		if (!profileArray.length) return;
		profile = profileArray[0];
		let profileSetRecipientUpdate = false;
		// WIRE TRANSFER
		let withdrawalApps: any = [];
		let wireApps: any[] = [];
		let genericWireID = 0;
		let showRecipientsDetails = false;

		if (profile.type === eDestinationTypes.SpritzBill || profile.type === eDestinationTypes.SpritzBank) {
			const _SpritzApp = get(SpritzApp);
			const _PaymentsInterface = get(PaymentsInterface);

			multiUpdateStore.store = NewProfile;
			multiUpdateStore.set = [{ value: profile }];
			await multiUpdateStore.update();

			multiUpdateStore.store = PaymentsInterface;
			multiUpdateStore.set = [
				{ object: 'profile.data', value: profile },
				{ object: 'profile.id', value: profile.id },
				{ object: 'objects.withdrawAppID', value: profile.withdrawAppID }
			];
			await multiUpdateStore.update();

			_SpritzApp.ui.step = eSpritzUI.EditProfile;
			_SpritzApp.spritzConstructor.destinationName = profile.name;

			_PaymentsInterface.ui.showDoneButton = true;
			_PaymentsInterface.ui.doneButtonFunction = async () => {
				const save = await this.spritzSaveProfile(_SpritzApp);
				if (save) {
					_SpritzApp.ui.step = eSpritzUI.SelectProfile;
					_PaymentsInterface.ui.showDoneButton = false;
					await this.recipientGet(_PaymentsInterface.recipient.id);
					await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
					await this.wizardHandleWording();
				}
			};

			await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
			await this.wizardHandleWording();
		} else {
			// if (profile.type == eDestinationTypes.Wire || (profile.type == eDestinationTypes.Exchange && profile.segment == eProfileSegments.Bank)) {
			// 	showRecipientsDetails = true;

			// 	if (profile.type == eDestinationTypes.Wire) {
			// 		if (profile.segment === eProfileSegments.Bank) {
			// 			// BANK WITHDRAWAL
			// 			const apps = await this.wizardGetApps(); // also saves objects.withdrawalApps
			// 			if (apps && apps.bankWithdrawalApps.length) {
			// 				withdrawalApps = apps.bankWithdrawalApps;
			// 				genericWireID = profile.withdrawAppID;
			// 			}
			// 		} else if (profile.segment == eProfileSegments.Wire) {
			// 			// WIRE TRANSFER
			// 			const genericWire = await createWyreUser();
			// 			if (genericWire == undefined || !Array.isArray(genericWire) || (Array.isArray(genericWire) && !genericWire.length)) {
			// 				return false;
			// 			}
			// 			wireApps = genericWire;
			// 			if (genericWire && Array.isArray(genericWire) && genericWire.length == 1 && genericWire[0].id) {
			// 				genericWireID = genericWire[0].id;
			// 			}
			// 		}
			// 	}

			// 	const _PaymentsInterface = get(PaymentsInterface);
			// 	const rInfo = _PaymentsInterface.recipient.data.recipients[0];
			// 	if (!rInfo.bankAccountNum || (!rInfo.bankRoutingNum && !rInfo.bankSwiftBic) || !rInfo.bankCountry || !rInfo.address1 || !rInfo.emailAddress || !rInfo.country || !rInfo.company || !rInfo.zip) {
			// 		// MISSING RECIPIENT DAT
			// 		profileSetRecipientUpdate = true;
			// 		let _NewRecipient = get(NewRecipient);
			// 		_NewRecipient = isSafe(() => _PaymentsInterface.recipient.data.recipients[0]) ? _PaymentsInterface.recipient.data.recipients[0] : _NewRecipient;
			// 		updateStore.store = NewRecipient;
			// 		updateStore.value = _NewRecipient;
			// 		await updateStore.update();
			// 	}
			// }

			const _PaymentsInterface = get(PaymentsInterface);
			await this.availableExchangeProviders({
				fromCoinCode: _PaymentsInterface.transactionInput.fromCoin.coinCode,
				fromNetwork: _PaymentsInterface.transactionInput.fromCoin.network,
				toCoinCode: _PaymentsInterface.transactionInput.toCoin.coinCode,
				toNetwork: _PaymentsInterface.transactionInput.toCoin.network,
				profileID: profileID,
				fromAccountID: _PaymentsInterface.transactionInput.fromAccountID
			});

			multiUpdateStore.store = NewProfile;
			multiUpdateStore.set = [{ value: profile }];
			await multiUpdateStore.update();

			multiUpdateStore.store = PaymentsInterface;
			multiUpdateStore.set = [
				{ object: 'profile.data', value: profile },
				{ object: 'ui.editProfile', value: true },
				{ object: 'ui.newRecipientDetails', value: showRecipientsDetails },
				{ object: 'ui.profileSetRecipientUpdate', value: profileSetRecipientUpdate },
				{ object: 'objects.withdrawAppID', value: profile.withdrawAppID ? profile.withdrawAppID : genericWireID },
				{ object: 'objects.withdrawalApps', value: withdrawalApps },
				{ object: 'objects.wireApps', value: wireApps }
			];
			await multiUpdateStore.update();

			await this.navigate(true);
		}
	};

	wizardRemoveProfile = async (profile: any, confirmed = false) => {
		if (!confirmed) {
			recurringModals.confirmAction({ title: 'Destination Removal', text: 'Are you sure you want to remove this destination?', OnSubmitRun: () => this.wizardRemoveProfile(profile, true) });
			return;
		}
		// await this.profileRemove(profile);
		await profileRemove(profile);
		const _PaymentsInterface = get(PaymentsInterface);
		const recipient = await this.recipientGet(_PaymentsInterface.recipient.id);
		let profiles: Array<iProfileViewFull> = [];
		if (recipient && recipient.recipients && recipient.recipients[0] && Array.isArray(recipient.recipients[0].profilesFull)) {
			profiles = recipient.recipients[0].profilesFull.filter((i) => i.active);
		}
		if (!profiles.length) {
			multiUpdateStore.store = PaymentsInterface;
			multiUpdateStore.set = [
				{ object: 'ui.newProfile', value: true },
				{ object: 'ui.selectDestination', value: false }
			];
			await multiUpdateStore.update();
			await this.resetNewProfile();
		}
	};

	wizardArchiveProfile = async (profile: any, confirmed = false) => {
		if (!confirmed) {
			recurringModals.confirmAction({ title: 'Destination Archive', text: 'Are you sure you want to archive this destination?', OnSubmitRun: () => this.wizardArchiveProfile(profile, true) });
			return;
		}
		// await this.profileArchive(profile);
		await profileArchive(profile);
		const _PaymentsInterface = get(PaymentsInterface);
		const recipient = await this.recipientGet(_PaymentsInterface.recipient.id);
		let profiles: Array<iProfileViewFull> = [];
		if (recipient && recipient.recipients && recipient.recipients[0] && Array.isArray(recipient.recipients[0].profilesFull)) {
			profiles = recipient.recipients[0].profilesFull.filter((i) => i.active) ?? [];
		}
		if (!profiles.length) {
			multiUpdateStore.store = PaymentsInterface;
			multiUpdateStore.set = [
				{ object: 'ui.newProfile', value: true },
				{ object: 'ui.selectDestination', value: false }
			];
			await multiUpdateStore.update();
			await this.resetNewProfile();
		}
	};

	defaultDestinationName = async (NewProfile: NewProfileMethod) => {
		const name = `${NewProfile.toCoinCode} (${NewProfile.preferredNetwork})`;
		return name;
	};

	resetNewProfile = async () => {
		const _resetProfile = new NewProfileMethod();
		updateStore.store = NewProfile;
		updateStore.value = _resetProfile;
		await updateStore.update();

		updateStore.store = PaymentsInterface;
		updateStore.object = 'ui.profileAvailableNetworks';
		updateStore.value = [];
		await updateStore.update();
		return _resetProfile;
	};

	resetNewRecipient = async () => {
		const _resetRecipient = clone(newRecipientMethod);
		updateStore.store = NewRecipient;
		updateStore.value = _resetRecipient;
		await updateStore.update();
		return _resetRecipient;
	};

	resetTransactionInput = async (preserveAmount = false) => {
		const _PaymentsInterface = get(PaymentsInterface);
		const _PaymentsMethods = new PaymentMethods();
		const _resetTransactionInput = _PaymentsMethods.transactionInput;

		// keep from account selected so wizard doesn't crash on reinit from 2nd step
		_resetTransactionInput.fromAccountID = _PaymentsInterface.transactionInput.fromAccountID;
		_resetTransactionInput.fromCoin = _PaymentsInterface.transactionInput.fromCoin;

		if (preserveAmount) {
			_resetTransactionInput.fromAmount = _PaymentsInterface.transactionInput.fromAmount;
			_resetTransactionInput.direction = _PaymentsInterface.transactionInput.direction;
		}

		updateStore.store = PaymentsInterface;
		updateStore.object = 'transactionInput';
		updateStore.value = _resetTransactionInput;
		await updateStore.update();
		return _resetTransactionInput;
	};

	handleGenericRecipient = async () => {
		const _PaymentsInterface = get(PaymentsInterface);
		const _NewProfile = get(NewProfile);
		let success = true;
		let recipientsList: any[] = [];
		if (!_PaymentsInterface.objects.recipients.length) {
			recipientsList = await this.recipientsGet();
			if (recipientsList && Array.isArray(recipientsList['recipients'])) {
				recipientsList = recipientsList['recipients'];
			}
		} else {
			recipientsList = _PaymentsInterface.objects.recipients;
		}

		const genericRecipients = recipientsList.filter((i: any) => i.name === 'Generic');
		let saveProfile = false;
		let profileToAddress = _NewProfile.toAddress;
		if (genericRecipients.length) {
			_PaymentsInterface.recipient.id = genericRecipients[0].id;
			_PaymentsInterface.recipient.name = genericRecipients[0].name;
			_PaymentsInterface.recipient.data.recipients = genericRecipients;

			const profiles = _PaymentsInterface.recipient.data && Array.isArray(_PaymentsInterface.recipient.data.recipients) ? _PaymentsInterface.recipient.data.recipients[0].profilesFull : [];
			// if no profiles or profiles don't match coinCode
			const activeProfiles = profiles.filter((i) => i.active) ?? [];
			if (!activeProfiles.length || (activeProfiles.length && !activeProfiles.filter((i: any) => i.toCoinCode === _NewProfile.toCoinCode && i.network === _NewProfile.preferredNetwork).length)) {
				saveProfile = true;
			}
			if (saveProfile) {
				if (_PaymentsInterface.ui.ignoreRecipient) {
					_NewProfile.toAddress = ''; // SAVE WITHOUT ADDRESS BECASUE GENERIC AND DYNAMIC PROFILES SHOULD NOT SAVE ADDRESSES! // PASS ADDRESS TO API TRASANCTION API !!!
				}
				const saveProfile = await this.profileSave({
					recipient: _PaymentsInterface.recipient,
					profile: _NewProfile,
					editProfile: _PaymentsInterface.ui.editProfile,
					withdrawAppID: _PaymentsInterface.objects.withdrawAppID
				});
				if (!saveProfile) {
					success = false;
				}
			} else {
				if (profiles.length) {
					// find proper profile by ADDRESS
					const findProfile = profiles.filter((i: any) => i.toCoinCode === _NewProfile.toCoinCode && i.network === _NewProfile.preferredNetwork);
					if (_PaymentsInterface.ui.ignoreRecipient && findProfile[0] !== undefined) {
						findProfile[0].toAddress = ''; // SAVE WITHOUT ADDRESS BECASUE GENERIC AND DYNAMIC PROFILES SHOULD NOT SAVE ADDRESSES! // PASS ADDRESS TO API TRASANCTION API !!!
					}
					multiUpdateStore.store = PaymentsInterface;
					multiUpdateStore.set = [
						{ object: 'profile.id', value: findProfile[0].id },
						{ object: 'profile.data', value: findProfile[0] }
					];
					await multiUpdateStore.update();
				}
			}
		} else {
			const saveRecipient: { recipient: iAddress } = (await this.recipientSave(true)).res;
			if (!saveRecipient) {
				success = false;
			}
			if (success) {
				const _PaymentsInterface = get(PaymentsInterface);
				const _PaymentsInterfaceRecipientObject = _PaymentsInterface.recipient;
				_PaymentsInterfaceRecipientObject.data.recipients = [saveRecipient.recipient];
				if (_PaymentsInterface.ui.ignoreRecipient) {
					_NewProfile.toAddress = ''; // SAVE WITHOUT ADDRESS BECASUE GENERIC AND DYNAMIC PROFILES SHOULD NOT SAVE ADDRESSES! // PASS ADDRESS TO API TRASANCTION API !!!
				}
				const saveProfile = await this.profileSave({
					recipient: _PaymentsInterfaceRecipientObject,
					profile: _NewProfile,
					editProfile: _PaymentsInterface.ui.editProfile,
					withdrawAppID: _PaymentsInterface.objects.withdrawAppID
				});
				if (!saveProfile) {
					success = false;
				}
			}
		}

		if (_PaymentsInterface.ui.ignoreRecipient) {
			_PaymentsInterface.ui.dynamicWalletAddress = profileToAddress;
			await storeUpdate(PaymentsInterface, _PaymentsInterface);
		}

		if (success) {
			await this.wizardPayAccountsSetup();
		}
		return success;
	};

	getDestinationWalletOrigins = async () => {
		const _PaymentsInterface = get(PaymentsInterface);
		if (_PaymentsInterface.objects.destinationWalletOrigins.length) return _PaymentsInterface.objects.destinationWalletOrigins;
		const response = await fetch.POSTJSONSILENT('getDestinationWalletOrigins', {}, { cache: true, cacheMaxAgeSeconds: 60 * 60 });
		let r = [];
		if (response.ok) {
			const res = await response.json();
			r = res;
		}

		await storeUpdate(PaymentsInterface, { 'objects.destinationWalletOrigins': r }, { replace: false });

		return r;
	};

	addAnotherDestination = async () => {
		const _PaymentsInterface = get(PaymentsInterface);
		const _permissions = get(permissions);

		await this.getDestinationWalletOrigins();

		multiUpdateStore.store = PaymentsInterface;
		multiUpdateStore.set = [
			{ object: 'profile.data', value: undefined },
			{ object: 'ui.newProfile', value: true },
			{ object: 'ui.selectDestination', value: false }
		];
		await multiUpdateStore.update();
		await this.resetNewProfile();

		if (isSafe(() => _PaymentsInterface.recipient.data.recipients[0]) && _PaymentsInterface.recipient.data.recipients[0].bankAccountNum && _permissions.isMasterUser) {
			updateStore.store = NewProfile;
			updateStore.object = 'type';
			updateStore.value = 5;
			await updateStore.update();
		}
		await this.initCreateNewDestination();
	};

	initCreateNewDestination = async (type?: number) => {
		const _newProfileMethod = new NewProfileMethod();
		const _permissions = get(permissions);
		let _NewProfile = get(NewProfile);
		const _PaymentsInterface = get(PaymentsInterface);
		let _NewRecipient: iAddress = get(NewRecipient);
		let profileSetRecipientUpdate = false;
		let newRecipientDetails = false;
		let withdrawalApps: any = [];
		let wireApps: any = [];

		let saveType: eDestinationTypes;
		if (type) {
			saveType = type;
		} else {
			saveType = _NewProfile.type;
		}
		_NewProfile = _newProfileMethod;
		_NewProfile.type = saveType;

		// if ((saveType == eDestinationTypes.Wire) && _PaymentsInterface.recipient.data?.recipients[0]?.company) {
		// 	_NewProfile.name = _PaymentsInterface.recipient.data.recipients[0].company;
		// } else if (_PaymentsInterface.recipient.name) {
		// 	// _NewProfile.name = _PaymentsInterface.recipient.name;
		// }

		let proceed = true;
		// WIRE TRANSFER
		// if (_NewProfile.type == eDestinationTypes.Wire) {
		// 	// FILL OUT NEWRECIPIENT WITH STORED RECIPIENT DATA
		// 	_NewRecipient = isSafe(() => _PaymentsInterface.recipient.data.recipients[0]) ? _PaymentsInterface.recipient.data.recipients[0] : _NewRecipient;
		// 	if (_PaymentsInterface.recipient.data && !_PaymentsInterface.recipient.data.aggreementTrigger) {
		// 		const recipientSettings = await this.recipientGetSettings();
		// 		_PaymentsInterface.recipient.data = { ..._PaymentsInterface.recipient.data, ...recipientSettings };
		// 	}
		// 	if (
		// 		!_NewRecipient ||
		// 		(_NewRecipient &&
		// 			(!_NewRecipient.bankAccountNum ||
		// 				!_NewRecipient.bankCountry ||
		// 				!_NewRecipient.address1 ||
		// 				!_NewRecipient.emailAddress ||
		// 				!_NewRecipient.country ||
		// 				!_NewRecipient.company ||
		// 				!_NewRecipient.zip))
		// 	) {
		// 		if (_permissions.recipients) {
		// 			profileSetRecipientUpdate = true;
		// 		} else {
		// 			await recurringModals.noRecipientsPermissions();
		// 			proceed = false;
		// 		}
		// 	}
		// 	// update NewRecipient right away to avoid recipient inputs data bad bind (bind early)
		// 	updateStore.store = NewRecipient;
		// 	updateStore.value = _NewRecipient;
		// 	await updateStore.update();

		// 	const genericWire = await createWyreUser();
		// 	if (genericWire == undefined || !Array.isArray(genericWire) || (Array.isArray(genericWire) && !genericWire.length)) {
		// 		proceed = false;
		// 	} else {
		// 		wireApps = genericWire;
		// 	}

		// 	if (isSafe(() => _PaymentsInterface.recipient.data.recipients[0])) {
		// 		const fn = _PaymentsInterface.recipient.data.recipients[0].bankFirstName;
		// 		const ln = _PaymentsInterface.recipient.data.recipients[0].bankLastName;
		// 		if (!_NewProfile.name && fn) {
		// 			_NewProfile.name = fn + ' ' + ln;
		// 		}
		// 	}
		// } else if (_NewProfile.type == eDestinationTypes.Withdraw) {
		// 	const apps = await this.wizardGetApps(); // also saves objects.withdrawalApps
		// 	if (!apps || !apps.bankWithdrawalApps || (apps.bankWithdrawalApps && !apps.bankWithdrawalApps.length)) {
		// 		modal.modalKind = 'error';
		// 		modal.modalOpen = true;
		// 		modal.modalTitle = 'Missing Withdrawal API or Permissions';
		// 		modal.modalText = 'Please contact your account owner or customer support for further assistance.';
		// 		modal.create();
		// 		proceed = false;
		// 	} else {
		// 		withdrawalApps = apps.bankWithdrawalApps;
		// 	}
		// } else
		if (_NewProfile.type == eDestinationTypes._SpritzUniversal) {
			const recipient = await this.recipientGet(_PaymentsInterface.ui.newRecipient ? -1 : _PaymentsInterface.recipient.id);
			_PaymentsInterface.ui.isSpritz = true;
			await this.PAY_SPRITZ_process_step1(_PaymentsInterface, recipient);
		}

		if (proceed) {
			// if (_NewProfile.type == eDestinationTypes.Wire) {
			// 	newRecipientDetails = true;
			// }
			updateStore.store = NewProfile;
			updateStore.value = _NewProfile;
			await updateStore.update();

			multiUpdateStore.store = PaymentsInterface;
			multiUpdateStore.set = [
				{ object: 'ui.newProfileAdvanced', value: false },
				{ object: 'ui.newRecipientDetails', value: newRecipientDetails },
				{ object: 'ui.profileSetRecipientUpdate', value: profileSetRecipientUpdate },
				{ object: 'objects.withdrawalApps', value: withdrawalApps },
				{ object: 'objects.wireApps', value: wireApps }
			];
			await multiUpdateStore.update();
		} else {
			await this.initCreateNewDestination(eDestinationTypes.Wallet);
		}
	};

	availableNetworks = async (coinCode: string) => {
		if (!coinCode) return;
		const _Accounts = new Accounts();
		const response = await _Accounts.availableNetworks(coinCode, false);

		if (response) {
			// sort response array by isDefault and A to Z
			response.sort((a, b) => {
				const aIsDefault = a.isDefault ?? false;
				const bIsDefault = b.isDefault ?? false;

				if (aIsDefault && !bIsDefault) return -1;
				if (!aIsDefault && bIsDefault) return 1;
				return a.title.localeCompare(b.title);
			});
			console.log('%csrc\lib\components\Payments\services.ts:3147 response', 'color: #007acc;', response);
			updateStore.store = PaymentsInterface;
			updateStore.object = 'ui.profileAvailableNetworks';
			updateStore.value = response;
			await updateStore.update();
			return response;
		}
	};

	onCloseWizard = async () => {
		const _PaymentsInterface = get(PaymentsInterface);
		// CLEAR WAITING STATUS IF NOT PAID/CLOSED WIZARD BEFORE GETTING TO SUCCESS PAGE
		if (this.isInvoice && !_PaymentsInterface.ui.transactionSuccess) {
			let _Invoices = new Invoices();
			let payInvoicePayment = await _Invoices.payInvoicePayment(this.invoiceObjectFull, true);
		}

		updateStore.store = PaymentsInterface;
		updateStore.value = new PaymentMethods();
		await updateStore.update();

		updateStore.store = NewRecipient;
		updateStore.value = clone(newRecipientMethod);
		await updateStore.update();

		updateStore.store = NewProfile;
		updateStore.value = new NewProfileMethod();
		await updateStore.update();

		updateStore.store = SpritzApp;
		updateStore.value = new SpritzAppObject();
		await updateStore.update();

		updateStore.store = InvoicePaySupport;
		updateStore.value = new invoicePaySupport();
		await updateStore.update();
	};

	clearRecipientBankFields = async () => {
		const _NewRecipient = clone(NewRecipient);

		if (!isSafe(() => _NewRecipient)) return;

		const passRecipient: any = _NewRecipient;
		passRecipient['bankCompanyType'] = 0;
		passRecipient['bankAccountType'] = 0;
		passRecipient['bankCurrency'] = 'USD';
		passRecipient['bankFirstName'] = '';
		passRecipient['bankLastName'] = '';
		passRecipient['bankAccountNum'] = '';
		passRecipient['bankRoutingNum'] = '';
		passRecipient['bankSwiftBic'] = '';
		passRecipient['bankCountry'] = '';

		updateStore.store = NewRecipient;
		updateStore.value = passRecipient;
		await updateStore.update();
	};

	//////////////////
	///// SPRITZ /////
	//////////////////
}
