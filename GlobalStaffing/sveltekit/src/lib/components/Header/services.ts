import Storage from '$lib/services/utilities/storage';
import { clearSession } from '../Login/services';
import { UpdateStore, accountInformation, approvals, customersList, storeUpdate } from '$lib/services/utilities/stores';
import fetch from '$lib/services/utilities/fetch';
import { ModalCreate } from '../modals/modalHandler';
import { writable, get } from 'svelte/store';
import { Transactions, AccountsInterface, getAccounts, DashboardGroups, AccountsInterface as AccountsInterfaceDashboard } from '../Dashboard/services';
import { getSessionSettings } from '$lib/main-shared';
import { HelloBar } from '$lib/components/elements/services';
import { eApprovalType, eTestingLevel } from '$lib/services/misc/types';
import { number } from '$lib/services/utilities/format';
import {
	MPCOperationalStepsInterface,
	MPCSignProgressUIInsertSteps,
	MPCSignProgressUI,
	MPCSignProgressUIReset,
	MPCRecovery,
	MPCRecoveryAdmin,
	MPCSystemInterface,
	MPCSystemInterfaceReset,
	MPCMultipleTransactionsApprovalState,
	MPCInterface,
	MPCKeysImportMethodInterface
} from '$lib/components/MPC/services';
import { MPCTransactionSign } from '$lib/components/Accounts/services';
import { cancelMPCSignature, cancelTransaction } from '$lib/components/Transactions//services';
import { permissions, GetPermissions } from '$lib/services/utilities/permissions';
import { isProduction, isStaging, sleep } from '$lib/services/utilities/general';
import { page } from '$app/stores';
import { PendingApprovals } from '$lib/components/Approvals/services';
import { ErrorModalAdd } from '$lib/components/elements/services';
import { TransactionDetailsInterface, getTransactionDetails } from '../Transactions/services';
import Data from '$services/utilities/data';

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
	};
}
export const AnnouncementsInterface = writable(new Announcements());

class Header {
	ui = {
		openWizard: false,
		startingType: 0
	};
}
export const headerInterface = writable(new Header());
export const headerInterfaceWizardClose = async () => {
	await storeUpdate(headerInterface, { 'ui.openWizard': false }, { replace: false });
};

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

