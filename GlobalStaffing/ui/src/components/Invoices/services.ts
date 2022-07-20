import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, MultiUpdateStore } from '../../services/utilities/stores'
import { Unformat, FormatString, number } from '../../services/utilities/format';
import { ModalCreate } from '../modals/modalHandler';

export let itemsTotal : any = writable(FormatString.Currency(0));

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const modal = new ModalCreate();

const InvoicesMethods = {
    states: {
        hasOutgoing : false,
        hasIncoming: false,
        missingData: false,
        invoiceID: -1,
        editInvoice: false,
        isNewInvoice : false,
        warnEditAwaitPayment: false,
        invoicePaid : false,
    },
    objects: {
        loadedInvoice: undefined,
        outgoingInvoices : [],
        incomingInvoices: [],
        paymentMethods: [],
        paymentMethod: {
            coinCode: undefined,
            network: undefined
        },
        depositInfo: undefined,
        modal : undefined
    },
    data: {
        workingData: null,
        initialData: null,
        passData: null,
        selectedClient: null,
        recipient: null,
        recipientMapping: null,
    },
    modal: {
        modalOpen: false,
        invoice: undefined,
        payment: undefined
    },
    unclaimedModal:false,
    unclaimedTransactions: [],
    unclaimedCurrentInvoice: undefined,
    mapUnclaimed: {
        invoiceId: undefined,
        transactionId: undefined,
        txId: undefined
    },
    forcePayment: false,
    clientNote:"" // used for forced payment

}
export const InvoicesInterface = writable(clone(InvoicesMethods));

export class Invoices {

    saveInvoice = async () => {
        const _InvoicesInterface = get(InvoicesInterface);

        let fpObj = {}
        if (_InvoicesInterface.data.workingData && _InvoicesInterface.data.recipient && _InvoicesInterface.data.workingData.paymentMapping.length) {
            fpObj = _InvoicesInterface.data.workingData.paymentMapping.find(i => i.receipientID === _InvoicesInterface.data.recipient.id);
            fpObj["clientNote"] = _InvoicesInterface.clientNote
        }
        let passObjWorking = {
            invoice: _InvoicesInterface.data.workingData['invoices'][0],
            forcePayment: fpObj
        }

        let passObjInitial = {
            invoice: _InvoicesInterface.data.initialData['invoices'][0]
        }

        const response = await fetch.SAVEJSON("transactionsSaveInvoiceV2", passObjWorking, passObjInitial);
        if (response.ok) {
            //`Invoice ${$InvoicesInterface.states.invoiceID > -1 ? 'Updated' : 'Created'} Successfully.`
            modal.modalType = 'Success';
			modal.modalOpen = true;
            modal.modalTitle = `Invoice ${_InvoicesInterface.states.invoiceID > -1 ? 'Updated' : 'Created'} Successfully.`
            modal.modalOnClose = async () => {
                await this.closeInvoice();
                await this.loadInvoices();
            }
			modal.create();
        }
    }

    invoiceInitiatedWarning = async (agreeFunction : any) => {
			modal.modalTitle = 'Invoice already initiated!';
			modal.modalText = 'Any unsettled payments of this invoice might not get settled.';
			modal.modalOpen = true;
            modal.modalType = 'warning';
            modal.modalProps = { actionText: 'Proceed', keepOpen: false };
            modal.modalOnSubmit = agreeFunction;
			//proceed or cancel
			modal.create();
    }

    payInvoice = async (confirmed: boolean = false) => {
        const _InvoicesInterface = get(InvoicesInterface);
		if (!confirmed && _InvoicesInterface.objects.loadedInvoice.invoices[0].markPaidDate && !_InvoicesInterface.objects.loadedInvoice.invoices[0].markPaidDate.startsWith('000')) {
            await this.invoiceInitiatedWarning(()=>this.payInvoice(true))
			return;
		}

		const response = await this.payInvoicePayment(_InvoicesInterface.objects.loadedInvoice);
        if (response) {
            if (!response || response.length == 0) return;

            let availableAssets = [];
            for (let asset of response) {
                let minPrice = asset.currencies[0].amountFiat;
                for (let network of asset.currencies) {
                    if (network.amountFiat < minPrice) minPrice= network.amountFiat
                }
                asset["minPrice"] = FormatString.Currency(minPrice)
                availableAssets.push(asset)
            }
            _InvoicesInterface.modal.modalOpen = true;
            _InvoicesInterface.modal.invoice = _InvoicesInterface.objects.loadedInvoice.invoices;
            _InvoicesInterface.modal.payment = availableAssets

            updateStore.store = InvoicesInterface;
            updateStore.object = "modal";
            updateStore.value = _InvoicesInterface.modal;
            updateStore.update();
		}
    };

