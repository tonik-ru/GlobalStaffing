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
        activeComponent: 'Debit',
        availableFunds: 0,
        walletFunds: 0,
        targetWalletAddress: null,
        targetDisplayName: '',
        targetWallet: null,
        entryWallet: null,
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

const serializeFormJSON = form => {
    const formData = new FormData(form);
    const pairs = {};
  
    for (const [name, value] of formData) {
      pairs[name] = value;
    }
  
    return JSON.stringify(pairs, null, 2);
}

const padTo2Digits = num => {
    return num.toString().padStart(2, '0');
}

const formatDate = date => {
    return [
      padTo2Digits(date.getMonth() + 1),
      padTo2Digits(date.getDate()),
      date.getFullYear(),
    ].join('/');
}

const getElementOffset = el => {
    const geoffsetElement = el.getBoundingClientRect();

    return {
        top: geoffsetElement.top + window.pageYOffset,
        left: geoffsetElement.left + window.pageXOffset,
    };
}

const flashRow = x => {
    x.classList.add('flash');
    setTimeout(function () {
        x.classList.remove('flash');
    }, 2000);
}

const hClean = h => {
    if (h && h.startsWith('<tr')) return h;
    if (h && h.startsWith('< NEW')) return h;
    // TODO
    // return DOMPurify.sanitize(h, { ADD_ATTR: ['onClick', 'target', 'onkeyup', 'onchange', 'onkeypress'] }, { ALLOW_DATA_ATTR: true });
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

        // txtFromDate, txtFfromDate, txtFtoDate init
        const today = new Date();
        const date = new Date();
        date.setDate(date.getDate() - 3);
        _TransactionsInterface.ui.txtFromDate = formatDate(date);
        _TransactionsInterface.ui.txtFfromDate = `1/1/${today.getFullYear()}`;
        _TransactionsInterface.ui.txtFtoDate = formatDate(today);
    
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
            const _TransactionsInterface = get(TransactionsInterface);
            if (type == 1) {
                _TransactionsInterface.response.divResultScheduled = data;
                document.getElementById("divResultScheduled").scrollIntoView({ behavior: 'smooth' });
            } else if (type == 2) {
                _TransactionsInterface.response.divResultDebit = data;
                document.getElementById("divResultDebit").scrollIntoView({ behavior: 'smooth' });
            } else if (type == 3) {
                _TransactionsInterface.response.divResultQB = data;
                document.getElementById("divResultQB").scrollIntoView({ behavior: 'smooth' });
            } else if (type == 4) {
                _TransactionsInterface.response.divResultFinancial = data;
                document.getElementById("divResultFinancial").scrollIntoView({ behavior: 'smooth' });
            }
            updateStore.store = TransactionsInterface;
            updateStore.value = _TransactionsInterface;
            updateStore.update();
        }

        // TODO - webapp.js
        // qTipLoad();

        if (process.env.DEVICE === 'mobile') {
            const gridRows = document.querySelectorAll('#transactionsView .gridRow');
            gridRows.forEach(row => {
                const tStatus = row.querySelector('.tStatus[data-pending-status]');
                if (tStatus) {
                    const dataPendingStatus = tStatus.getAttribute('data-pending-status');
                    row.classList.add('pending');
                    row.insertAdjacentHTML('beforeend', `<span class="pending-status"><span class="inlineLoader-small"></span>${dataPendingStatus}</span>`);
                }
            });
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
    
    transStatusReset = async id => {
        fullPageLoader();
        const response = await fetch.POSTJSON(`transactionsResetInvoiceID?tID=${id}`);
        if (response.ok) {
            const res = await response.text();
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
            modal.modalTitle = 'Transaction Cancelled';
			modal.modalText = '<span class="h6 mt-3 db">Allow minutes to process</span>';
        } else {
            modal.modalType = 'Error';
            modal.modalTitle = 'Error occurred';
        }
        fullPageLoader(false);
        modal.modalOpen = true;
        modal.create();
    };

    transFinOpenDet = async element => {
        const pID = element.getAttribute('data-pid') || '';
        const aID = element.getAttribute('data-aid') || '';

        if (aID !== '') {
            fullPageLoader();
            const response = await fetch.POSTJSON(`recipientsEdit?id=${aID}`);
            if (response.ok) {
                const data = await response.text();
                modal.modalType = 'Success';
                modal.modalTitle = 'Edit';
			    modal.modalText = data;
                modal.modalOnSubmit = () => this.transFinRecSave(aID);
            } else {
                modal.modalType = 'Error';
                modal.modalTitle = 'Error occurred';
            }
            fullPageLoader(false);
            modal.modalOpen = true;
            modal.create();
            return;
        }

        const _TransactionsInterface = get(TransactionsInterface);
        _TransactionsInterface.data.activeComponent = 'Debit';
        _TransactionsInterface.ui.txtFromDate = _TransactionsInterface.ui.txtFfromDate;
        _TransactionsInterface.ui.txtToDate = _TransactionsInterface.ui.txtFtoDate;
        _TransactionsInterface.ui.cboProfile = pID;
        updateStore.store = TransactionsInterface;
        updateStore.value = _TransactionsInterface;
        updateStore.update();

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
            fullPageLoader(false);
            modal.modalOpen = true;
            modal.create();
        }
    };

    missingTransactions = async () => {
        fullPageLoader();
        const response = await fetch.POSTJSON(`transactionsMissingTransactions`);
        if (response.ok) {
            const data = await response.text();
            const content = "<form id='frmEdit' name='frmEdit' autocomplete='off'>" + data + "</form>"; 

            modal.modalType = 'Success';
			modal.modalTitle = 'Missing Transactions';
            modal.modalText = content;
			modal.modalOnSubmit = () => {
                // TODO
                // qTipLoad();
                // TODO
                // this.gridEditSave(this, 0, null, \"transactionsMapMissingTransactions\")
            }
        } else {
            modal.modalType = 'Error';
            modal.modalText = "Error occurred";
        }
        fullPageLoader(false);
        modal.modalOpen = true;
        modal.create();
        return false;
    };

    showInvoice = async (type, id, amount, transactionID, x) => {
        fullPageLoader();
        const response = await fetch.POSTJSON(`transactionsRenderInvoice?type=${type}&id=${id}`);
        if (response.ok) {
            const data = await response.text();
            const cEl = x;
            if (cEl !== null) {
                cEl.closest(".gridRow").classList.add("editing");
            }
            const content = "<form id='frmEdit' name='frmEdit' autocomplete='off'><input type='hidden' id='hTransaction' name='hTransaction' value='" + transactionID + "'/><input type='hidden' id='hamount' name='hamount' value='" + amount + "'/><input type='hidden' id='htype' name='htype' value='" + type + "'/>" + data + "</form>";
            modal.modalType = 'Success';
            modal.modalText = content;
			modal.modalOnSubmit = () => {
                if (cEl !== null) {
                    cEl.closest(".gridRow").classList.remove("editing");
                }
            }
            modal.modalOnClose = () => {
                if (cEl !== null) {
                    cEl.closest(".gridRow").classList.remove("editing");
                }
            }
        } else {
            modal.modalType = 'Error';
            modal.modalText = 'Error occurred';
        }
        fullPageLoader(false);
        modal.modalOpen = true;
        modal.create();
        return false;
    };
    
    trackDBCheckbox = checkbox => {
        const dbFloatHdr = document.querySelector(".trans_db_floatHdr");
        const dbCkhCntr = document.querySelector("#dbCkhCntr");
        const dbChecked = document.querySelectorAll(".trans_db_check:checked").length;

        if (dbChecked > 0) {
            dbFloatHdr.classList.remove("d-none");
            if (dbCkhCntr) {
                const s = dbChecked > 1 ? 's' : '';
                dbCkhCntr.innerHTML = `${dbChecked} item${s} selected`;
            }
            window.addEventListener('scroll', this.dbBoxScrolling, false);
        } else {
            dbFloatHdr.classList.add("d-none");
            window.removeEventListener('scroll', this.dbBoxScrolling, false);
        }
    };

    dbBoxScrolling = () => {
        const dbTblHdr = document.querySelector<HTMLElement>('.trans_resultsHead');
        const dbFloatHdr = document.querySelector<HTMLElement>('.trans_db_floatHdr');
        if (dbFloatHdr) {
            const ebTopN = getElementOffset(dbTblHdr).top;
            if (window.pageYOffset < ebTopN) {
                dbFloatHdr.classList.remove('floating');
                dbFloatHdr.style.width = '';
            } else {
                dbFloatHdr.classList.add('floating');
                dbFloatHdr.style.width = dbTblHdr.clientWidth + 'px';
            }
        }
    };

    approveSync = async ids => {
        fullPageLoader();
        const response = await fetch.POSTJSON(`transactionsSaveQBStatus?status=1&ids=${ids}`);
        if (response.ok) {
            this.search(3);
        }
        fullPageLoader(false);
    };

    dbListApprove = async (type, status) => {
        if (type === 'list') {
            const rowIDs = [];
            document.querySelectorAll(".trans_db_check:checked").forEach(function (tr) {
                rowIDs.push(tr.getAttribute("value"));
            });

            fullPageLoader();
            const response = await fetch.POSTJSON(`transactionsSaveQBStatus?status=${status}&ids=${rowIDs.join(",")}`);
            if (response.ok) {
                this.search(3);
            }
            fullPageLoader(false);
        }
    };

    refreshTransactions = async () => {
        const table = document.querySelector('#transactionsView');
        if (table) {
            const rowIDs = [];
            table.querySelectorAll('tr[data-id]').forEach(function (tr) {
                rowIDs.push(tr.getAttribute('data-id'));
            });
            if (rowIDs.length > 0) {
                fullPageLoader();
                const response = await fetch.POSTJSON(`transactionsTransactionState?ids=${rowIDs.join(",")}`);
                if (response.ok) {
                    const data = await response.json();
                    const array = [];
                    for (const [key, value] of Object.entries(data)) {
                        array.push([`${key}`, `${value}`]);
                    }
                    if (array.length > 0) {
                        // TODO
                        const loadLine = document.querySelector<HTMLElement>('.progress-line');
                        loadLine.style.display = 'flex';
                        for (let i = 0; i < array.length; i++) {
                            const tid = array[i].ID || '';
                            const tv1 = array[i].Value || '';
                            const tv2 = array[i].Value2 || '';
                            if (tid !== '') {
                                const trow = table.querySelector(`tr[data-id="${tid}"]`);
                                if (trow) {
                                    let tstat = trow.querySelector('.tStatus');
                                    if (tstat) {
                                        // TODO - webapp.js
                                        // tstat.innerHTML = hClean(tv2);
                                    }
                                }
                            }
                        }
                        setTimeout(function () {
                            loadLine.style.display = "none";
                        }, 2000);
                    }
                    setTimeout(function () {
                        this.refreshTransactions();
                    }, 30000);
                }
                fullPageLoader(false);
            }
        }
    };

    popupSaveInvoice = async () => {
        const form = document.forms['frmEdit'];

        if (form) {
            fullPageLoader();
            const params = serializeFormJSON(form);
            const query = Object.keys(params)
                .map(key => `${key}=${params[key]}`)
                .join('&');
            const response = await fetch.POSTJSON(`transactionsSaveInvoice?${query}`);
            if (response.ok) {
                const cRow = document.querySelector(".gridRow.editing");
                if (cRow) {
                    cRow.scrollIntoView({ behavior: 'smooth' });
                    cRow.classList.add('invoiceEditing');
                }
                setTimeout(function () {
                    flashRow(cRow);
                }, 500);
                setTimeout(function () {
                    cRow.classList.remove('invoiceEditing');
                }, 2500);
            }
            fullPageLoader(false);
        }
        return false;
    };

    editNote = (note, id, x) => {
        const prevNote = x.closest('tr').querySelector('.tdTransNote').innerHTML;
        (document.getElementById('hTransactionID') as HTMLInputElement).value = id;
        //document.getElementById("txtNote").value = prevNote;

        if (x !== null && x) {
            x.closest('.gridRow').classList.add('editing');
        }

        modal.modalType = 'Success';
        modal.modalText = `<input id='txtNote' class='AlignCenter w100 required' placeholder='Note' value='${prevNote}' />`;
        modal.modalOnSubmit = () => this.saveNote();
        modal.modalOpen = true;
        modal.create();

        // TODO - modal is in commented status
        // $('#divNote').on('hidden.bs.modal', function () {
        //     if (x != null && x) {
        //         x.closest(".gridRow").classList.remove("editing");
        //     }
        // });
    };

    saveNote = async () => {
        const newNote = (document.getElementById('txtNote') as HTMLInputElement).value;
        (document.getElementById('hActionValue') as HTMLInputElement).value = newNote;

        const cEl = document.querySelector('.gridRow.editing');
        if (cEl) {
            cEl.classList.add('noteEditing');
            // TODO - webapp.js
            // cEl.querySelector(".tdTransNote").innerHTML = hClean(newNote);
        }
        const form = document.forms[0];
        if (form) {
            fullPageLoader();
            const params = serializeFormJSON(form);
            const query = Object.keys(params)
                .map(key => `${key}=${params[key]}`)
                .join('&');
            const response = await fetch.POSTJSON(`transactionsSavenote?${query}`);
            if (response.ok) {
                if (cEl) {
                    cEl.scrollIntoView({ behavior: 'smooth' });
                    setTimeout(function () {
                        flashRow(cEl);
                    }, 500);
                    setTimeout(function () {
                        cEl.classList.remove('noteEditing');
                    }, 2500);
                }
            }
            fullPageLoader(false);
        }
    };

    transferStatus = async (transferID, id, el) => {
        fullPageLoader();
        const response = await fetch.POSTJSON(`transactionsTransferStatus?transferID=${transferID}&id=${id}`);
        if (response.ok) {
            const data = await response.text();
            window.open(data);
        }
        fullPageLoader(false);
    };
}