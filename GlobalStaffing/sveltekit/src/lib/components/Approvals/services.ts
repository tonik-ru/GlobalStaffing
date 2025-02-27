import { eApprovalType } from "$services/misc/types";
import { get, writable } from "svelte/store";
import { Approvals } from "$components/Header/services";
import { storeUpdate } from "$services/utilities/stores";
import { getAccounts } from "$components/Dashboard/services";
import { page } from "$app/stores";
import { RecurringModals } from "$components/modals/recurringModals";
import { MPCBulkInterface, MPCOperationalStepsInterface, MPCSystemInterfaceReset } from "$components/MPC/services";



const _RecurringModals = new RecurringModals();

export class PendingApprovals {

    pendingApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[];
    pendingTransactionApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[];
    checked_pendingTransactionApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[];

    bulkSigningInProgress = false;

    headers = {
        transactions: [] as iDataGridDynamicHeader[],
        recovery: [] as iDataGridDynamicHeader[],
        others: [] as iDataGridDynamicHeader[],
    };

    init = async () => {
        const _approvals = new Approvals();
        const pendingApprovals = await _approvals.getApprovals(true);
        this.pendingApprovals = pendingApprovals;
        this.pendingTransactionApprovals = await this.prepareApprovalItems(pendingApprovals);
        this.headers = this.constructHeaders();
        await storeUpdate(pendingApprovalsInterface, this);
    }

    reinit = async () => {
        const _pendingApprovalsInterface = get(pendingApprovalsInterface);
        const _itemsOrder = get(itemsOrder);
        const currentState = structuredClone({
            headers: JSON.parse(JSON.stringify(_pendingApprovalsInterface.headers)),
            pendingItems: [..._pendingApprovalsInterface.pendingTransactionApprovals],
            checkedItems: [..._pendingApprovalsInterface.checked_pendingTransactionApprovals],
            pendingItemsOrder: [..._itemsOrder]
        });

        await this.init();

        this.headers = currentState.headers;
        if (currentState.pendingItemsOrder.length > 0) {
            const idOrderMap = new Map();
            currentState.pendingItemsOrder.forEach((item, index) => {
                idOrderMap.set(item, index);
            });
            
            this.pendingTransactionApprovals.sort((a, b) => {
                const aPos = idOrderMap.has(a.id) ? idOrderMap.get(a.id) : 999999;
                const bPos = idOrderMap.has(b.id) ? idOrderMap.get(b.id) : 999999;
                return aPos - bPos;
            });
        }

        if (currentState.checkedItems.length > 0) {
            const checkedIds = currentState.checkedItems.map(item => item.id);
            
            this.checked_pendingTransactionApprovals = this.pendingTransactionApprovals
                .filter(item => checkedIds.includes(item.id));
                
            const checkedOrderMap = new Map();
            currentState.checkedItems.forEach((item, index) => {
                checkedOrderMap.set(item.id, index);
            });
            
            this.checked_pendingTransactionApprovals.sort((a, b) => {
                const aPos = checkedOrderMap.has(a.id) ? checkedOrderMap.get(a.id) : 999999;
                const bPos = checkedOrderMap.has(b.id) ? checkedOrderMap.get(b.id) : 999999;
                return aPos - bPos;
            });
        }
        
        await storeUpdate(pendingApprovalsInterface, this);
    }

    approve = async (e: boolean, item: ServerAPI.Transactions.processTransactionSignatureResponse) => {
        const _approvals = new Approvals();
        await _approvals.approve(e, item.transactionID, item.id, item.action);
        await this.reinit();
    }

    approveBulkInit = async () => {
        const _approvals = new Approvals();
        const _pendingApprovalsInterface = get(pendingApprovalsInterface);
        const checkedItems = _pendingApprovalsInterface.checked_pendingTransactionApprovals;
        const itemsRequiringMPC = checkedItems.filter(item => item.coldWallet);
        const requiresDifferentMPCKeys = new Set(itemsRequiringMPC.map(i => i.id)).size > 1;
        if (requiresDifferentMPCKeys) {
            await _RecurringModals.hellobar_error({open:true, type: 'error', title: 'Not Allowed', message: 'Bulk signature of multiple MPC wallets is not allowed.'});
            return;
        }
        if (itemsRequiringMPC.length > 0) {
            const _MPCBulkInterface = get(MPCBulkInterface);
            _MPCBulkInterface.signature.transactionID = itemsRequiringMPC[0].transactionID;
            _MPCBulkInterface.signature.signingItem = itemsRequiringMPC[0];
            _MPCBulkInterface.signature.signingItems = itemsRequiringMPC;
            _MPCBulkInterface.signature.importSeekKey = itemsRequiringMPC[0]._coldStorage;
            _MPCBulkInterface.signature.open = true;
            await storeUpdate(MPCBulkInterface, _MPCBulkInterface, { replace: true });
        } else {
            await this.approveBulk(true);
        }
    }

