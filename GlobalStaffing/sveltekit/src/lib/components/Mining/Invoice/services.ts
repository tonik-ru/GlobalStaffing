import { get, writable } from 'svelte/store';
import fetch from '$services/utilities/fetch';
import { accountInformation, accountsIncludingSub, authenticateInit, authenticateReset, authenticateRead, storeUpdate } from '$services/utilities/stores';
import { permissions } from '$services/utilities/permissions';
import { goto } from '$app/navigation';
import { getParam, gotoAdvanced } from '$services/utilities/urls';
import { calculatePercentDifference } from '$services/utilities/math';
import { Transaction } from '$lib/components/Payments3/services';
import { NewProfileObject, NewRecipientObject, profileSave, recipientSave, recipientsGet } from '$components/AddressBook/services';
import { RecurringModals } from '$components/modals/recurringModals';
import { authenticate } from '$services/utilities/stores';
import { eChoice, eNFTInvoiceCostType, eOfferProviderType, eOfferRisk, eOfferType, eStatus } from '$services/misc/types';
import { isProduction } from '$services/utilities/general';

export class MiningInvoiceServices {
	init = async () => {
		await this.nftInvoiceFilters();
		await this.loadRecipients();
	};

	nftInvoiceFilters = async () => {
		const response = await fetch.POSTJSONSILENT('nftInvoiceFilters', {}, { cache: true, cacheMaxAgeSeconds: 60 });
		if (response.ok) {
			const _response: iInvoiceFiltersResult = await response.json();
			console.log(_response);
			await storeUpdate(MiningInvoiceStore, { filters: _response?.filters ?? [] }, { replace: false });
		}
	};

	getInvoices = async () => {
		const _MiningInvoiceStore = get(MiningInvoiceStore);
		const _selectedFilters = _MiningInvoiceStore.selectedFilters;
		const payload: NftInvoicesInput = {
			typeID: 0,
			locationID: _selectedFilters['Location'] ?? undefined,
			clientID: _selectedFilters['Client'] ?? undefined,
			nftID: _selectedFilters['Package'] ?? undefined,
			fromDt: _selectedFilters.fromDt,
			toDt: _selectedFilters.toDt,
			approved: _selectedFilters.approved ?? undefined
		};
		await storeUpdate(MiningInvoiceUIStore, { loadingInvoices: true }, { replace: false });
		const response = await fetch.POSTJSONSILENT('nftInvoices', payload, { cache: true, cacheMaxAgeSeconds: 5 });
		if (response.ok) {
			const _response: iNftInvoicesResult = await response.json();
			await storeUpdate(MiningInvoiceStore, { invoices: _response.invoices }, { replace: false });
			await storeUpdate(MiningInvoiceUIStore, { loadingInvoices: false, invoicesKey: new Date().getTime() }, { replace: false });
		}
	};

	showInvoiceDetails = async (item: iNftInvoice) => {
		await storeUpdate(MiningInvoiceUIStore, { showInvoiceDetails: true, invoiceDetails: item }, { replace: false });
	};

	loadRecipients = async () => {
		await storeUpdate(MiningInvoiceUIStore, { loadingRecipients: true }, { replace: false });
		const recipients = await recipientsGet();
		await storeUpdate(MiningInvoiceStore, { recipients: recipients.recipients }, { replace: false });
		await storeUpdate(MiningInvoiceUIStore, { loadingRecipients: false }, { replace: false });
	};

	handleInvoiceAmount = async () => {
		const _MiningInvoiceStore = get(MiningInvoiceStore);
		const _invoices = _MiningInvoiceStore.invoices.filter((invoice) => invoice['_checked'] === true);
		const amount = _invoices.reduce((acc, invoice) => acc + invoice.items[0].totalFiat, 0);
		await storeUpdate(MiningInvoiceStore, { invoiceAmount: amount }, { replace: false });
	};

