import { get, writable } from 'svelte/store';
import fetch from '$services/utilities/fetch';
import { accountInformation, accountsIncludingSub, authenticateInit, authenticateReset, authenticateRead, storeUpdate } from '$services/utilities/stores';
import { permissions } from '$services/utilities/permissions';
import { goto } from '$app/navigation';
import { getParam, gotoAdvanced } from '$services/utilities/urls';
import { calculatePercentDifference, numberSetDecimals } from '$services/utilities/math';
import { Transaction } from '$lib/components/Payments3/services';
import { NewProfileObject, NewRecipientObject, profileSave, recipientSave, recipientsGet } from '$components/AddressBook/services';
import { RecurringModals } from '$components/modals/recurringModals';
import { authenticate } from '$services/utilities/stores';
import { eChoice, eNFTInvoiceCostType, eOfferProviderType, eOfferRisk, eOfferType, eStatus } from '$services/misc/types';
import { isProduction } from '$services/utilities/general';
import { Transactions } from '$components/Dashboard/services';

export class MiningInvoiceServices {
	accountInformation = get(accountInformation);
	recurringModals = new RecurringModals();
	init = async () => {
		this.accountInformation = get(accountInformation);
		await this.nftInvoiceFilters();
		await this.loadRecipients(true);
		await this.presetInvoiceDates();
	};

	invoiceTotalFiat = (invoice?: iNftInvoice) => {
		const items = invoice?.items ?? [];
		const total = items.reduce((acc, groupItem) => acc + (Number(groupItem?.totalFiat ?? 0) || 0), 0);
		return numberSetDecimals(total, 4);
	};

	nftInvoiceFilters = async (config?: { refresh?: boolean }) => {
		const { refresh = false } = config ?? {};
		await storeUpdate(MiningInvoiceUIStore, { loadingFilters: true }, { replace: false });
		const response = await fetch.POSTJSONSILENT('nftInvoiceFilters', { refresh } as NftInvoiceFiltersInput, { cache: true, cacheMaxAgeSeconds: 60 });
		await storeUpdate(MiningInvoiceUIStore, { loadingFilters: false }, { replace: false });
		if (response.ok) {
			const _response: iInvoiceFiltersResult = await response.json();
			console.log(_response);
			await storeUpdate(MiningInvoiceStore, { filters: _response?.filters ?? [] }, { replace: false });
			return _response;
		}
	};

	getInvoices = async (config?: { filters?: { [key: string]: any }; state?: MiningInvoiceState }) => {
		const _MiningInvoiceStore = get(MiningInvoiceStore);
		let { filters = _MiningInvoiceStore.selectedFilters, state = _MiningInvoiceStore } = config ?? {};
		const _selectedFilters = filters;
		const payload: NftInvoicesInput = {
			typeID: _selectedFilters.typeID ?? 0,
			locationID: _selectedFilters['Location'] ?? undefined,
			clientID: _selectedFilters['Client'] ?? undefined,
			nftID: _selectedFilters['Package'] ?? undefined,
			fromDt: _selectedFilters.fromDt,
			toDt: _selectedFilters.toDt,
			approved: _selectedFilters.approved ?? undefined,
			processed: _selectedFilters.processed ?? undefined
		};
		await storeUpdate(MiningInvoiceUIStore, { loadingInvoices: true }, { replace: false });
		const response = await fetch.POSTJSONSILENT('nftInvoices', payload, { cache: true, cacheMaxAgeSeconds: 5 });
		if (response.ok) {
			const _response: iNftInvoicesResult = await response.json();
			if (!config?.state) {
				await storeUpdate(MiningInvoiceStore, { invoices: _response.invoices }, { replace: false });
			}
			await storeUpdate(MiningInvoiceUIStore, { loadingInvoices: false, invoicesKey: new Date().getTime() }, { replace: false });
			return _response;
		}
	};

	showInvoiceDetails = async (item: iNftInvoice) => {
		await storeUpdate(MiningInvoiceUIStore, { showInvoiceDetails: true, invoiceDetails: item }, { replace: false });
	};

	loadRecipients = async (purgeCache = false) => {
		await storeUpdate(MiningInvoiceUIStore, { loadingRecipients: true }, { replace: false });
		const recipients = await recipientsGet({ forceNewCache: purgeCache });
		await storeUpdate(MiningInvoiceStore, { recipients: recipients?.recipients ?? [] }, { replace: false });
		await storeUpdate(MiningInvoiceUIStore, { loadingRecipients: false }, { replace: false });
	};

	handleInvoiceAmount = async () => {
		const _MiningInvoiceStore = get(MiningInvoiceStore);
		const _invoices = _MiningInvoiceStore.invoices.filter((invoice) => invoice['_checked'] === true);
		const amount = _invoices.reduce((acc, invoice) => acc + this.invoiceTotalFiat(invoice), 0);
		await storeUpdate(MiningInvoiceStore, { invoiceAmount: amount }, { replace: false });
	};

