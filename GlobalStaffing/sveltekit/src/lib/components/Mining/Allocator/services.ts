import { get, writable } from 'svelte/store';
import { eChoice, eNFTInvoiceCostType, eTransactionStatus } from '$services/misc/types';
import fetch from '$services/utilities/fetch';
import { accountInformation, accountsIncludingSub, authenticateInit, authenticateReset, authenticateRead, storeUpdate } from '$services/utilities/stores';
import { permissions } from '$services/utilities/permissions';
import { goto } from '$app/navigation';
import { getParam, gotoAdvanced } from '$services/utilities/urls';
import { calculatePercentDifference, numberSetDecimals } from '$services/utilities/math';
import { PaymentsStore, Transaction } from '$lib/components/Payments3/services';
import { NewProfileObject, NewRecipientObject, profileSave, recipientSave, recipientsGet } from '$components/AddressBook/services';
import { RecurringModals } from '$components/modals/recurringModals';
import { authenticate } from '$services/utilities/stores';
import { eOfferProviderType, eOfferRisk, eOfferType, eStatus } from '$services/misc/types';
import { isProduction } from '$services/utilities/general';
import { MiningInvoiceServices } from '../Invoice/services';
import { PaymentsBase, Payments } from '$components/Payments3/services';
import { getTransactionDetails, transactionDetailsInit } from '$components/Transactions/services';

export class MiningPrepaymentServices {
	invoiceServices = new MiningInvoiceServices();
	paymentsBase = new PaymentsBase();
	paymentsService = new Payments();
	init = async () => {
		await storeUpdate(MiningPrepaymentUIStore, { loadingWallets: true }, { replace: false });
		await this.paymentsBase.accountsInit();
		await storeUpdate(MiningPrepaymentUIStore, { loadingWallets: false }, { replace: false });
		await this.nftInvoiceFilters();
	};

	invoiceTotalFiat = (invoice?: iNftInvoice) => {
		return this.invoiceServices.invoiceTotalFiat(invoice);
	};

	nftInvoiceFilters = async () => {
		await storeUpdate(MiningPrepaymentUIStore, { loadingFilters: true }, { replace: false });
		let filters = await this.invoiceServices.nftInvoiceFilters({ refresh: true });
		if (filters?.filters) {
			filters.filters = filters.filters.sort((a, b) => {
				if (a.Name === 'Facility') {
					return -1;
				} else if (a.Name === 'Client') {
					return 1;
				}
				return 0;
			});
		}
		await storeUpdate(MiningPrepaymentUIStore, { loadingFilters: false }, { replace: false });
		await storeUpdate(MiningPrepaymentStore, { filters: filters?.filters ?? [] }, { replace: false });
		return filters;
	};

	getInvoices = async () => {
		const _MiningPrepaymentStore = get(MiningPrepaymentStore);
		const _MiningPrepaymentUIData = new MiningPrepaymentUIData();
		const _selectedFilters = _MiningPrepaymentStore.selectedFilters;
		const invoices = await this.invoiceServices.getInvoices({ filters: _selectedFilters });
		if (_selectedFilters.typeID !== eNFTInvoiceCostType.Any) {
			_MiningPrepaymentStore.dynamicInvoiceTableHeaders = _MiningPrepaymentUIData.invoiceTableHeaders.filter((header) => header.id !== 'typeID');
		} else {
			_MiningPrepaymentStore.dynamicInvoiceTableHeaders = _MiningPrepaymentUIData.invoiceTableHeaders;
		}
		await storeUpdate(MiningPrepaymentStore, { invoices: invoices?.invoices ?? [], dynamicInvoiceTableHeaders: _MiningPrepaymentStore.dynamicInvoiceTableHeaders }, { replace: false });

		return invoices;
	};

	showInvoiceDetails = async (item: iNftInvoice) => {
		await storeUpdate(MiningPrepaymentUIStore, { showInvoiceDetails: true, invoiceDetails: item }, { replace: false });
	};

	handleInvoiceAmount = async () => {
		const _MiningPrepaymentStore = get(MiningPrepaymentStore);
		const _invoices = _MiningPrepaymentStore.invoices.filter((invoice) => invoice['_checked'] === true);
		const amount = _invoices.reduce((acc, invoice) => acc + this.invoiceTotalFiat(invoice), 0);
		await storeUpdate(MiningPrepaymentStore, { invoiceAmount: numberSetDecimals(amount, 4) }, { replace: false });
	};