export const getCustomers = async () => {
	let data = new Data();
	const settings = await data.download('sessionSettings', { customers: true }, { store: false, loader: false });
	await storeUpdate(customersList, settings['customerList'], { replace: true });
	return settings['customerList'];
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
			nObj['approvals'] = getApprovals.filter((i) => i.action === eApprovalType.Admin);
			nObj['mpcSignatures'] = getApprovals.filter((i) => i.action === eApprovalType.MPCSign || i.action === eApprovalType.Recovery);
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

type ApprovalsList = {
	id: number;
	details: {
		isFinished?: boolean;
		isCancelled?: boolean;
		approve?: boolean;
	};
};
export const ApprovalsListStore = writable<{ [id: number]: ApprovalsList }>({});
export const TxKeyCount = writable<{ [key: string]: number }>({});

export class Approvals {
	PendingApprovals = new PendingApprovals();
	DashboardGroups = new DashboardGroups();

	getApprovals = async (purgeCache = false, type?: eApprovalType) => {
		let res: ServerAPI.Transactions.processTransactionSignatureResponse[] = [];
		let _AnnouncementsInterface = get(AnnouncementsInterface);
		const response = await fetch.POSTJSONSILENT('getTransactionApprovals', {}, { cache: true, cacheMaxAgeSeconds: 5, forceNewCache: purgeCache, errorHandler: { customErrorHandler: true } });
		let recentTransactionsPull = false;
		if (response.ok) {
			try {
				const a: ServerAPI.Transactions.processTransactionSignatureResponse[] = await response.json();
				if (a) {
					let _AccountsInterface = get(AccountsInterface);

					const mpc = new MPCInterface();
					await mpc.precofig(true);

					let _MPCSystemInterface = get(MPCSystemInterface);
					const mpcAvailableKeys = _MPCSystemInterface.signature.keysAvailable.map((i) => i.split(/partyKeys-\d+-/)[1]);
					if (a?.length) {
						for (let approval of a) {
							let mID: Transactions.TransactionViewDash | undefined = _AccountsInterface.objects.transactions.pending.find((i) => i.id === number(approval.transactionID));
							if (!mID && !recentTransactionsPull) {
								const tx = new Transactions();
								await tx.dashboardRecentTransactions({ clearCache: true });
								_AccountsInterface = get(AccountsInterface);
								mID = _AccountsInterface.objects.transactions.pending.find((i) => i.id === number(approval.transactionID));
								recentTransactionsPull = true;
								setTimeout(() => {
									recentTransactionsPull = false;
								}, 2000);
							}
							// if (mID) {
							// }
							// const aID = mID.fromAccountID;
							const aID = approval.accountID;
							const acc = _AccountsInterface.objects.accounts.find((i) => i.id === aID);
							const coldID = approval.coldStorageID || (acc ? acc.coldStorageID : '');
							if (coldID) {
								if (!approval.coldStorageID) {
									approval.coldStorageID = coldID;
								}
								// approval._coldStorage = coldID;
								approval._coldKeyAvailable = coldID ? mpcAvailableKeys.includes(coldID) : false;
								approval._accountID = approval.accountID || (acc ? acc.id : 0); //acc ? acc.id : 0;
								approval._accountName = approval.accountName || (acc ? acc.name : '');
								approval._accountDisplayName = acc ? acc.displayName : approval.accountName || '';
							}
							continue;
						}
						res = a;
						_AnnouncementsInterface.approvals.data = a.filter((i) => i.action === eApprovalType.Admin && (!i.coldStorageID || (i.coldStorageID && !i._coldKeyAvailable)));
						_AnnouncementsInterface.mpcSignatures.data = a.filter((i) => i.action === eApprovalType.MPCSign || (i.coldStorageID && i._coldKeyAvailable) || i.action === eApprovalType.Recovery);
						_AnnouncementsInterface.otherApprovals.data = a.filter((i) => i.action !== eApprovalType.Admin && i.action !== eApprovalType.MPCSign && i.action !== eApprovalType.Recovery);
						await storeUpdate(AnnouncementsInterface, _AnnouncementsInterface, { replace: true });
					} else {
						_AnnouncementsInterface = new Announcements();
						await storeUpdate(AnnouncementsInterface, _AnnouncementsInterface, { replace: true });
					}

					const _page = get(page);
					if (_page.route?.id?.startsWith('/(dashboard)/approvals')) {
						await this.PendingApprovals.appendFreshApprovals(a);
					}
				}
			} catch (error) {}
		} else {
			console.log('getApprovals 167', JSON.stringify(response));
		}

		return res;
	};

	approveTmr: NodeJS.Timeout | undefined = undefined;
	approve = async (config: {
		approve: boolean;
		transactionID: number;
		approveID: number;
		action: eApprovalType;
		userTriggered: boolean;
		trustDevice?: boolean;
		keyPair?: { name: string; key: string };
		continuation?: boolean;
		continuationOfSignature?: boolean;
		approveObject?: ServerAPI.Transactions.processTransactionSignatureResponse;
	}) => {
		const { approve, transactionID, approveID, action, userTriggered, trustDevice, keyPair, continuation, continuationOfSignature, approveObject } = config;
		let _ApprovalsListStore = get(ApprovalsListStore);
		let crossCustomerSigning = false;
		let _accountInformation = get(accountInformation);
		if (approveObject) {
			const _accountInformation = get(accountInformation);
			const _accountInformationCID = _accountInformation.cid;
			crossCustomerSigning = approveObject?.customerID && approveObject?.customerID !== _accountInformationCID ? true : false;
		}

		debugger;
		if (!continuationOfSignature) {
			if (userTriggered || (!_ApprovalsListStore[approveID] && approveID)) {
				_ApprovalsListStore[approveID] = { id: approveID, details: {} };
				await storeUpdate(ApprovalsListStore, _ApprovalsListStore, { replace: true });

				const mpc = new MPCInterface();
				await mpc.precofig(true);
			}
		}

		if (userTriggered || !continuation) {
			await storeUpdate(TxKeyCount, {}, { replace: true });
		}

		const tx = new Transactions();
		const _AnnouncementsInterface = get(AnnouncementsInterface);

		if (action === eApprovalType.Admin || action === eApprovalType.MPCSign || action === eApprovalType.Recovery) {
			let item: ServerAPI.Transactions.processTransactionSignatureResponse = _AnnouncementsInterface.approvals.data.find(
				(i) => i.transactionID === transactionID
			) as ServerAPI.Transactions.processTransactionSignatureResponse;
			if (!item) {
				item = _AnnouncementsInterface.mpcSignatures.data.find((i) => i.transactionID === transactionID) as ServerAPI.Transactions.processTransactionSignatureResponse;
			}

			if (!item) {
				const _MPCSystemInterface = get(MPCSystemInterface);
				if (_MPCSystemInterface.signature.signingItem?.transactionID === transactionID) {
					item = _MPCSystemInterface.signature.signingItem;
				}
			}
			if (!item) {
				await _HelloBar.open({ open: true, title: `Transaction not found`, message: 'Please try again later.', type: 'error' });
				return false;
			}
			const postData = { transactionID: item.transactionID, approved: approve, approveID: approveID ?? undefined };
			if (action === eApprovalType.Admin && !item.coldStorageID) {
				const response = await fetch.POSTJSONSILENT('processTransactionApproval', postData);
				if (response.ok) {
					await _HelloBar.open({ open: true, title: `Transaction ${approve ? 'Approved' : 'Rejected'}`, message: '', type: 'success' });
					await getSessionSettings();
					await tx.dashboardRecentTransactions({ clearCache: true });
					await this.getApprovals(true);
				}
			} else if (action !== eApprovalType.Recovery) {
				let _MPCSystemInterface = get(MPCSystemInterface);
				let responseApprove;

				if (!continuationOfSignature) {
					if (action === eApprovalType.Admin) {
						responseApprove = await fetch.POSTJSONSILENT('processTransactionApproval', postData);
					}
					_MPCSystemInterface.signature.signingItem = item;
					_MPCSystemInterface.signature.importSeekKey = '';
					_MPCSystemInterface.signature.importKeyNeeded = false;
					_MPCSystemInterface.signature.signingRequestedByUser = true;
					_MPCSystemInterface.signature.transactionID = item.transactionID;
				}
				_MPCSystemInterface.signature.approvalObject = approveObject || undefined;

				if (continuationOfSignature || (approve && (responseApprove?.ok || action === eApprovalType.MPCSign))) {
					try {
						let proceed = false;
						if (!continuationOfSignature) {
							_MPCSystemInterface.signature.importKeyNeeded = false;
							await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });

							const signatureAlreadyApproved = _MPCSystemInterface.signature.multipleTransactionsApproved && approve === true ? true : false;
							_ApprovalsListStore = get(ApprovalsListStore);

							if (!signatureAlreadyApproved && !_ApprovalsListStore[approveID]?.details?.isFinished && !_ApprovalsListStore[approveID]?.details?.isCancelled) {
								const response = await fetch.POSTJSONSILENT('processTransactionSignature', postData, { errorHandler: { customErrorHandler: true } });
								if (response.ok) {
									proceed = true;
								} else {
									try {
										const res: iDataItem = await response.json();
										if (Array.isArray(res) && res?.length && res[0]?.ID?.toLowerCase() === 'critical') {
											proceed = true;
										} else {
											throw Error(res?.Value ?? 'Error processing transaction signature');
										}
									} catch (error) {
										throw error;
									}
								}
							} else {
								proceed = true;
							}
						} else {
							proceed = true;
						}

						if (proceed) {
							_MPCSystemInterface.signature.signingInProgress = true;
							_MPCSystemInterface.signature.signingStartedWaitingTransactionDetails = true;
							await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });

							const _MPCOperationalStepsInterface = get(MPCOperationalStepsInterface);
							_MPCOperationalStepsInterface.mpcSpecificActiveStepText = '';
							_MPCOperationalStepsInterface.mpcLoaderTitle = 'Preparing Signing Details';
							_MPCOperationalStepsInterface.prepareStepsActive = 1;
							_MPCOperationalStepsInterface.prepareStepsTotal = 2;
							await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });

							MPCSignProgressUI({ txID: transactionID });

							let mpcTransactionDetailsReady = false;
							let mpcMultipleTransactionsSuccess = false;
							let limitRetries = 1000;
							let isMultipleTransactions = false;
							let firstHit = true;
							let TxKey = '';
							while (limitRetries > 0) {
								let refreshSpeed = isProduction ? (firstHit ? 500 : limitRetries < 20 ? 3500 : 5000) : 500;
								await sleep(refreshSpeed);
								firstHit = false;
								const mpcStartSign = await fetch.POSTJSONSILENT(
									isProduction ? 'mpcGetTransactionSigningDetails' : 'mpcTestGetTransactionSigningDetails', //mpcTestGetTransactionSigningDetails
									{ TransactionId: transactionID, customerID: _MPCSystemInterface.signature.approvalObject?.customerID ?? _accountInformation.cid },
									{ cache: true, cacheMaxAgeSeconds: 0.2 }
								);
								limitRetries--;
								if (mpcStartSign.ok) {
									let res: ServerAPI.MPC.TransactionSigningDetailsResponseDto = await mpcStartSign.json();

									// TEST REMOVE LATER
									if (location.hostname.startsWith('localhost')) {
										//case-no-txKey match
										// res = {
										// 	SessionUuid: 'e71a85b1-4a81-40bc-9679-92baf3832b3a',
										// 	IsTxDetailsReady: true,
										// 	MessageToSign: '093a388577ddef6263431b3ec46e24217953f19311735ad8f5d9b82074546af0',
										// 	MessagesToSign: [
										// 		{
										// 			Uuid: 'e71a85b1-4a81-40bc-9679-92baf3832b3a',
										// 			Message: '093a388577ddef6263431b3ec46e24217953f19311735ad8f5d9b82074546af0'
										// 		}
										// 	],
										// 	TxDetails:
										// 		'{"From":"0x1dEf3DF296F853D6Fcbf8Fa231dD089c1Ee22E62","To":"0xe592427a0aece92de3edee1f18e0157c05861564","Amount":50.949011,"Coin":"USDC","RawTx":"{\\"nonce\\":\\"0x6\\",\\"accessList\\":null,\\"from\\":\\"0x1dEf3DF296F853D6Fcbf8Fa231dD089c1Ee22E62\\",\\"to\\":\\"0xe592427a0aece92de3edee1f18e0157c05861564\\",\\"gas\\":\\"0x30d40\\",\\"gasPrice\\":null,\\"value\\":\\"0x0\\",\\"data\\":\\"0xac9650d80000000000000000000000000000000000000000000000000000000000000020000000000000000000000000000000000000000000000000000000000000000100000000000000000000000000000000000000000000000000000000000000200000000000000000000000000000000000000000000000000000000000000104414bf389000000000000000000000000a0b86991c6218b36c1d19d4a2e9eb0ce3606eb48000000000000000000000000dac17f958d2ee523a2206206994597c13d831ec700000000000000000000000000000000000000000000000000000000000001f4000000000000000000000000611a1db6ddbb39031313bb2a02838c9eb126272000000000000000000000000000000000000000000000000000000000691d91790000000000000000000000000000000000000000000000000000000003096b930000000000000000000000000000000000000000000000000000000003088510000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000\\",\\"maxFeePerGas\\":\\"0x58eb45e3\\",\\"maxPriorityFeePerGas\\":\\"0xec75604\\",\\"type\\":\\"0x2\\",\\"chainId\\":null}"}',
										// 	TransactionId: 345381,
										// 	ExpectedTransactionsCount: 2,
										// 	Descriptions: [
										// 		{
										// 			Key: 'allowance_USDC_0xe59242',
										// 			Description:
										// 				'{"FromAddress":"0x1dEf3DF296F853D6Fcbf8Fa231dD089c1Ee22E62","ToAddress":"0xe592427a0aece92de3edee1f18e0157c05861564","ToAddressDescription":"Uniswap V3: Router","Amount":50.949011000000000000,"CoinCode":"USDC","Action":"Allowance","TxKey":"allowance_USDC_0xe59242"}'
										// 		},
										// 		{
										// 			Key: 'swap',
										// 			Description: '{"FromAddress":null,"ToAddress":null,"ToAddressDescription":null,"Amount":50.949011000000000000,"CoinCode":"USDC","Action":"Swap","TxKey":null}'
										// 		}
										// 	],
										// 	TxKey: '6',
										// 	IsFinished: false,
										// 	IsSuccess: false,
										// 	LastError: null
										// };
										//case0
										// res = {
										// 	SessionUuid: null,
										// 	IsTxDetailsReady: false,
										// 	MessageToSign: null,
										// 	MessagesToSign: null,
										// 	TxDetails: null,
										// 	TransactionId: 0,
										// 	ExpectedTransactionsCount: 0,
										// 	Descriptions: null,
										// 	TxKey: null,
										// 	IsFinished: false,
										// 	IsSuccess: false,
										// 	LastError: null
										// };
										//case0a
										// res = {
										// 	SessionUuid: null,
										// 	IsTxDetailsReady: false,
										// 	MessageToSign: null,
										// 	MessagesToSign: null,
										// 	TxDetails: null,
										// 	TransactionId: 0,
										// 	ExpectedTransactionsCount: 0,
										// 	Descriptions: null,
										// 	TxKey: null,
										// 	IsFinished: true,
										// 	IsSuccess: false,
										// 	LastError: 'asdasdas daskd jaskdjsakdas'
										// };
										// case1
										/* {"SessionUuid":null,"IsTxDetailsReady":false,"MessageToSign":null,"MessagesToSign":null,"TxDetails":null,"TransactionId":0,"ExpectedTransactionsCount":2,"Descriptions":[{"Key":"10001","Description":"{\"FromAddress\":\"0x91E64790b7018A995D28Fbf96924301271DdDE9b\",\"ToAddress\":\"0x68b3465833fb72a70ecdf485e0e4c7bd8665fc45\",\"ToAddressDescription\":\"Uniswap V3: Router 2\",\"Amount\":2000.0000000000000000000,\"CoinCode\":\"USDC\",\"Action\":\"Allowance\"}"},{"Key":"10002","Description":"{\"FromAddress\":\"0x91E64790b7018A995D28Fbf96924301271DdDE9b\",\"ToAddress\":\"0x68b3465833fb72a70ecdf485e0e4c7bd8665fc45\",\"ToAddressDescription\":\"Uniswap V3: Router 2\",\"Amount\":2000.000000000000000000,\"CoinCode\":\"USDC\",\"Action\":\"Invest\"}"}],"TxKey":"10001"} */
										// res = {
										// 	SessionUuid: 'ded33b03-f2d0-4b78-a6c1-3289be06bf56',
										// 	IsTxDetailsReady: true,
										// 	MessageToSign: 'e00d7b2764bba8e6242b24907dbd527d06679028edb048812c1757a27cd59e43',
										// 	MessagesToSign: [
										// 		{
										// 			Uuid: 'ded33b03-f2d0-4b78-a6c1-3289be06bf56',
										// 			Message: 'e00d7b2764bba8e6242b24907dbd527d06679028edb048812c1757a27cd59e43'
										// 		}
										// 	],
										// 	TxDetails:
										// 		'{"From":"0xDE136DEBDdBA6967084808436dCC671Dc610583F","To":"0x68b3465833fb72a70ecdf485e0e4c7bd8665fc45","Amount":10.0,"Coin":"USDC","RawTx":"{\\"nonce\\":\\"0x14\\",\\"accessList\\":null,\\"from\\":\\"0xDE136DEBDdBA6967084808436dCC671Dc610583F\\",\\"to\\":\\"0x68b3465833fb72a70ecdf485e0e4c7bd8665fc45\\",\\"gas\\":\\"0xaae60\\",\\"gasPrice\\":null,\\"value\\":\\"0x0\\",\\"data\\":\\"0xac9650d80000000000000000000000000000000000000000000000000000000000000020000000000000000000000000000000000000000000000000000000000000000500000000000000000000000000000000000000000000000000000000000000a000000000000000000000000000000000000000000000000000000000000001c000000000000000000000000000000000000000000000000000000000000002400000000000000000000000000000000000000000000000000000000000000380000000000000000000000000000000000000000000000000000000000000040000000000000000000000000000000000000000000000000000000000000000e404e45aaf000000000000000000000000a0b86991c6218b36c1d19d4a2e9eb0ce3606eb48000000000000000000000000c02aaa39b223fe8d0a0e5c4f27ead9083c756cc200000000000000000000000000000000000000000000000000000000000001f4000000000000000000000000000000000000000000000000000000000000000200000000000000000000000000000000000000000000000000000000004c4b400000000000000000000000000000000000000000000000000004191f848c12d40000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000044f2d5d56b000000000000000000000000a0b86991c6218b36c1d19d4a2e9eb0ce3606eb4800000000000000000000000000000000000000000000000000000000004c4b4000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000010411ed56c9000000000000000000000000a0b86991c6218b36c1d19d4a2e9eb0ce3606eb48000000000000000000000000c02aaa39b223fe8d0a0e5c4f27ead9083c756cc200000000000000000000000000000000000000000000000000000000000001f4fffffffffffffffffffffffffffffffffffffffffffffffffffffffffff2761a00000000000000000000000000000000000000000000000000000000000d89e600000000000000000000000000000000000000000000000000000000004b7ec1000000000000000000000000000000000000000000000000000413e0a3e25290000000000000000000000000de136debddba6967084808436dcc671dc610583f000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000044e90a182f000000000000000000000000a0b86991c6218b36c1d19d4a2e9eb0ce3606eb480000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000044e90a182f000000000000000000000000c02aaa39b223fe8d0a0e5c4f27ead9083c756cc2000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000\\",\\"maxFeePerGas\\":\\"0xfc8beca6\\",\\"maxPriorityFeePerGas\\":\\"0x4190ab00\\",\\"type\\":\\"0x2\\",\\"chainId\\":null}"}',
										// 	TransactionId: 315674,
										// 	ExpectedTransactionsCount: 1,
										// 	Descriptions: [
										// 		{
										// 			Key: 'invest',
										// 			Description:
										// 				'{"FromAddress":"0xDE136DEBDdBA6967084808436dCC671Dc610583F","ToAddress":"0x68b3465833fb72a70ecdf485e0e4c7bd8665fc45","ToAddressDescription":"Uniswap V3: Router 2","Amount":10.000000000000000000,"CoinCode":"USDC","Action":"Invest","TxKey":"invest"}'
										// 		},
										// 		{
										// 			Key: 'swap',
										// 			Description:
										// 				'{"FromAddress":"0xDE136DEBDdBA6967084808436dCC671Dc610583F","ToAddress":"0x68b3465833fb72a70ecdf485e0e4c7bd8665fc45","ToAddressDescription":"Uniswap V3: Router 2","Amount":10.000000000000000000,"CoinCode":"USDC","Action":"Invest","TxKey":"invest"}'
										// 		},
										// 		{
										// 			Key: 'close',
										// 			Description:
										// 				'{"FromAddress":"0xDE136DEBDdBA6967084808436dCC671Dc610583F","ToAddress":"0x68b3465833fb72a70ecdf485e0e4c7bd8665fc45","ToAddressDescription":"Uniswap V3: Router 2","Amount":10.000000000000000000,"CoinCode":"USDC","Action":"Invest","TxKey":"invest"}'
										// 		}
										// 	],
										// 	TxKey: 'invest',
										// 	IsFinished: false,
										// 	IsSuccess: false,
										// 	LastError: ''
										// };
										// case2
										// res.Descriptions = [
										// 	{
										// 		Key: '10001',
										// 		Description:
										// 			'{"FromAddress":"0x91E64790b7018A995D28Fbf96924301271DdDE9b","ToAddress":"0x68b3465833fb72a70ecdf485e0e4c7bd8665fc45","ToAddressDescription":"Uniswap V3: Router 2","Amount":2000.0000000000000000000,"CoinCode":"USDC","Action":"Allowance"}'
										// 	},
										// 	{
										// 		Key: '10002',
										// 		Description:
										// 			'{"FromAddress":"0x91E64790b7018A995D28Fbf96924301271DdDE9b","ToAddress":"0x68b3465833fb72a70ecdf485e0e4c7bd8665fc45","ToAddressDescription":"Uniswap V3: Router 2","Amount":2000.000000000000000000,"CoinCode":"USDC","Action":"Invest"}'
										// 	},
										// 	{
										// 		Key: '10002',
										// 		Description:
										// 			'{"FromAddress":"0x91E64790b7018A995D28Fbf96924301271DdDE9b","ToAddress":"0x68b3465833fb72a70ecdf485e0e4c7bd8665fc45","ToAddressDescription":"Uniswap V3: Router 2","Amount":2000.000000000000000000,"CoinCode":"USDC","Action":"Invest"}'
										// 	},
										// 	{
										// 		Key: '10002',
										// 		Description:
										// 			'{"FromAddress":"0x91E64790b7018A995D28Fbf96924301271DdDE9b","ToAddress":"0x68b3465833fb72a70ecdf485e0e4c7bd8665fc45","ToAddressDescription":"Uniswap V3: Router 2","Amount":2000.000000000000000000,"CoinCode":"USDC","Action":"Invest"}'
										// 	},
										// 	{
										// 		Key: '10002',
										// 		Description:
										// 			'{"FromAddress":"0x91E64790b7018A995D28Fbf96924301271DdDE9b","ToAddress":"0x68b3465833fb72a70ecdf485e0e4c7bd8665fc45","ToAddressDescription":"Uniswap V3: Router 2","Amount":2000.000000000000000000,"CoinCode":"USDC","Action":"Invest"}'
										// 	}
										// ];
										// res.ExpectedTransactionsCount = 2;
									}
									if ((Array.isArray(res.Descriptions) && res.Descriptions.length) || res.ExpectedTransactionsCount > 0) {
										// for (const description of res.Descriptions) {
										// 	MPCSignProgressUIInsertSteps(description.Key, res, true);
										// }
										MPCSignProgressUIInsertSteps(res.TxKey, res, true, transactionID);
									} else {
										MPCSignProgressUIInsertSteps(res.TxKey, res, false, transactionID);
									}

									// END TEST REMOVE LATER
									if (res.LastError && res.IsSuccess === false) {
										_ApprovalsListStore[approveID].details['isFinished'] = res.IsFinished;
										_ApprovalsListStore[approveID].details['IsSuccess'] = res.IsSuccess;
										await storeUpdate(ApprovalsListStore, _ApprovalsListStore, { replace: true });
										throw Error(`Failed preparing transaction. Error: "${res.LastError}"`);
									}

									_MPCSystemInterface.signature.txDetails = res;
									if (res.ExpectedTransactionsCount && res.ExpectedTransactionsCount > 0) {
										isMultipleTransactions = true;
									}
									if (res.IsFinished) {
										mpcMultipleTransactionsSuccess = true;
										limitRetries = 0;

										_ApprovalsListStore = get(ApprovalsListStore);
										_ApprovalsListStore[approveID].details['isFinished'] = true;
										await storeUpdate(ApprovalsListStore, _ApprovalsListStore, { replace: true });
									}
									if (res.IsTxDetailsReady) {
										mpcTransactionDetailsReady = true;
										TxKey = res.TxKey;
										const _TxKeyCount = get(TxKeyCount);
										_TxKeyCount[TxKey] = (_TxKeyCount[TxKey] ?? 0) + 1;
										console.log('TxKey', TxKey, _TxKeyCount[TxKey]);
										await storeUpdate(TxKeyCount, _TxKeyCount, { replace: true });
										limitRetries = 0;
									}
								}

								const _AccountsInterfaceDashboard = get(AccountsInterfaceDashboard);
								let txDetails = { id: -1, lastError: '', lastErrorSeverity: 0 };
								if (crossCustomerSigning) {
									let tx = await getTransactionDetails(transactionID, { cache: true, cacheMaxAgeSeconds: 5, forceNewCache: false, approval: _MPCSystemInterface.signature.approvalObject });
									if (tx) {
										txDetails = { id: tx.transactions[0].id, lastError: tx.transactions[0].lastError, lastErrorSeverity: tx.transactions[0].lastErrorSeverity };
									}
								} else {
									const _TransactionDetailsInterface = get(TransactionDetailsInterface);
									let tx2 = _TransactionDetailsInterface.transaction.id === transactionID ? _TransactionDetailsInterface.transaction : undefined;
									if (tx2) {
										txDetails = { id: tx2.id, lastError: tx2.lastError, lastErrorSeverity: tx2.lastErrorSeverity };
									} else {
										let tx1 = _AccountsInterfaceDashboard.objects.transactions.transactions.find((i) => i.id === transactionID);
										if (tx1) {
											txDetails = { id: tx1.id, lastError: tx1.lastError, lastErrorSeverity: tx1.lastErrorSeverity };
										}
									}
								}

								MPCSignProgressUI({ txID: transactionID, txLastError: txDetails.lastError, txLastErrorSeverity: txDetails.lastErrorSeverity });
								if (txDetails?.id === transactionID) {
									if (txDetails.lastError && txDetails.lastErrorSeverity > 1) {
										throw Error(`Failed Preparing Transaction "${txDetails.lastError}"`);
									}
								}
							}

							if (isMultipleTransactions && _MPCSystemInterface.signature.multipleTransactionsApproved === false) {
								const _MPCMultipleTransactionsApprovalState = new MPCMultipleTransactionsApprovalState();
								if (!_MPCSystemInterface.signature.multipleTransactionsApproved) {
									_MPCSystemInterface.signature.importKeyNeeded = false;
									_MPCSystemInterface.signature.signingInProgress = false;
									_MPCSystemInterface.signature.signingStartedWaitingTransactionDetails = false;
									_MPCSystemInterface.signature.signingItem = item;
									_MPCSystemInterface.signature.expectedTransactionsCountAtStart = _MPCSystemInterface.signature.txDetails?.ExpectedTransactionsCount ?? 0;
									await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });
									await _MPCMultipleTransactionsApprovalState.init(_MPCSystemInterface.signature.txDetails as ServerAPI.MPC.TransactionSigningDetailsResponseDto);
									return undefined;
								}
							}

							if (mpcTransactionDetailsReady && !mpcMultipleTransactionsSuccess) {
								if (item._coldKeyAvailable || keyPair?.name) {
									_MPCOperationalStepsInterface.mpcLoaderTitle = 'Signing Transaction';
									if (isMultipleTransactions && _MPCSystemInterface.signature.txDetails?.ExpectedTransactionsCount && _MPCSystemInterface.signature.txDetails.ExpectedTransactionsCount > 0) {
										let activeStep = _MPCOperationalStepsInterface.mpcBulkSigningActiveStep + 1;
										let steps = _MPCSystemInterface.signature.expectedTransactionsCountAtStart;
										if (activeStep > steps) {
											steps = activeStep;
										}

										// prevent same TxKey being signed more than 3 times
										const _TxKeyCount = get(TxKeyCount);
										console.log('TxKeyCount', _TxKeyCount);
										if (_TxKeyCount[TxKey] && _TxKeyCount[TxKey] > 3) {
											throw Error(`There is a problem with the transaction signing details. Please try again later or contact support.`);
										} else if (activeStep > 20) {
											throw Error(`There is a problem with the transaction signing details. Please try again later or contact support.`);
										}
										_MPCOperationalStepsInterface.mpcBulkSigningActiveStep = activeStep;
										_MPCOperationalStepsInterface.mpcBulkSigningSteps = steps;
										_MPCOperationalStepsInterface.mpcBulkSigningActiveStepText = `Signing Transaction ${activeStep} of ${steps}`;
									}

									_MPCSystemInterface = get(MPCSystemInterface);
									if (_MPCSystemInterface.signature.signingInProgress === false) {
										// protects against user not seeing the signing information, legal
										throw Error(`There is a problem with the transaction signing. Please try again later or contact support.`);
									}

									await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });
									await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
									await getSessionSettings();
									await tx.dashboardRecentTransactions({ clearCache: true });
									await this.getApprovals(true);
									const sign = await MPCTransactionSign(Number(item.transactionID), item.coldStorageID, '', keyPair);
									if (typeof sign === 'object' && sign !== null && 'status' in sign && sign && sign['status'] === 408) {
										// return sign as Response;
										return await this.approve({
											approve: _MPCSystemInterface.signature.multipleTransactionsApproved,
											transactionID: item.transactionID,
											approveID: item.id,
											action: eApprovalType.MPCSign,
											userTriggered: false,
											continuation: true,
											keyPair: keyPair,
											trustDevice: trustDevice,
											continuationOfSignature: true,
											approveObject: item
										});
									}
									if (sign === true) {
										_ApprovalsListStore = get(ApprovalsListStore);
										const isFinished = _ApprovalsListStore[approveID]?.details?.isFinished;
										const isCancelled = _ApprovalsListStore[approveID]?.details?.isCancelled;
										if (isMultipleTransactions && !isFinished && !isCancelled) {
											// return await this.approve(_MPCSystemInterface.signature.multipleTransactionsApproved, item.transactionID, item.id, eApprovalType.MPCSign);
											return await this.approve({
												approve: _MPCSystemInterface.signature.multipleTransactionsApproved,
												transactionID: item.transactionID,
												approveID: item.id,
												action: eApprovalType.MPCSign,
												userTriggered: false,
												continuation: true,
												keyPair: keyPair,
												trustDevice: trustDevice,
												approveObject: item
											});
										} else {
											await _HelloBar.open({ open: true, title: `Transaction Signed`, message: 'Transaction has been signed successfully.', type: 'success' });
											await MPCSystemInterfaceReset();
											await getSessionSettings();
											await tx.dashboardRecentTransactions({ clearCache: true });
											await this.getApprovals(true);
										}
									} else {
										await MPCSystemInterfaceReset();
										await cancelMPCSignature(item.transactionID, false);
										await this.getApprovals(true);
									}
								} else {
									_MPCSystemInterface.signature.importKeyNeeded = true;
									_MPCSystemInterface.signature.importSeekKey = item.coldStorageID;
									_MPCSystemInterface.signature.signingInProgress = false;
									_MPCSystemInterface.signature.signingStartedWaitingTransactionDetails = false;
									_MPCSystemInterface.signature.signingItem = item;
									await storeUpdate(MPCKeysImportMethodInterface, { trustDevice: false }, { replace: false });
									return await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });
								}
							} else if (mpcMultipleTransactionsSuccess) {
								await _HelloBar.open({ open: true, title: `Transaction Signed`, message: 'Transaction has been signed successfully.', type: 'success' });
								await MPCSystemInterfaceReset();
								await getSessionSettings();
								await tx.dashboardRecentTransactions({ clearCache: true });
								await this.getApprovals(true);
							} else {
								await _HelloBar.open({ open: true, title: `Transaction signing details not ready`, message: 'Please try again later.', type: 'error' });
								await MPCSystemInterfaceReset();
								await cancelMPCSignature(item.transactionID, false);
								return;
							}
						} else {
							throw Error('Transaction Signing Details Not Ready');
						}
					} catch (error) {
						_ApprovalsListStore = get(ApprovalsListStore);
						let allowCancelMPCSignature = true;
						if (_ApprovalsListStore[approveID]) {
							if (_ApprovalsListStore[approveID].details?.isCancelled || _ApprovalsListStore[approveID].details?.isFinished) {
								// await MPCSystemInterfaceReset();
								// await this.getApprovals(true);
								// return;
								allowCancelMPCSignature = false;
							} else {
								_ApprovalsListStore[approveID].details['isCancelled'] = true;
								await storeUpdate(ApprovalsListStore, _ApprovalsListStore, { replace: true });
							}
							_ApprovalsListStore[approveID].details['isCancelled'] = true;
							await storeUpdate(ApprovalsListStore, _ApprovalsListStore, { replace: true });
						} else {
							_ApprovalsListStore[approveID] = { id: approveID, details: { isCancelled: true } };
							await storeUpdate(ApprovalsListStore, _ApprovalsListStore, { replace: true });
						}

						await MPCSystemInterfaceReset();
						if (allowCancelMPCSignature) {
							await cancelMPCSignature(item.transactionID, false);
						}
						await this.getApprovals(true);
						// await _HelloBar.open({ open: true, title: `Approval Failed`, message: `${error}`, type: 'error', timeout: 7000 });
						const errorMessage = error instanceof Error ? error.message : String(error);
						let errorDetails = '';
						if (error instanceof Error) {
							errorDetails = {
								message: error.message,
								name: error.name,
								stack: error.stack, // This contains the full stack trace!
								// Custom properties if it's a custom error
								...(error as any)
							};
							errorDetails = JSON.stringify(errorDetails);
						}

						ErrorModalAdd({
							id: 'mpc-approval-error',
							title: 'Approval Failed',
							message: `${errorMessage}.`,
							details: errorDetails,
							trace: 'HDR service - L246',
							critical: false,
							onSubmit: () => {
								this.approve({
									approve: true,
									transactionID: item.transactionID,
									approveID: item.id,
									action: eApprovalType.MPCSign,
									userTriggered: true,
									approveObject: item
								});
							},
							submitText: 'Retry'
						});
						throw error;
					}
				} else if (!approve && action === eApprovalType.MPCSign) {
					await cancelTransaction(item.transactionID);
				}
			} else {
				if (approve) {
					const mpcRecoveryAdmin = new MPCRecoveryAdmin();
					await mpcRecoveryAdmin.startMPCRecoveryAdmin(postData.transactionID, item.recovery);
				} else {
					await cancelTransaction(postData.transactionID);
				}
			}
		} else {
			const postData = { approveID: approveID, transactionID: transactionID, approved: approve };
			const response = await fetch.POSTJSONSILENT('processTransactionApproval', postData);
			if (response.ok) {
				// const res = await response.json();
				let title = 'Transaction';
				if (action === eApprovalType.TransferRule) {
					title = 'Auto-Transfer Rule';
				}
				if (action === eApprovalType.Wallet) {
					title = 'New Wallet';
					await getAccounts({ cache: true, forceNewCache: true });
					await this.DashboardGroups.initGroups();
				}

				await _HelloBar.open({ open: true, title: `${title} ${approve ? 'Approved' : 'Rejected'}`, message: '', type: 'success' });
				await getSessionSettings();
				// await tx.dashboardRecentTransactions({ clearCache: true });
				await this.getApprovals(true);
			}
		}
	};
}

