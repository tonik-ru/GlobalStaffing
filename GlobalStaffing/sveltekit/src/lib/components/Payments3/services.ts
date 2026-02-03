import { eDestinationTypes, eStatus, eLargeAmountDirective, eExchangeProviderType, eProfileSegments } from '$lib/services/misc/types';
import { writable, get } from 'svelte/store';
import fetch, { purgeCacheByEndpoint } from '$lib/services/utilities/fetch';
import { accountsIncludingSub, publicTokens, accountLocale, storeUpdate, accounts } from '$lib/services/utilities/stores';
import { windowOpen } from '$services/utilities/general';
import { round, number, isStableCoin } from '$lib/services/utilities/format';
import { Accounts, deleteApp, getApps } from '$lib/components/Accounts/services';
import { ModalCreate } from '$lib/components/modals/modalHandler';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { getAccounts, getAccountsBalances } from '$lib/components//Dashboard/services';
import { Invoices } from '$lib/components/Invoices/services';
import { deleteParam, deleteParams, getParam, pushParams } from '$lib/services/utilities/urls';
import { bbaLoaderComponent } from '../loaders/BBALoader.svelte';
import {
	profileSave,
	profileArchive,
	profileRemove,
	profileGet,
	recipientsGet,
	recipientGet,
	recipientRemove,
	profilesGet,
	NewProfileObject,
	NewRecipientObject
} from '$lib/components/AddressBook/services';
import { SpritzAppObject, eSpritzUI } from './spritz-types';
import {
	getSpritzApps,
	refreshSpritzUser,
	createSpritzUser,
	spritzConstruct,
	spritzInstitutionsSearch,
	getSpritzBillAccounts,
	spritzDestinationName,
	wizardRemoveSpritzApp,
	spritzUINewApp
} from './spritz';
import { ErrorModalAdd } from '$components/elements/services';
import Storage, { getUserStorage, removeUserStorage, setUserStorage } from '$lib/services/utilities/storage';
import { goto } from '$app/navigation';

const modal = new ModalCreate();
const recurringModals = new RecurringModals();
const storage = new Storage();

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
			{ text: 'Invoices', value: eWizardType.Invoices, icon: 'outline/invoice', title: 'Invoices' }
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

export class Transaction implements iCreateTransactionPayload {
	allowedSlippage = 0.1;
	authentication_atempt = 0;
	authentication = {};
	fromAccountID = 0;
	toAccountID = 0;
	toProfileID = 0;
	toInvestOffer = undefined as Investments.InvestOfferView | undefined;
	fromInvestPos = undefined as Investments.InvestPositionView1 | undefined;
	toInvestPos = undefined as Investments.InvestPositionView1 | undefined;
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
	receiptID = null as number | null;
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
	_wireNote = '';
	_profile = undefined as iProfileViewFull | undefined;
	_invoice = undefined as iInvoiceV2 | undefined;
}

class InvoicesState {
	invoices: iGetInvoicesResult | undefined = undefined;
	incomingInvoices: iInvoiceV2[] = [] as iInvoiceV2[];
	selectedInvoice: iInvoiceV2 | undefined = undefined;
}

export class PaymentsState {
	ui: UI = new UI();
	uiData: UI_Data = new UI_Data();
	transaction: Transaction = new Transaction();
	transactionResults: (Transaction & iCreateTransactionResult) | undefined = undefined;
	spritz = new SpritzAppObject();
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
	invoices = new InvoicesState();
}

export class PaymentsBase {
	getState() {
		return get(PaymentsStore);
	}
	updateState(newState: PaymentsState) {
		return storeUpdate(PaymentsStore, newState, { replace: true });
	}

	getUIMicroState() {
		return get(PaymentsUIMicroStore);
	}
	updateUIMicroState(newState: PaymentsUIMicroState) {
		return storeUpdate(PaymentsUIMicroStore, newState, { replace: true });
	}

