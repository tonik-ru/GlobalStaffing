import { eApprovalType } from "$services/misc/types";
import { get, writable } from "svelte/store";
import { Approvals } from "$components/Header/services";
import { storeUpdate } from "$services/utilities/stores";
import { getAccounts } from "$components/Dashboard/services";


export class PendingApprovals {

    pendingApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[];

    pendingTransactionApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[];
    checked_pendingTransactionApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[];
    pendingTransactionApprovals_order = [] as string[];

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

    prepareApprovalItems = async (pendingApprovals: (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[]) => {
        // const accounts = await getAccounts();
        const transactionApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[];
        for (const approval of pendingApprovals) {
            if (approval.action === eApprovalType.Admin || approval.action === eApprovalType.MPCSign) {
                approval._checked = false;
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
                text: "Source Wallet",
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