export class Navigation {
	navigationFull = storage.getCookie('navexp') ? true : false;
	permissions = get(permissions);
	accountInformation = get(accountInformation);
	constructor() {
		this.permissions = get(permissions);
		this.accountInformation = get(accountInformation);
	}
	mainMenus = {
		active: true,
		_groupactive: false,
		visibility: true,
		menus: [
			{ title: 'Dashboard', route: '/', icon: 'dashboard', visibility: true },
			// { title: 'Pay', route: '/pay', icon: 'bolt', visibility: this.permissions.payment },
			// { title: 'Transfer', route: '/transfer', icon: 'transfer', visibility: this.permissions.payment },
			{ title: 'Payments', route: '/payments', icon: 'bolt', visibility: this.permissions.payment }, // this.permissions.testingLevel === eTestingLevel.Alpha
			{ title: 'Stake', route: '/earn', icon: 'outline/coins', visibility: this.permissions.payment } // this.permissions.testingLevel === eTestingLevel.Alpha
			// {name: 'Backoffice', route: '/backoffice', icon: 'outline/api-app', visibility: true},

			// {name: 'Settings', route: '/settings', icon: 'outline/settings', visibility: true},
		] as UI.tabs[]
	};

	generalMenus = {
		active: false,
		_groupactive: false,
		visibility: true,
		menus: [
			{ title: 'Activity', route: '/activity', icon: 'outline/activity', visibility: this.permissions.activity },
			{ title: 'Request Payment', route: '/invoices', icon: 'outline/invoice', visibility: this.permissions.payment },
			{ title: 'Address Book', route: '/addressbook', icon: 'outline/address-book', visibility: this.permissions.recipients },
			{ title: 'Pending Approvals', route: '/approvals', icon: 'outline/user-check', visibility: true }
		] as UI.tabs[]
	};

