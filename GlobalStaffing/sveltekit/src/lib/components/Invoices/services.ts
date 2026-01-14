import { writable, get } from 'svelte/store';
import fetch, { purgeCacheByEndpoint } from '$lib/services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, MultiUpdateStore } from '$lib/services/utilities/stores';
import { Unformat, FormatString, number } from '$lib/services/utilities/format';
import { Regex } from '$lib/services/utilities/regex';
import { ModalCreate } from '../modals/modalHandler';
import { goto } from '$app/navigation';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { eStatus } from '$services/misc/types';
export const itemsTotal: any = writable(FormatString.Currency(0));

const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();
const modal = new ModalCreate();
const recurringModals = new RecurringModals();
const InvoicesMethods: iInvoicesInterface = {
	states: {
		missingData: false,
		invoiceID: -1,
		isNewInvoice: false,
		warnEditAwaitPayment: false,
		invoicePaid: false
	},
	objects: {
		loadedInvoice: undefined,
		loadedInvoiceTimeStamp: 0,
		outgoingInvoices: [],
		incomingInvoices: [],
		paymentMethods: undefined,
		paymentMethod: {
			coinCode: undefined,
			network: undefined
		},
		depositInfo: {} as iInvoiceCurrency,
		modal: undefined
	},
	data: {
		workingData: null,
		initialData: null,
		passData: null,
		selectedClient: 0,
		recipient: {} as iAddress,
		recipientMapping: null
	},
	modal: {
		modalOpen: false,
		invoice: undefined,
		payment: undefined
	},
	unclaimedModal: false,
	unclaimedTransactions: [],
	unclaimedCurrentInvoice: undefined,
	mapUnclaimed: {
		invoiceId: undefined,
		transactionId: undefined,
		txId: undefined
	},
	forcePayment: false,
	clientNote: '', // used for forced payment
	timestamp: 0
};

export const InvoicesInterface = writable<iInvoicesInterface>(clone(InvoicesMethods));

export class Invoices {
	saveInvoice = async () => {
		const _InvoicesInterface = get(InvoicesInterface);
		let fpObj: any = {};
		if (_InvoicesInterface.data.workingData && _InvoicesInterface.data.recipient && _InvoicesInterface.data.workingData.paymentMapping.length) {
			fpObj = _InvoicesInterface.data.workingData.paymentMapping.find((i: iInvoicePaymentMapping) => i.receipientID === _InvoicesInterface.data.recipient?.id);
			if (fpObj) {
				fpObj['clientNote'] = _InvoicesInterface.clientNote;
			}
		}
		if (_InvoicesInterface.data.workingData && _InvoicesInterface.data.workingData['invoices'][0]['items'].length > 0) {
			for (let index = 0; index < _InvoicesInterface.data.workingData['invoices'][0]['items'].length; index++) {
				// _InvoicesInterface.data.workingData['invoices'][0]['items'][index]['price'] = _InvoicesInterface.data.workingData['invoices'][0]['items'][index]['price']; //yangqs
			}
		}
		let passObjWorking = {
			invoice: _InvoicesInterface.data.workingData && _InvoicesInterface.data.workingData['invoices'][0]
			// forcePayment: _InvoicesInterface.forcePayment ? fpObj : undefined
		};

		if (_InvoicesInterface.forcePayment) {
			passObjWorking['forcePayment'] = fpObj;
		}

		const passObjWorking_items = passObjWorking.invoice?.items;
		if (Array.isArray(passObjWorking_items) && passObjWorking_items.length) {
			const passObjWorking_items_filter = passObjWorking_items.filter((item: any) => item.item !== '');
			if (passObjWorking.invoice?.items !== undefined) {
				passObjWorking.invoice.items = passObjWorking_items_filter;
			}
		}
		const passObjInitial = {
			invoice: _InvoicesInterface.data.initialData && _InvoicesInterface.data.initialData['invoices'][0]
		};
		const response = await fetch.SAVEJSON('transactionsSaveInvoiceV2', passObjWorking, passObjInitial);
		if (response.ok) {
			//`Invoice ${$InvoicesInterface.states.invoiceID > -1 ? 'Updated' : 'Created'} Successfully.`
			modal.modalKind = 'success';
			modal.modalOpen = true;
			modal.modalTitle = `Invoice ${_InvoicesInterface.states.invoiceID > -1 ? 'Updated' : 'Created'} Successfully.`;
			modal.modalOnClose = async () => {
				await this.closeInvoice();
				goto('/invoices');
				// await this.loadInvoices();
			};
			modal.create();
		}
	};