    closePayingInvoice = async () => {
        const _InvoicesInterface = get(InvoicesInterface);
        _InvoicesInterface.modal.modalOpen = false;
        _InvoicesInterface.modal.invoice = undefined
        _InvoicesInterface.modal.payment = undefined
        _InvoicesInterface.objects.paymentMethods = []
        _InvoicesInterface.objects.paymentMethod = {coinCode: undefined,network: undefined}
        _InvoicesInterface.objects.depositInfo = undefined,

        multiUpdateStore.store = InvoicesInterface;
        multiUpdateStore.set = [
            {object: "modal", value:_InvoicesInterface.modal},
            {object: "objects", value:_InvoicesInterface.objects}
        ];
        multiUpdateStore.update();

    }

    checkPaidStatus = async (publicID) => {
        const response = await fetch.POSTJSON("transactionsGetInvoices", {publicID});
        if (response.ok) {
            let res = await response.json();
            let invoice = res.invoices[0];
            if (invoice.invoiceStatus == 1) {
                updateStore.store = InvoicesInterface;
                updateStore.object = "states";
                updateStore.key = "invoicePaid"
                updateStore.value = true;
                updateStore.update();
            }
        }
    }
    
    sendSelectedPaymentMethod = async () => {
        const _InvoicesInterface = get(InvoicesInterface);

        let passObj = {
            publicID: _InvoicesInterface.objects.loadedInvoice.invoices[0].publicURL,
            coinCode: _InvoicesInterface.objects.paymentMethod.coinCode,
            network: _InvoicesInterface.objects.paymentMethod.network,
            walletAddress: _InvoicesInterface.objects.depositInfo['depositAddress']
        }
        const response = await fetch.POSTJSON('SaveSelectedInvoicePayment', passObj );
    }

    loadInvoices = async () => {
        const _InvoicesInterface = get(InvoicesInterface);
        const response = await fetch.POSTJSON("transactionsGetInvoices", {id:0});
		if (response.ok) {
			let invoicesListData = await response.json();
			if (invoicesListData.invoices != undefined && invoicesListData.invoices.length == 0) {
                _InvoicesInterface.states.missingData = true;
			}
			
			_InvoicesInterface.objects.outgoingInvoices = []; //empty so on edit it doesn't add duplicated
			_InvoicesInterface.objects.incomingInvoices = [];
			for (let invoice of invoicesListData.invoices) {
				if (invoice.isOwner) {
					_InvoicesInterface.objects.outgoingInvoices.unshift(invoice);
					_InvoicesInterface.states.hasOutgoing = true;
				} else {
					_InvoicesInterface.objects.incomingInvoices.unshift(invoice);
					_InvoicesInterface.states.hasIncoming = true;
				}
            }
            
            
            _InvoicesInterface.objects.outgoingInvoices.sort(function (x, y) {
                return y.createDate.localeCompare(x.createDate);
            });
            _InvoicesInterface.objects.incomingInvoices.sort(function (x, y) {
                return y.createDate.localeCompare(x.createDate);
            });

            updateStore.store = InvoicesInterface;
            updateStore.value = _InvoicesInterface;
            updateStore.update();
		}
    }

    loadInvoice = async (invoice?:any, confirmed:boolean = false) => {
        const _InvoicesInterface = get(InvoicesInterface);

        if (invoice) {
            _InvoicesInterface.states.invoiceID = invoice.id;
            if (!confirmed && invoice.markPaidDate && !invoice.markPaidDate.startsWith('000')) {
                await this.invoiceInitiatedWarning(()=>this.loadInvoice(invoice, true));
                return;
            }
        } else {
             _InvoicesInterface.states.invoiceID = -1;
        }
        
        _InvoicesInterface.states.editInvoice = true;
        updateStore.store = InvoicesInterface;
        updateStore.object = "states"
        updateStore.value = _InvoicesInterface.states;
        updateStore.update();
    }
    
    loadInvoiceByPublicID = async (url) => {
        const response = await fetch.POSTJSON("transactionsGetInvoices", {publicID:url});
        if (response.ok) {
            let invoice = await response.json();
            updateStore.store = InvoicesInterface;
            updateStore.object = "objects";
            updateStore.key = "loadedInvoice"
            updateStore.value = invoice;
            updateStore.update();
            return invoice;
        }
        updateStore.store = InvoicesInterface;
        updateStore.object = "objects";
        updateStore.key = "loadedInvoice"
        updateStore.value = undefined;
        updateStore.update();
        return undefined        
    }

    deleteInvoice = async (id) => {
		const save = await fetch.SAVEJSON("transactionsSaveInvoiceV2", {id:id, status:4});
		if (save.ok) {
			this.loadInvoices();
		}
    }
    