	eaMsgTmr;
	estimateAmount = async (config: { state?: PaymentsState; initial?: boolean; allowEmpty?: boolean; userChangedSlippage?: boolean } = {}) => {
		let { state = this.getState(), initial = false, allowEmpty = false, userChangedSlippage = false } = config;
		if (!state.transaction.fromAmount && !allowEmpty) {
			return { state: state, response: undefined };
		}
		let passProfile: iProfileViewFull | undefined = undefined;
		if (userChangedSlippage) {
			setUserStorage('allowedSlippage', state.transaction.allowedSlippage.toString());
		}
		const user_preferences = {
			allowedSlippage: number(getUserStorage('allowedSlippage') ?? undefined)
		};

		if (state.ui.wizardType === eWizardType.Invoices) {
			state.transaction.exchangeProviderType = eExchangeProviderType.SystemExchange;
		} else if (state.ui.wizardType === eWizardType.Pay) {
			if (state.recipient?.tag == 'spritz') {
				// state.estimate = {} as tEstimateTransactionResult;
				// return { state: state, response: undefined };
			} else if (state.ui.settings.paymentWizard.ignoreRecipient) {
				state.transaction.toProfileID = -1;
				const _NewProfile = get(NewProfile);
				if (_NewProfile.toAddress && _NewProfile._toAddressRegexMatch) {
					passProfile = _NewProfile;
				} else {
					return { state: state, response: undefined };
				}
			}
		}
		const _accountsIncludingSub = get(accountsIncludingSub);
		const fromAccount = _accountsIncludingSub.find((i) => i.id === state.transaction.fromAccountID);
		const stableToStable = isStableCoin(state.transaction?.fromCoin.coinCode ?? '') && isStableCoin(state.transaction?.toCoin.coinCode ?? '');
		const isFromAutoReplenish = fromAccount?.autoReplenish && initial && state.ui.wizardType !== eWizardType.Invoices && state.transaction.exchangeProviderType === eExchangeProviderType.Defi;
		if (isFromAutoReplenish) {
			// DEFI optimized
			state.transaction.speed = 10;
		} else {
			state.transaction.speed = 3;
		}
		if (!userChangedSlippage) {
			if (isFromAutoReplenish) {
				state.transaction.allowedSlippage = 0.5;
				state.transaction.speed = 10;
				state.transaction.exchangeProviderType = eExchangeProviderType.Defi;
			} else if (state.transaction.exchangeProviderType === eExchangeProviderType.Defi && !user_preferences.allowedSlippage && !stableToStable) {
				state.transaction.allowedSlippage = 0.5;
			} else if (user_preferences.allowedSlippage && !stableToStable) {
				state.transaction.allowedSlippage = number(user_preferences.allowedSlippage);
			} else if (stableToStable) {
				state.transaction.allowedSlippage = 0.1;
			} else {
				state.transaction.allowedSlippage = 0.1;
			}
		} else {
			state.transaction.allowedSlippage = user_preferences.allowedSlippage;
		}

		state.estimate = state.estimate ?? ({} as tEstimateTransactionResult);
		state.estimate._loading = true;
		await this.updateState(state);

		let res = {} as tEstimateTransactionResult;
		clearTimeout(this.eaMsgTmr);
		this.eaMsgTmr = setTimeout(async () => {
			const _microUI = this.getUIMicroState();
			_microUI.estimateLongLoadMessageShown = true;
			await this.updateUIMicroState(_microUI);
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

			if (state.transaction.fromAmount && res.newFromAmount && res.newFromAmount > state.transaction.fromAmount) {
				state.transaction.fromAmount = res.newFromAmount;
			}

			if (!config.state) {
				state.transaction.fees = res.fromFeesFiat;
				await this.updateState(state);
			}
		} else {
			state.ui.settings.allowCreateTransaction = false;
			state.estimate._key = new Date();
			if (response.status !== 499 && state.estimate._loading) {
				state.estimate._loading = false;
			}
			if (!config.state) {
				await this.updateState(state);
			}
		}
		clearTimeout(this.eaMsgTmr);
		const _microUI = this.getUIMicroState();
		_microUI.estimateLongLoadMessageShown = false;
		await this.updateUIMicroState(_microUI);
		return { state: state, response: res };
	};

	estimateAmountWithLoader = async (config: { updateStore?: boolean; initial?: boolean; userChangedSlippage?: boolean } = {}) => {
		let { updateStore = false, initial = false, userChangedSlippage = false } = config;
		const res = await this.estimateAmount({ initial: initial, userChangedSlippage: userChangedSlippage });
		return res;
	};

	accountsInit = async (source?: number, state?: PaymentsState) => {
		let _state = state ?? this.getState();
		let _accounts: any = get(accountsIncludingSub);
		setTimeout(async () => {
			const newState = this.getState();
			const _accountsBalances = await getAccountsBalances({ accountIDs: _accounts.map((a) => a.id), cache: true });
			if (_accountsBalances) {
				for (const id of Object.keys(_accountsBalances)) {
					const av = newState.accounts.available.find((a) => a.id === parseInt(id));
					const fl = newState.accounts.fromList.find((a) => a.id === parseInt(id));
					const tl = newState.accounts.toList.find((a) => a.id === parseInt(id));
					if (av) {
						av.balanceFiat = _accountsBalances[id].balanceFiat;
						av.balanceLastCheckDt = _accountsBalances[id].balanceLastCheckDt;
						av.balanceLastError = _accountsBalances[id].balanceLastError;
						av.coins = _accountsBalances[id].coins;
					}
					if (fl) {
						const innerAccount = _accountsBalances[id].multiCoin ? _accountsBalances[id].subAccounts.find((a) => a.id === parseInt(id)) : undefined;
						fl.displayName = innerAccount ? innerAccount.displayName : _accountsBalances[id].displayName;
						fl.balanceFiat = innerAccount ? innerAccount.balanceFiat : _accountsBalances[id].balanceFiat;
						fl.balanceLastCheckDt = innerAccount ? innerAccount.balanceLastCheckDt : _accountsBalances[id].balanceLastCheckDt;
						fl.balanceLastError = innerAccount ? innerAccount.balanceLastError : _accountsBalances[id].balanceLastError;
						fl.coins = innerAccount ? innerAccount.coins : _accountsBalances[id].coins;
					}
					if (tl) {
						const innerAccount = _accountsBalances[id].multiCoin ? _accountsBalances[id].subAccounts.find((a) => a.id === parseInt(id)) : undefined;
						tl.displayName = innerAccount ? innerAccount.displayName : _accountsBalances[id].displayName;
						tl.balanceFiat = innerAccount ? innerAccount.balanceFiat : _accountsBalances[id].balanceFiat;
						tl.balanceLastCheckDt = innerAccount ? innerAccount.balanceLastCheckDt : _accountsBalances[id].balanceLastCheckDt;
						tl.balanceLastError = innerAccount ? innerAccount.balanceLastError : _accountsBalances[id].balanceLastError;
						tl.coins = innerAccount ? innerAccount.coins : _accountsBalances[id].coins;
					}
				}
				await this.updateState(newState);
				_state = newState;
			}
		}, 100);

		const pAccounts: Array<iAccountView3> = [];

		_state.accounts.fromList = [];
		_state.accounts.toList = [];

		const sourceIDURL = getParam('source');
		if (sourceIDURL) {
			_state.transaction.fromAccountID = parseInt(sourceIDURL);
			// remove param from url
			deleteParams({ source: sourceIDURL });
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

				if (_state.ui.wizardType !== eWizardType.Invoices && _state.transaction.direction === 1) {
					_state.transaction.coinCurrency.coinCode = a.coins[0] ? a.coins[0].coinCode : undefined;
					_state.transaction.coinCurrency.network = a.coins[0] ? a.coins[0].network : undefined;
				}
				_state.transaction.fromCoin.coinCode = a.coins[0] ? a.coins[0].coinCode : '';
				_state.transaction.fromCoin.network = a.coins[0] ? a.coins[0].network : '';
			}

			if ((source === 2 || _state.transaction.direction === 2) && _state.transaction.toAccountID == a.id) {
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
			await this.updateState(_state);
		}
		return _state;
	};
}

class InvoicePayments extends PaymentsBase {
	InvoicesService: Invoices;
	constructor(invoicesService?: Invoices) {
		super();
		this.InvoicesService = invoicesService || new Invoices();
	}
	loadInvoices = async (config: { state?: PaymentsState; purgeCache?: boolean } = {}) => {
		let { state = this.getState(), purgeCache = false } = config;
		const invoices = await this.InvoicesService.loadInvoices({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: purgeCache });
		if (invoices) {
			state.invoices.invoices = invoices;
			state.invoices.incomingInvoices = invoices.invoices.filter((i: any) => !i.isOwner && (i.invoiceStatus === 2 || i.invoiceStatus === 4)).sort((a, b) => b.id - a.id) ?? [];
		}
		if (!config.state) {
			await this.updateState(state);
		}
		return state;
	};