	createInvoice = async () => {
		const _MiningInvoiceStore = get(MiningInvoiceStore);
		const checkedItems = _MiningInvoiceStore.invoices.filter((invoice) => invoice['_checked'] === true);
		const recreateItems: Partial<iInvoiceV2Item>[] = [];
		for (const invoice of checkedItems) {
			debugger;
			for (const groupItem of invoice.items) {
				const items = groupItem.items;
				for (const childItem of items) {
					recreateItems.push({
						status: eStatus.NewAdded,
						id: -1,
						item: childItem.description,
						price: childItem.amountFiat.toString(),
						qty: childItem.qty,
						description: childItem.description,
						groupName: groupItem.name,
						indexValue: childItem.kWused,
						indexValue2: childItem.hashrateUsed,
						indexValue3: childItem.kwSpec,
						indexValue4: childItem.hashrateSpec
					});
				}
			}
		}
		const blankInvoiceResponse = await fetch.POSTJSONSILENT('transactionsGetInvoices', { id: -1, details: 1 }, { cache: true, cacheMaxAgeSeconds: 5 });
		let blankInvoice: iInvoiceV2 = {} as iInvoiceV2;
		if (blankInvoiceResponse.ok) {
			const _response: iGetInvoicesResult = await blankInvoiceResponse.json();
			blankInvoice = _response.invoices[0] ?? ({} as iInvoiceV2);
		}
		const payload: transactionsSaveInvoiceV2Input = {
			nftInvoiceIDs: checkedItems.map((invoice) => invoice.id),
			invoice: {
				...blankInvoice,
				status: eStatus.NewAdded,
				toCustomerID: this.accountInformation.cid,
				fromCustomerID: _MiningInvoiceStore.selectedFilters['Client'] ?? 0,
				addressID: _MiningInvoiceStore.invoiceRecipientID,
				invoiceDate: _MiningInvoiceStore.invoiceDate,
				dueDate: _MiningInvoiceStore.dueDate,
				expirationDate: _MiningInvoiceStore.expirationDate,
				toAccountID: _MiningInvoiceStore.receivingWalletID,
				items: recreateItems as iInvoiceV2Item[],
				totalValue: _MiningInvoiceStore.invoiceAmount
			}
		};
		const response = await fetch.POSTJSONSILENT('transactionsSaveInvoiceV2', payload, { cache: true, cacheMaxAgeSeconds: 1 });
		if (response.ok) {
			const _response: transactionsSaveInvoiceV2Result = await response.json();
			await storeUpdate(InvoiceCreatedModalStore, { open: true, invoice: _response.invoice ?? undefined }, { replace: false });
			// await this.recurringModals.hellobar_success({ open: true, message: 'Invoice has been created successfully.', type: 'success' });
			await this.clearInvoice();
			// await storeUpdate(MiningInvoiceUIStore, { showInvoiceDetails: true, invoiceDetails: _response }, { replace: false });
		}
	};

	presetInvoiceDates = async () => {
		const _MiningInvoiceStore = get(MiningInvoiceStore);
		_MiningInvoiceStore.invoiceDate = new Date().toISOString().split('T')[0];
		_MiningInvoiceStore.dueDate = new Date(new Date().setDate(new Date().getDate() + 7)).toISOString().split('T')[0];
		_MiningInvoiceStore.expirationDate = new Date(new Date().setDate(new Date().getDate() + 30)).toISOString().split('T')[0];
		await storeUpdate(
			MiningInvoiceStore,
			{ invoiceDate: _MiningInvoiceStore.invoiceDate, dueDate: _MiningInvoiceStore.dueDate, expirationDate: _MiningInvoiceStore.expirationDate },
			{ replace: false }
		);
	};

	presetInvoiceExpirationDate = async () => {
		const _MiningInvoiceStore = get(MiningInvoiceStore);
		const dueDate = _MiningInvoiceStore.dueDate ? new Date(_MiningInvoiceStore.dueDate) : null;
		const now = new Date();

		if (!dueDate || isNaN(dueDate.getTime())) {
			return;
		}

		let expirationDateStr: string;
		const nowYMD = now.toISOString().split('T')[0];
		const dueYMD = dueDate.toISOString().split('T')[0];

		if (new Date(dueYMD).getTime() < new Date(nowYMD).getTime()) {
			expirationDateStr = dueYMD;
		} else {
			const expirationDate = new Date(dueDate);
			expirationDate.setDate(dueDate.getDate() + 20);
			expirationDateStr = expirationDate.toISOString().split('T')[0];
		}
		_MiningInvoiceStore.expirationDate = expirationDateStr;
		await storeUpdate(MiningInvoiceStore, { expirationDate: _MiningInvoiceStore.expirationDate }, { replace: false });
	};

	clearInvoice = async () => {
		const _MiningInvoiceStore = get(MiningInvoiceStore);
		const _MiningInvoiceState = new MiningInvoiceState();
		_MiningInvoiceState.filters = _MiningInvoiceStore.filters;
		_MiningInvoiceState.selectedFilters = _MiningInvoiceStore.selectedFilters;
		_MiningInvoiceState.recipients = _MiningInvoiceStore.recipients;
		await storeUpdate(MiningInvoiceStore, _MiningInvoiceState, { replace: true });
		await this.getInvoices();
		await this.presetInvoiceDates();
	};