	createInvoice = async () => {
		const _MiningInvoiceStore = get(MiningInvoiceStore);
		const checkedItems = _MiningInvoiceStore.invoices.filter((invoice) => invoice['_checked'] === true);
		const recreateItems: Partial<iInvoiceV2Item>[] = [];
		for (const invoice of checkedItems) {
			for (const groupItem of invoice.items) {
				const items = groupItem.items;
				for (const childItem of items) {
					recreateItems.push({
						status: eStatus.Existing,
						id: childItem.id,
						item: childItem.description,
						price: childItem.amountFiat.toString(),
						qty: childItem.qty,
						description: childItem.description,
						groupName: groupItem.name
					});
				}
			}
		}
		const payload: transactionsSaveInvoiceV2Input = {
			invoice: {
				status: eStatus.NewAdded,
				toCustomerID: _MiningInvoiceStore.invoiceRecipientID,
				invoiceDate: _MiningInvoiceStore.invoiceDate,
				dueDate: _MiningInvoiceStore.dueDate,
				expirationDate: _MiningInvoiceStore.expirationDate,
				toAccountID: _MiningInvoiceStore.receivingWallet,
				items: recreateItems as iInvoiceV2Item[]
			}
		};
		debugger;
		const response = await fetch.POSTJSONSILENT('transactionsSaveInvoiceV2', payload, { cache: true, cacheMaxAgeSeconds: 1 });
		if (response.ok) {
			const _response: iInvoiceV2 = await response.json();
			console.log(_response);
			// await storeUpdate(MiningInvoiceUIStore, { showInvoiceDetails: true, invoiceDetails: _response }, { replace: false });
		}
	};
}

export class MiningInvoiceState {
	filters: iAccountNFTAssetTagCategory[] = [];
	selectedFilters: { [key: string]: any } = {};
	invoices: iNftInvoice[] = [];
	recipients: iAddress[] = [];

	invoiceRecipientID: number = 0;
	invoiceDate: string = '';
	dueDate: string = '';
	expirationDate: string = '';
	invoiceAmount: number = 0;
	receivingWallet: number = 0;
}
export const MiningInvoiceStore = writable<MiningInvoiceState>(new MiningInvoiceState());