	estimateAmount = async () => {
		const _MiningPrepaymentStore = get(MiningPrepaymentStore);
		const _PaymentsStore = get(PaymentsStore);
	};

	createTransaction = async () => {
		const _MiningPrepaymentStore = get(MiningPrepaymentStore);
		const _PaymentsStore = get(PaymentsStore);

		if (!_MiningPrepaymentStore.invoiceAmount) return;

		const selectedInvoices = _MiningPrepaymentStore.invoices.filter((invoice) => invoice['_checked'] === true);
		const groupInvoicesByTypeAndLocation = selectedInvoices.reduce(
			(acc: Record<number, Record<number, iNftInvoice[]>>, invoice: iNftInvoice) => {
				const type = invoice.typeID;
				const location = invoice.locationID;
				if (!acc[`${type}-${location}`]) {
					acc[`${type}-${location}`] = [];
				}
				acc[`${type}-${location}`].push(invoice);
				return acc;
			},
			{} as Record<number, Record<number, iNftInvoice[]>>
		);

		const array = Object.values(groupInvoicesByTypeAndLocation);
		const paymentRules = await this.getPaymentRules();

		await storeUpdate(MiningPaymentTransactionProgressUIStore, { open: true, transactions: new Array(array.length).fill(null) }, { replace: false });

		let successIndex = 0;
		for (let index = 0; index < array.length; index++) {
			const group = array[index] as unknown as iNftInvoice[];
			const combinedItems = group.flatMap((invoice) => invoice.items).flatMap((item) => item.items.map((i) => ({ ...i, _groupName: item.name }))) ?? [];
			const rule = paymentRules.find((rule) => rule.typeID === group[0].typeID && rule.locationID === group[0].locationID);
			const sourceAccount = _PaymentsStore.accounts.fromList.find((account) => account.id === rule?.sourceAccountID);
			const destinationAccount = _PaymentsStore.accounts.toList.find((account) => account.id === rule?.destinationAccountID);
			if (!sourceAccount || !destinationAccount) {
				const currentTransactions = [...get(MiningPaymentTransactionProgressUIStore).transactions];
				const errorRes: iCreateTransactionResult = {
					authentication: {} as iUserAuthenticationResult,
					errors: [
						{
							ID: 'error',
							Value: !sourceAccount
								? `Source account not found or lack sufficient funds. Rule ID: ${rule?.id ?? ''}`
								: `Destination account ${destinationAccount?.name ?? ''} not found. Rule ID: ${rule?.id ?? ''}`,
							Value2: '',
							Value3: '',
							Value4: '',
							Value5: ''
						}
					],
					transactionID: 0,
					profile: {} as iProfileViewFull,
					sourcewallet: '',
					blockchain: '',
					neededApprovals: []
				};
				currentTransactions[index] = { transaction: errorRes, details: undefined, group: group };
				await storeUpdate(MiningPaymentTransactionProgressUIStore, { transactions: currentTransactions }, { replace: false });
				continue;
			}
			const _receipts: iInvoiceV2Item[] = combinedItems.map((item) => ({
				item: item.description,
				id: item.id,
				qty: item.qty,
				price: item.amountFiat.toString(),
				description: item.description,
				groupName: item['_groupName'] ?? '',
				status: eStatus.Existing,
				indexValue: item.kWused,
				indexValue2: item.hashrateUsed,
				indexValue3: item.kwSpec,
				indexValue4: item.hashrateSpec
				// groupName: item._groupName
			}));

			let currentTransactions = [...get(MiningPaymentTransactionProgressUIStore).transactions];
			currentTransactions[index] = { transaction: {} as iCreateTransactionResult, details: undefined, group: group };
			await storeUpdate(MiningPaymentTransactionProgressUIStore, { transactions: currentTransactions }, { replace: false });

			const payload: Partial<iCreateTransactionPayload> = {
				rule: {
					ruleID: group[0].ruleID,
					fromAmountFiat: combinedItems.reduce((acc, item) => acc + item.amountFiat * item.qty, 0),
					nftInvoiceIDs: group.map((item) => item.id)
				},
				fromAccountID: sourceAccount.id,
				toAccountID: destinationAccount.id,
				coinCurrency: {
					coinCode: sourceAccount.coins?.[0]?.coinCode ?? '',
					network: sourceAccount.coins?.[0]?.network ?? ''
				},
				fromCoin: {
					coinCode: sourceAccount.coins?.[0]?.coinCode ?? '',
					network: sourceAccount.coins?.[0]?.network ?? ''
				},
				toCoin: {
					coinCode: destinationAccount.coins?.[0]?.coinCode ?? '',
					network: destinationAccount.coins?.[0]?.network ?? ''
				},
				authentication: {},
				direction: 1,
				receipt: _receipts
			};

			// availableNetworks
			const _availableExchangeProvidersInput: availableExchangeProvidersInput = {
				fromCoinCode: payload.fromCoin?.coinCode ?? '',
				fromNetwork: payload.fromCoin?.network ?? '',
				toCoinCode: payload.toCoin?.coinCode ?? '',
				toNetwork: payload.toCoin?.network ?? '',
				direction: payload.direction
			};
			const response = await fetch.POSTJSONSILENT('AvailableExchangeProviders', _availableExchangeProvidersInput, {
				cache: true,
				forceNewCache: false,
				cacheMaxAgeSeconds: 60,
				singleInstance: true
			});
			let availableProviders = {} as tAvailableExchangeProvidersResult;
			if (response.ok) {
				availableProviders = await response.json();
			}
			if (availableProviders && Array.isArray(availableProviders.exchangeTypes)) {
				const selectedExchangeType = availableProviders.exchangeTypes.find((type) => type.Selected) ?? availableProviders.exchangeTypes[0];
				if (selectedExchangeType) {
					payload.exchangeProviderType = selectedExchangeType.ID as number;
				}
			}

			const transaction = await fetch.POSTJSONSILENT('CreateTransaction', payload);
			let res: iCreateTransactionResult;
			let txDetails: Transactions.iGetTransactionsResult | undefined;
			currentTransactions = [...get(MiningPaymentTransactionProgressUIStore).transactions];
			if (transaction.ok) {
				res = await transaction.json();
				txDetails = await getTransactionDetails(res.transactionID, { cache: true, cacheMaxAgeSeconds: 10 });
				successIndex++;
			} else {
				res = (await transaction.json()) as iCreateTransactionResult;
			}

			currentTransactions[index] = { transaction: res, details: txDetails ?? undefined, group: group };
			await storeUpdate(MiningPaymentTransactionProgressUIStore, { transactions: currentTransactions }, { replace: false });
			console.log(res);
			if (array.length === 1 && res.transactionID) {
				goto('/payments/status?id=' + res.transactionID);
			}
		}

		if (successIndex > 0) {
			let maxTries = 20;
			while (true && get(MiningPaymentTransactionProgressUIStore).open && maxTries > 0) {
				maxTries--;
				await new Promise((resolve) => setTimeout(resolve, 1000 * 10));
				const _MiningPaymentTransactionProgressUIStore = get(MiningPaymentTransactionProgressUIStore);
				const mapNonCompletedTransactions =
					_MiningPaymentTransactionProgressUIStore?.transactions?.filter(
						(tx) => tx && tx.details && tx.details.transactions?.[0]?.confirmStatus !== eTransactionStatus.Complete && tx.details.transactions?.[0]?.confirmStatus !== eTransactionStatus.Cancelled
					) ?? [];
				if (mapNonCompletedTransactions.length > 0) {
					// for each transaction,get new tx details and replace in store
					for (const tx of mapNonCompletedTransactions) {
						if (!tx || !tx.transaction || !tx.transaction.transactionID) continue;
						await new Promise((resolve) => setTimeout(resolve, 1000));
						const txDetails = await getTransactionDetails(tx?.transaction?.transactionID, { cache: true, cacheMaxAgeSeconds: 5 });
						if (txDetails && txDetails.transactions && txDetails.transactions.length > 0) {
							const __tx: { transaction: iCreateTransactionResult; details?: Transactions.iGetTransactionsResult } | undefined =
								_MiningPaymentTransactionProgressUIStore.transactions.find((t) => t?.transaction?.transactionID === tx?.transaction?.transactionID) ?? undefined;
							if (__tx) {
								tx.details = txDetails;
							}
						}
					}
					await storeUpdate(MiningPaymentTransactionProgressUIStore, { transactions: _MiningPaymentTransactionProgressUIStore.transactions }, { replace: false });
				}
				if (!mapNonCompletedTransactions?.length) {
					break;
				}
			}
		}
	};