	downloadReceipt = async (invoice: iInvoiceV2) => {
		const transactions = new Transactions();
		await transactions.getReceipt(invoice.id, true);
	};

	clientSelection = async () => {
		const _MiningInvoiceStore = get(MiningInvoiceStore);
		const clientID = _MiningInvoiceStore.selectedFilters['Client'] ?? 0;
		if (clientID) {
			// filters -> Client -> Tags, get tag and tag2
			const clientTags = _MiningInvoiceStore.filters.find((filter) => filter.Name === 'Client')?.Tags ?? [];
			const clientTagID = Number(clientTags?.[0]?.id ?? '') ?? 0;
			const clientTag2 = Number(clientTags?.[0]?.tag2 ?? '') ?? 0;

			// tag -> recipipents -> find recipient where linkedCustomerID is the tagID
			if (clientTagID) {
				const recipient = _MiningInvoiceStore.recipients.find((recipient) => recipient.linkedCustomerID === clientTagID);
				if (recipient) {
					_MiningInvoiceStore.invoiceRecipientID = recipient.id;
				}
			}
			if (clientTag2) {
				const _accounts = get(accountsIncludingSub);
				// find accounts by tag2
				const account = _accounts.find((account) => account.id === clientTag2);
				if (account) {
					_MiningInvoiceStore.receivingWalletID = account.id;
				}
			}

			await storeUpdate(MiningInvoiceStore, _MiningInvoiceStore, { replace: true });
		}
	};
}

export class MiningInvoiceState {
	filters: iAccountNFTAssetTagCategory[] = [];
	selectedFilters: { [key: string]: any } = {
		approved: eChoice.No,
		processed: eChoice.No
	};
	invoices: iNftInvoice[] = [];
	recipients: iAddress[] = [];

	invoiceRecipientID: number = 0;
	invoiceDate: string = '';
	dueDate: string = '';
	expirationDate: string = '';
	invoiceAmount: number = 0;
	receivingWalletID: number = 0;
}
export const MiningInvoiceStore = writable<MiningInvoiceState>(new MiningInvoiceState());

export class MiningInvoiceUIState {
	loadingFilters = false;
	loadingInvoices = false;
	loadingRecipients = false;
	invoicesKey = 0;
	showInvoiceDetails = false;
	invoiceDetails: iNftInvoice = {} as iNftInvoice;
}
export const MiningInvoiceUIStore = writable<MiningInvoiceUIState>(new MiningInvoiceUIState());

export class MiningInvoiceUIData {
	invoiceTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'ID', id: 'id', sortable: true, width: 60, minWidth: 60, maxWidth: 60, cellClass: 'fs85' },
		{ text: 'Date', id: 'createDate', maxWidth: 90, sortable: true, dataType: 'date', cellClass: 'fs90' },
		{ text: 'Item', id: 'memo', customCellID: 'memo', sortable: true, minWidth: 250 },
		{ text: 'Package', id: 'nftID', customCellID: 'nftID', sortable: true, width: 140 },
		{ text: 'Location', id: 'locationID', customCellID: 'locationID', sortable: true, width: 140 },
		{ text: 'Amount', id: 'amount', customCellID: 'amount', sortable: true, width: 130 },
		{ text: 'Pay Invoice ID', id: 'payInvoiceID', sortable: true, cellClass: 'fs85', minWidth: 90, width: 100 },
		{ text: 'Settle Date', id: 'settleDate', sortable: true, dataType: 'date', cellClass: 'fs90', width: 100, minWidth: 90 },
		{ text: 'TX ID', id: 'transactionID', customCellID: 'transactionID', sortable: true, width: 80, minWidth: 80, maxWidth: 80, cellClass: 'fs85' }
	];

	invoiceTableDetailsHeaders: iDataGridDynamicHeader[] = [
		{ text: 'ID', id: 'id', sortable: false, width: 55, minWidth: 55, maxWidth: 55, cellClass: 'fs80' },
		{ text: 'Date', id: 'startDate', dataType: 'date', sortable: false, width: 120, minWidth: 120, maxWidth: 120, cellClass: 'fs85' },
		{ text: 'Description', id: 'description', sortable: false },
		{ text: 'Qty', id: 'qty', sortable: false, width: 80, minWidth: 80, maxWidth: 80 },
		{ text: 'Amount', id: 'amountFiat', customCellID: 'amountFiat', sortable: false },
		{ text: 'Sub Total', id: 'subTotal', customCellID: 'subTotal', sortable: false }
	];
}

export class InvoiceCreatedModal {
	open: boolean = false;
	invoice: iInvoiceV2 = {} as iInvoiceV2;
}
export const InvoiceCreatedModalStore = writable<InvoiceCreatedModal>(new InvoiceCreatedModal());