    showPaymentMehods = async (id) => {
        const _InvoicesInterface = get(InvoicesInterface);
		const response = await fetch.POSTJSON("transactionsGetInvoices", {id:id});
        if (response.ok) {
			let r = await response.json();
            _InvoicesInterface.objects.paymentMethods = r.invoices[0];
            _InvoicesInterface.objects.modal = {
                modalOpen : true
            }

            updateStore.store = InvoicesInterface;
            updateStore.object = "objects";
            updateStore.value = _InvoicesInterface.objects;
            updateStore.update();
		}
	}

    payInvoicePayment = async (invoice) => {
        const response = await fetch.POSTJSON("RequestInvoicePayment", {publicID:invoice.invoices[0].publicURL, amountFiat: invoice.invoices[0].totalValue});
        if (response.ok) {
            let payObject = await response.json();
            return payObject;
        }
        return undefined;
    }

    loadNewInvoice = async () => {
        const _InvoicesInterface = get(InvoicesInterface);
        const response = await fetch.POSTJSON("transactionsGetInvoices", {id:_InvoicesInterface.states.invoiceID,details:1})
        const _RecipientClass = new Recipient;
        
        if (response.ok) {
            let _response = await response.json();
            let isNewInvoice = true;
            _InvoicesInterface.data.workingData = clone(_response);
            _InvoicesInterface.data.initialData = clone(_response);
            // edit if recipient then it's edit
            if (_response.invoices[0].recipient) {
                isNewInvoice = false
                _InvoicesInterface.data.selectedClient = _response.invoices[0].recipient.id;
                _RecipientClass.recipientSelect(_response.invoices[0].recipient.id);
            }

            await this.calcTotalAll();
            multiUpdateStore.store = InvoicesInterface;
            multiUpdateStore.set = [
                {object: "data", value: _InvoicesInterface.data},
                {object: "states.isNewInvoice", value: isNewInvoice}
            ];
            multiUpdateStore.update();     
            
            return _response;
        }
        return undefined;
    }

    closeInvoice = async () => {
        let _InvoicesInterface = get(InvoicesInterface);
        _InvoicesInterface.states.editInvoice = false;
        _InvoicesInterface.states.warnEditAwaitPayment = false;
        _InvoicesInterface.states.invoiceID = -1;
        _InvoicesInterface.data.workingData = null;
        _InvoicesInterface.data.initialData = null;
        _InvoicesInterface.data.recipient = null;
        _InvoicesInterface.data.selectedClient = null;
        updateStore.store = InvoicesInterface;
        updateStore.value = _InvoicesInterface;
        updateStore.update();
    }

    calcTotalAll = async () => {
        const _InvoicesInterface = get(InvoicesInterface);
        let workingData = _InvoicesInterface.data.workingData;
		let _itemsTotalValue:number = 0;
		if (workingData) {
            for (let item of workingData.invoices[0].items) {
                _itemsTotalValue = number(item["price"]) * number(item["qty"]) + number(_itemsTotalValue);
                console.log(_itemsTotalValue);
			}
			if (workingData.invoices[0].invoiceStatus == 6) {
				_InvoicesInterface.states.warnEditAwaitPayment = true
			}
        }
		_itemsTotalValue = FormatString.Currency(_itemsTotalValue);
        updateStore.store = InvoicesInterface;
        updateStore.object = "states";
        updateStore.value = _InvoicesInterface.states;
        updateStore.update();

        updateStore.store = itemsTotal;
        updateStore.value = _itemsTotalValue;
        updateStore.update();

        return _itemsTotalValue;

	}

    calcItemTotal = (qty, price) => {
        price = number(price);
        qty = number(qty);
		let calc = price * qty;
		return FormatString.Currency(calc)
    }
    
    findUnclaimed = async (InvoiceId) => {
        const _InvoicesInterface = get(InvoicesInterface);
        const response = await fetch.POSTJSON("findUnclaimedTransactionsForInvoice", { InvoiceId })
       
        if (response.ok) {
            let res = await response.json();

            if (res && res.length == 0) {
                modal.modalTitle = "Invoice not found."
                modal.modalText = `Invoice ID ${InvoiceId} was not found in our system.`
                modal.modalOpen = true;
                modal.create();
            } else if (res && res.length > 0) {
                let currentInvoice = _InvoicesInterface.objects.outgoingInvoices.filter(i => i.id == InvoiceId);
                multiUpdateStore.store = InvoicesInterface;
                multiUpdateStore.set = [
                    { object: "unclaimedTransactions", value: res },
                    {object: "unclaimedModal", value: true},
                    {object: "unclaimedCurrentInvoice", value: currentInvoice.length > 0 ? currentInvoice[0] : undefined}
                ]
                multiUpdateStore.update();
            }
        }
    }

