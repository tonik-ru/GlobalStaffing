import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, accounts, accountInformation } from '../../services/utilities/stores';
import { loadScript } from '../../services/utilities/general'

const updateStore = new UpdateStore;

const PaymentsMethods = {
    ui: {
    },
    objects: {
        modal: {
            open: false,
            title: "",
            text: "",
            type: "success"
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