	settingsMenus = {
		active: false,
		_groupactive: false,
		visibility: true,
		menus: [
			{ title: 'Personal', name: 'Personal', route: '/settings/personal/user', routeName: 'user', icon: 'outline/user-square' },
			{ title: 'Security', name: 'Security', route: '/settings/security/access', routeName: 'access', icon: 'outline/shield' },
			{ title: 'Users Control', name: 'Users', route: '/settings/users', routeName: 'users', icon: 'outline/users', visibility: this.permissions.users },
			{ title: 'Notifications', route: '/settings/notifications', routeName: 'notifications', icon: 'outline/notification' },
			{
				name: 'Wallets',
				title: 'Wallets',
				route: '/settings/accounts',
				routeName: 'accounts',
				icon: 'outline/wallet',
				visibility: this.permissions.accounts
			},
			{
				name: 'Integrations',
				title: 'Integrations',
				route: '/settings/integrations',
				routeName: 'integrations',
				icon: 'outline/api-app',
				visibility: this.permissions.accounts
			},
			{
				name: 'Auto Transfer Rules',

				title: 'Auto Transfer Rules',
				route: '/settings/transferrules',
				routeName: 'transferrules',
				icon: 'outline/arrows-split-2',
				visibility: this.permissions.accounts
			},
			{
				title: 'Fees Center',
				name: 'Gas',
				route: '/settings/gas',
				routeName: 'gas',
				icon: 'outline/gas-station',
				visibility: this.permissions.accounts
			},
			{
				title: 'Billing Information',
				route: '/settings/billing',
				routeName: 'billing',
				icon: 'outline/receipt',
				visibility: this.permissions.accounts
			},
			{
				title: 'Quickbooks',
				route: '/settings/quickbooks',
				routeName: 'quickbooks',
				icon: 'outline/book-2',
				visibility: this.permissions.accounts
			},

			
			{
				title: 'Processing Gateway',
				name: 'Gateway',
				route: '/settings/gateway',
				routeName: 'gateway',
				icon: 'outline/shopping-cart',
				visibility: this.permissions.isSuperUser
			}
		] as UI.tabs[]
	};

