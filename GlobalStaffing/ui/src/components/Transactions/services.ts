import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore, accountsIncludingSub } from '../../services/utilities/stores';
import { round } from '../../services/utilities/format';
import { ModalCreate } from '../modals/modalHandler';
import fullPageLoader from '../loaders/FullpageLoader';
import _ from '../../services/utilities/languages';
import { Transactions as DashboardTransactions } from '../Dashboard/services'

import { Reports, ReportsInterface } from '../Reports/services'
import { URLParams } from '../../services/utilities/urls'

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const modal = new ModalCreate;

const TransactionsMethods = {
    ui: {
        id: '',
        cboType: '',
        txtID: '',
        cboProfile: '',
        cboStatus: '',
        cboInvoice: '',
        minTxtDebitDate: "01/01/2018",
        maxTxtDebitDate: new Date(),
        minTxtScheduleDate: '',
        maxTxtScheduleDate: '',
        choScheduleProfile: '',
        cboQBStatus: 0,
        txtIDMobile: '',
        walletAddress: '',
        accountID: '',
        accountType: 1,
        activeComponent: 'Debit',
        resultsLoading : false
    },
    data: {
        hasAid: false,
        profiles: [],
        scheduled: {
            searched: false,
            transactions: [],
            totalTransactions: 0,
            totalMoney: 0,
        },
        debit: {
            searched: false,
            searchSource: undefined,
            gridHeaders: [],
            headerRules: {
                showPO:false,
                showInvoice:false,
                showNote:false,
            },
            gridByAccountType : 1,
            transactions: [],
            pendingRefund: 0,
            totalTransactions: 0,
            totalCredits: 0,
            totalDebits: 0,
        },
        quickBooks: {
            searched: false,
            requestQboStatus: 0,
            sortColumn: 0,
            sortDecending: true,
            transactions: [],
            checkedRows: []
        }
    },
    modal: {
        notes: '',
        transactionID: '',
        open: false
    },
}
export const TransactionsInterface = writable(clone(TransactionsMethods));

export const eTransactionStatus = {
    AdminConfirmation: -1,
    Unknown: 0,
    Pending: 1,
    Complete: 2,
    Cancelled: 3,
    Processing: 4,
    ProcessingInt: 5,
    Step6: 6,
    Step7: 7,
    SentToDestination: 8,
    bbBurn: 9,
};

export const transactionStatuses = {
    '-1': 'Waiting Admin Confirmation',
    '0': 'Unknown',
    '1': 'Pending',
    '2': 'Complete',
    '3': 'Cancelled',
    '4': 'Processing',
    '5': 'Processing Int',
    '6': 'Preparing Reserve',
    '7': 'Processing',
    '8': 'Almost Complete',
    '9': 'Cleanup',
};

export const exchangeTaskState = {
    New: 0,
    NewV2: 1,
    NewDirect: 2,
    PreparingIntermediate: 5,
    PreparingDone: 7,
    ReadyForWalletTransfer: 10,
    PrepareReserve: 12,
    TransferingBB: 13,
    TransferingReserve: 14,
    BurnBB: 15,
    MoneySentFromWallet: 20,
    MoneySentFromWalletNetConfirmed: 25,
    MoneyArrivedToExchange: 30,
    ExchangeDone: 40,
    ReadyForWithdrawal: 45,
    WitdrawnFromExchange: 50,
    AwaitingConsolidation: 55,
    AwaitingMoneyAtBankWithdrawalExchange: 57,
    MoneyArrivedToBankWithdrawalExchange: 60,
    ExchangeDoneOnBankWithdrawalExchange: 65,
    WithdrawalToBankCreated: 70,
    Complete: 90,
    FinalSendingFromImmediate: 95,
    Cancelled: 100,
};

export const eApproveStatus = {
    None: -1,
    Pending: 0,
    Approved: 1,
    Synced: 2
};

/* Public Enum eAccountType
None = 0
IncomeWallet = 1
StorageWallet = 2
InterestWalet = 3
Bank = 4
Exchange = 5
DebitCard = 6
InternalUse = 7
*/
export class Transactions {