	loadInvoice = async (config: { state?: PaymentsState } = {}) => {
		let { state = this.getState() } = config;

		const _microUI = this.getUIMicroState();
		_microUI.invoicePreparingLoading = true;
		await this.updateUIMicroState(_microUI);

		const invoice = state.invoices.incomingInvoices.find((i: any) => i.publicURL === state.transaction.invoicePublicURL);
		if (invoice) {
			state = await this.INVOICE_profileHandle({ state: state, invoice: invoice });
		}
		const r = await this.estimateAmount({ state: state });
		state = r.state;
		const estimate = state.estimate;
		if (!config.state) {
			await this.updateState(state);
		}

		_microUI.invoicePreparingLoading = false;
		await this.updateUIMicroState(_microUI);

		return { state, estimate };
	};

	INVOICE_profileHandle = async (config: { state?: PaymentsState; invoice: iInvoiceV2 }) => {
		let { state = this.getState(), invoice = undefined } = config;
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
				recipient: state.recipient,
				data: state.recipientDetails ?? ({} as iGetRecipientsResult & { receipt?: any[] })
			};

			const newProfile = await profileSave({
				recipient: pmRecipient.recipient,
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

		let payInvoicePayment = await _Invoices.payInvoicePaymentByInvoice(state.invoices.selectedInvoice, false);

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
				state = await this.accountsInit(1, state);
			}
		}
		if (!config.state) {
			await this.updateState(state);
		}
		return state;
	};

	invoiceReset = async (invoice: iInvoiceV2) => {
		const _Invoices = new Invoices();
		const r = await _Invoices.payInvoicePaymentByInvoice(invoice, true);
		return r;
	};
}

export class Payments extends PaymentsBase {
	private InvoicePaymentsService = new InvoicePayments();
	payInit = async (config: { state?: PaymentsState } = {}) => {
		let $NewProfile = get(NewProfile);
		let { state = this.getState() } = config;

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
		} else {
			if (state.transaction.toProfileID && state.transaction.toProfileID > 0) {
				const profile = state.recipient?.profilesFull?.find((i) => i.id === state.transaction.toProfileID) ?? undefined;
				if (!profile) {
					state.transaction.toProfileID = 0;
					state.transaction._profile = undefined;
				}
				state.transaction._profile = profile;
				if (profile) {
					if (
						(profile.type === eDestinationTypes.Wallet || profile.type === eDestinationTypes.Withdraw) &&
						profile.toAddress == '' &&
						(profile.segment === eProfileSegments.Income || profile.segment === eProfileSegments.Vendor)
					) {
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
			await this.updateState(state);
		}

		if (state.transaction._profile) {
			this.recipientDestinationSafeCheck({
				toAddress: state.transaction._profile.toAddress ?? '',
				toCoinCode: state.transaction._profile.toCoinCode,
				preferredNetwork: state.transaction._profile.preferredNetwork
			});
		}
		return state;
	};

	payInitQuickPay = async (config: { state?: PaymentsState } = {}) => {
		let $NewProfile = get(NewProfile);
		let { state = this.getState() } = config;
		let profile: iProfileViewFull | undefined = undefined;
		state.ui.settings.paymentWizard.dynamicAddress = true;

		debugger;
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
					$NewProfile = { ...matchedProfile, ...$NewProfile, id: matchedProfile.id, _dynamicWallet: $NewProfile._dynamicWallet, status: eStatus.Updated };
				}
			}
			if (requiresProfileSave) {
				const pmRecipient: tPaymentMethodsRecipient = {
					id: state.recipient.id,
					name: state.recipient.name,
					recipient: state.recipient,
					data: state.recipientDetails ?? ({} as iGetRecipientsResult & { receipt?: any[] })
				};
				const p = await profileSave({ recipient: pmRecipient.recipient, profile: $NewProfile, editProfile: overrideProfile });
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
			await this.updateState(state);
		}
		return { state: state, profile: profile };
	};

