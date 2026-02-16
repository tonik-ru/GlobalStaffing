import { eApprovalRuleType } from '$lib/services/misc/types';
import { writable, get } from 'svelte/store';
import clone from 'just-clone';
import fetch from '$lib/services/utilities/fetch';
import { accountInformation, storeUpdate, UpdateStore, authenticate, authenticateReset } from '$lib/services/utilities/stores';
import { switchUser } from '../Login/services';
import { ModalCreate } from '../modals/modalHandler';
import { RecurringModals } from '../modals/recurringModals';
import { getSessionSettings } from '$lib/main-shared';
import { Validate } from '$lib/services/utilities/validate';
import { number } from '$lib/services/utilities/format';
import { makeCredential, makeCredentialOptions, createBiometric, assertionOptions, makeAssertion, getBiometric, makeAssertionPayload } from '$lib/services/misc/biometrics';
import { goto } from '$app/navigation';
import { getCredentials } from '$lib/components/Login/services';
import { eStatus } from '$lib/services/misc/types';
import Storage from '$lib/services/utilities/storage';

const updateStore = new UpdateStore();
const modal = new ModalCreate();
const recurringModals = new RecurringModals();
const storage = new Storage();

class SettingsMethods {
	states = {
		authenticate: false,
		deviceInvalidated: false,
		inlineEditUser: {} as UserViewPermissions,
		userRemoved: false,
		emailInvite: false,
		userInvite: false,
		saveReplenish: false,
		resetQbCache: false,
		saveSuccess: false,
		payeesRestrict: false,
		approvalForm: false,
		approvalEdit: false,
		saveMerchantSettings: false,
		removeQB: false,
		loadingTransactions: false
	};

	objects = {
		qburl: {} as tGetQBUrlResult,
		approval: {} as Settings.Security.approvalRule
	};

	data = {
		devices: [] as any[],
		users: {
			users: [] as UserViewPermissions[],
			invites: [] as InviteView[]
		},
		userData: {} as UserViewPermissions,
		loggedUser: {} as iUserView1 & { status?: eStatus; emailCode?: string },
		authentication: {},
		customer: {} as iCustomerView3,
		initialCustomerData: {} as iCustomerView3,
		activities: [] as any[],
		transactionFees: [] as any[],
		transactions: [] as any[],
		profiles: [] as any[],
		notifications: {} as any,
		lookup: undefined as any,
		passwordObj: {
			userID: 0,
			passwordOld: '',
			passwordNew: '',
			confirmPassword: '',
			forceReset: false,
			authentication: {}
		},
		pinObj: {
			pinOld: null,
			pinNew: null,
			pinConfirm: null,
			authentication: {}
		},
		approvalRules: {} as Settings.Security.getApprovalRulesResult,
		approvalsTriggerBy: [] as any[],
		gateway: undefined as any,
		singleTransaction: null as any,
		transactionID: null,
		changeMasterUserID: undefined
	};

	modal = {
		open: false,
		error: false,
		name: '',
		title: '',
		text: '',
		type: '' as '' | 'form' | 'iframe' | 'success' | 'warning' | 'error' | 'crystal' | 'full' | 'page' | 'message' | 'noaction' | undefined,
		ask: false,
		onSubmit: () => {},
		changeMaster: false,
		removePin: false
	};

	gateway = {
		authenticate: false,
		authentication: {} as iUserAuthenticationInput,
		key: 'xxxx',
		secret: 'xxxx'
	};
}

export const SettingsInterface = writable(new SettingsMethods());

export const newBiometrics = async () => {
	if (typeof window === 'undefined') return;
	let r;
	if (window.PublicKeyCredential) {
		const mcOptions = await makeCredentialOptions({ attType: 'none', authType: '', userVerification: 'preferred' });
		// const mcOptions = await makeCredentialOptions({ attType: 'direct', authType: 'platform', userVerification: 'required' });
		const biometric = await createBiometric(mcOptions);
		if (biometric && biometric.id) {
			console.log(biometric);
			const mcCredential = await makeCredential(biometric);
			r = mcCredential;
		}
	} else {
		r = undefined;
	}
	return r;
};

export const checkBiometrics = async (triggerMakeAssertion = true) => {
	const assertOptions = await assertionOptions();
	const getBiometrics = await getBiometric(assertOptions);
	let r;
	if (triggerMakeAssertion) {
		r = await makeAssertion(assertOptions, getBiometrics);
	} else {
		r = await makeAssertionPayload(assertOptions, getBiometrics);
	}
	return r;
};

class AccessMethods {
	passkey = [] as tGetCredentials[];
}

export const AccessInterface = writable(new AccessMethods());

