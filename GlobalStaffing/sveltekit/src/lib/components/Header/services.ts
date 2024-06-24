import Storage from '$lib/services/utilities/storage';
import { clearSession } from '../Login/services';
import { UpdateStore, accountInformation, approvals, storeUpdate } from '$lib/services/utilities/stores';
import fetch from '$lib/services/utilities/fetch';
import { ModalCreate } from '../modals/modalHandler';
import { writable, get } from 'svelte/store';
import { Transactions, AccountsInterface } from '../Dashboard/services';
import { getSessionSettings } from '$lib/main-shared';
import { HelloBar } from '$lib/components/elements/services';
import { eApprovalType } from '$lib/services/misc/types';
import { number } from '$lib/services/utilities/format';

const updateStore = new UpdateStore();
const storage = new Storage();
const modal = new ModalCreate();
const tx = new Transactions();
const storedRecents: string | null = storage.get('switchCRecent');
const _HelloBar = new HelloBar();

class Announcements {
	key: Date = new Date();
	approvals: ApprovalMethods = new ApprovalMethods();
	mpcSignatures: ApprovalMethods = new ApprovalMethods();
}

class ApprovalMethods {
	data = [] as ServerAPI.Transactions.processTransactionSignatureResponse[];
	states = {
		modalOpen: false,
		modalSuccessOpen: false,
		key: new Date().getTime()
	}
};
export const AnnouncementsInterface = writable(new Announcements());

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

		const nObj: User.Notifications = {} as User.Notifications;
		nObj['showNotifications'] = false; // default turn off notifications // added below

		if (userInfo.kycApproved || (userInfo.kycSubmitted && !userInfo.kycRejectReasons) || (storage.getCookie('kycSubmitted') && !userInfo.kycRejectReasons)) {
			nObj['kycNeeded'] = false;
		} else {
			nObj['kycNeeded'] = true;
			nObj['kycRejectReasons'] = userInfo.kycRejectReasons;
			nObj['showNotifications'] = true;
		}

		if (getApprovals && getApprovals.length > 0) {
			nObj['approvals'] = getApprovals.filter(i=>i.action === eApprovalType.Admin);
			nObj['mpcSignatures'] = getApprovals.filter(i=>i.action === eApprovalType.MPCSign);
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
	getApprovals = async (purgeCache=false, type?:eApprovalType) => {
		let res:ServerAPI.Transactions.processTransactionSignatureResponse[] = [];
		let _AnnouncementsInterface = get(AnnouncementsInterface);
		const response = await fetch.POSTJSONSILENT('usersTransactionApproval', {}, {cache:true, cacheMaxAgeSeconds:5, forceNewCache:purgeCache});
		if (response.ok) {
			const a:ServerAPI.Transactions.processTransactionSignatureResponse[] = await response.json();
			const _AccountsInterface = get(AccountsInterface);

			if (a?.length) {
				for (let approval of a) {
					const mID:Transactions.TransactionViewDash|undefined = _AccountsInterface.objects.transactions.pending.find(i=>i.id === number(approval.transactionID));
					if (mID) {
						const aID = mID.fromAccountID;
						const acc = _AccountsInterface.objects.accounts.find(i=>i.id === aID);
						const coldID = acc ? acc.coldStorageID : "";
						approval.coldStorage = coldID;
						continue;
					}
				}
				res = a;
				_AnnouncementsInterface.approvals.data = a.filter(i=>i.action === eApprovalType.Admin && !i.coldStorage);
				_AnnouncementsInterface.approvals.states.modalOpen = true;
				_AnnouncementsInterface.mpcSignatures.data = a.filter(i=>i.action === eApprovalType.MPCSign || i.coldStorage);
				_AnnouncementsInterface.mpcSignatures.states.modalOpen = true;
				await storeUpdate(AnnouncementsInterface, _AnnouncementsInterface, { replace: true });
			}
		}

		return res;
	};

	// handleCloseModal = async () => {
	// 	updateStore.store = ApprovalsInterface;
	// 	updateStore.object = 'data';
	// 	updateStore.value = [];
	// 	await updateStore.update();

	// 	updateStore.store = ApprovalsInterface;
	// 	updateStore.object = 'states';
	// 	updateStore.key = 'modalOpen';
	// 	updateStore.value = false;
	// 	await updateStore.update();

	// 	// await tx.dashboardRecentTransactions();
	// };
	approveTmr: NodeJS.Timeout | undefined = undefined;
	approve = async (e: any, item: ServerAPI.Transactions.processTransactionSignatureResponse, action:eApprovalType) => {
		const postData = { transactionID: item.id, approved: e };
		if (action === eApprovalType.Admin && !item.coldStorage) {
			const response = await fetch.POSTJSON('processTransactionApproval', postData);
			if (response.ok) {
				// const res = await response.json();
				await _HelloBar.open({ open: true, title: `Transaction ${e ? "Approved": "Rejected"}`, message: '', type: 'success' });
				await getSessionSettings({ notifications: true });
				await tx.dashboardRecentTransactions({ clearCache: true });
				await this.getApprovals(true);
			}
		} else {
			const responseApprove = await fetch.POSTJSON('processTransactionApproval', postData);
			if (responseApprove.ok) {
				const response = await fetch.POSTJSON('processTransactionSignature', postData);
				if (response.ok) {
					await getSessionSettings({ notifications: true });
					await tx.dashboardRecentTransactions({ clearCache: true });
					await this.getApprovals(true);
				}
			}
		}
	};
}
