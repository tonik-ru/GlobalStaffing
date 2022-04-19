import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore } from '../../services/utilities/stores';
import { FormatString, round } from '../../services/utilities/format';

import { ModalCreate } from '../modals/modalHandler';

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const modal = new ModalCreate;

const TransactionsMethods = {
    ui: {
    },
    objects: {
    },
    data: {
        availableFunds: 0,
        walletFunds: 0,
        targetWalletAddress: '',
        targetWallet: '',
        entryWallet: ''
    },
    states: {
        qbExists: false
    }
}
export const TransactionsInterface = writable(clone(TransactionsMethods));

export class Transactions {

    search = async () => {
        // const response = await fetch.POSTJSON("getNFTAsset", passOBJ);
        // if (response.ok) {
        //     let res = await response.json();
        //     ...
        // }


        //  reading store in a method
        //const _TransactionsInterface = get(TransactionsInterface);
    }

}