    getURL = async () => {
        let _TransactionsInterface = get(TransactionsInterface);

        let _URLParams = new URLParams;
        let params = _URLParams.entries();
        // for (let param of params) {
        for (let param of params) {
            let filters = _TransactionsInterface.ui[Object.keys(param)[0]];
            let parameters = Array.isArray(param) ? param.length == 1 && param[0].indexOf(",") > -1 ? param[0].split(",") : param : typeof param === "object" ? param[Object.keys(param)[0]] : param;
            if (typeof parameters === "string" && parameters.indexOf(",") > -1) parameters = parameters.split(",") // converts array's or objects value with commas into array
            if (Array.isArray(filters)) {
                if (filters.length) {
                    filters.push(parameters);
                } else {
                    filters = Array.isArray(parameters) ? parameters : [parameters]
                }
            } else if ((typeof filters == "string" || typeof filters == "number") && typeof parameters === "string") {
                filters = parameters
            }
            _TransactionsInterface.ui[Object.keys(param)[0]] = filters;
        }

        _TransactionsInterface.ui.txtID = _TransactionsInterface.ui.txtID !== "" ? _TransactionsInterface.ui.txtID.replace(/\D/g,'') : "";
        multiUpdateStore.store = TransactionsInterface;
        multiUpdateStore.set = [
            { object: "ui", value: _TransactionsInterface.ui }
        ];
        multiUpdateStore.update();
    }

    setURL = async () => {
        let _TransactionsInterface = get(TransactionsInterface);

        let _URLParams = new URLParams;

        _URLParams.set("id", _TransactionsInterface.ui.id);
        _URLParams.set("txtID", _TransactionsInterface.ui.txtID);
        _URLParams.push();
    }


    initData = async () => {
        const _TransactionsInterface = get(TransactionsInterface);
        const query = window ? window.location.search : undefined;
        if (query) {
            const params = new URLSearchParams(query)
            // if (query.indexOf('aid') !== -1) {
            //     _TransactionsInterface.data.hasAid = true;
            // }
    
            let id = '';
            if (query.indexOf('id') !== -1) {
                id = params.get('id');
            }
            await this.getURL();
    
            if (id) {
                let _accountsIncludingSub = get(accountsIncludingSub);
                if (id.length > 20) {
                    let findAccount = _accountsIncludingSub.filter(i => i.address == id);
                    if (findAccount.length) {
                        if (findAccount.length > 1) {
                            findAccount = findAccount.filter(i => i.isPaymentAllowed || i.isTransferAllowed);
                        }
                        if (findAccount.length) {
                            _TransactionsInterface.ui.accountID = findAccount[0].id;
                            _TransactionsInterface.ui.walletAddress = findAccount[0].address;
                            _TransactionsInterface.ui.accountType = findAccount[0].type;
                        }
                    }            
                } else if (id === "all") {
                    _TransactionsInterface.ui.accountID = "all";
                    _TransactionsInterface.ui.walletAddress = id;
                    _TransactionsInterface.ui.accountType = undefined
                } else {
                    let findAccount = _accountsIncludingSub.filter(i => i.id == id);
                    if (findAccount.length) {
                        _TransactionsInterface.ui.accountID = findAccount[0].id;
                        _TransactionsInterface.ui.walletAddress = findAccount[0].address;
                        _TransactionsInterface.ui.accountType = findAccount[0].type;
                    }
                }
            }
        }
            
        updateStore.store = TransactionsInterface;
        updateStore.value = _TransactionsInterface;
        updateStore.update();
    };

    getProfiles = async () => {
        const response = await fetch.POSTJSON('getProfiles', {});
        if (response.ok) {
            const data = await response.json();
    
            updateStore.store = TransactionsInterface;
            updateStore.object = 'data.profiles';
            updateStore.value = data;
            updateStore.update();
        }
    };

