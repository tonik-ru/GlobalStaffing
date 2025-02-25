import { eApprovalType } from "$services/misc/types";
import { writable } from "svelte/store";
import { Approvals } from "$components/Header/services";
import { storeUpdate } from "$services/utilities/stores";
import { getAccounts } from "$components/Dashboard/services";


export class PendingApprovals {

    pendingApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[];

    pendingTransactionApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[];
    checked_pendingTransactionApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[];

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

    prepareApprovalItems = async (pendingApprovals: (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[]) => {
        // const accounts = await getAccounts();
        const transactionApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & {_checked?: boolean})[];
        for (const approval of pendingApprovals) {
            if (approval.action === eApprovalType.Admin || approval.action === eApprovalType.MPCSign) {
                approval._checked = false;
                transactionApprovals.push(approval);
            }
        }
        return transactionApprovals;
    }

    constructHeaders = () => {
        this.headers.transactions = [
            {
                text: "",
                id: "",
                visible: true,
                width: 30
            },
            {
                text: "Date",
                id: "createDate",
                visible: true,
                width:135
            },
            {
                text: "Transaction",
                id: "transactionID",
                visible: true,
                width:100
            },
            {
                text: "Source Wallet",
                id: "id",
                visible: true,
                width:150
            },
            {
                text: "Customer",
                id: "customer",
                visible: true,
                width:120
            },
            {
                text: "Trigger By",
                id: "triggerBy",
                visible: true,
                width:140
            },
            {
                text: "Note",
                id: "type",
                visible: true,
                
            },
            {
                text: "Amount",
                id: "amount",
                visible: true,
                
            },
            {
                text: "",
                id: "",
                visible: true,
                width: 60
                
            }
        ];  
        return this.headers;
    }
    

}

export const pendingApprovalsInterface = writable(new PendingApprovals());