	showTransactionDetails = async (item: { transaction: iCreateTransactionResult; details?: Transactions.iGetTransactionsResult } | null) => {
		if (!item) return;
		await transactionDetailsInit(item.transaction.transactionID);
		// await storeUpdate(MiningPaymentTransactionProgressUIStore, { showTransactionDetails: true, transactionDetails: item }, { replace: false });
	};

	getPaymentRules = async () => {
		const response: Response = await fetch.POSTJSONSILENT('GetNftInvoiceRules', {});
		let res;
		if (response.ok) {
			res = await response.json();
			res = res?.rules ?? [];
		}
		return res ?? [];
	};

	showPaymentRules = async () => {
		const rules = await this.getPaymentRules();
		await storeUpdate(MiningPrepaymentStore, { paymentRules: rules }, { replace: false });
		await storeUpdate(MiningPrepaymentUIStore, { showPaymentRules: true }, { replace: false });
		return rules;
	};

	addPaymentRule = async () => {
		// create a blank new rule object
		const _MiningPrepaymentStore = get(MiningPrepaymentStore);
		const newRule: iNftInvoiceRule = {
			id: 0,
			typeID: 0,
			locationID: 0,
			sourceAccountID: 0,
			destinationAccountID: 0,
			status: eStatus.NewAdded
		};
		await storeUpdate(MiningPrepaymentStore, { paymentNewRule: newRule }, { replace: false });
	};

