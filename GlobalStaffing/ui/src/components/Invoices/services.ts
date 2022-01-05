import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore } from '../../services/utilities/stores'

const updateStore = new UpdateStore;

const InvoicesMethods = {
    states: {
        hasOutgoing : false,
        hasIncoming: false,
        missingData: false,
        invoiceID: -1,
        editInvoice : false
    },
    objects: {
        outgoingInvoices : [],
        incomingInvoices: [],
        paymentMethods: [],
        modal : undefined
    }
}
export const InvoicesInterface = writable(clone(InvoicesMethods));

export class Invoices {

    loadInvoices = async () => {
        const _InvoicesInterface = get(InvoicesInterface);
        const response = await fetch.POSTJSON("transactionsGetInvoices", {id:0});
		if (response.ok) {
			let invoicesListData = await response.json();
			
			if (invoicesListData.invoices != undefined && invoicesListData.invoices.length == 0) {
				// import('../MissingData.svelte').then(res => {
                //     missingData = res.default;
                // });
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
            console.log(invoicesListData);

            updateStore.store = InvoicesInterface;
            updateStore.value = _InvoicesInterface;
            updateStore.update();
		}
    }

    loadInvoice = (id?) => {
        const _InvoicesInterface = get(InvoicesInterface);
        if (id) {
            _InvoicesInterface.states.invoiceID = id;
        }
        _InvoicesInterface.states.editInvoice = true;

        updateStore.store = InvoicesInterface;
        updateStore.value = _InvoicesInterface;
        updateStore.update();
    }
    
    loadInvoiceByPublicID = async (url) => {
        const response = await fetch.POSTJSON("transactionsGetInvoices", {publicID:url});
        if (response.ok) {
            let invoice = await response.json();  
            return invoice;
        }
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
            updateStore.value = _InvoicesInterface;
            updateStore.update();
			// import('./../elements/Modal.svelte').then(component => {
			// 	modalComponent = component.default;
			// 	modalOpen = true;
			// })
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

    loadNewInvoice = async (invoiceId) => {
        const response = await fetch.POSTJSON("transactionsGetInvoices", {id:invoiceId,details:1})
        if(response.ok){
            return await response.json();  
        }
        return undefined;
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