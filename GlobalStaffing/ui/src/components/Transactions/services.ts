import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore } from '../../services/utilities/stores';
import { FormatString, round } from '../../services/utilities/format';
import { accounts } from '../../services/utilities/stores';
import { ModalCreate } from '../modals/modalHandler';
import fullPageLoader from '../loaders/FullpageLoader';

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const modal = new ModalCreate;

const TransactionsMethods = {
    ui: {
        hTabActive: 'Debit',
        hWallet: '',
        hAccount: '',
        hAction: '',
        hActionValue: '',
        hTransactionID: '',
        hInvoiceType: '',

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
        txtFfromDate: '',
        txtFtoDate: '',
        chkMonthly: true,
        txtIDMobile: ''
    },
    objects: {
    },
    data: {
        selectedAccount: null,
        availableFunds: 0,
        walletFunds: 0,
        targetWalletAddress: null,
        targetDisplayName: '',
        targetWallet: null,
        entryWallet: null,
        hasAid: false,
        profiles: [],
    },
}
export const TransactionsInterface = writable(clone(TransactionsMethods));

export class Transactions {
    initData = () => {
        const _TransactionsInterface = get(TransactionsInterface);
        const _accounts = get(accounts);
    
        const query = window ? window.location.search : undefined;
        if (query) {
            const params = new URLSearchParams(query)
            if (query.indexOf('aid') !== -1) {
                _TransactionsInterface.data.hasAid = true;
                _TransactionsInterface.ui.hAccount = params.get('aid');
            }
    
            let targetWalletAddress = '';
            if (query.indexOf('w') !== -1) {
                targetWalletAddress = params.get('w');
            } else if (query.indexOf('hWallet') !== -1) {
                targetWalletAddress = params.get('hWallet');
            }
    
            if (targetWalletAddress) {
                _TransactionsInterface.data.targetWalletAddress = targetWalletAddress;
                _TransactionsInterface.ui.hWallet  = targetWalletAddress;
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

    search = async (type, manualSearch = 1) => {
        const _TransactionsInterface = get(TransactionsInterface);

        fullPageLoader();
        const {
            hWallet, 
            hAccount, 
            hAction, 
            hActionValue, 
            hTransactionID, 
            hInvoiceType, 
            txtScheduleFromDate, 
            txtScheduleToDate, 
            choScheduleProfile, 
            cboQBStatus, 
            txtFfromDate,
            txtFtoDate,
            cboType,
            txtFromDate,
            txtToDate,
            txtID,
            cboProfile,
            cboStatus,
            cboInvoice
        } = _TransactionsInterface.ui;
        const chkMonthly = _TransactionsInterface.ui.chkMonthly ? 'on' : '';

        const response = await fetch.POSTJSON(`transactionsSearch?type=${type}`
            + `&manualSearch=${manualSearch}`
            + `&hWallet=${hWallet}`
            + `&hAccount=${hAccount}`
            + `&hAction=${hAction}`
            + `&hActionValue=${hActionValue}`
            + `&hTransactionID=${hTransactionID}`
            + `&hInvoiceType=${hInvoiceType}`
            + `&txtScheduleFromDate=${txtScheduleFromDate}`
            + `&txtScheduleToDate=${txtScheduleToDate}`
            + `&choScheduleProfile=${choScheduleProfile}`
            + `&cboQBStatus=${cboQBStatus}`
            + `&txtFfromDate=${txtFfromDate}`
            + `&txtFtoDate=${txtFtoDate}`
            + `&chkMonthly=${chkMonthly}`
            + `&cboType=${cboType}`
            + `&txtFromDate=${txtFromDate}`
            + `&txtToDate=${txtToDate}`
            + `&txtID=${txtID}`
            + `&cboProfile=${cboProfile}`
            + `&cboStatus=${cboStatus}`
            + `&cboInvoice=${cboInvoice}`);
        if (response.ok) {
            const res = await response.json();
            if (type == 1) {
                document.getElementById("divResultScheduled").innerHTML = res;
                document.getElementById("divResultScheduled").scrollIntoView({ behavior: 'smooth' });
            } else if (type == 2) {
                document.getElementById("divResultDebit").innerHTML = res;
                document.getElementById("divResultDebit").scrollIntoView({ behavior: 'smooth' });
            } else if (type == 3) {
                document.getElementById("divResultQB").innerHTML = res;
                document.getElementById("divResultQB").scrollIntoView({ behavior: 'smooth' });
            } else if (type == 4) {
                document.getElementById("divResultFinancial").innerHTML = res;
                document.getElementById("divResultFinancial").scrollIntoView({ behavior: 'smooth' });
            }
        }

        fullPageLoader(false);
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
    };

    transSwitchAcc = (address) => {
        // window.location.href = `/Transactions?w=${address}`;
    };
    
    transStatusReset = async (id) => {
        fullPageLoader();
        const response = await fetch.POSTJSON('transactionsResetInvoiceID', {tID: id});
        if (response.ok) {
            const res = await response.json();
            this.search(2);
        }
        fullPageLoader(false);
    };

    transStatusCancel = async (id, ticketID) => {
        fullPageLoader();
        const response = await fetch.POSTJSON('transactionsCancelInvoiceID', {id, ticketID});
        if (response.ok) {
            const res = await response.json();
        }
        fullPageLoader(false);
    }
}