import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore } from '../../services/utilities/stores';
import { FormatString, round } from '../../services/utilities/format';
import { accounts } from '../../services/utilities/stores';
import { ModalCreate } from '../modals/modalHandler';

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const modal = new ModalCreate;

const TransactionsMethods = {
    ui: {
        cboType: '',
        txtFromDate: '',
        txtToDate: '',
        txtID: '',
        cboProfile: '',
        cboStatus: '',
        cboInvoice: '',
        hWallet: ''
    },
    objects: {
    },
    data: {
        availableFunds: 0,
        walletFunds: 0,
        targetWalletAddress: '',
        targetDisplayName: '',
        targetWallet: '',
        entryWallet: '',
        hasAid: false
    },
}
export const TransactionsInterface = writable(clone(TransactionsMethods));

export const initData = () => {
    const _TransactionsInterface = get(TransactionsInterface);
    const _accounts = get(accounts);

    const query = window ? window.location.search : undefined;
    if (query) {
        const params = new URLSearchParams(query)
        if (query.indexOf('aid') !== -1) {
            _TransactionsInterface.data.hasAid = true;
        }

        let targetWalletAddress = '';
        if (query.indexOf('w') !== -1) {
            targetWalletAddress = params.get('w');
        } else if (query.indexOf('hWallet') !== -1) {
            targetWalletAddress = params.get('hWallet');
        }

        if (targetWalletAddress) {
            _TransactionsInterface.data.targetWalletAddress = targetWalletAddress;
            _accounts.forEach(_account => {
                if (targetWalletAddress === _account.Address) {
                    _TransactionsInterface.data.targetDisplayName = _account.DisplayName;
                }
            });
        }
    }

    updateStore.store = TransactionsInterface;
    updateStore.value = _TransactionsInterface;
    updateStore.update();
};

export class Transactions {

    search = async () => {
        // const response = await fetch.POSTJSON("getNFTAsset", passOBJ);
        // if (response.ok) {
        //     let res = await response.json();
        //     ...
        // }


        //  reading store in a method
        //const _TransactionsInterface = get(TransactionsInterface);
    };

    download = (type) => {
        const {cboType, txtFromDate, txtToDate, txtID, cboProfile, cboStatus, cboInvoice, hWallet} = get(TransactionsInterface).ui;
        window.open('/Transactions?action=download&type=' + encodeURI(type)
            + '&cboType=' + encodeURI(cboType)
            + '&txtFromDate=' + encodeURI(txtFromDate)
            + '&txtToDate=' + encodeURI(txtToDate)
            + '&txtID=' + encodeURI(txtID)
            + '&cboProfile=' + encodeURI(cboProfile)
            + '&cboStatus=' + encodeURI(cboStatus)
            + '&cboInvoice=' + encodeURI(cboInvoice)
            + '&w=' + hWallet
        );
    }
}