	invoiceInitiatedWarning = async (agreeFunction?: any, returnOnClose?: boolean) => {
		modal.modalTitle = 'Invoice already initiated!';
		modal.modalText = 'Any unsettled payments of this invoice might not get settled.';
		modal.modalOpen = true;
		modal.modalKind = 'warning';
		modal.modalProps = { actionText: 'Proceed', keepOpen: false };
		modal.modalOnSubmit = agreeFunction;
		if (returnOnClose) {
			modal.modalOnClickClose = () => {
				goto('/invoices');
			};
		}
		//proceed or cancel
		modal.create();
	};

	payInvoice = async (confirmed = false) => {
		const _InvoicesInterface = get(InvoicesInterface);
		if (
			!confirmed &&
			_InvoicesInterface.objects.loadedInvoice &&
			_InvoicesInterface.objects.loadedInvoice.invoices[0].markPaidDate &&
			!_InvoicesInterface.objects.loadedInvoice.invoices[0].markPaidDate.startsWith('000')
		) {
			await this.invoiceInitiatedWarning(() => this.payInvoice(true), false);
			return;
		}
		debugger;
		if (_InvoicesInterface.objects.loadedInvoice) {
			const response = await this.payInvoicePayment(_InvoicesInterface.objects.loadedInvoice, false);
			if (response) {
				if (!response || response.length == 0) return;

				const availableAssets: iInvoiceCoin[] = [];
				for (const asset of response) {
					let minPrice = asset.currencies[0].amountFiat;
					for (const network of asset.currencies) {
						if (network.amountFiat < minPrice) minPrice = network.amountFiat;
					}
					asset['minPrice'] = FormatString.Currency(minPrice);
					availableAssets.push(asset);
				}
				_InvoicesInterface.modal.modalOpen = true;
				_InvoicesInterface.modal.invoice = _InvoicesInterface.objects.loadedInvoice?.invoices;
				_InvoicesInterface.modal.payment = availableAssets;

				updateStore.store = InvoicesInterface;
				updateStore.object = 'modal';
				updateStore.value = _InvoicesInterface.modal;
				updateStore.update();
			}
		}
	};

	closePayingInvoice = async () => {
		const _InvoicesInterface = get(InvoicesInterface);
		_InvoicesInterface.modal.modalOpen = false;
		_InvoicesInterface.modal.invoice = undefined;
		_InvoicesInterface.modal.payment = undefined;
		_InvoicesInterface.objects.paymentMethods = undefined;
		_InvoicesInterface.objects.paymentMethod = { coinCode: undefined, network: undefined };
		(_InvoicesInterface.objects.depositInfo = {} as iInvoiceCurrency), (multiUpdateStore.store = InvoicesInterface);
		multiUpdateStore.set = [
			{ object: 'modal', value: _InvoicesInterface.modal },
			{ object: 'objects', value: _InvoicesInterface.objects }
		];
		multiUpdateStore.update();
	};

	checkPaidStatus = async (publicID: string) => {
		const response = await fetch.POSTJSONSILENT('transactionsGetInvoices', { publicID: publicID });
		if (response.ok) {
			const res = await response.json();
			const invoice = res.invoices[0];
			if (invoice.invoiceStatus == 1) {
				updateStore.store = InvoicesInterface;
				updateStore.object = 'states';
				updateStore.key = 'invoicePaid';
				updateStore.value = true;
				updateStore.update();
			}
		}
	};

	sendSelectedPaymentMethod = async (passObj?: { publicID: string; coinCode: string; network: string; walletAddress: string }) => {
		const _InvoicesInterface = get(InvoicesInterface);
		const _passObj = passObj
			? passObj
			: {
					publicID: _InvoicesInterface.objects.loadedInvoice && _InvoicesInterface.objects.loadedInvoice.invoices[0].publicURL,
					coinCode: _InvoicesInterface.objects.paymentMethod.coinCode,
					network: _InvoicesInterface.objects.paymentMethod.network,
					walletAddress: _InvoicesInterface.objects.depositInfo && _InvoicesInterface.objects.depositInfo.depositAddress
				};
		const response = await fetch.POSTJSON('SaveSelectedInvoicePayment', _passObj);
	};