	payPrepareTransaction = async (config: { state?: PaymentsState; profileID?: number; newProfile?: iProfileViewFull } = {}) => {
		let { state = this.getState(), profileID = state.transaction.toProfileID, newProfile = get(NewProfile) } = config;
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

		profileToAddress = selectedProfile.toAddress ?? '';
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

	changeDirection = async (config: { clearAmount?: boolean; state?: PaymentsState } = {}) => {
		let { clearAmount = true, state = this.getState() } = config;

		const microUI = this.getUIMicroState();
		microUI.changeDirectionLoading = true;
		await this.updateUIMicroState(microUI);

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

		microUI.changeDirectionLoading = false;
		await this.updateUIMicroState(microUI);

		if (!config.state) {
			await this.updateState(state);
		}
		return state;
	};

	clearPrefill = async () => {
		const $payments = this.getState();
		$payments.transaction.prefill = undefined;
		await this.updateState($payments);
	};

	extractAssets = async () => {
		const $payments = this.getState();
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
		let state = this.getState();
		if (prefill === 100) {
			state.transaction.prefill = prefill;
		} else {
			state.transaction.prefill = 0;
		}
		state.transaction.fromAmount = null;

		await this.updateState(state);
		const res: tEstimateTransactionResult | undefined = (await this.estimateAmount({ state: state, initial: true, allowEmpty: true }))?.response;
		if (res) {
			const decimals = res && res.CoinCurrency && res.CoinCurrency.decimals ? res.CoinCurrency.decimals : 2;
			const maxInWallet = res.maxCoinCurrency;
			const prefilled = Number((maxInWallet * prefill) / 100);
			state.transaction.fromAmount = round(prefilled, decimals);
			state = (await this.estimateAmount({ state: state, initial: true, allowEmpty: true }))?.state; // update estimate with new from amount
		}
		await this.updateState(state);
	};

	changeCoinCurrency = async (config: { clearAmount?: boolean; state?: PaymentsState } = {}) => {
		const { clearAmount = true, state = this.getState() } = config;

		const microUI = this.getUIMicroState();
		microUI.changeDirectionLoading = true;
		await this.updateUIMicroState(microUI);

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
			await this.updateState(state);
		}

		microUI.changeDirectionLoading = false;
		await this.updateUIMicroState(microUI);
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

	clearEstimate = async (config: { state?: PaymentsState } = {}) => {
		let { state = this.getState() } = config;
		state.estimate = undefined;
		if (!config.state) {
			await this.updateState(state);
		}
		return state;
	};

	clearTransaction = async () => {
		const $payments = this.getState();
		$payments.transaction = new Transaction();
		await this.updateState($payments);
	};

	createTransaction = async (authed: boolean, config = new CreateTransactionConfig()) => {
		config = { ...new CreateTransactionConfig(), ...config };
		let $payments = this.getState();
		const $NewProfile = get(NewProfile);
		if (!authed && $payments.ui.wizardType === eWizardType.Invoices && $payments.transaction.invoicePublicURL && $payments.invoices.selectedInvoice) {
			const r = await this.InvoicePaymentsService.loadInvoice({ state: $payments });
			if (r?.estimate && r.estimate.estimateID) {
				$payments = r.state;
				$payments.transaction.exchangeProviderType = eExchangeProviderType.SystemExchange;
				$payments.transaction.receipt = $payments.invoices.selectedInvoice?.items ?? [];
				$payments.transaction.receiptID = $payments.invoices.selectedInvoice?.id ?? null;
			} else {
				await this.InvoicePaymentsService.invoiceReset($payments.invoices.selectedInvoice);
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
							await this.updateState($payments);
							await this.estimateAmountWithLoader({ updateStore: true, initial: false });
							await this.createTransaction(false);
						};
					} else {
						await recurringModals.error({ title: 'Dusting Not Possible', text: 'The account balance is insufficient to cover the estimated fees.' });
					}

					await this.updateState($payments);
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
		debugger;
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
					if ($payments.ui.wizardType === eWizardType.Invoices) {
						let _Invoices = new Invoices();
						await _Invoices.sendSelectedPaymentMethod({
							publicID: $payments.transaction.invoicePublicURL,
							coinCode: $payments.transaction.coinCurrency.coinCode,
							network: $payments.transaction.coinCurrency.network,
							walletAddress: $payments.transaction.toAddress
						});
						$payments = await this.InvoicePaymentsService.loadInvoices({ state: $payments, purgeCache: true });
					}

					if (!authed) {
						// authentication not required if internal transaction
						storage.set('$PaymentsStore', JSON.stringify($payments));
						await goto('/payments/status');
					}
				} else {
					success = false;
					$payments.ui.settings.transactionSuccess = false;
				}

				$payments.ui.authOpen = true;
				if (success) {
					$payments.ui.authOpen = false;
				}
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
						// let title = res.errors[0].Value ?? 'Error';
						// let text = (res.errors[0].Value2 ?? res.errors[0].Value) ? '' : 'An error occurred while processing the transaction. Please try again.';
						// await recurringModals.error({ title: title, text: text });
						ErrorModalAdd({
							id: 'createTransaction-01',
							title: res.errors[0].Value ?? 'Error',
							message: (res.errors[0].Value2 ?? res.errors[0].Value) ? '' : 'An error occurred while processing the transaction. Please try again.',
							details: JSON.stringify(res),
							trace: 'Payments service - L1080',
							critical: false
						});
					} else if (Array.isArray(res) && res[0]?.ID) {
						const errorTextLong = res[0].Value.length > 80 ? true : false;
						let title = res[0].Value && !errorTextLong ? res[0].Value : 'Error';
						let text = errorTextLong ? res[0]?.Value : (res[0]?.Value2 ?? res[0]?.Value) ? '' : 'An error occurred while processing the transaction. Please try again.';
						ErrorModalAdd({
							id: 'createTransaction-02',
							title: title,
							message: text,
							details: JSON.stringify(res),
							trace: 'Payments service - L1091',
							critical: false
						});
					}
				} else if (Array.isArray(res) && res[0]?.ID === 'abort') {
					const errorTextLong = res[0].Value.length > 80 ? true : false;
					let title = res[0].Value && !errorTextLong ? res[0].Value : 'Error';
					let text = errorTextLong ? res[0].Value : (res.errors[0].Value2 ?? res.errors[0].Value) ? '' : 'An error occurred while processing the transaction. Please try again.';
					// await recurringModals.error({ title: title, text: text });
					ErrorModalAdd({
						id: 'createTransaction-03',
						title: title,
						message: text,
						details: JSON.stringify(res),
						trace: 'Payments service - L1103',
						critical: false
					});
				} else {
					await recurringModals.hellobar_success({ open: true, type: 'error', title: 'Transaction Error', message: 'An error occurred while processing the transaction. Please try again.' });
				}
			}
		} catch (error) {
			if ($payments.ui.wizardType === eWizardType.Invoices && $payments.invoices.selectedInvoice) {
				await this.InvoicePaymentsService.invoiceReset($payments.invoices.selectedInvoice);
			}
			await this.updateState($payments);
			await bbaLoaderComponent({ open: false, identifier: 'createTransaction' });
			throw new Error(`Error creating transaction: ${error}`);
		}

		await this.updateState($payments);

		return success;
	};

	availableExchangeProviders = async (config: { state?: PaymentsState; availableExchangeProvidersInput?: availableExchangeProvidersInput; forceNewCache?: boolean; newProfile?: boolean } = {}) => {
		let { state = this.getState(), availableExchangeProvidersInput = {} as availableExchangeProvidersInput, forceNewCache = false } = config;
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

		if (config.newProfile) {
			const newProfile = get(NewProfile);
			availableExchangeProvidersInput.toCoinCode = newProfile.toCoinCode;
			availableExchangeProvidersInput.toNetwork = newProfile.preferredNetwork;
		}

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
				await this.updateState(state);
			}
		}
		return state;
	};

	/////////////            /////////////
	///////////// RECIPIENTS /////////////
	/////////////            /////////////

	recipientSelect = async (config: { state?: PaymentsState; cache?: boolean; cacheMaxAgeSeconds?: number; forceNewCache?: boolean } = {}) => {
		let { state = this.getState(), cache = true, cacheMaxAgeSeconds = 60 * 3, forceNewCache = false } = config;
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
				await this.updateState(state);
			}
		}
		return state;
	};
	recipientNew = async () => {
		const $payments = this.getState();
		const newRecipient = await recipientGet(-1);
		const settingsRecipientNew = new PaymentsState().ui.settings.recipient;
		$payments.ui.settings.recipient = settingsRecipientNew;
		$payments.ui.settings.recipient.modalOpen = true;
		$payments.recipientDetails = newRecipient;
		await storeUpdate(NewRecipient, new NewRecipientObject(), { replace: true });
		await this.updateState($payments);
	};
	recipientEdit = async (id: number) => {
		const $payments = this.getState();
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
			await this.updateState($payments);
		}
	};

	recipientSave = async (config: { state?: PaymentsState; generic?: boolean; newDestination?: boolean; invoice?: iInvoiceV2 } = {}) => {
		let { state = this.getState(), generic = false, newDestination = false, invoice = undefined } = config;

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
			await purgeCacheByEndpoint('recipientsGet');
			if (res && res.recipient.profilesFull === undefined) {
				res.recipient.profilesFull = [];
			}
			const recipients = await recipientsGet({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: true, purgeEndpointCache: true });
			state.recipients = recipients.recipients;
			state.recipient = res?.recipient ?? ({} as iAddress);
			if (!config.state) {
				await this.updateState(state);
			}
			await storeUpdate(NewRecipient, new NewRecipientObject(), { replace: true });

			if (newDestination) {
				await this.recipientDestinationsNew(state.recipient.id);
			}
		}
		return { state: state, response: res };
	};
	recipientRemove = async (id: number) => {
		let $payments = this.getState();
		const remove = await recipientRemove(id);
		if (remove) {
			const recipients = await recipientsGet({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: true, purgeEndpointCache: true });
			$payments.recipients = recipients.recipients;
			if ($payments.recipient.id === id) {
				$payments = await this.recipientSelectClear(false);
				$payments = await this.recipientDestinationSelectClear(false);
				$payments.ui.settings.recipient.modalOpen = false;
			}
			await this.updateState($payments);
		}
		return $payments;
	};

	recipientSelectClear = async (updateStore = true) => {
		const $payments = this.getState();
		$payments.recipient = {} as iAddress;
		$payments.recipientDetails = {} as iGetRecipientsResult;
		if (updateStore) {
			await this.updateState($payments);
		}
		return $payments;
	};

	/////////////              /////////////
	///////////// DESTINATIONS /////////////
	/////////////              /////////////
	recipientDestinationsView = async (recipientID: number) => {
		const $payments = this.getState();
		$payments.ui.settings.destinations.modalOpen = true;
		$payments.ui.settings.destinations.mode = eDestinationsWizard.View;
		await this.updateState($payments);
	};
	recipientDestinationsNew = async (recipientID: number) => {
		await this.recipientDestinationFormClear();
		let state = this.getState();
		state.ui.settings.destinations.modalOpen = true;
		state.ui.settings.destinations.mode = eDestinationsWizard.New;
		await this.updateState(state);
	};
	recipientDestinationsNewTypeInit = async (config: { state?: PaymentsState } = {}) => {
		let { state = this.getState() } = config;
		let $NewProfile = get(NewProfile);
		if (
			state.ui.settings.destinations.type === eDestinationTypes._SpritzUniversal ||
			state.ui.settings.destinations.type === eDestinationTypes.SpritzBank ||
			state.ui.settings.destinations.type === eDestinationTypes.SpritzCard ||
			state.ui.settings.destinations.type === eDestinationTypes.SpritzBill
		) {
			state.spritz.ui.step = eSpritzUI.SelectApp;
			const apps = await getSpritzApps(undefined);
			state.spritz.spritzApps = apps;
			$NewProfile.type = eDestinationTypes.SpritzBill;
		} else if (state.ui.settings.destinations.type === eDestinationTypes.Wallet) {
			state = await this.availableExchangeProviders({ state: state, forceNewCache: true });
			const origins = await this.getDestinationWalletOrigins({ state: state });
			state = origins.state;
			state.uiData.destinationWalletOrigins = origins.response;
		} else if (state.ui.settings.destinations.type === eDestinationTypes.Withdraw) {
			$NewProfile.type = eDestinationTypes.Withdraw;
		}
		if (!config.state) {
			await this.updateState(state);
		}
		await storeUpdate(NewProfile, $NewProfile, { replace: true });
		return state;
	};
	recipientDestinationsEdit = async (profileID: number) => {
		const $payments = this.getState();
		let $NewProfile = get(NewProfile);
		const profile = await profileGet(profileID);
		let res: iProfileViewFull | undefined = undefined;
		if (Array.isArray(profile) && profile.length) {
			const profileData = profile[0];
			const isDynamicWallet = !profileData.toAddress || profileData.destinationWalletOriginID > 0;
			$payments.transaction.toProfileID = profileData.id;
			$payments.transaction._profile = profileData;
			$NewProfile = { ...$NewProfile, ...profileData, toAddress: profileData.toAddress ?? '', _dynamicWallet: isDynamicWallet };
			console.log('profile[0]', profileData, 'isDynamicWallet', isDynamicWallet);
			$payments.ui.settings.destinations.modalOpen = true;
			$payments.ui.settings.destinations.mode = eDestinationsWizard.Edit;
			$payments.ui.settings.destinations.type = profileData.type;
			if (
				profileData.type === eDestinationTypes._SpritzUniversal ||
				profileData.type === eDestinationTypes.SpritzBank ||
				profileData.type === eDestinationTypes.SpritzCard ||
				profileData.type === eDestinationTypes.SpritzBill
			) {
				$payments.spritz.spritzApps = await getSpritzApps();
				$payments.spritz.id = profileData.withdrawAppID;
				if (profileData.type === eDestinationTypes.SpritzBill) {
					const billAccounts = await getSpritzBillAccounts($payments.spritz.id);
					const matchBillAccount = billAccounts.find((i) => i.Id === profileData.toAddress) ?? undefined;
					if (matchBillAccount) {
						$payments.spritz.spritzConstructor.billTypeID = Number(matchBillAccount.BillType);
						$payments.spritz.spritzConstructor.institutionName = matchBillAccount.Institution;
						$payments.spritz.spritzConstructor.destinationName = profileData.name;
					}
				} else if (profileData.type === eDestinationTypes.SpritzBank) {
					$payments.spritz.spritzConstructor.bankInformation.accountNumber = profileData?.bankSettings?.AccountNumber ?? '****';
					$payments.spritz.spritzConstructor.bankInformation.routingNumber = profileData?.bankSettings?.RoutingNumber ?? '****';
					$payments.spritz.spritzConstructor.bankInformation.holder = profileData.name;
				}
			}
			await storeUpdate(NewProfile, $NewProfile, { replace: true });

			await this.updateState($payments);
			res = profileData;
		}
		return res;
	};
	recipientDestinationsSave = async () => {
		let $payments = this.getState();
		let res: SaveProfileResult | undefined = undefined;
		const profile = get(NewProfile);
		const recipientObject: tPaymentMethodsRecipient = {
			name: $payments.recipient.name,
			id: $payments.recipient.id,
			recipient: $payments.recipient,
			data: $payments.recipientDetails as iGetRecipientsResult & { receipt?: any[] }
		};
		const valid = await this.recipientDestinationsValidate({ profile: profile, recipient: recipientObject });

		if (!valid) {
			return await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Invalid Destination', message: 'Please fill out all required fields.' });
		}

		if ($payments.ui.settings.destinations.type === eDestinationTypes.Withdraw && profile.withdrawAppID) {
			profile.segment = eProfileSegments.Bank;
			profile.toCoinCode = 'USDC';
			profile.preferredNetwork = 'ETH';
		}

		const save = await profileSave({
			recipient: recipientObject.recipient,
			profile: profile,
			editProfile: $payments.ui.settings.destinations.mode === eDestinationsWizard.Edit ? true : false,
			spritz:
				$payments.ui.settings.destinations.type === eDestinationTypes._SpritzUniversal ||
				$payments.ui.settings.destinations.type === eDestinationTypes.SpritzBank ||
				$payments.ui.settings.destinations.type === eDestinationTypes.SpritzCard ||
				$payments.ui.settings.destinations.type === eDestinationTypes.SpritzBill
					? $payments.spritz
					: undefined
		});
		if (save) {
			if (save.existingAccount) {
				await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Destination Already Exists', message: 'Destination with matching wallet address, coin and network already exists.' });
				res = undefined;
			} else {
				const recipients = await recipientsGet({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: true, purgeEndpointCache: true });
				await purgeCacheByEndpoint('getProfiles');
				const affectedRecipientID = save.profile?.addressID ?? 0;
				let matchRecipient = $payments.recipient.id === affectedRecipientID || false;

				if ($payments.transaction.toProfileID === save.profile?.id || matchRecipient) {
					$payments.transaction.toProfileID = save.profile?.id ?? 0;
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
				await this.updateState($payments);
				await this.payInit();
			}
		}
		res = save;
		return res;
	};
	recipientDestinationsValidate = async (config: { profile: NewProfileObject; recipient: tPaymentMethodsRecipient }) => {
		let { profile, recipient } = config;
		const $payments = this.getState();
		debugger;
		if ($payments.ui.settings.destinations.type === eDestinationTypes.Wallet) {
			if (profile._dynamicWallet) {
				if (profile.toCoinCode && profile.preferredNetwork && profile.name) {
					return true;
				}
			} else {
				if (profile.toAddress && profile.toCoinCode && profile.preferredNetwork && profile.name) {
					return true;
				}
			}
		} else if ($payments.ui.settings.destinations.type === eDestinationTypes.Withdraw) {
			if (profile.withdrawAppID && profile.name) {
				return true;
			}
		} else if (
			$payments.ui.settings.destinations.type === eDestinationTypes._SpritzUniversal ||
			$payments.ui.settings.destinations.type === eDestinationTypes.SpritzBank ||
			$payments.ui.settings.destinations.type === eDestinationTypes.SpritzCard ||
			$payments.ui.settings.destinations.type === eDestinationTypes.SpritzBill
		) {
			if ($payments.ui.settings.destinations.mode === eDestinationsWizard.Edit) {
				if ($payments.spritz.spritzConstructor.destinationName) {
					return true;
				}
			} else {
				if ($payments.spritz.id) {
					if ($payments.spritz.spritzConstructor.billTypeID && $payments.spritz.spritzConstructor.institutiontID && $payments.spritz.spritzConstructor.toAddress) {
						return true;
					} else if (
						$payments.spritz.spritzConstructor.bankInformation.accountNumber &&
						$payments.spritz.spritzConstructor.bankInformation.routingNumber &&
						$payments.spritz.spritzConstructor.bankInformation.holder
					) {
						return true;
					}
				}
			}
		}
		return false;
	};

	recipientDestinationsRemove = async (profile: iProfileViewFull, confirm = false) => {
		let $payments = this.getState();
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
				await this.updateState($payments);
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
		let $payments = this.getState();
		if (r) {
			const recipients = await recipientsGet({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: true, purgeEndpointCache: true });
			$payments.recipients = recipients.recipients;
			await this.updateState($payments);
		}
	};
	recipientDestinationEditInit = async (profile: iProfileViewFull) => {
		await storeUpdate(NewProfile, profile, { replace: true });
	};
	recipientDestinationFormClear = async () => {
		await storeUpdate(NewProfile, new NewProfileObject(), { replace: true });
		const _payments = this.getState();
		_payments.spritz = new SpritzAppObject();
		const newUI = new UI();
		_payments.ui.settings.paymentWizard.offerExistingProfile = undefined;
		_payments.ui.settings.destinations = newUI.settings.destinations;
		await this.updateState(_payments);
	};
	recipientDestinationSafeCheck = async (config: { toAddress?: string; toCoinCode?: string; preferredNetwork?: string } = {}) => {
		const $NewProfile = get(NewProfile);
		const $payments = this.getState();

		let walletDetails: any | undefined = undefined;
		if ($NewProfile._toAddressRegexMatch || $payments.ui.settings.destinations.mode === eDestinationsWizard.Edit) {
			walletDetails = await this.getWalletDetails({
				address: $NewProfile.toAddress,
				network: $NewProfile.preferredNetwork,
				coinCode: $NewProfile.toCoinCode
			});
		} else if (config?.toAddress) {
			walletDetails = await this.getWalletDetails({
				address: config.toAddress,
				network: config.preferredNetwork ?? '',
				coinCode: config.toCoinCode ?? ''
			});
		}
		return walletDetails;
	};
	recipientDestinationGenericInit = async (config: { state?: PaymentsState } = {}) => {
		let { state = this.getState() } = config;
		const _microUI = this.getUIMicroState();
		_microUI.quickPay.allowEnterDestinationName = false;
		await this.updateUIMicroState(_microUI);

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
		debugger;
		if ($NewProfile.toAddress && $NewProfile.toCoinCode && $NewProfile.preferredNetwork) {
			const getProfiles = await profilesGet();
			const profile = getProfiles.find((i: any) => i.toAddress === $NewProfile.toAddress && i.addressID !== genericRecipientID && i.name?.toLowerCase() !== 'generic');
			if (profile) {
				state.ui.settings.paymentWizard.offerExistingProfile = profile;
			} else {
				if ($NewProfile._toAddressRegexMatch) {
					this.recipientDestinationSafeCheck();
					state.ui.settings.paymentWizard.offerExistingProfile = undefined;
				}
			}
		} else {
			state.ui.settings.paymentWizard.offerExistingProfile = undefined;
		}

		if (!config.state) {
			await this.updateState(state);
		}

		await this.payInit();

		_microUI.quickPay.allowEnterDestinationName = true;
		await this.updateUIMicroState(_microUI);

		return state;
	};
	recipientDestinationCheckExisting = async () => {
		const $NewProfile = get(NewProfile);
		let state = this.getState();
		state.ui.settings.paymentWizard.offerExistingProfile = undefined;
		if ($NewProfile.toAddress && $NewProfile.toCoinCode && $NewProfile.preferredNetwork) {
			const getProfiles = await profilesGet();
			const profile = getProfiles.find((i) => i.toAddress === $NewProfile.toAddress && i.toCoinCode === $NewProfile.toCoinCode && i.preferredNetwork === $NewProfile.preferredNetwork);
			if (profile) {
				state.ui.settings.paymentWizard.offerExistingProfile = profile;
			}
		}
		await this.updateState(state);
	};
	recipientDestinationGenericSwitchToExisting = async (profile: iProfileViewFull | undefined) => {
		let state = this.getState();
		if (profile) {
			const matchRecipient = state.recipients.find((i: any) => i.id === profile.addressID);
			if (!matchRecipient) return;
			state.recipient = matchRecipient;
			state = await this.recipientSelect({ state: state });
			state.transaction.toProfileID = profile.id;
			state.transaction._profile = profile;
			state.ui.settings.paymentWizard.ignoreRecipient = false;
			state = await this.payInit({ state: state });
			await this.updateState(state);

			await this.recipientDestinationFormClear();
		}
	};

	recipientDestinationSelectClear = async (updateStore = true) => {
		const $payments = this.getState();
		$payments.transaction.toProfileID = 0;
		$payments.transaction._profile = undefined;
		$payments.ui.settings.allowEstimate = false;
		if (updateStore) {
			await this.updateState($payments);
		}
		return $payments;
	};
	getDestinationWalletOrigins = async (config: { state?: PaymentsState } = {}) => {
		let { state = this.getState() } = config;
		if (state.uiData.destinationWalletOrigins.length) return { state: state, response: state.uiData.destinationWalletOrigins };
		const response = await fetch.POSTJSONSILENT('getDestinationWalletOrigins', {}, { cache: true, cacheMaxAgeSeconds: 60 * 60 });
		let r: iLookupItem[] = [] as iLookupItem[];
		if (response.ok) {
			const res = await response.json();
			r = res as iLookupItem[];
		}

		if (!config.state) {
			await this.updateState(state);
		}

		return { state: state, response: r };
	};

	getWalletDetails = async (payload: GetWalletDetailsInput) => {
		if (!payload) return;
		const $walletDetailsList = get(walletDetailsListStore);
		const cached = $walletDetailsList.list[payload.address] ?? undefined;
		let shieldSafe = false;
		walletDetailsListStore.update((prev) => ({ ...prev, loading: true, shieldSafe: shieldSafe }));
		let res = cached;
		if (!cached) {
			const response = await fetch.POSTJSONSILENT('getWalletDetails', payload, { cache: true, cacheMaxAgeSeconds: 100000, deepCacheMinutes: 60, errorHandler: { customErrorHandler: true } });
			if (response.ok) {
				res = await response.json();
				walletDetailsListAdd(payload.address, res);
			}
		}

		if (res) {
			if (res.isContract) {
				shieldSafe = false;
			} else {
				shieldSafe = true;
			}
		}

		walletDetailsListStore.update((prev) => ({ ...prev, loading: false, shieldSafe: shieldSafe }));
		return res;
	};

	// SPRITZ
	spritzStepModalInit = async () => {
		let state = this.getState();
		state.spritz.ui.stepModal = true;
		state = await this.recipientDestinationsNewTypeInit({ state: state });
		await this.updateState(state);
	};
	spritzConstruct = async () => {
		const $payments = this.getState();
		const object = await spritzConstruct($payments.spritz, $payments.ui.settings.apps);
		$payments.spritz = object;
		await this.updateState($payments);
		return object;
	};
	spritzInstitutionsSearch = async () => {
		const $payments = this.getState();
		const institutions = await spritzInstitutionsSearch($payments.spritz);
		$payments.spritz.spritzConstructor.institutions = institutions ?? [];
		await this.updateState($payments);
		return institutions;
	};
	createSpritzUser = async () => {
		let state = this.getState();
		const user = await createSpritzUser({ spritz: state.spritz });
		if (user && (user.errors === null || user.errors?.length === 0)) {
			await recurringModals.hellobar_success({ open: true, type: 'success', message: 'Your Spritz account is set up, and you can now choose it as your payment destination.' });
			state = await this.recipientDestinationsNewTypeInit({ state: state });
			state.spritz.ui.stepModal = false;
			await this.updateState(state);
		}
	};
	refreshSpritzUser = async (config: { appID?: number; purgeCache?: boolean } = {}) => {
		let { appID = 0, purgeCache = false } = config;
		const $payments = this.getState();
		const refresh = await refreshSpritzUser({ appID: appID, purgeCache: purgeCache });
		const res = refresh;
		const apps = await getSpritzApps(undefined);
		const timeNow = new Date();
		const _spritzApp = $payments.spritz;
		if (res && res.app?.providerSpritzData?.kycComplete) {
			// await getApps(true);
		} else {
			// if (!slientRefresh) {
			// 	_spritzApp.ui.kyc.showNotification = true;
			// 	_spritzApp.ui.kyc.kycURL = res.app.providerSpritzData.kycUrl;
			// 	_spritzApp.ui.kyc.appID = AppId;
			// 	windowOpen(res.app.providerSpritzData.kycUrl, '_blank');
			// 	await storeUpdate(PaymentsInterface, $payments, { replace: true });
			// }
		}
		return res;
	};
	spritzDestinationName = async () => {
		const $payments = this.getState();
		const ss = await spritzDestinationName($payments.spritz);
		$payments.spritz.spritzConstructor.destinationName = ss;
		await this.updateState($payments);
		return ss;
	};
	spritzInstitutionSelected = async () => {
		const $payments = this.getState();
		const institutionObject = $payments.spritz.spritzConstructor.institutions.find((i) => i.ID == $payments.spritz.spritzConstructor.institutiontID) ?? ({} as iDataItem);
		$payments.spritz.spritzConstructor.institutionSelected = institutionObject;
		await this.updateState($payments);
	};
	spritzRemoveApp = async (spritzApp: any) => {
		const res = await deleteApp(spritzApp);
		await this.recipientDestinationsNewTypeInit();
		return res;
	};

	// MISCELLANEOUS
	availableNetworks = async (coinCode: string) => {
		if (!coinCode) return;
		const _Accounts = new Accounts();
		const $payments = this.getState();
		$payments.uiData._availableNetworksLoading = true;
		await this.updateState($payments);
		const response = await _Accounts.availableNetworks(coinCode, false);
		console.log('response', response, coinCode);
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
		await this.updateState($payments);
		return response;
	};
}
export const PaymentsStore = writable(new PaymentsState());