    search = async type => {
        const _TransactionsInterface = get(TransactionsInterface);
        const sendObj = {};
        let source = undefined;
        sendObj['qboSyncStatus'] = -1; // always null unless type 3
        if (type === 1) {
            _TransactionsInterface.data.scheduled.searched = false;
            _TransactionsInterface.data.scheduled.transactions = [];
            _TransactionsInterface.data.scheduled.totalTransactions = 0;
            _TransactionsInterface.data.scheduled.totalMoney = 0;
            sendObj['scheduleOnly'] = true;
            sendObj['fromDate'] = _TransactionsInterface.ui.minTxtScheduleDate;
            sendObj['toDate'] = _TransactionsInterface.ui.maxTxtScheduleDate;
            sendObj['profileID'] = _TransactionsInterface.ui.choScheduleProfile;
        } else if (type === 2) { // credits/debits activity
            _TransactionsInterface.data.debit.searched = false;
            _TransactionsInterface.data.debit.transactions = [];
            _TransactionsInterface.data.debit.pendingRefund = 0;
            _TransactionsInterface.data.debit.totalTransactions = 0;
            _TransactionsInterface.data.debit.totalCredits = 0;
            _TransactionsInterface.data.debit.totalDebits = 0;
            sendObj['id'] = _TransactionsInterface.ui.txtID;
            sendObj['fromDate'] = _TransactionsInterface.ui.minTxtDebitDate;
            sendObj['toDate'] = _TransactionsInterface.ui.maxTxtDebitDate;
            if (_TransactionsInterface.ui.txtID) {// search by ID should check all dates
                sendObj['fromDate'] = "1/1/2018";
                sendObj['toDate'] = "";

                multiUpdateStore.store = TransactionsInterface;
                multiUpdateStore.set = [
                    { object: "ui", key: "minTxtDebitDate", value: "01/01/2018" },
                    { object: "ui", key: "maxTxtDebitDate", value: this.toCorrectDateFormat(new Date()) },
                ];
                multiUpdateStore.update();

            }
            sendObj['type'] = _TransactionsInterface.ui.cboType;
            sendObj['profileID'] = _TransactionsInterface.ui.cboProfile;
            // sendObj['status'] = _TransactionsInterface.ui.cboStatus;
            sendObj['invoice'] = _TransactionsInterface.ui.cboInvoice;

            if (_TransactionsInterface.ui.walletAddress && _TransactionsInterface.ui.walletAddress.length > 20) {
                sendObj['walletAddress'] = _TransactionsInterface.ui.walletAddress;
                source = _TransactionsInterface.ui.walletAddress
            } else if (_TransactionsInterface.ui.accountID === "all") {
                // sendObj['recentOnly'] = true;
                sendObj['walletAddress'] = "all";
                source = "all"
            } else {
                sendObj['accountID'] = _TransactionsInterface.ui.accountID;
                source = _TransactionsInterface.ui.accountID
            }
            _TransactionsInterface.data.debit.searchSource = source;

        } else if (type === 3) {
            _TransactionsInterface.data.quickBooks.searched = false;
            _TransactionsInterface.data.quickBooks.transactions = [];
            _TransactionsInterface.data.quickBooks.checkedRows = [];
            _TransactionsInterface.data.quickBooks.requestQboStatus = _TransactionsInterface.ui.cboQBStatus;
            sendObj['qboSyncStatus'] = _TransactionsInterface.ui.cboQBStatus;
        }

        _TransactionsInterface.ui.resultsLoading = true;

        updateStore.store = TransactionsInterface;
        updateStore.value = _TransactionsInterface;
        updateStore.update();

        const response = await fetch.POSTJSONSILENT('GetTransactions', sendObj);
        if (response.ok) {
            const data = await response.json();
            const pendingRefund = data && data.pendingRefund || 0;
            let headerRulesPO = false;
            let headerRulesInvoice = false;
            let headerRulesNote = false;


            let transactions = [];
            if (Array.isArray(data)) {
                transactions = data;
            } else if (data.transactions && data.transactions.length) {
                transactions = data.transactions;
            }

            if (type == 1) {
                let totalTransactions = 0, totalMoney = 0;
                if (transactions && transactions.length > 0) {
                    transactions.forEach(item => {
                        if (item.confirmStatus === 2) {
                            totalTransactions ++;
                            totalMoney += Number(item.amount || 0);
                        }
                        item.profile = _TransactionsInterface.data.profiles.find(profile => profile.id === item.destinationProfileID);
                    });
                }
                _TransactionsInterface.data.scheduled.transactions = transactions;
                _TransactionsInterface.data.scheduled.totalTransactions = totalTransactions;
                _TransactionsInterface.data.scheduled.totalMoney = totalMoney;
            } else if (type == 2) {
                let totalTransactions = 0, totalCredits = 0, totalDebits = 0;
                if (transactions && transactions.length > 0) {
                    transactions = transactions.filter(item => item.type !== 9 || _TransactionsInterface.ui.txtID !== '' || item.fromAmountFiat !== 0);
                    transactions.forEach(item => {
                        if (!headerRulesPO && item.po) {
                            headerRulesPO = true;
                        }
                        if (!headerRulesPO && item.invoice) {
                            headerRulesInvoice = true;
                        }
                        if (!headerRulesPO && item.notes) {
                            headerRulesNote = true;
                        }
                        if (Array.isArray(data)) {
                            totalTransactions++;
                            totalCredits += Number(item.type == "Credit" ? item.amount : 0);
                            totalDebits += Number(item.type == "Debit" ? item.amount : 0);
                        } else {
                            if (item.confirmStatus === 2) {
                                totalTransactions++;
                                if (!item.debit) {
                                    totalCredits += item.toAmountFiat
                                } else {
                                    totalDebits += item.fromAmountFiat
                                }
                            }
                        }
                    });
                }
                _TransactionsInterface.data.debit.transactions = transactions;
                _TransactionsInterface.data.debit.pendingRefund = round(pendingRefund, 2);
                _TransactionsInterface.data.debit.totalTransactions = totalTransactions;
                _TransactionsInterface.data.debit.totalCredits = round(totalCredits, 2);
                _TransactionsInterface.data.debit.totalDebits = round(totalDebits, 2);

                _TransactionsInterface.data.debit.headerRules.showPO = headerRulesPO;
                _TransactionsInterface.data.debit.headerRules.showInvoice = headerRulesInvoice;
                _TransactionsInterface.data.debit.headerRules.showNote = headerRulesNote;

            } else if (type == 3) {
                _TransactionsInterface.data.quickBooks.transactions = transactions;
                _TransactionsInterface.data.quickBooks.checkedRows = transactions.map((item) => Object.assign({ id: item['id'], checked: false, lock: item["lock"] }));
            }
        }

        if (type === 1) {
            _TransactionsInterface.data.scheduled.searched = true;
        } else if (type === 2) {
            _TransactionsInterface.data.debit.searched = true;
        } else if (type === 3) {
            _TransactionsInterface.data.quickBooks.searched = true;
        }
        _TransactionsInterface.ui.resultsLoading = false
        updateStore.store = TransactionsInterface;
        updateStore.value = _TransactionsInterface;
        updateStore.update();
        
        if (type === 2) {
            await this.switchAccount();
        }
    };

