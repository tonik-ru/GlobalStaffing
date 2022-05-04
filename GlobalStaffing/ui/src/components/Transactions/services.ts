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
        txtIDMobile: '',
        walletAddress: '',
        activeComponent: 'Debit',
    },
    data: {
        hasAid: false,
        profiles: [],
    },
    modal: {
        notes: '',
        transactionID: '',
        open: false
    },
    response: {
        scheduled: {
            transactions: []
        },
        debit: {
            transactions: [],
            pendingRefund: 0,
            totalTransactions: 0,
            totalCredits: 0,
            totalDebits: 0
        }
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
    
            let walletAddress = '';
            if (query.indexOf('w') !== -1) {
                walletAddress = params.get('w');
            } else if (query.indexOf('hWallet') !== -1) {
                walletAddress = params.get('hWallet');
            }
    
            if (walletAddress) {
                _TransactionsInterface.ui.walletAddress = walletAddress;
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
            if (_TransactionsInterface.ui.walletAddress) {
                sendObj['type'] = _TransactionsInterface.ui.cboType;
                sendObj['walletAddress'] = _TransactionsInterface.ui.walletAddress;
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
            const data = await response.json();
            const {pendingRefund, transactions} = data;
            if (type == 1) {
                document.getElementById("divResultScheduled").scrollIntoView({ behavior: 'smooth' });
            } else if (type == 2) {
                let totalTransactions = 0, totalCredits = 0, totalDebits = 0;
                transactions.forEach(item => {
                    if (item.type !== 9 && item.toWalletBB !== '' && !item.toWalletBB.startsWith('card:') && !item.toWalletBB.startsWith('DebitCard:')) {
                        item.type2 = `${item.type}<br/>( ${item.toWalletBB.slice(-4)} )`;
                    }
                    if (item.description !== '') {
                        if (item.agreement !== '') {
                            item.recipient = `${item.name}<br/><span class='muted smaller'>${item.description}</span><br/><span class='muted smaller'>${item.agreement}</span>`;
                        } else {
                            item.recipient = `${item.name}<br/><span class='muted smaller'>${item.description}</span>`;
                        }
                    } else if (item.agreement !== '') {
                        item.recipient = `${item.name}<br/><span class='muted smaller'>${item.agreement}</span>`;
                    } else {
                        item.recipient = item.name;
                    }
                    item.status = item.confirmStatus === 1 ? 'Pending' : item.confirmStatus === 2 ? 'Complete' : item.confirmStatus === 3 ? 'Cancelled' : item.confirmStatus;
                    if (item.confirmStatus === 2) {
                        totalTransactions ++;
                        totalCredits += Number(item.toAmountFiat || 0)
                        totalDebits += Number(item.fromAmountFiat || 0)
                    }
                });
                _TransactionsInterface.response.debit.pendingRefund = pendingRefund;
                _TransactionsInterface.response.debit.transactions = transactions;
                _TransactionsInterface.response.debit.totalTransactions = totalTransactions;
                _TransactionsInterface.response.debit.totalCredits = totalCredits;
                _TransactionsInterface.response.debit.totalDebits = totalDebits;
                document.getElementById("divResultDebit").scrollIntoView({ behavior: 'smooth' });
            }
            updateStore.store = TransactionsInterface;
            updateStore.value = _TransactionsInterface;
            updateStore.update();
        }
        fullPageLoader(false);
    };

    download = type => {
        const {cboType, txtFromDate, txtToDate, txtID, cboProfile, cboStatus, cboInvoice, walletAddress} = get(TransactionsInterface).ui;
        window.open('/Transactions?action=download&type=' + encodeURI(type)
            + '&cboType=' + encodeURI(cboType)
            + '&txtFromDate=' + encodeURI(txtFromDate)
            + '&txtToDate=' + encodeURI(txtToDate)
            + '&txtID=' + encodeURI(txtID)
            + '&cboProfile=' + encodeURI(cboProfile)
            + '&cboStatus=' + encodeURI(cboStatus)
            + '&cboInvoice=' + encodeURI(cboInvoice)
            + '&w=' + walletAddress
        );
    };

    transSwitchAcc = address => {
        if (address !== storage.getCookie('transactionWalletAddress')) {
            storage.setCookie('transactionWalletAddress', address, 0.5);
            window.location.href = `/Transactions?w=${address}`;
        }
    };

    editNote = async (id, notes) => {
        const _TransactionsInterface = get(TransactionsInterface);
        _TransactionsInterface.modal.transactionID = id;
        _TransactionsInterface.modal.notes = notes;
        _TransactionsInterface.modal.open = true;
        updateStore.store = TransactionsInterface;
        updateStore.value = _TransactionsInterface;
        updateStore.update();
    };

    saveTransaction = async () => {
        fullPageLoader();
        const _TransactionsInterface = get(TransactionsInterface);
        const response = await fetch.POSTJSONSILENT('SaveTransaction', 
            { 
                ID: _TransactionsInterface.modal.transactionID, 
                Note: _TransactionsInterface.modal.notes, 
                ChangeNote: true 
            }
        );
        if (response.ok) {
            modal.modalType = 'Success';
            modal.modalTitle = 'Successfully saved!';
        } else {
            modal.modalType = 'Error';
            modal.modalTitle = 'Error occurred';
        }
        modal.modalOpen = true;
        modal.create();
        fullPageLoader(false);
    };

    closeModal = () => {
        const _TransactionsInterface = get(TransactionsInterface);
        _TransactionsInterface.modal.open = false;
        updateStore.store = TransactionsInterface;
        updateStore.value = _TransactionsInterface;
        updateStore.update();
    };

    transactionDetails = (txID, toCoinCode) => {
        if (txID.startsWith('Internal transfer')) {
            modal.modalType = 'Error';
            modal.modalTitle = 'Internal Reserve Transaction. No details available';
            modal.modalOpen = true;
            modal.create();
        } else {
            window.open((toCoinCode === 'BTC' ? 'https://www.blockchain.com/btc/tx/' : 'https://etherscan.io/tx/') + txID, '_blank');
        }
    };

    sourceWallet = (fromAddress, fromCoinCode) => {
        window.open((fromCoinCode === 'BTC' ? 'https://www.blockchain.com/btc/address/' : 'https://etherscan.io/address/') + fromAddress, '_blank');
    };
}