export const SourceDestinationProcess = async (config: { state?: PaymentsState } = {}) => {
	let { state = get(PaymentsStore) } = config;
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
		await storeUpdate(PaymentsStore, state, { replace: true });
	}
	return state;
};

export const initWizardType = async (config: { fresh?: boolean; type?: eWizardType } = {}) => {
	let { fresh = true } = config;
	console.log('init wizard type');
	const InvoicesService = new InvoicePayments();
	const payments = new Payments();
	// await payments.recipientDestinationFormClear();
	const $payments = get(PaymentsStore);
	let freshPayments = fresh ? new PaymentsState() : $payments;
	freshPayments.ui.wizardType = config.type ?? $payments.ui.wizardType;
	freshPayments.ui.wizardTypeLoading = true;
	await storeUpdate(PaymentsStore, freshPayments, { replace: true });

	if (freshPayments.ui.wizardType === eWizardType.Invoices) {
		const invoiceID = getParam('id');
		if (invoiceID) {
			freshPayments.transaction.invoicePublicURL = invoiceID;
		}
		freshPayments = await InvoicesService.loadInvoices({ state: freshPayments, purgeCache: true });
		freshPayments.transaction.fromAccountID = 0;
		freshPayments.ui.settings.paymentWizard.ignoreRecipient = false;
	} else {
		freshPayments.transaction.fromAccountID = $payments.transaction.fromAccountID;
		freshPayments.ui.settings.paymentWizard.ignoreRecipient = $payments.ui.settings.paymentWizard.ignoreRecipient;
	}

	freshPayments = await payments.accountsInit(undefined, freshPayments);

	freshPayments.ui.wizardTypeLoading = false;
	await storeUpdate(PaymentsStore, freshPayments, { replace: true });

	const typeParam = freshPayments.ui.wizardType === eWizardType.Transfer ? 'transfer' : freshPayments.ui.wizardType === eWizardType.Pay ? 'pay' : 'invoice';
	pushParams(new URLSearchParams({ type: typeParam.toString() }));
};

