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
import { MPCRecovery, MPCRecoveryAdmin, MPCSystemInterface, MPCSystemInterfaceReset } from '$lib/components/MPC/services';
import { MPCTransactionSign } from '$lib/components/Accounts/services';
import { cancelMPCSignature, cancelTransaction } from '$lib/components/Transactions//services';
	

const storage = new Storage();
const storedRecents: string | null = storage.get('switchCRecent');
const _HelloBar = new HelloBar();

class Announcements {
	key: Date = new Date();
	pullTimer: NodeJS.Timeout | undefined = undefined;
	approvals: ApprovalMethods = new ApprovalMethods();
	mpcSignatures: ApprovalMethods = new ApprovalMethods();
	otherApprovals: ApprovalMethods = new ApprovalMethods();
}

export class ApprovalMethods {
	data = [] as ServerAPI.Transactions.processTransactionSignatureResponse[];
	states = {
		modalOpen: false,
		transactionID: -1,
		key: new Date().getTime()
	}
};
export const AnnouncementsInterface = writable(new Announcements());

class Header {
	ui = {
		openWizard: false,
		startingType: 0
	}
}
export const headerInterface = writable(new Header());
export const headerInterfaceWizardClose = async () => {
	await storeUpdate(headerInterface, {"ui.openWizard":false}, {replace:false});
}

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
			nObj['mpcSignatures'] = getApprovals.filter(i=>i.action === eApprovalType.MPCSign || i.action === eApprovalType.Recovery);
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
		const response = await fetch.POSTJSONSILENT('getTransactionApprovals', {}, {cache:true, cacheMaxAgeSeconds:2, forceNewCache:purgeCache});
		let getTransactionsRanInLast2Seconds = false;
		if (response.ok) {
			try {
				const a:ServerAPI.Transactions.processTransactionSignatureResponse[] = await response.json();
				if (a) {
					let _AccountsInterface = get(AccountsInterface);
		
					const _MPCSystemInterface = get(MPCSystemInterface);
					const mpcAvailableKeys = _MPCSystemInterface.signature.keysAvailable.map(i=>i.split(/partyKeys-\d+-/)[1]);
					if (a?.length) {
						for (let approval of a) {
							let mID:Transactions.TransactionViewDash|undefined = _AccountsInterface.objects.transactions.pending.find(i=>i.id === number(approval.transactionID));
							if (!mID && !getTransactionsRanInLast2Seconds) {
								const tx = new Transactions();
								await tx.dashboardRecentTransactions({ clearCache: true });
								_AccountsInterface = get(AccountsInterface);
								mID = _AccountsInterface.objects.transactions.pending.find(i=>i.id === number(approval.transactionID));
								getTransactionsRanInLast2Seconds = true;
								setTimeout(()=>{
									getTransactionsRanInLast2Seconds = false;
								}, 2000);
							}
							if (mID) {
								const aID = mID.fromAccountID;
								const acc = _AccountsInterface.objects.accounts.find(i=>i.id === aID);
								const coldID = acc ? acc.coldStorageID : "";
								approval._coldStorage = coldID;
								approval._coldKeyAvailable = acc?.coldStorageID ? mpcAvailableKeys.includes(coldID): false;
								approval._accountID = acc ? acc.id : 0;
								approval._accountName = acc ? acc.name : '';
								continue;
							}
						}
						res = a;
						_AnnouncementsInterface.approvals.data = a.filter(i=>i.action === eApprovalType.Admin && (!i._coldStorage || (i._coldStorage && !i._coldKeyAvailable)));
						_AnnouncementsInterface.mpcSignatures.data = a.filter(i=>i.action === eApprovalType.MPCSign || (i._coldStorage && i._coldKeyAvailable) || i.action === eApprovalType.Recovery);
						_AnnouncementsInterface.otherApprovals.data = a.filter(i=>i.action !== eApprovalType.Admin && i.action !== eApprovalType.MPCSign && i.action !== eApprovalType.Recovery);
						await storeUpdate(AnnouncementsInterface, _AnnouncementsInterface, { replace: true });
					} else {
						_AnnouncementsInterface = new Announcements();
						await storeUpdate(AnnouncementsInterface, _AnnouncementsInterface, { replace: true });
		
					}
				}
				
			} catch (error) {
			}
		}

		return res;
	};

	approveTmr: NodeJS.Timeout | undefined = undefined;
	approve = async (e: boolean, transactionID: number, approveID: number, action:eApprovalType, trustDevice:boolean=false, keyPair?:{name:string, key:string}) => {
		const tx = new Transactions();
		const _AnnouncementsInterface = get(AnnouncementsInterface);
		
		if (action === eApprovalType.Admin || action === eApprovalType.MPCSign || action === eApprovalType.Recovery) { 
			let item:ServerAPI.Transactions.processTransactionSignatureResponse = _AnnouncementsInterface.approvals.data.find(i=>i.transactionID === transactionID) as ServerAPI.Transactions.processTransactionSignatureResponse;
			if (!item) {
				item = _AnnouncementsInterface.mpcSignatures.data.find(i=>i.transactionID === transactionID) as ServerAPI.Transactions.processTransactionSignatureResponse
			}
			if (!item) {
				return false;
			}
			const postData = { transactionID: item.transactionID, approved: e, approveID: approveID ?? undefined };
			if (action === eApprovalType.Admin && !item._coldStorage) {
				const response = await fetch.POSTJSON('processTransactionApproval', postData);
				if (response.ok) {
					// const res = await response.json();
					await _HelloBar.open({ open: true, title: `Transaction ${e ? "Approved": "Rejected"}`, message: '', type: 'success' });
					await getSessionSettings({ notifications: true });
					await tx.dashboardRecentTransactions({ clearCache: true });
					await this.getApprovals(true);
				}
			} else if (action !== eApprovalType.Recovery) {
				let responseApprove;
				if (action === eApprovalType.Admin) {
					responseApprove = await fetch.POSTJSON('processTransactionApproval', postData);
				}

				const _MPCSystemInterface = get(MPCSystemInterface);
				_MPCSystemInterface.signature.signingItem = item;
				_MPCSystemInterface.signature.importSeekKey = '';
				_MPCSystemInterface.signature.importKeyNeeded = false;
				_MPCSystemInterface.signature.signingRequestedByUser = true;

				if (e && (responseApprove?.ok || action === eApprovalType.MPCSign)) {
					try {
						_MPCSystemInterface.signature.importKeyNeeded = false;
						await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });
		
						if (item._coldKeyAvailable || (!trustDevice && keyPair?.name)) {
							const response = await fetch.POSTJSON('processTransactionSignature', postData);
							if (response.ok) {
								await getSessionSettings({ notifications: true });
								await tx.dashboardRecentTransactions({ clearCache: true });
								await this.getApprovals(true);
								const sign = await MPCTransactionSign(number(item.transactionID), item._coldStorage, "", keyPair);
								if (sign === true) {
									await _HelloBar.open({ open: true, title: `Transaction Signed`, message:  'Transaction has been signed successfully.', type: 'success' });
									await getSessionSettings({ notifications: true });
									await tx.dashboardRecentTransactions({ clearCache: true });
									await this.getApprovals(true);
								} else {
									await MPCSystemInterfaceReset();
									await cancelMPCSignature(item.transactionID, false);
									await this.getApprovals(true);
								}
							}
						} else {
							const _MPCSystemInterface = get(MPCSystemInterface);
							_MPCSystemInterface.signature.importKeyNeeded = true;
							_MPCSystemInterface.signature.importSeekKey = item._coldStorage;
							return await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });
						}
					} catch (error) {
						await MPCSystemInterfaceReset();
						await cancelMPCSignature(item.transactionID, false);
						await this.getApprovals(true);
						throw error;
					}
				} else if (!e && action === eApprovalType.MPCSign) {
					await cancelTransaction(item.transactionID);
				}
			} else {
				if (e) {
					const mpcRecoveryAdmin = new MPCRecoveryAdmin();
					await mpcRecoveryAdmin.startMPCRecoveryAdmin(postData.transactionID, item.recovery);
				} else {
					await cancelTransaction(postData.transactionID);
				}
			}
		} else {
			const postData = { approveID: approveID, transactionID: transactionID, approved: e };
			const response = await fetch.POSTJSON('processTransactionApproval', postData);
				if (response.ok) {
					// const res = await response.json();
					let title = "New Wallet";
					if (action === eApprovalType.TransferRule) {
						title = "Auto-Transfer Rule";
					}
					await _HelloBar.open({ open: true, title: `${title} ${e ? "Approved": "Rejected"}`, message: '', type: 'success' });
					await getSessionSettings({ notifications: true });
					// await tx.dashboardRecentTransactions({ clearCache: true });
					await this.getApprovals(true);
				}
		}
	};
}