    download = type => {
        // const {cboType, minTxtDebitDate, maxTxtDebitDate, txtID, cboProfile, cboStatus, cboInvoice, walletAddress} = get(TransactionsInterface).ui;
        // window.open('/Transactions?action=download&type=' + encodeURI(type)
        //     + '&cboType=' + encodeURI(cboType)
        //     + '&txtFromDate=' + encodeURI(minTxtDebitDate)
        //     + '&txtToDate=' + encodeURI(maxTxtDebitDate)
        //     + '&txtID=' + encodeURI(txtID)
        //     + '&cboProfile=' + encodeURI(cboProfile)
        //     + '&cboStatus=' + encodeURI(cboStatus)
        //     + '&cboInvoice=' + encodeURI(cboInvoice)
        //     + '&w=' + walletAddress
        // );
    };

    dl = async() =>{
        let reports = new Reports();
        await reports.init();
        let _ReportsInterface = get(ReportsInterface);
        let _TransactionsInterface = get(TransactionsInterface);
        let index = _ReportsInterface.reports.types.findIndex((e) => {return (e.name == 'Activity')});
        updateStore.store = ReportsInterface;
        updateStore.object = "reports";
        updateStore.key = "buildType";
        updateStore.value = index;
        updateStore.update();

        
        await reports.buildUI();
     
        let walletIndex = _ReportsInterface.reports.buildUI.creterias.findIndex((e) => {return (e.name == 'Wallet')});
        _ReportsInterface.reports.buildUI.creterias[walletIndex].value = String(_TransactionsInterface.ui.accountID  == "all" ? 0 : _TransactionsInterface.ui.accountID);
        
        let fromIndex = _ReportsInterface.reports.buildUI.creterias.findIndex((e) => {return (e.name == 'From')});
        _ReportsInterface.reports.buildUI.creterias[fromIndex].value = this.toCorrectDateFormat(_TransactionsInterface.ui.minTxtDebitDate);
        
        let toIndex = _ReportsInterface.reports.buildUI.creterias.findIndex((e) => {return (e.name == 'To')});
        _ReportsInterface.reports.buildUI.creterias[toIndex].value = this.toCorrectDateFormat(_TransactionsInterface.ui.maxTxtDebitDate);
        
        let typeIndex = _ReportsInterface.reports.buildUI.creterias.findIndex((e) => {return (e.name == 'Type')});
        _ReportsInterface.reports.buildUI.creterias[typeIndex].value = _TransactionsInterface.ui.cboType == "" ? "0" :  String(_TransactionsInterface.ui.cboType);
        
        let profileIndex = _ReportsInterface.reports.buildUI.creterias.findIndex((e) => {return (e.name == 'Profile')});
        _ReportsInterface.reports.buildUI.creterias[profileIndex].value = _TransactionsInterface.ui.choScheduleProfile == "" ? "0" : String(_TransactionsInterface.ui.choScheduleProfile);
        
        let statusIndex = _ReportsInterface.reports.buildUI.creterias.findIndex((e) => {return (e.name == 'Status')});
        _ReportsInterface.reports.buildUI.creterias[statusIndex].value = _TransactionsInterface.ui.cboStatus == "" ? "0" : String(_TransactionsInterface.ui.cboStatus);
        
        let transactionID = _ReportsInterface.reports.buildUI.creterias.findIndex((e) => {return (e.name == 'Transaction ID')});
        _ReportsInterface.reports.buildUI.creterias[transactionID].value = _TransactionsInterface.ui.txtID == "" ? "0" : String(_TransactionsInterface.ui.txtID.replace(/\D/g,''));
        

        console.log(_ReportsInterface.reports.buildUI);
        // window.open('/reports'); 

        // await reports.generate();
        await reports.download();
    }