	loadInvoices = async (config: { cache?: boolean; cacheMaxAgeSeconds?: number; forceNewCache?: boolean } = {}) => {
		const _config = { cache: false, cacheMaxAgeSeconds: 60 * 3, forceNewCache: false, ...config };
		const _InvoicesInterface = get(InvoicesInterface);
		const response = await fetch.POSTJSONSILENT('transactionsGetInvoices', { id: 0 }, _config);
		if (response.ok) {
			const invoicesListData: iGetInvoicesResult = await response.json();
			if (invoicesListData.invoices != undefined && invoicesListData.invoices.length == 0) {
				_InvoicesInterface.states.missingData = true;
			}

			_InvoicesInterface.objects.outgoingInvoices = []; //empty so on edit it doesn't add duplicated
			_InvoicesInterface.objects.incomingInvoices = [];
			for (const invoice of invoicesListData.invoices) {
				if (invoice.isOwner) {
					_InvoicesInterface.objects.outgoingInvoices.push(invoice);
				} else {
					_InvoicesInterface.objects.incomingInvoices.push(invoice);
				}
			}

			// _InvoicesInterface.objects.outgoingInvoices.sort(function (x: any, y: any) {
			// 	return y.createDate.localeCompare(x.createDate);
			// });
			// _InvoicesInterface.objects.incomingInvoices.sort(function (x: any, y: any) {
			// 	return y.createDate.localeCompare(x.createDate);
			// });

			_InvoicesInterface.timestamp = new Date().valueOf();

			updateStore.store = InvoicesInterface;
			updateStore.value = _InvoicesInterface;
			await updateStore.update();
			return invoicesListData;
		}
		return undefined;
	};

	loadInvoice = async (id: number, confirmed = false) => {
		const _InvoicesInterface = get(InvoicesInterface);
		let invoice: iInvoiceV2 | undefined;
		const response = await this.loadNewInvoice(id);
		if (response) {
			invoice = response.invoices[0];
		}
		// if (invoice) {
		// 	_InvoicesInterface.states.invoiceID = invoice.id;
		// 	if (!confirmed && invoice.markPaidDate && !invoice.markPaidDate.startsWith('000')) {
		// 		await this.invoiceInitiatedWarning(() => this.loadInvoice(id, true));
		// 	}
		// } else {
		// 	_InvoicesInterface.states.invoiceID = -1;
		// }

		// _InvoicesInterface.states.editInvoice = true;
		updateStore.store = InvoicesInterface;
		updateStore.object = 'states';
		updateStore.value = _InvoicesInterface.states;
		await updateStore.update();
		return invoice;
	};

	loadInvoiceByPublicID = async (url: string) => {
		const response = await fetch.POSTJSONSILENT('transactionsGetInvoices', { publicID: url });
		if (response.ok) {
			const invoice: iGetInvoicesResult = await response.json();
			multiUpdateStore.store = InvoicesInterface;
			multiUpdateStore.set = [
				{ object: 'objects', key: 'loadedInvoice', value: invoice },
				{ object: 'objects', key: 'loadedInvoiceTimeStamp', value: new Date().valueOf() }
			];
			await multiUpdateStore.update();
			return invoice;
		}
		updateStore.store = InvoicesInterface;
		updateStore.object = 'objects';
		updateStore.key = 'loadedInvoice';
		updateStore.value = undefined;
		await updateStore.update();
		return undefined;
	};

	deleteInvoice = async (id: string | number) => {
		const save = await fetch.SAVEJSON('transactionsSaveInvoiceV2', { invoice: { id: id, status: 4 } });
		if (save.ok) {
			this.loadInvoices();
		}
	};

