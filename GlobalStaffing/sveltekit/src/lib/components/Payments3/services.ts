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

	loadInvoices = async (config: { state?: Payments; purgeCache?: boolean } = {}) => {
		let { state = get(PaymentsInterface), purgeCache = false } = config;
		const invoices = await invoicesClass.loadInvoices({ cache: true, cacheMaxAgeSeconds: 60, forceNewCache: purgeCache });
		if (invoices) {
			state.invoices.invoices = invoices;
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
		const res = await this.estimateAmount({ initial: initial });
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
						$payments = await $payments.invoices.loadInvoices({ state: $payments, purgeCache: true });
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
		}
	};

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

const getWizardApps = async (forcePull = false) => {
	const $payments = get(PaymentsInterface);
	const apps = await getApps(forcePull);
	if (!apps.length) return undefined;
	const bankWithdrawalApps = apps.filter((i: any) => i.withdrawAvailable);
	const wireApps = apps.filter((i: any) => i.wireAvailable);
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
	// const res = await deleteApp(spritzApp);
	// let _spritzApps = await this.getSpritzApps(undefined, true);
	// const _SpritzApp = get(SpritzApp);
	// _SpritzApp.spritzApps = _spritzApps;
	// if (!_spritzApps.length) {
	// 	_SpritzApp.ui.step = eSpritzUI.CreateApp;
	// } else {
	// 	_SpritzApp.ui.step = eSpritzUI.SelectApp;
	// }
	// await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
	// return res;
};

const spritzUINewApp = async (type) => {
	// const _SpritzApp = get(SpritzApp);
	// const _PaymentsInterface = get(PaymentsInterface);
	// const SpritzDestintations = _PaymentsInterface.recipient.data.recipients[0].profilesFull.filter(
	// 	(i) => i.type === eDestinationTypes.SpritzBill || i.type === eDestinationTypes.SpritzBank || i.type === eDestinationTypes.SpritzCard
	// );
	// const spritzApps = await this.getSpritzApps(undefined, true);
	// _SpritzApp.spritzApps = spritzApps;
	// if (spritzApps.length && type !== 'app') {
	// 	_SpritzApp.ui.step = eSpritzUI.SelectApp;
	// } else {
	// 	_SpritzApp.ui.step = eSpritzUI.CreateApp;
	// }
	// await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
};

const spritzBankMode = async () => {
	const _SpritzApp = get(SpritzApp);
	const _PaymentsInterface = get(PaymentsInterface);
	_SpritzApp.ui.step = eSpritzUI.EnterBankingInformation;
	await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
};
