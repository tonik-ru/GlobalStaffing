import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, accounts, accountInformation } from '../../services/utilities/stores';
import { loadScript } from '../../services/utilities/general'

const updateStore = new UpdateStore;

const PaymentsMethods = {
    ui: {
    },
    transactionInput: {
        toAccountID     : 0,
        toProfileID     : 0,
        toAddress       : "",
        toNetwork       : "",
        coinCurrency    : "",
        direction       : 0,
        gurantee        : false,
        amount          : 0,
        prefill         : undefined,
        speed           : 3,
        fees            : 0,
        feeType         : undefined,
        receipt         : undefined,
        wireNote        : "",
        frequency       : undefined,
        executeDate     : undefined,
        invoiceNumber   : ""
    },
    objects: {
        estimate: {
            includeETA      : false,
            includeNetworks : false
        },
        modal: {
            open    : false,
            title   : "",
            text    : "",
            type    : "success"
        }
    }
}
export const PaymentsInterface = writable(clone(PaymentsMethods));

export class Payments {

    init = async () => {

    } 

    pay = async () => {
        
    }

    resetWizard = async () => {
        
    }

}