	showPaymentMehods = async (id: string | number) => {
		const _InvoicesInterface = get(InvoicesInterface);
		const response = await fetch.POSTJSONSILENT('transactionsGetInvoices', { id: id });
		if (response.ok) {
			const r: iGetInvoicesResult = await response.json();
			_InvoicesInterface.objects.paymentMethods = r.invoices[0];
			_InvoicesInterface.objects.modal = {
				modalOpen: true
			};

			updateStore.store = InvoicesInterface;
			updateStore.object = 'objects';
			updateStore.value = _InvoicesInterface.objects;
			updateStore.update();
		}
	};

	payInvoicePayment = async (invoice: iGetInvoicesResult | undefined, deleteAll: boolean) => {
		if (!invoice) return;
		const amountToPay = invoice.invoices[0].totalValue - invoice.invoices[0].totalPaid;
		if (amountToPay <= 0) return [];
		const response = await fetch.POSTJSON('RequestInvoicePayment', {
			id: invoice.invoices[0].id,
			publicID: invoice.invoices[0].publicURL,
			amountFiat: amountToPay,
			deleteAll: deleteAll
		});
		let payObject: iInvoiceCoin[] = [];
		if (response.ok) {
			payObject = await response.json();
		}
		return payObject;
	};

	payInvoicePaymentByInvoice = async (invoice: iInvoiceV2 | undefined, deleteAll: boolean) => {
		if (!invoice) return;
		const amountToPay = invoice.totalValue - invoice.totalPaid;
		if (amountToPay <= 0) return [];
		const response = await fetch.POSTJSON('RequestInvoicePayment', {
			id: invoice.id,
			publicID: invoice.publicURL,
			amountFiat: amountToPay,
			deleteAll: deleteAll
		});
		let payObject: iInvoiceCoin[] = [];
		if (response.ok) {
			payObject = await response.json();
		}
		return payObject;
	};

	loadNewInvoice = async (id: number = -1) => {
		const _InvoicesInterface = get(InvoicesInterface);
		const response = await fetch.POSTJSONSILENT('transactionsGetInvoices', { id: id, details: 1 });
		const _RecipientClass = new Recipient();

		if (response.ok) {
			const _response: iGetInvoicesResult = await response.json();
			let isNewInvoice = true;
			_InvoicesInterface.data.workingData = clone(_response);
			_InvoicesInterface.data.initialData = clone(_response);
			// edit if recipient then it's edit

			if (_response.invoices[0].recipient) {
				isNewInvoice = false;
				_InvoicesInterface.data.selectedClient = _response.invoices[0].recipient.id;
				_RecipientClass.recipientSelect(_response.invoices[0].recipient.id);
			}

			await this.calcTotalAll();
			multiUpdateStore.store = InvoicesInterface;
			multiUpdateStore.set = [
				{ object: 'data', value: _InvoicesInterface.data },
				{ object: 'states.isNewInvoice', value: isNewInvoice }
			];
			multiUpdateStore.update();

			return _response;
		}
		return undefined;
	};

	closeInvoice = async () => {
		const _InvoicesInterface = get(InvoicesInterface);
		_InvoicesInterface.states.warnEditAwaitPayment = false;
		_InvoicesInterface.states.invoiceID = -1;
		_InvoicesInterface.data.workingData = null;
		_InvoicesInterface.data.initialData = null;
		_InvoicesInterface.data.recipient = {} as iAddress;
		_InvoicesInterface.data.selectedClient = 0;
		updateStore.store = InvoicesInterface;
		updateStore.value = _InvoicesInterface;
		updateStore.update();
	};

	calcTotalAll = async () => {
		const _InvoicesInterface = get(InvoicesInterface);
		const workingData = _InvoicesInterface.data.workingData;
		let _itemsTotalValue = 0;
		if (workingData) {
			for (const item of workingData.invoices[0].items) {
				item['qty'] = item['qty'] == 0 ? 1 : item['qty'];
				_itemsTotalValue = number(item['price']) * number(item['qty']) + number(_itemsTotalValue);
			}
			if (workingData.invoices[0].invoiceStatus == 6) {
				_InvoicesInterface.states.warnEditAwaitPayment = true;
			}
		}
		console.log(_itemsTotalValue);
		_itemsTotalValue = FormatString.Currency(_itemsTotalValue);
		updateStore.store = InvoicesInterface;
		updateStore.object = 'states';
		updateStore.value = _InvoicesInterface.states;
		updateStore.update();

		updateStore.store = itemsTotal;
		updateStore.value = _itemsTotalValue;
		updateStore.update();

		return _itemsTotalValue;
	};