	savePaymentRules = async () => {
		let _MiningPrepaymentStore = get(MiningPrepaymentStore);
		_MiningPrepaymentStore.paymentNewRule.status = _MiningPrepaymentStore.paymentNewRule.id > 0 ? eStatus.Updated : eStatus.NewAdded;
		const payload: SaveNftInvoiceRuleInput = {
			rules: [_MiningPrepaymentStore.paymentNewRule]
		};
		const response = await fetch.POSTJSONSILENT('SaveNftInvoiceRules', payload);
		if (response.ok) {
			const _response = await response.json();

			await this.showPaymentRules();
			_MiningPrepaymentStore = get(MiningPrepaymentStore);
			await storeUpdate(MiningPrepaymentStore, { paymentRules: _MiningPrepaymentStore.paymentRules ?? [], paymentNewRule: {} as iNftInvoiceRule }, { replace: false });
			await storeUpdate(MiningPrepaymentUIStore, { rulesKey: new Date().getTime() }, { replace: false });

			return _MiningPrepaymentStore;
		}
	};

	cancelNewPaymentRule = async () => {
		await storeUpdate(MiningPrepaymentStore, { paymentNewRule: {} as iNftInvoiceRule }, { replace: false });
	};

	editPaymentRule = async (id: number) => {
		const _MiningPrepaymentStore = get(MiningPrepaymentStore);
		const rule = _MiningPrepaymentStore.paymentRules.find((rule) => rule.id === id);
		if (rule) {
			await storeUpdate(MiningPrepaymentStore, { paymentNewRule: rule }, { replace: false });
		}
	};

	deletePaymentRule = async (id: number) => {
		// call SaveNftInvoiceRules with rule status set to eStatus.Deleted
		let _MiningPrepaymentStore = get(MiningPrepaymentStore);
		const rule = _MiningPrepaymentStore.paymentRules.find((rule) => rule.id === id);
		if (!rule) {
			return;
		}
		rule.status = eStatus.Deleted;
		const payload: SaveNftInvoiceRuleInput = {
			rules: [rule]
		};
		const response = await fetch.POSTJSONSILENT('SaveNftInvoiceRules', payload);
		if (response.ok) {
			const _response = await response.json();
			await this.showPaymentRules();
			_MiningPrepaymentStore = get(MiningPrepaymentStore);
			await storeUpdate(MiningPrepaymentStore, { paymentRules: _MiningPrepaymentStore.paymentRules ?? [] }, { replace: false });
			await storeUpdate(MiningPrepaymentUIStore, { rulesKey: new Date().getTime() }, { replace: false });
		}
	};

	clearPaymentRules = async () => {
		await storeUpdate(MiningPrepaymentStore, { paymentNewRule: {} as iNftInvoiceRule }, { replace: false });
	};
}

export class MiningPrepaymentState {
	filters: iAccountNFTAssetTagCategory[] = [];
	selectedFilters: { [key: string]: any } = {
		typeID: eNFTInvoiceCostType.Any,
		approved: eChoice.No,
		processed: eChoice.No
	};
	invoices: iNftInvoice[] = [];
	recipients: iAddress[] = [];

	sourceWalletID: number = 0;
	destinationWalletID: number = 0;
	invoiceAmount: number = 0;