    approveBulk = async (e: boolean, imported?:{ imported: boolean, keyPair: { name: string, key: string, cid?: string } }) => {
        const _approvals = new Approvals();
        const _MPCOperationalStepsInterface = get(MPCOperationalStepsInterface);
        const _pendingApprovalsInterface = get(pendingApprovalsInterface);
        const checkedItems = _pendingApprovalsInterface.checked_pendingTransactionApprovals;
        if (e) {
            _pendingApprovalsInterface.bulkSigningInProgress = true;
            await storeUpdate(pendingApprovalsInterface, _pendingApprovalsInterface, { replace: true });
            for (const [index, item] of checkedItems.entries()) {
                _MPCOperationalStepsInterface.mpcBulkSigningSteps = checkedItems.length;
                _MPCOperationalStepsInterface.mpcBulkSigningActiveStepText = `Signing Transaction ${index + 1} of ${checkedItems.length}`;
                _MPCOperationalStepsInterface.mpcBulkSigningActiveStep++;
                await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
                let r = await _approvals.approve(e, item.transactionID, item.id, item.action, false, imported?.keyPair ?? undefined);
            }
            await this.reinit();
            _pendingApprovalsInterface.bulkSigningInProgress = false;
            await storeUpdate(pendingApprovalsInterface, _pendingApprovalsInterface, { replace: true });
            await MPCSystemInterfaceReset();
        } else {
            for (const [index, item] of checkedItems.entries()) {
                await _approvals.approve(e, item.transactionID, item.id, item.action);
            }
        }
    }

    appendFreshApprovals = async (res: ServerAPI.Transactions.processTransactionSignatureResponse[]) => {
        const _pendingApprovalsInterface = get(pendingApprovalsInterface);
        const resIds = res.map(r => r.transactionID);
        _pendingApprovalsInterface.pendingApprovals = res;
        _pendingApprovalsInterface.pendingTransactionApprovals = _pendingApprovalsInterface.pendingTransactionApprovals.filter(item => resIds.includes(item.transactionID));
        // also replace pendingtransactionapproval item if id is found but the action key is different
        _pendingApprovalsInterface.pendingTransactionApprovals.forEach(item => {
            const resItem = res.find(r => r.transactionID === item.transactionID);
            if (resItem && resItem.action !== item.action) {
                item.action = resItem.action;
            }
        });
        await storeUpdate(pendingApprovalsInterface, {pendingApprovals: _pendingApprovalsInterface.pendingApprovals, pendingTransactionApprovals: _pendingApprovalsInterface.pendingTransactionApprovals}, { replace: false });
    }

    prepareApprovalItems = async (pendingApprovals: (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[]) => {
        // const accounts = await getAccounts();
        const transactionApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[];
        for (const approval of pendingApprovals) {
            if (approval.action === eApprovalType.Admin || approval.action === eApprovalType.MPCSign) {
                approval._checked = approval._checked ?? false;
                transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
                // transactionApprovals.push(approval);
            }
        }
        return transactionApprovals;
    }

    constructHeaders = () => {
        this.headers.transactions = [
            // {
            //     text: "",
            //     id: "",
            //     visible: true,
            //     width: 30,
            //     minWidth:30, 
            //     maxWidth:30,
            //     pin:true,
            // },
            {
                text: "Date",
                id: "createDate",
                visible: true,
                _format:"date",
                dataType:"datetime",
                pin:false,
                width:140
            },
            {
                text: "Transaction",
                id: "transactionID",
                visible: true,
                width:110,
                pin:false
            },
            {
                text: "Paying Wallet",
                id: "id",
                visible: true,
            },
            {
                text: "Customer",
                id: "customer",
                visible: true,
            },
            {
                text: "Trigger By",
                id: "triggerBy",
                visible: true,
            
            },
            {
                text: "Details",
                id: "detail",
                visible: true
                
            },
            {
                text: "Note",
                id: "type",
                visible: true,
            },
            {
                text: "Amount",
                id: "amountFiat",
                visible: true,
                _format:"currency",
             
            },
            // {
            //     text: "",
            //     id: "",
            //     visible: true,
              
            //     pin:true,
                
            // }
        ];  
        return this.headers;
    }
    

}

export const pendingApprovalsInterface = writable(new PendingApprovals());

export const itemsOrder = writable([]); // should be kept separate to avoid re-rendering the component when the order changes