	backofficeMenus = {
		active: false,
		_groupactive: false,
		visibility: this.permissions.backoffice,
		menus: [
			{
				title: 'Reports',
				route: '/backoffice/reports',
				routeName: 'reports',
				icon: 'outline/chart-histogram',
				visibility: this.permissions.reports
			},
			{ title: 'Compliance', route: '/backoffice/users', routeName: 'users', icon: 'outline/file-invoice', visibility: this.permissions.backoffice_compliance },
			{ title: 'Accounts', route: '/backoffice/accounts', routeName: 'accounts', icon: 'outline/users', visibility: this.permissions.backoffice_accounts },
			{
				title: 'New Account',
				route: '/backoffice/newcustomer',
				routeName: 'newcustomer',
				icon: 'outline/user-plus',
				visibility: this.permissions.backoffice_accounts
			},
			{
				title: 'RSA Generate',
				route: '/backoffice/rsa',
				routeName: 'rsa',
				icon: 'outline/key',
				visibility: this.permissions.backoffice_superuser || this.accountInformation.uid === 14 || this.accountInformation.uid === 15 || this.accountInformation.uid === 37
			},
			{
				title: 'Playground',
				route: '/backoffice/playground',
				routeName: 'playground',
				icon: 'outline/sandbox',
				visibility: this.permissions.testingLevel === eTestingLevel.Alpha
			}
		] as UI.tabs[]
	};