    toCorrectDateFormat = (e) => {

        let dt = new Date(e);


        let date = dt.getDate() <= 9 ? '0'+dt.getDate() : dt.getDate();
        let month = dt.getMonth()+1 <= 9 ? '0'+(dt.getMonth()+1) : (dt.getMonth()+1);
        let year = dt.getFullYear();

        return month+'/'+date+'/'+year;

    }
    switchAccount = async() => {
        const _TransactionsInterface = get(TransactionsInterface);
        let id = _TransactionsInterface.ui.accountID;
        let address = _TransactionsInterface.ui.walletAddress;
        let type = _TransactionsInterface.ui.accountType;

        _TransactionsInterface.data.debit.gridByAccountType = type;
        /* primary, wallet or interest wallet */
        if (!_TransactionsInterface.ui.accountType || _TransactionsInterface.ui.accountType == 1 || _TransactionsInterface.ui.accountType == 2 || _TransactionsInterface.ui.accountType == 3) {
            _TransactionsInterface.data.debit.gridHeaders = [
                { text: _.GetLabel('Date') },
                { text: _.GetLabel('Type') },
                _TransactionsInterface.data.debit.headerRules.showInvoice ? { text: _.GetLabel('Invoice') }:null,
                _TransactionsInterface.data.debit.headerRules.showPO ?{ text: _.GetLabel('PO') }:null,
                { text: _.GetLabel('Recipient') },
                { text: _.GetLabel('Status') },
                { text: _.GetLabel('Sent') },
                { text: _.GetLabel('Received') },
                { text: _.GetLabel('Coin') },
                { text: _.GetLabel('Balance') },
                _TransactionsInterface.data.debit.headerRules.showNote ?{ text: _.GetLabel('Note') } : null,
                { text: '', class: 'action' }
            ]
        } else if (_TransactionsInterface.ui.accountType == 4) {
            // bank
             _TransactionsInterface.data.debit.gridHeaders = [
                { text: _.GetLabel('Date') },
                 { text: _.GetLabel('Type') },
                 { text: "Name" },
                { text: "Description" },
            ]
        } else if (_TransactionsInterface.ui.accountType == 6) {
            // DebitCard
             _TransactionsInterface.data.debit.gridHeaders = [
                { text: _.GetLabel('Date') },
                 { text: _.GetLabel('Type') },
                 { text: "Name" },
                { text: "Description" },
                { text: "Amount" },
            ]
        }

        let param = "";
        if (address && address.length > 20) {
            param = address;
        } else {
            param = id;
        }
        _TransactionsInterface.ui.id = param;
        updateStore.store = TransactionsInterface;
        updateStore.object = "ui";
        updateStore.value = _TransactionsInterface.ui;
        updateStore.update();
        // return window.history.pushState(null, null, `${param ? `?id=${param}` : ``}`);
        await this.setURL();
    };