	calcItemTotal = (qty: string | number, price: string | number) => {
		price = number(price);
		qty = number(qty);
		const calc = price * qty;
		return calc;
	};

	findUnclaimed = async (InvoiceId: string | number) => {
		const _InvoicesInterface = get(InvoicesInterface);
		const response = await fetch.POSTJSON('findUnclaimedTransactionsForInvoice', { InvoiceId });

		if (response.ok) {
			const res: iUnclaimedTransactionDto[] = await response.json();

			if (res && res.length == 0) {
				modal.modalTitle = 'Mapping Not Possible';
				modal.modalText = `Invoice ID ${InvoiceId} cannot be mapped.`;
				modal.modalOpen = true;
				modal.modalKind = 'message';
				modal.create();
			} else if (res && res.length > 0) {
				const currentInvoice = _InvoicesInterface.objects.outgoingInvoices.filter((i: any) => i.id == InvoiceId);
				multiUpdateStore.store = InvoicesInterface;
				multiUpdateStore.set = [
					{ object: 'unclaimedTransactions', value: res },
					{ object: 'unclaimedModal', value: true },
					{ object: 'unclaimedCurrentInvoice', value: currentInvoice.length > 0 ? currentInvoice[0] : undefined }
				];
				multiUpdateStore.update();
			}
		}
	};

	selectUnclaimedTransaction = async (transaction: iUnclaimedTransactionDto) => {
		if (!transaction) return;
		const _InvoicesInterface = get(InvoicesInterface);
		_InvoicesInterface.mapUnclaimed.transactionId = transaction.id;
		_InvoicesInterface.mapUnclaimed.txId = transaction.txId;
		_InvoicesInterface.mapUnclaimed.invoiceId = _InvoicesInterface.unclaimedCurrentInvoice?.id;
		updateStore.store = InvoicesInterface;
		updateStore.object = 'mapUnclaimed';
		updateStore.value = _InvoicesInterface.mapUnclaimed;
		updateStore.update();
	};

	mapUnclaimer = async () => {
		const _InvoicesInterface = get(InvoicesInterface);
		const response = await fetch.POSTJSON('mapTransactionToInvoice', _InvoicesInterface.mapUnclaimed);
		if (response.ok) {
			const res = await response.json();
			modal.modalTitle = 'Transaction Mapped';
			modal.modalKind = 'success';
			modal.modalText = `Invoice ID ${_InvoicesInterface.mapUnclaimed.invoiceId} was successfully mapped to transaction txID ${_InvoicesInterface.mapUnclaimed.txId}.`;
			modal.modalOpen = true;
			modal.create();

			_InvoicesInterface.mapUnclaimed = clone(InvoicesMethods.mapUnclaimed);
			multiUpdateStore.store = InvoicesInterface;
			multiUpdateStore.set = [
				{ object: 'mapUnclaimed', value: _InvoicesInterface.mapUnclaimed },
				{ object: 'unclaimedTransactions', value: [] }
			];
			multiUpdateStore.update();

			this.loadInvoices();
		}
	};

	markSettled = async (invoiceID: number) => {
		if (!invoiceID) return;
		const invoice = await this.loadInvoice(invoiceID);
		if (!invoice) return;
		const discount = invoice.totalValue - invoice.totalPaid - invoice.totalSent;
		if (discount > invoice.totalValue || discount <= 0) {
			recurringModals.error({ title: 'Invoice was not settled', text: 'Due to pending payments to this invoice, it cannot be settled.' });
			return;
		}
		const payloadInvoice = invoice;
		payloadInvoice.discount = discount;
		payloadInvoice.status = eStatus.Updated;

		const save = await fetch.POSTJSON('transactionsSaveInvoiceV2', {
			invoice: payloadInvoice
		});
		if (save.ok) {
			recurringModals.hellobar_success({ open: true, message: 'Invoice was settled successfully.', type: 'success' });
			await this.loadInvoices({ forceNewCache: true });
		}
	};
}

