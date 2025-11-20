import { get, writable } from 'svelte/store';
import { eNFTInvoiceCostType } from '$services/misc/types';
import fetch from '$services/utilities/fetch';
import { accountInformation, accountsIncludingSub, authenticateInit, authenticateReset, authenticateRead, storeUpdate } from '$services/utilities/stores';
import { permissions } from '$services/utilities/permissions';
import { goto } from '$app/navigation';
import { getParam, gotoAdvanced } from '$services/utilities/urls';
import { calculatePercentDifference } from '$services/utilities/math';
import { PaymentsStore, Transaction } from '$lib/components/Payments3/services';
import { NewProfileObject, NewRecipientObject, profileSave, recipientSave, recipientsGet } from '$components/AddressBook/services';
import { RecurringModals } from '$components/modals/recurringModals';
import { authenticate } from '$services/utilities/stores';
import { eOfferProviderType, eOfferRisk, eOfferType, eStatus } from '$services/misc/types';
import { isProduction } from '$services/utilities/general';
import { MiningInvoiceServices } from '../Invoice/services';
import { PaymentsBase } from '$components/Payments3/services';

export class MiningPrepaymentServices {
	invoiceServices = new MiningInvoiceServices();
	paymentsBase = new PaymentsBase();
	init = async () => {
		await storeUpdate(MiningPrepaymentUIStore, { loadingWallets: true }, { replace: false });
		await this.paymentsBase.accountsInit();
		await storeUpdate(MiningPrepaymentUIStore, { loadingWallets: false }, { replace: false });
		await this.nftInvoiceFilters();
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
		const amount = _invoices.reduce((acc, invoice) => acc + invoice.items[0].totalFiat, 0);
		await storeUpdate(MiningPrepaymentStore, { invoiceAmount: amount }, { replace: false });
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
		for (const group of array as unknown as iNftInvoice[][]) {
			// group is of type iNftInvoice[]
			const combinedItems = (group as unknown as iNftInvoice[]).flatMap((invoice) => invoice.items).flatMap((item) => item.items) ?? [];
			const rule = paymentRules.find((rule) => rule.typeID === group[0].typeID && rule.locationID === group[0].locationID);
			const sourceAccount = _PaymentsStore.accounts.fromList.find((account) => account.id === rule?.sourceAccountID);
			const destinationAccount = _PaymentsStore.accounts.toList.find((account) => account.id === rule?.destinationAccountID);
			if (!sourceAccount || !destinationAccount) {
				continue;
			}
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
				}
			};

			const transaction = await fetch.POSTJSONSILENT('CreateTransaction', payload);
			if (transaction.ok) {
				const response = await transaction.json();
				debugger;
				console.log(response);
			}
		}
		// const payload: iCreateTransactionPayload = {
		// 	fromAmount: _MiningPrepaymentStore.invoiceAmount,
		// 	sourceAccountID: _MiningPrepaymentStore.sourceWalletID,
		// 	destinationAccountID: _MiningPrepaymentStore.destinationWalletID
		// };

		// const fundingAccount = get(accountsIncludingSub).find((a) => a.id === state.newInvestment.sourceID);
		// state.transaction.fromAccountID = state.newInvestment.sourceID;
		// state.transaction.fromAmount = state.newInvestment.amount;
		// state.transaction.coinCurrency.coinCode = state.newInvestment.coinCode;
		// state.transaction.coinCurrency.network = fundingAccount?.coins?.[0]?.network ?? '';
		// state.transaction.toInvestOffer = state.newInvestment.offer ?? undefined;
		// state.transaction.allowedSlippage = state.newInvestment.allowedSlippage;
		// state.transaction.estimateID = state.estimate.estimateID;
		// if (!authed) {
		// 	state.transaction.authentication = {};
		// }

		// const response = await fetch.POSTJSON('CreateTransaction', payload, { cache: false, errorHandler: { customErrorHandler: true } });
		let success = false;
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
		typeID: eNFTInvoiceCostType.Any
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
		{ text: 'Date', id: 'createDate', maxWidth: 80, sortable: true, dataType: 'date', cellClass: 'fs90' },
		{ text: 'Type', id: 'typeID', customCellID: 'typeID', sortable: true, maxWidth: 80 },
		{ text: 'Facility', id: 'locationID', customCellID: 'locationID', sortable: true },
		{ text: 'Client', id: 'clientID', customCellID: 'clientID', sortable: true, maxWidth: 120 },
		{ text: 'Item', id: 'memo', customCellID: 'memo', sortable: true, minWidth: 220 },
		{ text: 'Package', id: 'nftID', customCellID: 'nftID', sortable: true, maxWidth: 120 },
		// { text: 'Qty', id: 'qty', sortable: true, width: 70, minWidth: 70, maxWidth: 70 },
		{ text: 'Amount', id: 'amount', customCellID: 'amount', sortable: true, width: 100 }
	];

	invoiceTableDetailsHeaders: iDataGridDynamicHeader[] = [
		{ text: 'ID', id: 'id', sortable: false, width: 45, minWidth: 45, maxWidth: 45, cellClass: 'fs80' },
		{ text: 'Date', id: 'startDate', dataType: 'date', sortable: false, width: 120, minWidth: 120, maxWidth: 120, cellClass: 'fs85' },
		{ text: 'Description', id: 'description', sortable: false },
		{ text: 'Qty', id: 'qty', sortable: false, width: 80, minWidth: 80, maxWidth: 80 },
		{ text: 'Amount', id: 'amountFiat', dataType: 'currency', sortable: false }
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