export class Settings {
	getSettingsData = async (forceNewCache?: boolean, cacheMaxAgeSeconds: number = 60 * 30) => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POSTJSONSILENT('getSettingsData', {}, { cache: true, cacheMaxAgeSeconds: cacheMaxAgeSeconds, forceNewCache: forceNewCache ? true : false });

		let r: Settings.getSettingsDataResult = {} as Settings.getSettingsDataResult;
		if (response.ok) {
			r = await response.json();
			_SettingsInterface.data.customer = r.customer;
			_SettingsInterface.data.loggedUser = r.user;
			_SettingsInterface.data.initialCustomerData = new SettingsMethods().data.customer;
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
		return r;
	};

	getEventLog = async (userID?: number, fromDt?: string | Date, toDt?: string | Date) => {
		const _SettingsInterface = get(SettingsInterface);

		const response = await fetch.POSTJSONSILENT('getEventLog', { userID, fromDt, toDt }, { cache: true, cacheMaxAgeSeconds: 60 });
		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.activities = res;
			await storeUpdate(SettingsInterface, _SettingsInterface);
			return res;
		}
	};

	getDevices = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POST('getDevices', {}, false, { cache: true, cacheMaxAgeSeconds: 300 });

		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.devices = res.reverse(); // reverse for newest first
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	saveDevices = async (device: any) => {
		const response = await fetch.POST('saveDevices', { ids: device.id, name: device.deviceName }, false);
		if (response.ok) {
			const res = await response;
			// it has no response
		}
	};

	invalidateDevice = async (device: any) => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POST('usersInvalidateDevice', { ids: device.id }, false);
		if (response.ok) {
			//   let res =  await response;
			_SettingsInterface.states.deviceInvalidated = true;
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	getNotifications = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POST('getNotifications');
		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.notifications = res;
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	saveNotifications = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const notification = _SettingsInterface.data.notifications ? _SettingsInterface.data.notifications : {};
		const userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};

		//TODO: don't submit if authentication (twoFA, pin, email etc) has no value
		const response = await fetch.POSTJSON('saveNotifications', { notification, authentication: userAuth });

		if (response.ok) {
			const res = await response.json();
			if (res.authentication && !res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
			} else {
				// success here
				_SettingsInterface.data.authentication = {};
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal.open = true;
				_SettingsInterface.modal.text = 'Notification settings saved successfully';
				_SettingsInterface.modal.type = 'success';
			}
		} else {
			// overlapping with other error modal
			// let res = await response.json();
			// _SettingsInterface.modal.text = res.errors[0].Value;
			// _SettingsInterface.modal.type = 'error';
			// _SettingsInterface.modal.open = true;
		}
		await storeUpdate(SettingsInterface, _SettingsInterface);
	};

	/*
	 * sometimes we need to use the store value
	 * so we can pass only true to use alreayd binded value
	 * like this saveCustomer(true)
	 * and for passing customer object saveCustomer(false, customer)
	 */
	saveCustomer = async (store_data = false, customer?: any, history?: boolean) => {
		const _SettingsInterface = get(SettingsInterface);
		if (store_data) {
			customer = _SettingsInterface.data.customer;
		}
		const _authenticate = get(authenticate);
		const authentication = _authenticate.payload;
		const response = await fetch.POSTJSON('saveCustomer', { customer, authentication });
		if (!response.ok) return;
		const res: { authentication?: iUserAuthenticationResult; errors?: tDataItems } = await response.json().catch(() => ({}));
		if (res?.authentication && !res.authentication.success) {
			_authenticate.open = true;
			_authenticate.response = res.authentication;
			_authenticate.OnSubmitRun = async () => await this.saveCustomer(true, undefined, history);
			await storeUpdate(authenticate, _authenticate);
			return;
		}
		await authenticateReset();
		await recurringModals.hellobar_success({ open: true, type: 'success', message: 'Billing information saved successfully' });
		await this.getSettingsData(true);
	};

	saveCustomerSilent = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const customer = _SettingsInterface.data.customer;
		const response = await fetch.POSTJSON('saveCustomer', { customer: customer });
		if (response.ok) {
			this.getSettingsData(true);
		}
	};

	resetQBCache = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POST('resetQbCache');
		if (response.ok) {
			_SettingsInterface.states.resetQbCache = true;
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	qbGetToken = async () => {
		await this.saveCustomerSilent();
		await this.getLookupData();
		const _SettingsInterface = get(SettingsInterface);
		window.open(_SettingsInterface.objects.qburl.qbPrivateURL as string, '_blank');
	};

	getLookupData = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const customer = _SettingsInterface.data.customer; // needed for getting QB url
		const response = await fetch.POST('settingsGetLookupData');
		const QBresponse = await fetch.POSTJSONSILENT('GetQBUrl', customer);

		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.lookup = res;
		}

		if (QBresponse.ok) {
			const res = await QBresponse.json();
			_SettingsInterface.objects.qburl = res;
		}

		await storeUpdate(SettingsInterface, _SettingsInterface);
	};

	addQBCategory = async (category: string) => {
		const catObj = {
			categoryType: 4,
			accountType: 10,
			privateCategory: true,
			publicCategory: false,
			name: category
		};

		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POSTJSON('newQBcategory', catObj);

		if (response.ok) {
			const res = await response.json();
			// _SettingsInterface.data.transactionFees = res;
			// updateStore.store = SettingsInterface;
			// updateStore.value = _SettingsInterface;
		}
	};

	remvoveQB = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POST('delinkQB');

		if (response.ok) {
			// let res =  await response.json();
			_SettingsInterface.states.removeQB = true;
			await storeUpdate(SettingsInterface, _SettingsInterface);
			window.location.reload();
		}
	};

	saveAccountingID = async () => {
		const _SettingsInterface = get(SettingsInterface);
		if (_SettingsInterface.data.customer.accountingInvoiceToAccountID) {
			const response = await fetch.POST(
				'SaveAccountingInvoiceToAccountID',
				{
					accountID: _SettingsInterface.data.customer.accountingInvoiceToAccountID
				},
				false
			);
			if (response.ok) {
				/* empty */
			}
		}
	};
	modalClose = async () => {
		const _SettingsInterface = get(SettingsInterface);
		_SettingsInterface.modal = new SettingsMethods().modal;
		_SettingsInterface.states.authenticate = false;
		_SettingsInterface.data.authentication = new SettingsMethods().data.authentication;

		await storeUpdate(SettingsInterface, _SettingsInterface);
	};
}

