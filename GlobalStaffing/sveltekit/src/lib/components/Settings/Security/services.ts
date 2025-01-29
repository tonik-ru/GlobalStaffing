import fetch from "$lib/services/utilities/fetch"
import { storeUpdate } from "$lib/services/utilities/stores";
import { get, writable } from "svelte/store";
import { RecurringModals } from "$lib/components/modals/recurringModals";

const recurringModals = new RecurringModals();

type SaveTransactionApprovalInput = {
    id: number;
    userNote: string;
}

export class ApprovalRequestNote {
    open = false;
    userNote = ''
    requestID = 0;

    initRequest = async (requestID: number) => {
        this.requestID = requestID;
        this.open = true;
        this.userNote = '';
        await storeUpdate(ApprovalRequestInterface, this);
    }

    saveTransactionApproval = async () => {
        const _ApprovalRequestInterface = get(ApprovalRequestInterface);
        if (_ApprovalRequestInterface.userNote) {
            const response = await fetch.POSTJSONSILENT('SaveTransactionApproval', { id: _ApprovalRequestInterface.requestID, userNote: _ApprovalRequestInterface.userNote } as SaveTransactionApprovalInput);
            if (response.ok) {
                await recurringModals.hellobar_success({open:true, type:'success', message:'Your request has been submitted successfully.'});
                this.clear();
            }
        } else {
            return true;
        }
    }

    clear = async () => {
        Object.assign(this, new ApprovalRequestNote());
        await storeUpdate(ApprovalRequestInterface, this);
    }
}

export const ApprovalRequestInterface = writable(new ApprovalRequestNote());