	dynamicInvoiceTableHeaders: iDataGridDynamicHeader[] = [];
	paymentRules: iNftInvoiceRule[] = [];
	paymentNewRule: iNftInvoiceRule = {} as iNftInvoiceRule;
}
export const MiningPrepaymentStore = writable<MiningPrepaymentState>(new MiningPrepaymentState());

export class MiningPrepaymentUIData {
	typeOptions = Object.values(eNFTInvoiceCostType)
		.filter((type) => type !== eNFTInvoiceCostType.None && typeof type !== 'string')
		.map((type) => ({ text: eNFTInvoiceCostType[type], value: type }))
		.sort((a, b) => {
			if (a.value === eNFTInvoiceCostType.Any) {
				return -1;
			} else if (b.value === eNFTInvoiceCostType.Any) {
				return 1;
			}
			return 0;
		});

	invoiceTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'ID', id: 'id', sortable: true, width: 50, minWidth: 50, maxWidth: 50, cellClass: 'fs85' },
		{ text: 'Status', id: 'status', customCellID: 'status', sortable: true, cellClass: 'fs95', width: 100 },
		{ text: 'Date', id: 'createDate', maxWidth: 80, sortable: true, dataType: 'date', cellClass: 'fs90' },
		{ text: 'Type', id: 'typeID', customCellID: 'typeID', sortable: true, maxWidth: 80 },
		{ text: 'Facility', id: 'locationID', customCellID: 'locationID', sortable: true, minWidth: 160 },
		{ text: 'Client', id: 'clientID', customCellID: 'clientID', sortable: true, maxWidth: 120 },
		{ text: 'Item', id: 'memo', customCellID: 'memo', sortable: true, minWidth: 220 },
		{ text: 'Amount', id: 'amount', customCellID: 'amount', sortable: true, width: 100 },
		{ text: 'Package', id: 'nftID', customCellID: 'nftID', sortable: true, maxWidth: 120 }
		// { text: 'Pay Invoice ID', id: 'payInvoiceID', sortable: true, cellClass: 'fs85', minWidth: 80 },
		// { text: 'Settle Date', id: 'settleDate', sortable: true, dataType: 'date', cellClass: 'fs90' },
		// { text: 'TX ID', id: 'transactionID', customCellID: 'transactionID', sortable: true, cellClass: 'fs85' }
	];

	invoiceTableDetailsHeaders: iDataGridDynamicHeader[] = [
		{ text: 'ID', id: 'id', sortable: false, width: 45, minWidth: 45, maxWidth: 45, cellClass: 'fs80' },
		{ text: 'Date', id: 'startDate', dataType: 'date', sortable: false, width: 120, minWidth: 120, maxWidth: 120, cellClass: 'fs85' },
		{ text: 'Description', id: 'description', sortable: false },
		{ text: 'Qty', id: 'qty', sortable: false, width: 80, minWidth: 80, maxWidth: 80 },
		{ text: 'Amount', id: 'amountFiat', customCellID: 'amountFiat', sortable: true },
		{ text: 'Sub Total', id: 'subTotal', customCellID: 'subTotal', sortable: true }
	];

	paymentRulesTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'ID', id: 'id', sortable: true, width: 45, minWidth: 45, maxWidth: 45, cellClass: 'fs85' },
		{ text: 'Type', id: 'typeID', customCellID: 'typeID', sortable: true },
		{ text: 'Location', id: 'locationID', customCellID: 'locationID', sortable: true },
		{ text: 'Source Wallet', id: 'sourceAccountID', customCellID: 'sourceAccountID', sortable: true },
		{ text: 'Destination Wallet', id: 'destinationAccountID', customCellID: 'destinationAccountID', sortable: true }
	];
}

export class MiningPrepaymentUIState {
	loadingFilters = false;
	loadingWallets = false;
	showInvoiceDetails = false;
	invoiceDetails: iNftInvoice = {} as iNftInvoice;
	showPaymentRules = false;

	rulesKey = 0;
}
export const MiningPrepaymentUIStore = writable<MiningPrepaymentUIState>(new MiningPrepaymentUIState());

class MiningPaymentTransactionProgressUIState {
	open = false;
	transactions: ({ transaction: iCreateTransactionResult; details?: Transactions.iGetTransactionsResult; group?: iNftInvoice[] } | null)[] = [];
	allowTxStatusChecks = false;
}
export const MiningPaymentTransactionProgressUIStore = writable<MiningPaymentTransactionProgressUIState>(new MiningPaymentTransactionProgressUIState());