export const recipientGet = async (id: number, isClone = false) => {
	const response = await fetch.POSTJSONSILENT('recipientsGet', { id: id, details: true, status: id == -1 ? 0 : 1 }, { cache: true, cacheMaxAgeSeconds: 3 });
	let ret = { fullRecipient: {} as iGetRecipientsResult, recipient: {} as iAddress };
	if (response.ok) {
		const fullRecipient: iGetRecipientsResult = await response.json();
		const recipient: iAddress = fullRecipient.recipients ? fullRecipient.recipients[0] : ({} as iAddress);
		if (recipient !== undefined) {
			if (isClone) {
				recipient.id = -1;
			}
		}
		ret = { fullRecipient, recipient };
	}
	return ret;
};

export class Recipient {
	saveRecipient = async (recipient: any): Promise<boolean> => {
		return await fetch.SAVEJSON('recipientSave', recipient).then(async (res) => {
			if (res.ok) {
				await purgeCacheByEndpoint('recipientsGet');
				return true;
			} else {
				return false;
			}
		});
	};

	searchPublicCompanies = async (recipient: iAddress) => {
		const customer = await fetch.POSTJSONSILENT('recipientCustomerSearch', { Phrase: recipient.company, PostalCode: recipient.zip }, { cache: true, cacheMaxAgeSeconds: 3 });
		if (customer.ok) {
			const cJson: iCustomerSearchResult = await customer.json();
			if (cJson.customers.length > 0) {
				const getRec = await fetch.POSTJSONSILENT('recipientsGet', { id: recipient.id, details: 1 }, { cache: true, cacheMaxAgeSeconds: 3 });
				const detailedRecipient: iGetRecipientsResult = await getRec.json();
				return { detailedRecipient, cJson };
			}
			return undefined;
		}
		return undefined;
	};

	recipientSelect = async (selectedClient: number) => {
		const _InvoicesInterface = get(InvoicesInterface);
		if (!_InvoicesInterface) return;

		const workingData = _InvoicesInterface.data.workingData;
		let recipient = {} as iAddress | null;
		if (workingData) {
			workingData['invoices'][0]['addressID'] = selectedClient;
			recipient = workingData['recipient'].find((a: iAddress) => a.id == selectedClient) ?? null;
		}

		_InvoicesInterface.data.recipient = recipient ?? ({} as iAddress);
		_InvoicesInterface.data.selectedClient = selectedClient;

		_InvoicesInterface.objects.modal = {
			selectCustomerModal: false,
			passData: { recipient: undefined, companies: [] }
		};

		if (!recipient) return;
		const linkedCusID = recipient['linkedCustomerID'];
		if (linkedCusID && workingData) {
			workingData['invoices'][0]['fromCustomerID'] = linkedCusID;
		} else {
			const res1: { detailedRecipient: iGetRecipientsResult; cJson: iCustomerSearchResult } | undefined = await this.searchPublicCompanies(recipient);
			if (res1) {
				const { detailedRecipient, cJson } = res1;
				if (detailedRecipient && cJson) {
					_InvoicesInterface.objects.modal = {
						selectCustomerModal: cJson.customers && cJson.customers.length > 0 ? true : false,
						passData: { recipient: detailedRecipient.recipients[0], companies: cJson.customers }
					};
				}
			}
		}
		updateStore.store = InvoicesInterface;
		updateStore.object = 'objects';
		updateStore.key = 'modal';
		updateStore.value = _InvoicesInterface.objects.modal;
		await updateStore.update();
	};

	reloadRecipients = async () => {
		const _InvoicesInterface = get(InvoicesInterface);
		const _InvoiceClass = new Invoices();

		const rememberRecipient = _InvoicesInterface.data.selectedClient;
		const res = await _InvoiceClass.loadNewInvoice();
		if (res) {
			// workingData.recipient = res.recipient;
			if (_InvoicesInterface.data.workingData) _InvoicesInterface.data.workingData.recipient = res.recipient;
			await this.recipientSelect(rememberRecipient);
			// selectedClient = rememberRecipient;
		}
		updateStore.store = InvoicesInterface;
		updateStore.value = _InvoicesInterface;
		await updateStore.update();
	};
}

/* 
Public Enum eInvoiceStatus As Integer
        None = 0
        Paid = 1
        NotPaid = 2
        Expired = 3
        PartialPaid = 4
        ExpiredPartialPaid = 5
    End Enum
*/