export class MiningInvoiceUIState {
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
		{ text: 'Date', id: 'createDate', maxWidth: 130, sortable: true, dataType: 'datetime', cellClass: 'fs90' },
		{ text: 'Item', id: 'memo', customCellID: 'memo', sortable: true, minWidth: 250 },
		{ text: 'Package', id: 'nftID', customCellID: 'nftID', sortable: true, width: 140 },
		// { text: 'Qty', id: 'qty', sortable: true, width: 70, minWidth: 70, maxWidth: 70 },
		{ text: 'Amount', id: 'amount', customCellID: 'amount', sortable: true, width: 130 }
	];

	invoiceTableDetailsHeaders: iDataGridDynamicHeader[] = [
		{ text: 'ID', id: 'id', sortable: false, width: 55, minWidth: 55, maxWidth: 55, cellClass: 'fs80' },
		{ text: 'Date', id: 'startDate', dataType: 'datetime', sortable: false, width: 120, minWidth: 120, maxWidth: 120, cellClass: 'fs85' },
		{ text: 'Description', id: 'description', sortable: false },
		{ text: 'Qty', id: 'qty', sortable: false, width: 80, minWidth: 80, maxWidth: 80 },
		{ text: 'Amount', id: 'amountFiat', dataType: 'currency', sortable: false }
	];

	asdinvoiceTableItems = [
		{
			// id: 1,
			date: '2021-01-01',
			item: 'Hosting 40kW',
			qty: 40,
			amount: 1000
		},
		{
			// id: 2,
			date: '2021-01-02',
			item: 'Management 5 Units',
			qty: 5,
			amount: 200
		},
		{
			// id: 3,
			date: '2021-01-03',
			item: '31kW',
			qty: 3,
			amount: 300
		},
		{
			// id: 4,
			date: '2021-01-04',
			item: '10kW',
			qty: 4,
			amount: 400
		},
		{
			// id: 5,
			date: '2021-01-05',
			item: '10kW',
			qty: 5,
			amount: 500
		},
		{
			// id: 6,
			date: '2021-01-06',
			item: '50kW',
			qty: 6,
			amount: 600
		},
		{
			// id: 7,
			date: '2021-01-07',
			item: '11kW',
			qty: 7,
			amount: 700
		},
		{
			// id: 8,
			date: '2021-01-08',
			item: '15kW',
			qty: 8,
			amount: 800
		},
		{
			// id: 9,
			date: '2021-01-09',
			item: '17kW',
			qty: 9,
			amount: 900
		},
		{
			// id: 10,
			date: '2021-01-10',
			item: '17kW',
			qty: 11,
			amount: 1000
		},
		{
			// id: 11,
			date: '2021-01-11',
			item: '17kW',
			qty: 11,
			amount: 1000
		},
		{
			// id: 12,
			date: '2021-01-12',
			item: '17kW',
			qty: 12,
			amount: 1000
		},
		{
			// 					id: 13,
			date: '2021-01-13',
			item: '17kW',
			qty: 13,
			amount: 1000
		},
		{
			// id: 14,
			date: '2021-01-14',
			item: '17kW',
			qty: 14,
			amount: 1000
		},
		{
			// id: 15,
			date: '2021-01-15',
			item: '17kW',
			qty: 15,
			amount: 1000
		},
		{
			// id: 16,
			date: '2021-01-16',
			item: '17kW',
			qty: 16,
			amount: 1000
		},
		{
			// id: 17,
			date: '2021-01-17',
			item: '17kW',
			qty: 17,
			amount: 1000
		},
		{
			// id: 18,
			date: '2021-01-17',
			item: '17kW',
			qty: 17,
			amount: 1000
		},
		{
			// id: 19,
			date: '2021-01-17',
			item: '17kW',
			qty: 17,
			amount: 1000
		},
		{
			id: 20,
			date: '2021-01-17',
			item: '17kW',
			qty: 17,
			amount: 1000
		}
	] as any[];

	asdinvoiceTableDetailsItems = [
		{
			date: '2021-01-01',
			time: '06:00 AM',
			item: 'Hosting 40kW',
			qty: 5,
			amount: 1000
		},
		{
			date: '2021-01-01',
			time: '07:00 AM',
			item: 'Hosting 40kW',
			qty: 2,
			amount: 1000
		},
		{
			date: '2021-01-01',
			time: '08:00 AM',
			item: 'Hosting 40kW',
			qty: 6,
			amount: 1000
		},
		{
			date: '2021-01-01',
			time: '09:00 AM',
			item: 'Hosting 40kW',
			qty: 10,
			amount: 1000
		},
		{
			date: '2021-01-01',
			time: '10:00 AM',
			item: 'Hosting 40kW',
			qty: 5,
			amount: 1000
		},
		{
			date: '2021-01-01',
			time: '11:00 AM',
			item: 'Hosting 40kW',
			qty: 5,
			amount: 1000
		},
		{
			date: '2021-01-01',
			time: '12:00 PM',
			item: 'Hosting 40kW',
			qty: 5,
			amount: 1000
		},
		{
			date: '2021-01-01',
			time: '01:00 PM',
			item: 'Hosting 40kW',
			qty: 5,
			amount: 1000
		},
		{
			date: '2021-01-01',
			time: '02:00 PM',
			item: 'Hosting 40kW',
			qty: 5,
			amount: 1000
		},
		{
			date: '2021-01-01',
			time: '03:00 PM',
			item: 'Hosting 40kW',
			qty: 6,
			amount: 1000
		},
		{
			date: '2021-01-01',
			time: '04:00 PM',
			item: 'Hosting 40kW',
			qty: 8,
			amount: 1000
		},
		{
			date: '2021-01-01',
			time: '05:00 PM',
			item: 'Hosting 40kW',
			qty: 9,
			amount: 1000
		}
	] as any[];
}