	miningMenus = {
		active: false,
		_groupactive: false,
		visibility: this.permissions.backoffice_mining,
		menus: [
			{
				title: 'Assets Dashboard',
				route: '/mining/dashboard',
				routeName: 'mining',
				icon: 'outline/cpu',
				visibility: this.permissions.backoffice_mining
			},
			{
				title: 'Assets Management',
				route: '/mining/assets',
				routeName: 'assets',
				icon: 'outline/click',
				visibility: this.permissions.backoffice_mining
			},
			{
				title: 'Invoice',
				route: '/mining/invoice',
				routeName: 'invoice',
				icon: 'outline/credit-card-pay',
				visibility: this.permissions.invoices || this.permissions.payment
			},
			{
				title: 'Allocator',
				route: '/mining/allocator',
				routeName: 'allocator',
				icon: 'outline/credit-card-pay',
				visibility: this.permissions.payment
			},
			{
				title: 'Pool',
				route: '/mining/pool',
				routeName: 'pool',
				icon: 'outline/whale',
				visibility: this.permissions.backoffice_mining
			}
		] as UI.tabs[]
	};

	mobileBottomNavigation = {
		active: false,
		_groupactive: false,
		visibility: true,
		menus: [
			{ title: 'Dashboard', route: '/', icon: 'dashboard', visibility: true },
			{ title: 'Activity', route: '/activity', icon: 'outline/activity', visibility: this.permissions.activity },

			// { title: 'Pay', route: '/pay', icon: 'bolt', visibility: this.permissions.payment },
			// { title: 'Transfer', route: '/transfer', icon: 'transfer', visibility: this.permissions.payment },
			{ title: 'Payments', route: '/payments', icon: 'bolt', visibility: this.permissions.payment }, // this.permissions.testingLevel === eTestingLevel.Alpha
			{ title: 'Stake', route: '/earn', icon: 'outline/coins', visibility: this.permissions.payment } // this.permissions.testingLevel === eTestingLevel.Alpha
			// {name: 'Backoffice', route: '/backoffice', icon: 'outline/api-app', visibility: true},

			// { title: 'Settings', route: '/settings', icon: 'outline/settings', visibility: true }
		] as UI.tabs[]
	};

	// [
	// 	{
	// 		group: {
	// 			name: 'Account Settings',
	// 			tabs:
	// 		}
	// 	},
	// 	{
	// 		group: {
	// 			name: 'Address Book',
	// 			tabs: [
	// 				{ title: 'Recipients', route: '/settings/recipients', routeName: 'recipients', visibility: this.permissions.recipients, icon: 'payees', iconSize: 14 },
	// 				{ title: 'Customers', route: '/settings/customers', routeName: 'customers', visibility: this.permissions.recipients, icon: 'payees', iconSize: 14 }
	// 			]
	// 		}
	// 	},

	// ] as UI.tabs[];
}

export const navigationInterface = writable(new Navigation());

export const tempStore = writable({
	openWizard: false,
	startingType: 0
});
