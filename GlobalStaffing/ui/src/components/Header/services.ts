import Storage from '../../services/utilities/storage';
import { clearSession } from '../Login/services';
import { UpdateStore, accountInformation, approvals, sessionSettings } from '../../services/utilities/stores';
import fetch from '../../services/utilities/fetch';
import { ModalCreate } from '../modals/modalHandler';							 
import { writable, get } from 'svelte/store';
import clone from 'just-clone';
import {Transactions} from '../Dashboard/services'
import { getSessionSettings } from '../../main-shared';

const updateStore = new UpdateStore();
const storage = new Storage();
const modal = new ModalCreate();
const tx = new Transactions();
let storedRecents = storage.get('switchCRecent');

const ApprovalMethods = {
    data: [],
    states:{
        modalOpen: false,
        modalSuccessOpen: false,
    }
}

export const ApprovalsInterface = writable(clone(ApprovalMethods));		 

export const switchCustomer = async (id) => {
	let obj = [];
	if (storedRecents) {
		obj = JSON.parse(storedRecents);
	}
	obj.push(id);
	clearSession();
	storage.set('switchCRecent', JSON.stringify(obj));
	location.replace('/');
};

export const userInformation = async () => {
	let userInfo = get(accountInformation);
	return userInfo.firstName + ' ' + userInfo.customerName + ' KYCLevel: ' + userInfo.kycLevel;
};

export class Notifications {
	getNotifications = async () => {
		let userInfo = get(accountInformation);
		let getApprovals = get(approvals);
		if (location.pathname.toLowerCase().startsWith('/login')) {
			return undefined;
		}

		let nObj = {};
		nObj['showNotifications'] = false; // default turn off notifications // added below

		if (userInfo.kycApproved || (userInfo.kycSubmitted && !userInfo.kycRejectReasons) || (storage.getCookie('kycSubmitted') && !userInfo.kycRejectReasons)) {
			nObj['kycNeeded'] = false;
		} else {
			nObj['kycNeeded'] = true;
			nObj['kycRejectReasons'] = userInfo.kycRejectReasons;
			nObj['showNotifications'] = true;
		}

		if (getApprovals && getApprovals.length > 0) {
			nObj['approvals'] = getApprovals;
			nObj['showNotifications'] = true;
		}

		return nObj;
		// updateStore.store = notifications;
		// updateStore.value = nObj;
		// updateStore.update();
	};


    setNotification = async() => {

        // $sessionSettings.notifications

        let test = 'Helo';
        sessionSettings.update((notifications) => { return notifications = test });
    
    }
}

export class Approvals {
    getApprovals = async ()=>{
        const response = await fetch.POSTJSON('usersTransactionApproval', {  });
        if (response.ok) {
            let aprovals = await response.json();

            updateStore.store = ApprovalsInterface;
            updateStore.object = 'data';
            updateStore.value = aprovals;
            updateStore.update();

            updateStore.store = ApprovalsInterface;
            updateStore.object = 'states';
            updateStore.key = 'modalOpen';
            updateStore.value = true;
            updateStore.update();

            return aprovals;
        }
        return undefined;

    }

   
    handleCloseModal = async () => {

        updateStore.store = ApprovalsInterface;
        updateStore.object = 'data';
        updateStore.value = [];
        updateStore.update();
 
        updateStore.store = ApprovalsInterface;
        updateStore.object = 'states';
        updateStore.key = 'modalOpen';
        updateStore.value = false;
        await updateStore.update();

        
    }
    approve = async (e, id, batch = false) => {
        let postData = {transactionID: id, confirmed: e};
        const response = await fetch.POST('usersSaveTransactionApproval',  postData);
        if (response.ok) {
            if (batch){
                const _HelpdeskInterface = get(ApprovalsInterface);
            
                let data = await this.getApprovals();
                if (_HelpdeskInterface.data.length == 0){
                    await getSessionSettings({notifications:true });
                    await tx.dashboardRecentTransactions();
                    modal.modalType = 'success';
                    modal.modalOpen = true;
                    modal.modalTitle = `Transactions Approved Successfully.`;
                    modal.modalOnClose = async () => {
                        updateStore.store = ApprovalsInterface;
                        updateStore.object = 'data';
                        updateStore.value = [];
                        updateStore.update();

                        updateStore.store = ApprovalsInterface;
                        updateStore.object = 'states';
                        updateStore.key = 'modalOpen';
                        updateStore.value = false;
                        updateStore.update();
                    };
                    modal.create();
                }
            }else{
                const _HelpdeskInterface = get(ApprovalsInterface);
            
                let data = await this.getApprovals();
                if (_HelpdeskInterface.data.length > 0){
                    // success modal with on cancel modal
                    await getSessionSettings({notifications:true });
                    modal.modalType = 'success';
                    modal.modalOpen = true;
                    modal.modalTitle = `Transaction ID: ${id} ${e == 0 ? 'Rejected' : 'Approved'} Successfully.`;
                    modal.create();

                }else{
                    // success modal with on cancel -> cancel all modals
                    modal.modalType = 'success';
                    modal.modalOpen = true;
                    modal.modalTitle = `Transaction ID: ${id} ${e == 0 ? 'Rejected' : 'Approved'} Successfully.`;
                    modal.modalOnClose = async () => {
                        await getSessionSettings({notifications:true });
                        await tx.dashboardRecentTransactions();
                        updateStore.store = ApprovalsInterface;
                        updateStore.object = 'data';
                        updateStore.value = [];
                        updateStore.update();

                        updateStore.store = ApprovalsInterface;
                        updateStore.object = 'states';
                        updateStore.key = 'modalOpen';
                        updateStore.value = false;
                        updateStore.update();
                    };
                    modal.create();
                }
            }
            

        }
    }
}