export class UserSettings {
	getUsers = async () => {
		const _SettingsInterface = get(SettingsInterface);

		const response = await fetch.POSTJSONSILENT('getUsers', { users: true, invites: true });
		if (response.ok) {
			const res = (await response.json()) as getUsersResult;
			_SettingsInterface.data.users = res;
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	openUser = async (type: number, user?: any) => {
		const _SettingsInterface = get(SettingsInterface);
		_SettingsInterface.modal.open = true;
		if (type == 1) {
			const permissions =
				_SettingsInterface.data.users.users?.[0].Permissions.map((user: Permission) => {
					return {
						id: user.id,
						value: false,
						label: user.label,
						toolTip: user.toolTip
					};
				}) ?? [];
			_SettingsInterface.data.userData = { Permissions: permissions } as UserViewPermissions;
			debugger;
			_SettingsInterface.modal.name = 'inviteUserModal';
			_SettingsInterface.modal.title = 'Invite User';
		} else {
			_SettingsInterface.data.userData = user;
			_SettingsInterface.modal.name = 'EditUserModal';
			_SettingsInterface.modal.title = 'Edit User';
		}
		await storeUpdate(SettingsInterface, _SettingsInterface);
	};

	saveUser = async (modalName: string, userData?: UserViewPermissions) => {
		const _SettingsInterface = get(SettingsInterface);

		if (modalName == 'EditUserModal' || modalName == 'inviteUserModal') {
			if (userData) {
				_SettingsInterface.data.userData = userData;
				_SettingsInterface.modal.name = modalName;
			}
			const _userData = _SettingsInterface.data.userData;
			const _userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};

			_userData.status = modalName == 'EditUserModal' ? 3 : 2;
			if (modalName == 'inviteUserModal') {
				const valid = await Validate('inviteUser');
				if (!valid) return;
				_userData.id = -1;
			}

			const response = await fetch.POSTJSON('SaveUser', { user: _userData, authentication: _userAuth });
			if (response.ok) {
				const res = await response.json();

				if (res.authentication && !res.authentication.success) {
					_SettingsInterface.data.authentication = res.authentication;
					_SettingsInterface.states.authenticate = true;
				} else {
					_SettingsInterface.data.authentication = {};
					_SettingsInterface.states.authenticate = false;
					_SettingsInterface.states.inlineEditUser = {} as UserViewPermissions;
					_SettingsInterface.modal = new SettingsMethods().modal;
					// _SettingsInterface.states.saveSuccess = true;
					recurringModals.hellobar_success({ open: true, type: 'success', title: 'User Saved Successfully' });
					this.getUsers();
				}
				await storeUpdate(SettingsInterface, _SettingsInterface);
			}
		}
		// handling other modals api calls those are coming from Users
		if (modalName == 'Reset2FA') {
			this.reset2FA(_SettingsInterface.data.userData);
		}
		if (modalName == 'RemoveInvite') {
			const inviteUser: InviteView = { ...userData } as InviteView;
			this.removeInvite(inviteUser);
		}
		if (modalName == 'RemoveUser') {
			this.removeUser();
		}
		if (modalName == 'RestrictPayeesModal') {
			let ids;
			ids = _SettingsInterface.data.profiles.filter((item: any) => item.selected == true);
			ids = ids.map((item: any) => item.id);
			this.saveUserProfiles(ids);
		}
		if (modalName == 'PasswordChangeModal') {
			this.changePassword();
		}
	};

	saveEmailSecret = async () => {
		const _SettingsInterface = get(SettingsInterface);
		_SettingsInterface.data.loggedUser.status = 3;
		const response = await fetch.POSTJSON('saveEmailSecurityCode', {
			emailCode: _SettingsInterface.data.loggedUser.emailCode,
			authentication: _SettingsInterface.data.authentication
		});
		if (response.ok) {
			const res = await response.json();

			if (res.authentication && !res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
				_SettingsInterface.modal.name = 'saveEmailSecret';
			} else {
				_SettingsInterface.data.authentication = {};
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = new SettingsMethods().modal;
				// _SettingsInterface.states.saveSuccess = true;
				recurringModals.hellobar_success({ open: true, type: 'success', title: 'Saved Successfully' });
			}
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	removeUser = async (user?: any, removeAll = false, askModal = false) => {
		const _SettingsInterface = get(SettingsInterface);
		const userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
		let _user;

		if (user) {
			_user = user;
			_SettingsInterface.data.userData = user;
		} else {
			_user = _SettingsInterface.data.userData;
		}
		_user.status = 4;
		if (removeAll) _user.deleteAll = true;

		if (askModal) {
			_SettingsInterface.modal.ask = true;
			_SettingsInterface.modal.title = 'Remove User';
			_SettingsInterface.modal.name = 'RemoveUser';
			_SettingsInterface.modal.text = 'Are you sure you want to remove your account?';
			_SettingsInterface.modal.onSubmit = () => this.removeUser(user, removeAll);
			await storeUpdate(SettingsInterface, _SettingsInterface);
			return;
		} else {
			_SettingsInterface.modal.ask = false;
		}

		const response = await fetch.POSTJSON('saveUser', { user: _user, authentication: userAuth });
		if (response.ok) {
			const res = await response.json();

			if (res.authentication && !res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
			} else {
				_SettingsInterface.data.authentication = {};
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = new SettingsMethods().modal;
				this.getUsers();
			}
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	modalClose = async (auth: boolean) => {
		const _SettingsInterface = get(SettingsInterface);
		if (auth) {
			_SettingsInterface.states.authenticate = false;
			_SettingsInterface.data.authentication = new SettingsMethods().data.authentication;
		} else {
			_SettingsInterface.modal = new SettingsMethods().modal;
			_SettingsInterface.data.passwordObj = new SettingsMethods().data.passwordObj;
		}
		await storeUpdate(SettingsInterface, _SettingsInterface);
	};

	emailInvite = async (userID: string | number) => {
		const _SettingsInterface = get(SettingsInterface);

		const response = await fetch.POSTJSON('sendInvite', userID);
		if (response.ok) {
			_SettingsInterface.states.emailInvite = true;
			await storeUpdate(SettingsInterface, _SettingsInterface);

			// no need to return anything, just update the store and show a modal
		}
	};

	removeInvite = async (user: InviteView & { status?: number; inviteID?: number }) => {
		const _SettingsInterface = get(SettingsInterface);
		let _user;
		if (user && user.id) {
			user.status = 4; // for delete
			user.inviteID = user.id;
			user.id = -1;
			_user = user;
			_SettingsInterface.data.userData = _user as UserViewPermissions;
		} else {
			_user = _SettingsInterface.data.userData;
		}

		const userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
		const response = await fetch.POSTJSON('SaveUser', { user: _user, authentication: userAuth });
		if (response.ok) {
			const res = await response.json();
			if (!res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
				_SettingsInterface.modal.name = 'RemoveInvite';
			} else {
				_SettingsInterface.data.authentication = {};
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = new SettingsMethods().modal;
				_SettingsInterface.states.userRemoved = true;
				recurringModals.hellobar_success({ open: true, type: 'success', title: 'Invite Removed' });
				this.getUsers();
			}
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	reset2FA = async (user?: any) => {
		const _SettingsInterface = get(SettingsInterface);
		const userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
		const id = user ? user.id : '-1';

		if (user && user.id) {
			_SettingsInterface.data.userData = user;
		}

		const response = await fetch.POSTJSON('reset2fa', { userID: id, authentication: userAuth });
		if (response.ok) {
			const res = await response.json();

			if (res.authentication && !res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
				_SettingsInterface.modal.open = true;
				_SettingsInterface.modal.name = 'Reset2FA';
			} else {
				_SettingsInterface.data.authentication = {};
				_SettingsInterface.states.authenticate = false;
				const userInfo = user ?? get(accountInformation);
				modal.modalOpen = true;
				modal.modalKind = 'success';
				modal.modalTitle = 'Two-Factor Authentication Reset Link Sent';
				modal.modalText = `Reset link was sent to ${userInfo.emailAddress || 'your inbox'}. `;
				modal.create();

				// INVALIDATE the login only if user is the current user. id = -1 means current user
				// if (id === '-1') {
				// 	switchUser(); // method from login services
				// }
			}
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	getCredentials = async () => {
		const credentials = (await getCredentials()) as tGetCredentials[];
		await storeUpdate(AccessInterface, { passkey: credentials } as AccessMethods);
		return credentials;
	};

	removeCredential = async (id) => {
		const response = await fetch.POSTJSON('updateCredentials', { id: id, name: '' });
		if (response.ok) {
			const res = await response.json();
			const credentials = await this.getCredentials();
			if (!credentials || credentials?.length === 0) {
				const _accountInformation = get(accountInformation);
				storage.remove(`pk_used-${_accountInformation.uid}`);
				storage.deleteCookie(`pk_used-${_accountInformation.uid}`);
			}
		}
	};

	changePassword = async (openModal = false) => {
		const _SettingsInterface = get(SettingsInterface);
		if (openModal) {
			const userInfo = get(accountInformation);
			_SettingsInterface.modal.name = 'changePassword';
			_SettingsInterface.modal.title = 'Change Password';
			_SettingsInterface.data.passwordObj = new SettingsMethods().data.passwordObj;
			_SettingsInterface.data.passwordObj.userID = userInfo.uid;
			_SettingsInterface.modal.open = true;
			_SettingsInterface.data.pinObj = new SettingsMethods().data.pinObj;

			await storeUpdate(SettingsInterface, _SettingsInterface);
			return;
		}
		const userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
		_SettingsInterface.data.passwordObj.authentication = userAuth;

		const response = await fetch.POSTJSON('changePassword', _SettingsInterface.data.passwordObj);
		if (response.ok) {
			const res = await response.json();

			if (!res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
			} else {
				_SettingsInterface.data.authentication = {};
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = new SettingsMethods().modal;
				_SettingsInterface.data.passwordObj = new SettingsMethods().data.passwordObj;

				modal.modalOpen = true;
				modal.modalKind = 'success';
				modal.modalTitle = 'Password Reset Successfully';
				modal.modalText = `Your password was changed successfully and will be required on your next login.`;
				modal.create();
			}
		}
		await storeUpdate(SettingsInterface, _SettingsInterface);
	};

	adminChangePassword = async (user: any) => {
		const id = user ? user.id : '-1';
		const pass = {
			userID: id
		};
		const response = await fetch.POSTJSON('changePassword', pass);
		if (response.ok) {
			modal.modalOpen = true;
			modal.modalKind = 'success';
			modal.modalTitle = 'Password Reset Link Sent';
			modal.modalText = `Link to reset user password was sent to ${user.emailAddress || 'your inbox'}. `;
			modal.create();
		}
	};

	changePin = async (initiate = false, remove = false) => {
		const _SettingsInterface = get(SettingsInterface);

		if (initiate) {
			_SettingsInterface.modal.open = true;
			_SettingsInterface.modal.name = 'changePin';
			_SettingsInterface.modal.title = 'Change PIN';

			if (remove && _SettingsInterface.data.loggedUser.pinExists) {
				_SettingsInterface.modal.removePin = true;
			}

			await storeUpdate(SettingsInterface, _SettingsInterface);
			return;
		}

		const userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
		_SettingsInterface.data.pinObj.authentication = userAuth;

		const response = await fetch.POSTJSON('resetPin', _SettingsInterface.data.pinObj);
		if (response.ok) {
			const res = await response.json();

			if (!res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
				_SettingsInterface.modal.open = true;
				_SettingsInterface.modal.name = 'changePin';
			} else {
				if (_SettingsInterface.data.pinObj.pinOld && !_SettingsInterface.data.pinObj.pinNew) {
					// has old pin but no new pin and request status 200 which means pin removed
					_SettingsInterface.data.loggedUser.pinExists = false;
				}

				_SettingsInterface.data.authentication = {};
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = new SettingsMethods().modal;
				_SettingsInterface.data.pinObj = new SettingsMethods().data.pinObj;
				modal.modalOpen = true;
				modal.modalKind = 'success';
				modal.modalTitle = 'PIN Changed Successful';
				modal.create();
			}
			await storeUpdate(SettingsInterface, _SettingsInterface);
			// return res;
		}
	};

	closeChangePin = async () => {
		const _SettingsInterface = get(SettingsInterface);
		_SettingsInterface.modal = new SettingsMethods().modal;
		_SettingsInterface.data.pinObj = new SettingsMethods().data.pinObj;
		await storeUpdate(SettingsInterface, _SettingsInterface);
	};

	resetQuestions = async (user?: any) => {
		const _SettingsInterface = get(SettingsInterface);
		const userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
		const userID = user ? user.id : '-1';
		const response = await fetch.POSTJSON('resetQuestions', { userID: userID, authentication: userAuth });
		if (response.ok) {
			const res = await response.json();

			if (res.authentication && !res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
				_SettingsInterface.modal.open = true;
				_SettingsInterface.modal.name = 'resetQuestions';
			} else {
				_SettingsInterface.data.authentication = {};
				_SettingsInterface.states.authenticate = false;
				const userInfo = user ?? get(accountInformation);
				modal.modalOpen = true;
				modal.modalKind = 'success';
				modal.modalTitle = 'Secret Questions Reset Link Sent';
				modal.modalText = `Link to reset your secret questions was sent to ${userInfo.emailAddress || 'your inbox'}. `;
				modal.create();
			}
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	getUserProfiles = async (user: any) => {
		const _SettingsInterface = get(SettingsInterface);
		_SettingsInterface.data.userData = user;

		const response = await fetch.POSTJSON('getUserProfiles', user.id);
		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.modal.open = true;
			_SettingsInterface.modal.name = 'RestrictPayeesModal';
			_SettingsInterface.modal.title = `Restrict Payees for ${user.username}`;
			_SettingsInterface.data.profiles = res;

			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	saveUserProfiles = async (ids: string[] | number[]) => {
		const _SettingsInterface = get(SettingsInterface);
		const userID = _SettingsInterface.data.userData.id;

		const response = await fetch.POSTJSON('saveUserProfiles', { userID, ids });
		if (response.ok) {
			// _SettingsInterface.modal = new SettingsMethods().modal;
			// _SettingsInterface.states.saveSuccess = true;
			// storeUpdate(SettingsInterface, _SettingsInterface);
			recurringModals.hellobar_success({ open: true, type: 'success', title: 'Saved Successfully' });
		}
	};

	changeMasterUser = async (askModal = false) => {
		const _SettingsInterface = get(SettingsInterface);
		if (askModal) {
			_SettingsInterface.modal.changeMaster = true;
			await storeUpdate(SettingsInterface, _SettingsInterface);
			return;
		} else {
			_SettingsInterface.modal.changeMaster = false;
		}

		if (_SettingsInterface.data.changeMasterUserID && _SettingsInterface.data.changeMasterUserID != -1) {
			const response = await fetch.POSTJSON('saveCustomerMaster', _SettingsInterface.data.changeMasterUserID);

			if (response.ok) {
				modal.modalOpen = true;
				modal.modalKind = 'success';
				modal.modalTitle = 'Master User Changed Successfully';
				modal.create();
			}
		}
		await storeUpdate(SettingsInterface, _SettingsInterface);
		await getSessionSettings();
	};
}

export class Approvals {
	getRulesData = async () => {
		const _SettingsInterface = get(SettingsInterface);

		const response = await fetch.POSTJSON('getApprovalRules', {}, { cache: true, cacheMaxAgeSeconds: 1 });
		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.approvalRules = res;
			_SettingsInterface.data.approvalsTriggerBy = res.users;
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	editApproval = async (approval = {} as Settings.Security.approvalRule) => {
		const _SettingsInterface = get(SettingsInterface);
		if (Object.keys(approval).length !== 0) {
			_SettingsInterface.states.approvalEdit = true;
			_SettingsInterface.objects.approval = approval;
		} else {
			_SettingsInterface.objects.approval = {
				ToType: 0,
				DayInterval: 1,
				AmountFiat: 0,
				ID: 0,
				status: eStatus.Existing,
				FromAccountID: 0,
				ToID: 0
			} as Settings.Security.approvalRule;
		}

		_SettingsInterface.states.approvalForm = true;

		await storeUpdate(SettingsInterface, _SettingsInterface);
	};

	resetUsers = async () => {
		const _SettingsInterface = get(SettingsInterface);
		// if (_SettingsInterface.objects.approval) {
		// 	if (_SettingsInterface.objects.approval.ApproveBy1a == undefined || _SettingsInterface.objects.approval.ApproveBy1a == 0) {
		// 		_SettingsInterface.objects.approval.ApproveBy2a = 0;
		// 		_SettingsInterface.objects.approval.ApproveBy3 = 0;
		// 		_SettingsInterface.objects.approval.ApproveBy4 = 0;
		// 		_SettingsInterface.objects.approval.ApproveBy5 = 0;
		// 	} else if (_SettingsInterface.objects.approval.ApproveBy2a == 0) {
		// 		_SettingsInterface.objects.approval.ApproveBy3 = 0;
		// 		_SettingsInterface.objects.approval.ApproveBy4 = 0;
		// 		_SettingsInterface.objects.approval.ApproveBy5 = 0;
		// 	} else if (_SettingsInterface.objects.approval.ApproveBy3 == 0) {
		// 		_SettingsInterface.objects.approval.ApproveBy4 = 0;
		// 		_SettingsInterface.objects.approval.ApproveBy5 = 0;
		// 	}
		// }
		await storeUpdate(SettingsInterface, _SettingsInterface);
	};

	saveRulesData = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const editMode = _SettingsInterface.objects.approval.ID > 0;

		// look for existing rules of which only single can exist and reject save
		const walletRules = _SettingsInterface.data?.approvalRules?.rules?.filter((rule) => rule.RuleType === eApprovalRuleType.Wallet) ?? [];
		const transferRules = _SettingsInterface.data?.approvalRules?.rules?.filter((rule) => rule.RuleType === eApprovalRuleType.TransferRule) ?? [];

		if (!editMode) {
			if (walletRules.length && _SettingsInterface.objects.approval.RuleType === eApprovalRuleType.Wallet) {
				return recurringModals.hellobar_error({ open: true, type: 'error', message: 'Wallet creation approval rule already exists. Only one of this type is allowed.' });
			} else if (transferRules.length && _SettingsInterface.objects.approval.RuleType === eApprovalRuleType.TransferRule) {
				return recurringModals.hellobar_error({ open: true, type: 'error', message: 'Auto-transfer creation approval rule already exists. Only one of this type is allowed.' });
			}
		}

		if (editMode) {
			_SettingsInterface.objects.approval.status = 3; // updated status
		} else {
			_SettingsInterface.objects.approval.ID = 0;
			_SettingsInterface.objects.approval.status = 2; // new added status
		}
		// required to parse due to text type
		if (typeof _SettingsInterface.objects.approval.AmountFiat == 'string') {
			_SettingsInterface.objects.approval.AmountFiat = number(_SettingsInterface.objects.approval.AmountFiat);
		}
		const response = await fetch.POST('saveApprovalRules', _SettingsInterface.objects.approval, false);
		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.states.approvalForm = false;
			_SettingsInterface.states.approvalEdit = false;
			// refreshRules();
			await storeUpdate(SettingsInterface, _SettingsInterface);
			await recurringModals.hellobar_success({ open: true, type: 'success', title: 'Approval Rule Saved' });
			await this.getRulesData();
		}
	};
}

export class Billing {
	getTransactionFees = async () => {
		const _SettingsInterface = get(SettingsInterface);
		_SettingsInterface.states.loadingTransactions = true;
		await storeUpdate(SettingsInterface, _SettingsInterface);

		const response = await fetch.POST('getTransactionFees', {}, false, { cache: true, cacheMaxAgeSeconds: 60 });

		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.transactionFees = res.terms;
			_SettingsInterface.data.transactions = res.transactions;
		}
		_SettingsInterface.states.loadingTransactions = false;
		await storeUpdate(SettingsInterface, _SettingsInterface);
	};

	getTransactionFeeDetails = async (event: any) => {
		if (!event) return;
		const _SettingsInterface = get(SettingsInterface);

		const fullTR = event.fullTR;
		const transactionID = fullTR.querySelector('#transactionID').textContent;

		if (transactionID) {
			const response = await fetch.POSTJSON('getTransactionFeeDetails', transactionID, { cache: true, cacheMaxAgeSeconds: 60 * 3 });

			if (response.ok) {
				const res = await response.json();
				_SettingsInterface.data.transactionID = transactionID;
				_SettingsInterface.data.singleTransaction = res;
				await storeUpdate(SettingsInterface, _SettingsInterface);
			}
		}
	};

	clearTransactionID = async () => {
		const _SettingsInterface = get(SettingsInterface);
		_SettingsInterface.data.transactionID = null;
		_SettingsInterface.data.singleTransaction = null;
		await storeUpdate(SettingsInterface, _SettingsInterface);
	};

	openModal = async (modalName: string) => {
		const _SettingsInterface = get(SettingsInterface);
		if (modalName) {
			_SettingsInterface.modal.open = true;
			_SettingsInterface.modal.name = modalName;
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};
	saveReplenishAmount = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const replenishAmount = _SettingsInterface.data.customer.feeReplenishAmount;
		const response = await fetch.POSTJSON('saveReplenishAmount', replenishAmount);

		if (response.ok) {
			const res = await response;
			_SettingsInterface.states.saveReplenish = true;
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	saveReplenishFeeAmount = async (amount: number, fromAccountID: number, fromAccountBalanceFiat: number) => {
		const valid = await Validate('replenishModal');
		if (!valid || !amount || !fromAccountID) return;

		if (fromAccountBalanceFiat < amount) {
			await recurringModals.notEnoughFundsToProceed();
			return;
		}

		const _SettingsInterface = get(SettingsInterface);
		const payload: ReplenishFeeAccountInput = { replenishAmount: amount, fromAccountID };
		const response = await fetch.POSTJSON('replenishFeeAccount', payload);

		if (response.ok) {
			_SettingsInterface.states.saveReplenish = true;
		} else {
			const res = await response.json();
			_SettingsInterface.modal.text = res[0].Value;
			_SettingsInterface.modal.type = 'error';
			_SettingsInterface.modal.open = true;
			_SettingsInterface.modal.error = true;
		}

		await storeUpdate(SettingsInterface, _SettingsInterface);
	};

	saveReplenishGasAmount = async (amount: number, fromAccountID: number, fromAccountBalanceFiat: number, dedicatedGasWallet: string) => {
		const valid = await Validate('replenishGasModal');
		if (!valid || !amount || !fromAccountID || !dedicatedGasWallet) return;

		if (fromAccountBalanceFiat < amount) {
			await recurringModals.notEnoughFundsToProceed();
			return;
		}

		const _SettingsInterface = get(SettingsInterface);
		const payload: ReplenishFeeAccountInput = { replenishAmount: amount, fromAccountID, dedicatedGasWallet };
		const response = await fetch.POSTJSON('replenishFeeAccount', payload);

		if (response.ok) {
			_SettingsInterface.states.saveReplenish = true;
		} else {
			const res = await response.json();
			_SettingsInterface.modal.text = res[0].Value;
			_SettingsInterface.modal.type = 'error';
			_SettingsInterface.modal.open = true;
			_SettingsInterface.modal.error = true;
		}

		await storeUpdate(SettingsInterface, _SettingsInterface);
	};

	getMerchantSettings = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POST('getMerchantSettings');

		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.gateway = res.Settings;
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	saveMerchantSettings = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POSTJSON('saveMerchantSettings', _SettingsInterface.data.gateway);

		if (response.ok) {
			_SettingsInterface.states.saveMerchantSettings = true;
			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};

	generateMerchantAPI = async (authenticated = false) => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POSTJSON('generateMerchantAPI', { authentication: _SettingsInterface.gateway.authentication });

		if (response.ok) {
			const res = await response.json();
			if (res.authentication?.success) {
				_SettingsInterface.gateway.authenticate = false;
				_SettingsInterface.gateway.authentication = {} as iUserAuthenticationInput;
				_SettingsInterface.gateway.key = res.apikey;
				_SettingsInterface.gateway.secret = res.secretKey;
			} else {
				_SettingsInterface.gateway.authenticate = true;
				_SettingsInterface.gateway.authentication = res.authentication;
			}

			await storeUpdate(SettingsInterface, _SettingsInterface);
		}
	};
}

class AccountControlMethods {
	accountDelete = {
		open: false,
		reason: '',
		balanceGroups: [] as Array<tGetCoinBalancesObject>,
		availableNetworks: []
	};
}
export const AccountControlInterface = writable(new AccountControlMethods());
export const prepareAccountDelete = async () => {
	const _AccountControl = new AccountControl();
	_AccountControl.getCoinBalances();
	await storeUpdate(AccountControlInterface, { 'accountDelete.open': true }, { replace: false });
};
export const removeAccount = async (confirmed = false) => {
	if (!confirmed) {
		recurringModals.confirmAction({
			title: 'Are You Sure You Want To Delete Your Account?',
			text: 'By proceeding, you are confirming that you have entered the correct wallet addresses for each coin and that they are on the correct networks. This action cannot be undone.',
			OnSubmitRun: async () => await removeAccount(true)
		});
		return;
	} else {
		const _AccountControlInterface = get(AccountControlInterface);
		const coins = _AccountControlInterface.accountDelete.balanceGroups;
		const reason = _AccountControlInterface.accountDelete.reason;
		const _authenticate = get(authenticate);
		const authentication = _authenticate.payload;
		const response = await fetch.POSTJSON('dustAccounts', { coins, authentication, reason });
		if (response.ok) {
			const res: { authentication: iUserAuthenticationResult; errors: tDataItems } = await response.json();
			if (res && res.authentication) {
				if (res.authentication.success) {
					await storeUpdate(AccountControlInterface, new AccountControlMethods());
					setTimeout(() => {
						goto('/farewell');
					}, 500);
				} else {
					_authenticate.open = true;
					_authenticate.response = res.authentication;
					_authenticate.OnSubmitRun = async () => await removeAccount(true);
					await storeUpdate(authenticate, _authenticate);
				}
			}
		}
	}
};

class AccountControl {
	getCoinBalances = async () => {
		const response = await fetch.POSTJSON('getCoinBalances', {});
		if (response.ok) {
			const res = await response.json();

			if (Array.isArray(res)) {
				await storeUpdate(AccountControlInterface, { 'accountDelete.balanceGroups': res }, { replace: false });
			}
		}
	};
}