    editNote = async (id, notes) => {
        multiUpdateStore.store = TransactionsInterface;
        multiUpdateStore.set = [
            { object: "modal.transactionID", value: id },
            { object: "modal.notes", value: notes },
            { object: "modal.open", value: true }
        ];
        multiUpdateStore.update();
    };

    saveTransaction = async () => {
        this.closeModal();
        fullPageLoader();
        const _TransactionsInterface = get(TransactionsInterface);
        const {transactionID, notes} = _TransactionsInterface.modal;
        const response = await fetch.POSTJSONSILENT('SaveTransaction', 
            { 
                ID: transactionID, 
                Note: notes, 
                ChangeNote: true 
            }
        );
        if (response.ok) {
            modal.modalType = 'Success';
            modal.modalTitle = 'Successfully saved!';
            _TransactionsInterface.data.debit.transactions.forEach(item => {
                if (item.ID === transactionID) {
                    item.notes = notes;
                }
            });
            updateStore.store = TransactionsInterface;
            updateStore.value = _TransactionsInterface;
            updateStore.update();
        } else {
            modal.modalType = 'Error';
            modal.modalTitle = 'Error occurred';
        }
        modal.modalOpen = true;
        modal.create();
        fullPageLoader(false);
    };

    saveQBOStatus = async (status, id = '') => {
        fullPageLoader();
        const _TransactionsInterface = get(TransactionsInterface);
        let selectedIDs;
        if (id != '') {
            selectedIDs = [id];
        } else {
            selectedIDs = Array.from(_TransactionsInterface.data.quickBooks.checkedRows.filter(item => item.checked == true), i => i.id);
        }
        const response = await fetch.POSTJSONSILENT('SaveQBOStatus', 
            { 
                IDs: selectedIDs.join(","),
                accountingStatus: status
            }
        );
        if (response.ok) {
            selectedIDs.forEach(id => {
                const index = _TransactionsInterface.data.quickBooks.transactions.findIndex(e => e.id == id);
                if (index > -1) {
                    _TransactionsInterface.data.quickBooks.transactions.splice(index, 1);
                    _TransactionsInterface.data.quickBooks.checkedRows.splice(index, 1);
                }
            });
            updateStore.store = TransactionsInterface;
            updateStore.value = _TransactionsInterface;
            updateStore.update();
            modal.modalType = 'Success';
            modal.modalTitle = 'Successfully approved!';
        } else {
            modal.modalType = 'Error';
            modal.modalTitle = 'Error occurred';
        }
        modal.modalOpen = true;
        modal.create();
        fullPageLoader(false);
    };

    closeModal = () => {
        updateStore.store = TransactionsInterface;
        updateStore.object = 'modal.open';
        updateStore.value = false;
        updateStore.update();
    };

    cancelTransaction = async id => {
        fullPageLoader();
        const response = await fetch.POSTJSONSILENT('SaveTransaction', 
            { 
                ID: id, 
                Cancel: true
            }
        );
        if (response.ok) {
            modal.modalType = 'Success';
            modal.modalTitle = 'Successfully cancelled!';
            const _TransactionsInterface = get(TransactionsInterface);
            _TransactionsInterface.data.scheduled.transactions.forEach(item => {
                if (item.ID === id) {
                    item.allowCancel = false;
                    item.processState = 100;
                    item.processStateText = "Cancelled";
                }
            });
            updateStore.store = TransactionsInterface;
            updateStore.value = _TransactionsInterface;
            updateStore.update();

            this.search(2)
        } else {
            modal.modalType = 'Error';
            modal.modalTitle = 'Error occurred';
        }
        modal.modalOpen = true;
        modal.create();
        fullPageLoader(false);
    };

    checkAllRows = (checked) => {
		const _TransactionsInterface = get(TransactionsInterface);
        _TransactionsInterface.data.quickBooks.checkedRows.forEach(item => {
            item.checked = checked;
        })
        updateStore.store = TransactionsInterface;
        updateStore.value = _TransactionsInterface;
        updateStore.update();
	};

    getReceipt = async (id, groupItems = true) => {
        let dashboardTransactions = new DashboardTransactions;
        await dashboardTransactions.getReceipt(id, groupItems);
    }
}