    selectUnclaimedTransaction = async (transaction) => {
        if (!transaction) return;
        const _InvoicesInterface = get(InvoicesInterface);
        _InvoicesInterface.mapUnclaimed.transactionId = transaction.id
        _InvoicesInterface.mapUnclaimed.txId = transaction.txId
        _InvoicesInterface.mapUnclaimed.invoiceId = _InvoicesInterface.unclaimedCurrentInvoice.id;
        updateStore.store = InvoicesInterface
        updateStore.object = "mapUnclaimed"
        updateStore.value = _InvoicesInterface.mapUnclaimed;
        updateStore.update();
    }

    mapUnclaimer = async () => {
        const _InvoicesInterface = get(InvoicesInterface);
        const response = await fetch.POSTJSON("mapTransactionToInvoice", _InvoicesInterface.mapUnclaimed)
        if (response.ok) {
            let res = await response.json();
            modal.modalTitle = "Transaction Mapped"
            modal.modalType = "success"
            modal.modalText = `Invoice ID ${_InvoicesInterface.mapUnclaimed.invoiceId} was successfully mapped to transaction txID ${_InvoicesInterface.mapUnclaimed.txId}.`
            modal.modalOpen = true;
            modal.create();
    
            _InvoicesInterface.mapUnclaimed = clone(InvoicesMethods.mapUnclaimed);
            multiUpdateStore.store = InvoicesInterface
            multiUpdateStore.set = [
                { object: "mapUnclaimed", value: _InvoicesInterface.mapUnclaimed },
                { object: "unclaimedTransactions", value: []}
            ]
            multiUpdateStore.update();
    
            this.loadInvoices();
        }
    }
}

export class Recipient {

    saveRecipient = async (recipient) => {
        await fetch.SAVEJSON('recipientSave', recipient).then(res=>{
            if (res.ok) {
                return true;
            } else {
                return false;
            }
        });
    }

    loadNewRecipients = async (id) => {
		const response = await fetch.POSTJSON("recipientsGet", {id:id, details:1, status:id == -1?0:1})
        if (response.ok) {
            let fullRecipient = await response.json();
            let recipient = fullRecipient.recipients ? fullRecipient.recipients[0] : undefined;
            return [fullRecipient, recipient];
        }
        return undefined;
	}

    searchPublicCompanies = async (recipient) => {
		let customer = await fetch.POSTJSON('recipientCustomerSearch', {Phrase: recipient.company, PostalCode: recipient.zip});
		if (customer.ok) {
			let cJson = await customer.json();
			if (cJson.customers.length > 0) {
				let getRec = await fetch.POSTJSON("recipientsGet", {id: recipient.id, details:1});
				let detailedRecipient = await getRec.json();
                return [detailedRecipient, cJson];
			}
            return undefined;
		}
        return undefined;
	}

    recipientSelect = async (selectedClient) => {	
        const _InvoicesInterface = get(InvoicesInterface);        
        let workingData = _InvoicesInterface.data.workingData;
		workingData["invoices"][0]["addressID"] = selectedClient;

        let recipient = workingData["recipient"].find(a => a.id == selectedClient );
        _InvoicesInterface.data.recipient = recipient;
        _InvoicesInterface.data.selectedClient = selectedClient;

         _InvoicesInterface.objects.modal = {
                selectCustomerModal: false,
                passData: {recipient: [], companies: []},
            };

		if (!recipient) return;
		let linkedCusID = recipient["linkedCustomerID"];
		if (linkedCusID != 0) {
			workingData["invoices"][0]["fromCustomerID"] = linkedCusID;
		} else {
            let res = await this.searchPublicCompanies(recipient);

			if(res){
                let [detailedRecipient, cJson] = res;
                _InvoicesInterface.objects.modal = {
                    selectCustomerModal: cJson.customers && cJson.customers.length > 0 ? true : false,
                    passData: {recipient: detailedRecipient.recipients[0], companies: cJson.customers},
                };
			}
		}
        updateStore.store = InvoicesInterface;
        updateStore.object = "objects";
        updateStore.key = "modal";
        updateStore.value = _InvoicesInterface.objects.modal;
        updateStore.update();

	}

    reloadRecipients = async (invoiceId) => {
        
        const _InvoicesInterface = get(InvoicesInterface); 
        const _InvoiceClass = new Invoices;

		let rememberRecipient = _InvoicesInterface.data.selectedClient;
		let res = await _InvoiceClass.loadNewInvoice();
		if (res) {
			// workingData.recipient = res.recipient;
            _InvoicesInterface.data.workingData.recipient = res.recipient;
			await this.recipientSelect(rememberRecipient);
			// selectedClient = rememberRecipient;
		}
        updateStore.store = InvoicesInterface;
        updateStore.value = _InvoicesInterface;
        updateStore.update();
	}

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