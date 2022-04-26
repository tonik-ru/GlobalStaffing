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

const serializeFormJSON = form => {
    // Create a new FormData object
    const formData = new FormData(form);
  
    // Create an object to hold the name/value pairs
    const pairs = {};
  
    // Add each name/value pair to the object
    for (const [name, value] of formData) {
      pairs[name] = value;
    }
  
    // Return the JSON string
    return JSON.stringify(pairs, null, 2);
}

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
        const {chkMonthly, ...params} = _TransactionsInterface.ui;
        const query = Object.keys(params)
                .map(key => `${key}=${params[key]}`)
                .join('&');

        const response = await fetch.POSTJSON(`transactionsSearch?type=${type}&manualSearch=${manualSearch}&chkMonthly=${chkMonthly ? 'on' : ''}&${query}`);
        if (response.ok) {
            const data = await response.text();
            if (type == 1) {
                document.getElementById("divResultScheduled").innerHTML = data;
                document.getElementById("divResultScheduled").scrollIntoView({ behavior: 'smooth' });
            } else if (type == 2) {
                document.getElementById("divResultDebit").innerHTML = data;
                document.getElementById("divResultDebit").scrollIntoView({ behavior: 'smooth' });
            } else if (type == 3) {
                document.getElementById("divResultQB").innerHTML = data;
                document.getElementById("divResultQB").scrollIntoView({ behavior: 'smooth' });
            } else if (type == 4) {
                document.getElementById("divResultFinancial").innerHTML = data;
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
        window.location.href = `/Transactions?w=${address}`;
    };
    
    transStatusReset = async (id) => {
        fullPageLoader();
        const response = await fetch.POSTJSON(`transactionsResetInvoiceID?tID=${id}`);
        if (response.ok) {
            const res = await response.json();
            this.search(2);
        }
        fullPageLoader(false);
    };

    transStatusCancel = async (id, ticketid) => {
        fullPageLoader();
        const response = await fetch.POSTJSON(`transactionsCancelInvoiceID?ID=${id}&ticketID=${ticketid}`);
        if (response.ok) {
            const res = await response.json();
            modal.modalType = 'Success';
			modal.modalTitle = 'Allow minutes to process';
        } else {
            modal.modalType = 'Error';
            modal.modalTitle = 'Error occurred';
        }
        modal.modalOpen = true;
        modal.create();
        fullPageLoader(false);
    };

    transFinOpenDet = async (element) => {
        const pID = element.getAttribute("data-pid") || "";
        const aID = element.getAttribute("data-aid") || "";

        if (aID != "") {
            fullPageLoader();
            const response = await fetch.POSTJSON(`recipientsEdit?id=${aID}`);
            if (response.ok) {
                const data = await response.text();
                modal.modalType = 'Modal';
			    modal.modalText = data;
                modal.modalOnSubmit = () => this.transFinRecSave(aID);
            } else {
                modal.modalType = 'Error';
                modal.modalTitle = 'Error occurred';
            }
            modal.modalOpen = true;
            modal.create();
            fullPageLoader(false);
            return;
        }
        

        // TODO - webapp.js
        // switchTabsClick("sw_debit");

        const _TransactionsInterface = get(TransactionsInterface);
        _TransactionsInterface.ui.txtFromDate = _TransactionsInterface.ui.txtFfromDate;
        _TransactionsInterface.ui.txtToDate = _TransactionsInterface.ui.txtFtoDate;
        updateStore.store = TransactionsInterface;
        updateStore.value = _TransactionsInterface;
        updateStore.update();

        // TODO - webapp.js
        // selectOptionByValue(el_cboProfile, pID);
        this.search(2);
    };

    transFinRecSave = async (aID) => {
        // TODO - validateForm
        const form = document.forms['frmEdit'];

        if (form) {
            fullPageLoader();
            const params = serializeFormJSON(form);
            const query = Object.keys(params)
                .map(key => `${key}=${params[key]}`)
                .join('&');
            const response = await fetch.POSTJSON(`recipientsSave?id=${aID}&${query}`);
            if (response.ok) {
                modal.modalType = 'Success';
			    modal.modalTitle = 'Edit Successful';
            } else {
                modal.modalType = 'Error';
			    modal.modalTitle = 'Error occurred';
            }
            modal.modalOpen = true;
            modal.create();
            fullPageLoader(false);
        }
    }

    missingTransactions = async () => {
        fullPageLoader();
        const response = await fetch.POSTJSON(`transactionsMissingTransactions`);
        if (response.ok) {
            const data = await response.text();
            const content = "<div class='editModuleBody'><h2 class='mSleek_title'>Missing Transactions</h2><form id='frmEdit' name='frmEdit' autocomplete='off'>" + data + "</form></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='gridEditSave(this, 0, null, \"transactionsMapMissingTransactions\")' class='btn btn-primary'>Save</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>Cancel</a> </div>"; 

            modal.modalType = 'Success';
			modal.modalText = content;
			modal.modalTitle = 'Missing Records';
			modal.modalOnSubmit = () => {
                // TODO
                // qTipLoad();
            }
			modal.modalOnClose = () =>{};
        } else {
            modal.modalType = 'Error';
            modal.modalText = "Error occurred";
        }
        modal.modalOpen = true;
        modal.create();
        fullPageLoader(false);

        return false;
    };
}