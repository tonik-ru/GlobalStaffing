import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore } from '../../services/utilities/stores';
import { FormatString, round } from '../../services/utilities/format';
import Storage from '../../services/utilities/storage';
import { accounts } from '../../services/utilities/stores';
import { ModalCreate } from '../modals/modalHandler';
import fullPageLoader from '../loaders/FullpageLoader';

const storage = new Storage();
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
        txtScheduleFromDate: '',
        txtScheduleToDate: '',
        choScheduleProfile: '',
        cboQBStatus: '',
        txtIDMobile: ''
    },
    data: {
        selectedAccount: null,
        activeComponent: 'Debit',
        targetWalletAddress: null,
        hasAid: false,
        profiles: [],
    },
    response: {
        divResultScheduled: '',
        divResultDebit: '',
        divResultQB: '',
        divResultFinancial: ''
    }
}
export const TransactionsInterface = writable(clone(TransactionsMethods));

export class Transactions {
    initData = () => {
        const _TransactionsInterface = get(TransactionsInterface);
    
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
            }
        }

        const today = new Date();
        const date = new Date();
        date.setDate(date.getDate() - 30);
        _TransactionsInterface.ui.txtFromDate = date.getMonth() + 1 + '/' + date.getDate() + '/' + date.getFullYear();
        _TransactionsInterface.ui.txtToDate = today.getMonth() + 1 + '/' + today.getDate() + '/' + today.getFullYear();
    
        updateStore.store = TransactionsInterface;
        updateStore.value = _TransactionsInterface;
        updateStore.update();
    };

    getUserProfiles = async () => {
        const response = await fetch.POSTJSON('getUserProfiles');
        if (response.ok) {
            const res = await response.json();
    
            const _TransactionsInterface = get(TransactionsInterface);
            _TransactionsInterface.data.profiles = res;
            updateStore.store = TransactionsInterface;
            updateStore.value = _TransactionsInterface;
            updateStore.update();
        }
    };

    search = async type => {
        fullPageLoader();
        const _TransactionsInterface = get(TransactionsInterface);
        const sendObj = {};

        if (type === 1) {
            if (_TransactionsInterface.data.targetWalletAddress) {
                sendObj['type'] = _TransactionsInterface.ui.cboType;
                sendObj['walletAddress'] = _TransactionsInterface.data.targetWalletAddress;
                sendObj['fromDt'] = _TransactionsInterface.ui.txtFromDate;
                sendObj['toDt'] = _TransactionsInterface.ui.txtToDate;
                sendObj['profileID'] = _TransactionsInterface.ui.cboProfile;
                sendObj['status'] = _TransactionsInterface.ui.cboStatus;
                sendObj['invoice'] = _TransactionsInterface.ui.cboInvoice;
                sendObj['id'] = _TransactionsInterface.ui.txtID;
            } else {
                sendObj['recentOnly'] = true;
            }
        } else if (type === 2) {
            sendObj['scheduleOnly'] = true;
            sendObj['fromDt'] = _TransactionsInterface.ui.txtScheduleFromDate;
            sendObj['toDt'] = _TransactionsInterface.ui.txtScheduleToDate;
            sendObj['profileID'] = _TransactionsInterface.ui.choScheduleProfile;
        }

        const response = await fetch.POSTJSONSILENT('GetTransactions', sendObj);
        if (response.ok) {
            const data = await response.text();
            
            if (type == 1) {
                _TransactionsInterface.response.divResultScheduled = data;
                document.getElementById("divResultScheduled").scrollIntoView({ behavior: 'smooth' });
            } else if (type == 2) {
                _TransactionsInterface.response.divResultDebit = data;
                document.getElementById("divResultDebit").scrollIntoView({ behavior: 'smooth' });
            }
            updateStore.store = TransactionsInterface;
            updateStore.value = _TransactionsInterface;
            updateStore.update();
        }
        fullPageLoader(false);
    };

    download = type => {
        const _TransactionsInterface = get(TransactionsInterface);
        const {cboType, txtFromDate, txtToDate, txtID, cboProfile, cboStatus, cboInvoice} = get(TransactionsInterface).ui;
        window.open('/Transactions?action=download&type=' + encodeURI(type)
            + '&cboType=' + encodeURI(cboType)
            + '&txtFromDate=' + encodeURI(txtFromDate)
            + '&txtToDate=' + encodeURI(txtToDate)
            + '&txtID=' + encodeURI(txtID)
            + '&cboProfile=' + encodeURI(cboProfile)
            + '&cboStatus=' + encodeURI(cboStatus)
            + '&cboInvoice=' + encodeURI(cboInvoice)
            + '&w=' + _TransactionsInterface.data.targetWalletAddress
        );
    };

    transSwitchAcc = (address) => {
        if (address !== storage.getCookie('transactionWalletAddress')) {
            storage.setCookie('transactionWalletAddress', address, 0.5);
            window.location.href = `/Transactions?w=${address}`;
        }
    };
}