export const PaymentsIntefraceClear = async () => {
	await storeUpdate(PaymentsStore, new PaymentsState(), { replace: true });
};

export class PaymentsUIMicroState {
	changeDirectionLoading = false;
	estimateLongLoadMessageShown = false;
	invoicePreparingLoading = false;

	quickPay = {
		allowEnterDestinationName: false
	};
}
export const PaymentsUIMicroStore = writable(new PaymentsUIMicroState());

export const NewRecipient = writable(new NewRecipientObject());

export const NewProfile = writable(new NewProfileObject());

class CreateTransactionConfig {
	resetPrefill? = false;
	confirmedFiatAmountByUser? = 0;
	confirmedCoinAmountByUser? = 0;
}

export const getWizardApps = async (forcePull = false) => {
	const $payments = get(PaymentsStore);
	const apps = await getApps(forcePull);
	if (!apps.length) return undefined;
	const bankWithdrawalApps = apps.filter((i: any) => i.withdrawAvailable);
	const wireApps = apps.filter((i: any) => i.wireAvailable);
	$payments.ui.settings.apps = apps;
	await storeUpdate(PaymentsStore, $payments, { replace: true });
	return { apps, bankWithdrawalApps, wireApps };
};

type getWalletDetailsResultCoin = {
	Balance: number;
	Coin: {
		CoinCode: string;
		ContractAddress: string;
		Decimals: number;
		IsNative: boolean;
		NativeCoinCode: string;
		Network: string;
		bbCoinCode: string;
		bbContractAddress: string;
		coinCodeDisplayName: string;
		creditCustomerID: number;
		displayName: string;
		isBBNetwork: boolean;
		isColdStorage: boolean;
		isCredit: boolean;
		preserveWallet: string;
		walletSupport: boolean;
	};
	LastTransactions: {
		Amount: number;
		Date: string;
		IsIncoming: boolean;
	}[];
};
type getWalletDetailsResult = {
	coins: getWalletDetailsResultCoin[];
	errorMessage: string | null;
	explorerURL: string;
	firstTxDate: string;
	incomingTransactionCount: number;
	isContract: boolean;
	isSuccess: boolean;
	knownAccountName: string;
	outcomingTransactionCount: number;
};
type walletDetailsListState = {
	list: Record<string, getWalletDetailsResult>;
	loading: boolean;
	open: boolean;
	details: getWalletDetailsResult;
	shieldSafe: boolean;
	_checkAddress?: string;
};
export const walletDetailsListStore = writable({ list: {}, loading: false, open: false, details: {} as getWalletDetailsResult, shieldSafe: false } as walletDetailsListState);
const walletDetailsListClear = () => {
	walletDetailsListStore.set({ list: {}, loading: false, open: false, details: {} as getWalletDetailsResult, shieldSafe: false });
};
const walletDetailsListAdd = (walletAddress: string, walletDetails: getWalletDetailsResult) => {
	walletDetailsListStore.update((prev) => ({ ...prev, loading: false, list: { ...prev.list, [walletAddress]: walletDetails } }));
};
const walletDetailsListRemove = (walletAddress: string) => {
	const list = get(walletDetailsListStore).list;
	delete list[walletAddress];
	walletDetailsListStore.update((prev) => ({ ...prev, list }));
};
export const walletDetailsListOpen = (walletAddress: string) => {
	walletDetailsListStore.update((prev) => ({ ...prev, open: true, details: prev.list[walletAddress], _checkAddress: walletAddress }));
};
export const walletDetailsListClose = () => {
	walletDetailsListStore.update((prev) => ({ ...prev, open: false }));
};
