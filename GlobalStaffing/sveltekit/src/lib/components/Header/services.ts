import Storage from '$lib/services/utilities/storage';
import { clearSession } from '../Login/services';
import { UpdateStore, accountInformation, approvals, storeUpdate } from '$lib/services/utilities/stores';
import fetch from '$lib/services/utilities/fetch';
import { ModalCreate } from '../modals/modalHandler';
import { writable, get } from 'svelte/store';
import clone from 'just-clone';
import { Transactions } from '../Dashboard/services';
import { getSessionSettings } from '$lib/main-shared';
import { HelloBar } from '$lib/components/elements/services';

const updateStore = new UpdateStore();
const storage = new Storage();
const modal = new ModalCreate();
const tx = new Transactions();
const storedRecents: string | null = storage.get('switchCRecent');
const _HelloBar = new HelloBar();

const ApprovalMethods: any = {
	data: [],
	states: {
		modalOpen: false,
		modalSuccessOpen: false,
		key: new Date().getTime()
	}
};
export const ApprovalsInterface = writable(clone(ApprovalMethods));

export const switchCustomer = async (id: string) => {
	let obj: string[] = [];
	if (storedRecents) {
		obj = JSON.parse(storedRecents);
	}
	obj.push(id);
	clearSession();
	storage.set('switchCRecent', JSON.stringify(obj));
	location.replace('/');
};

export const userInformation = async () => {
	const userInfo: any = get(accountInformation);
	return userInfo.firstName + ' ' + userInfo.customerName + ' KYCLevel: ' + userInfo.kycLevel;
};

export class Notifications {
	getNotifications = async () => {
		const userInfo: any = get(accountInformation);
		const getApprovals = get(approvals);

		if (location.pathname.toLowerCase().startsWith('/login')) {
			return undefined;
		}

		const nObj: any = {};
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

	setNotification = async () => {
		// $sessionSettings.notifications
		// const test = 'Helo';
		// sessionSettings.update((notifications: any) => {
		// 	return (notifications = test);
		// }); // yangqs
	};
}

export class Approvals {
	getApprovals = async (purgeCache=false) => {
		let res = [];
		const response = await fetch.POSTJSON('usersTransactionApproval', {}, {cache:true, cacheMaxAgeSeconds:5, forceNewCache:purgeCache});
		if (response.ok) {
			const a = await response.json();

			updateStore.store = ApprovalsInterface;
			updateStore.object = 'data';
			updateStore.value = a;
			await updateStore.update();

			updateStore.store = ApprovalsInterface;
			updateStore.object = 'states';
			updateStore.key = 'modalOpen';
			updateStore.value = true;
			await updateStore.update();
			res = a;
		}

		return res;
	};

	handleCloseModal = async () => {
		updateStore.store = ApprovalsInterface;
		updateStore.object = 'data';
		updateStore.value = [];
		await updateStore.update();

		updateStore.store = ApprovalsInterface;
		updateStore.object = 'states';
		updateStore.key = 'modalOpen';
		updateStore.value = false;
		await updateStore.update();

		// await tx.dashboardRecentTransactions();
	};
	approveTmr: NodeJS.Timeout | undefined = undefined;
	approve = async (e: any, id: string, batch = false) => {
		const postData = { transactionID: id, confirmed: e };
		
		const response = await fetch.POST('usersSaveTransactionApproval', postData, false);
		if (response.ok) {

			let checkApprovals = await this.getApprovals(true);

			if (batch) {
				await _HelloBar.open({ open: true, title: 'Transactions Approved', message: '', type: 'success' });
				await getSessionSettings({ notifications: true });
				await tx.dashboardRecentTransactions({ clearCache: true });
				await storeUpdate(ApprovalsInterface, { states: { modalOpen: response.waiting === "0" ? false : true, key: new Date().getTime() }, data: checkApprovals }, { replace: false });
			} else {
				await _HelloBar.open({ open: true, title: 'Transaction Approved', message: '', type: 'success' });
				await getSessionSettings({ notifications: true });
				await tx.dashboardRecentTransactions({ clearCache: true });
				await storeUpdate(ApprovalsInterface, { states: { modalOpen: response.waiting === "0" ? false : true, key: new Date().getTime() }, data: checkApprovals }, { replace: false });
				// const _HelpdeskInterface = get(ApprovalsInterface);

				// const data = await this.getApprovals();
				// if (_HelpdeskInterface.data.length > 0) {
				// 	// success modal with on cancel modal
				// 	await getSessionSettings({ notifications: true });
				// 	modal.modalKind = `${e == 0 ? 'error' : 'success'}`;
				// 	modal.modalOpen = true;
				// 	modal.modalTitle = `${e == 0 ? 'Approval Rejected' : 'Approval Successful'}`;
				// 	modal.modalText = `Transaction ID: ${id}`;
				// 	modal.create();
				// } else {
				// 	// success modal with on cancel -> cancel all modals
				// 	modal.modalKind = `${e == 0 ? 'error' : 'success'}`;
				// 	modal.modalOpen = true;
				// 	modal.modalTitle = `${e == 0 ? 'Approval Rejected' : 'Approval Successful'}`;
				// 	modal.modalText = `Transaction ID: ${id}`;
				// 	modal.modalOnClose = async () => {
				// 		await getSessionSettings({ notifications: true });
				// 		await tx.dashboardRecentTransactions({ clearCache: true });
				// 		updateStore.store = ApprovalsInterface;
				// 		updateStore.object = 'data';
				// 		updateStore.value = [];
				// 		updateStore.update();

				// 		updateStore.store = ApprovalsInterface;
				// 		updateStore.object = 'states';
				// 		updateStore.key = 'modalOpen';
				// 		updateStore.value = false;
				// 		updateStore.update();
				// 	};
				// 	modal.create();
				// }
			}
		}
	};
}
