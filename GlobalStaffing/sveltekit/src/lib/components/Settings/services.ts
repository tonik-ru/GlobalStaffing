import { writable, get } from 'svelte/store';
import clone from 'just-clone';
import fetch from '$lib/services/utilities/fetch';
import { accountInformation, storeUpdate, UpdateStore, authenticate } from '$lib/services/utilities/stores';
import { switchUser } from '../Login/services';
import { ModalCreate } from '../modals/modalHandler';
import { RecurringModals } from '../modals/recurringModals';
import { getSessionSettings } from '$lib/main-shared';
import { Validate } from '$lib/services/utilities/validate';
import { number } from '$lib/services/utilities/format';
import { makeCredential, makeCredentialOptions, createBiometric, assertionOptions, makeAssertion, getBiometric } from '$lib/services/misc/biometrics';
import { goto } from '$app/navigation';

const updateStore = new UpdateStore();
const modal = new ModalCreate();
const recurringModals = new RecurringModals();

interface SettingsMethodsInterface {
	states: {
		authenticate: boolean;
		deviceInvalidated: boolean;
		inlineEditUser: any;
		userRemoved: boolean;
		emailInvite: boolean;
		userInvite: boolean;
		saveReplenish: boolean;
		resetQbCache: boolean;
		saveSuccess: boolean;
		payeesRestrict: boolean;
		approvalSaved: boolean;
		approvalForm: boolean;
		approvalEdit: boolean;
		saveMerchantSettings: boolean;
		removeQB: boolean;
	};
	objects: {
		qburl: any;
		approval: any;
	};
	data: {
		devices: any[];
		users: {
			users: any[];
			invites: any[];
		};
		userData: any;
		loggedUser: any;
		authentication: any;
		customer: any;
		initialCustomerData: any;
		activities: any[];
		transactionFees: any[];
		transactions: any[];
		profiles: any[];
		notifications: any;
		lookup: any;
		passwordObj: {
			passwordOld: string;
			passwordNew: string;
			confirmPassword: string;
			forceReset: boolean;
			authentication: any;
		};
		pinObj: {
			pinOld: any;
			pinNew: any;
			pinConfirm: any;
			authentication: any;
		};
		approvalRules: Record<string, string>;
		gateway: any;
		singleTransaction: any;
		transactionID: any;
		changeMasterUserID: any;
	};
	modal: {
		open: boolean;
		error: boolean;
		name: string;
		title: string;
		text: string;
		type: string;
		ask: boolean;
		onSubmit: any;
		changeMaster: boolean;
		removePin: boolean;
	};
}

const SettingsMethods: any = {
	states: {
		authenticate: false,
		deviceInvalidated: false,
		inlineEditUser: null,
		userRemoved: false,
		emailInvite: false,
		userInvite: false,
		saveReplenish: false,
		resetQbCache: false,
		saveSuccess: false,
		payeesRestrict: false,
		approvalSaved: false,
		approvalForm: false,
		approvalEdit: false,
		saveMerchantSettings: false,
		removeQB: false
	},
	objects: {
		qburl: null,
		approval: null
	},
	data: {
		devices: [],
		users: {
			users: [],
			invites: []
		},
		userData: undefined,
		loggedUser: undefined,
		authentication: {},
		customer: undefined,
		initialCustomerData: undefined,
		activities: [],
		transactionFees: [],
		transactions: [],
		profiles: [],
		notifications: undefined,
		lookup: undefined,
		passwordObj: {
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
		approvalRules: {},
		gateway: undefined,
		singleTransaction: undefined,
		transactionID: undefined,
		changeMasterUserID: undefined
	},
	modal: {
		open: false,
		error: false,
		name: '',
		title: '',
		text: '',
		type: '',
		ask: false,
		onSubmit: null,
		changeMaster: false,
		removePin: false
	},

	gateway: {
		authenticate: false,
		authentication: {} as iUserAuthenticationInput,
		key: 'xxxx',
		secret: 'xxxx'
	}
};

export const SettingsInterface = writable(clone(SettingsMethods));

const _updateStore = (value: any) => {
	updateStore.store = SettingsInterface; // as our store same for this service
	updateStore.value = value;
	updateStore.update();
};

export class Settings {
	getSettingsData = async (newCache?) => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POSTJSON('getSettingsData', {}, { cache: true, cacheMaxAgeSeconds: 120, forceNewCache: newCache ? true : false });

		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.customer = res.customer;
			_SettingsInterface.data.loggedUser = res.user;
			_SettingsInterface.data.initialCustomerData = clone(_SettingsInterface.data.customer);
			_updateStore(_SettingsInterface);
		}
	};

	getEventLog = async (userID?: number, fromDt?: string | Date, toDt?: string | Date) => {
		const _SettingsInterface = get(SettingsInterface);

		const response = await fetch.POSTJSON('getEventLog', { userID, fromDt, toDt }, { cache: true, cacheMaxAgeSeconds: 60 });
		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.activities = res;
			_updateStore(_SettingsInterface);
			return res;
		}
	};

	getDevices = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POST('getDevices', {}, false, { cache: true, cacheMaxAgeSeconds: 300 });

		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.devices = res.reverse(); // reverse for newest first
			_updateStore(_SettingsInterface);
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
			_updateStore(_SettingsInterface);
		}
	};

	getNotifications = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POST('getNotifications');
		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.notifications = res;
			_updateStore(_SettingsInterface);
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
				_SettingsInterface.data.authentication = undefined;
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
		_updateStore(_SettingsInterface);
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
		const response = await fetch.POSTJSON('saveCustomer', { customer: customer });
		if (response.ok) {
			_SettingsInterface.states.saveSuccess = true && !history;
			await this.getSettingsData(true);
		}
	};

	saveCustomerSilent = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const customer = _SettingsInterface.data.customer;
		const response = await fetch.POSTJSON('saveCustomer', { customer: customer });
		if (response.ok) {
			// _SettingsInterface.states.saveSuccess = true && !history;
			this.getSettingsData(true);
		}
	};

	resetQBCache = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POST('resetQbCache');
		if (response.ok) {
			_SettingsInterface.states.resetQbCache = true;
			_updateStore(_SettingsInterface);
		}
	};

	qbGetToken = async () => {
		await this.saveCustomerSilent();
		await this.getLookupData();
		const _SettingsInterface = get(SettingsInterface);
		window.open(_SettingsInterface.objects.qburl.qbPrivateURL, '_blank');
	};

	getLookupData = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const customer = _SettingsInterface.data.customer; // needed for getting QB url
		const response = await fetch.POST('settingsGetLookupData');
		const QBresponse = await fetch.POSTJSON('GetQBUrl', customer);

		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.lookup = res;
		}

		if (QBresponse.ok) {
			const res = await QBresponse.json();
			_SettingsInterface.objects.qburl = res;
		}

		_updateStore(_SettingsInterface);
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
			_updateStore(_SettingsInterface);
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
	modalClose = () => {
		const _SettingsInterface = get(SettingsInterface);
		_SettingsInterface.modal = clone(SettingsMethods.modal);
		_SettingsInterface.states.authenticate = false;
		_SettingsInterface.data.authentication = clone(SettingsMethods.data.authentication);

		_updateStore(_SettingsInterface);
	};
}

export class UserSettings {
	getUsers = async () => {
		const _SettingsInterface = get(SettingsInterface);

		const response = await fetch.POSTJSONSILENT('getUsers', { users: true, invites: true });
		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.users = res;
			_updateStore(_SettingsInterface);
		}
	};

	openUser = (type: number, user?: any) => {
		const _SettingsInterface = get(SettingsInterface);
		_SettingsInterface.modal.open = true;
		if (type == 1) {
			_SettingsInterface.data.userData = {};
			_SettingsInterface.modal.name = 'inviteUserModal';
			_SettingsInterface.modal.title = 'Invite User';
		} else {
			_SettingsInterface.data.userData = user;
			_SettingsInterface.modal.name = 'EditUserModal';
			_SettingsInterface.modal.title = 'Edit User';
		}
		_updateStore(_SettingsInterface);
	};

	saveUser = async (modalName: string, userData?: any) => {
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
					_SettingsInterface.data.authentication = undefined;
					_SettingsInterface.states.authenticate = false;
					_SettingsInterface.states.inlineEditUser = null;
					_SettingsInterface.modal = clone(SettingsMethods.modal);
					_SettingsInterface.states.saveSuccess = true;
					this.getUsers();
				}
				_updateStore(_SettingsInterface);
			}
		}
		// handling other modals api calls those are coming from Users
		if (modalName == 'Reset2FA') {
			this.reset2FA(_SettingsInterface.data.userData);
		}
		if (modalName == 'RemoveInvite') {
			this.removeInvite();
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
				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = clone(SettingsMethods.modal);
				_SettingsInterface.states.saveSuccess = true;
			}
			_updateStore(_SettingsInterface);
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
			_updateStore(_SettingsInterface);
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
				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = clone(SettingsMethods.modal);
				this.getUsers();
			}
			_updateStore(_SettingsInterface);
		}
	};

	modalClose = (auth: boolean) => {
		const _SettingsInterface = get(SettingsInterface);
		if (auth) {
			_SettingsInterface.states.authenticate = false;
			_SettingsInterface.data.authentication = clone(SettingsMethods.data.authentication);
		} else {
			_SettingsInterface.modal = clone(SettingsMethods.modal);
			_SettingsInterface.data.passwordObj = clone(SettingsMethods.data.passwordObj);
		}
		_updateStore(_SettingsInterface);
	};

	emailInvite = async (userID: string | number) => {
		const _SettingsInterface = get(SettingsInterface);

		const response = await fetch.POSTJSON('sendInvite', userID);
		if (response.ok) {
			_SettingsInterface.states.emailInvite = true;
			_updateStore(_SettingsInterface);

			// no need to return anything, just update the store and show a modal
		}
	};

	removeInvite = async (user?: any, askModal = false) => {
		const _SettingsInterface = get(SettingsInterface);
		let _user; // for later use on authentication

		if (user) {
			user.status = 4; // for delete
			user.inviteID = user.id;
			delete user.id;
			_SettingsInterface.data.userData = user;
			_user = user;
		} else {
			_user = _SettingsInterface.data.userData;
		}

		if (askModal) {
			_SettingsInterface.modal.ask = true;
			_SettingsInterface.modal.title = 'Remove User';
			_SettingsInterface.modal.text = 'Are you sure you want to remove this user?';
			_SettingsInterface.modal.onSubmit = () => this.removeInvite();
			_updateStore(_SettingsInterface);
			return;
		} else {
			_SettingsInterface.modal.ask = false;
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
				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = clone(SettingsMethods.modal);
				_SettingsInterface.states.userRemoved = true;
				_SettingsInterface.states.saveSuccess = true;
				this.getUsers();
			}
			_updateStore(_SettingsInterface);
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
				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				const userInfo = user ?? get(accountInformation);
				modal.modalOpen = true;
				modal.modalType = 'success';
				modal.modalTitle = 'Two-Factor Authentication Reset Link Sent';
				modal.modalText = `Reset link was sent to ${userInfo.emailAddress || 'your inbox'}. `;
				modal.create();

				// INVALIDATE the login only if user is the current user. id = -1 means current user
				// if (id === '-1') {
				// 	switchUser(); // method from login services
				// }
			}
			_updateStore(_SettingsInterface);
		}
	};

	newBiometrics = async () => {
		if (typeof window === 'undefined') return;
		if (window.PublicKeyCredential) {
			const mcOptions = await makeCredentialOptions({ attType: 'none', authType: '', userVerification: 'preferred' });
			// const mcOptions = await makeCredentialOptions({ attType: 'direct', authType: 'platform', userVerification: 'required' });
			const biometric = await createBiometric(mcOptions);
			if (biometric && biometric.id) {
				console.log(biometric);
				const mcCredential = await makeCredential(biometric);
			}
		} else {
			return undefined;
		}
	};

	checkBiometrics = async () => {
		const assertOptions = await assertionOptions();
		const getBiometrics = await getBiometric(assertOptions);
		console.log(getBiometrics);
		await makeAssertion(assertOptions, getBiometrics);
	};

	changePassword = async (openModal = false) => {
		const _SettingsInterface = get(SettingsInterface);
		if (openModal) {
			_SettingsInterface.modal.name = 'changePassword';
			_SettingsInterface.modal.title = 'Change Password';
			_SettingsInterface.data.passwordObj = clone(SettingsMethods.data.passwordObj);
			_SettingsInterface.modal.open = true;
			_SettingsInterface.data.pinObj = clone(SettingsMethods.data.pinObj);

			_updateStore(_SettingsInterface);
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
				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = clone(SettingsMethods.modal);
				_SettingsInterface.data.passwordObj = clone(SettingsMethods.data.passwordObj);

				modal.modalOpen = true;
				modal.modalType = 'success';
				modal.modalTitle = 'Password Reset Successfully';
				modal.modalText = `Your password was changed successfully and will be required on your next login.`;
				modal.create();
			}
		}
		_updateStore(_SettingsInterface);
	};

	adminChangePassword = async (user: any) => {
		const id = user ? user.id : '-1';
		const pass = {
			userID: id
		};
		const response = await fetch.POSTJSON('changePassword', pass);
		if (response.ok) {
			modal.modalOpen = true;
			modal.modalType = 'success';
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

			_updateStore(_SettingsInterface);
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

				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = clone(SettingsMethods.modal);
				_SettingsInterface.data.pinObj = clone(SettingsMethods.data.pinObj);
				modal.modalOpen = true;
				modal.modalType = 'success';
				modal.modalTitle = 'PIN Changed Successful';
				modal.create();
			}
			_updateStore(_SettingsInterface);
			// return res;
		}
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
				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				const userInfo = user ?? get(accountInformation);
				modal.modalOpen = true;
				modal.modalType = 'success';
				modal.modalTitle = 'Secret Questions Reset Link Sent';
				modal.modalText = `Link to reset your secret questions was sent to ${userInfo.emailAddress || 'your inbox'}. `;
				modal.create();
			}
			_updateStore(_SettingsInterface);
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

			_updateStore(_SettingsInterface);
		}
	};

	saveUserProfiles = async (ids: string[] | number[]) => {
		const _SettingsInterface = get(SettingsInterface);
		const userID = _SettingsInterface.data.userData.id;

		const response = await fetch.POSTJSON('saveUserProfiles', { userID, ids });
		if (response.ok) {
			_SettingsInterface.modal = clone(SettingsMethods.modal);
			_SettingsInterface.states.saveSuccess = true;
			_updateStore(_SettingsInterface);
		}
	};

	changeMasterUser = async (askModal = false) => {
		const _SettingsInterface = get(SettingsInterface);
		if (askModal) {
			_SettingsInterface.modal.changeMaster = true;
			_updateStore(_SettingsInterface);
			return;
		} else {
			_SettingsInterface.modal.changeMaster = false;
		}

		if (_SettingsInterface.data.changeMasterUserID && _SettingsInterface.data.changeMasterUserID != -1) {
			const response = await fetch.POSTJSON('saveCustomerMaster', _SettingsInterface.data.changeMasterUserID);

			if (response.ok) {
				modal.modalOpen = true;
				modal.modalType = 'success';
				modal.modalTitle = 'Master User Changed Successfully';
				modal.create();
				// _SettingsInterface.states.masterUser = true;
			}
		}
		_updateStore(_SettingsInterface);
		await getSessionSettings();
	};
}

export class Approvals {
	getRulesData = async () => {
		const _SettingsInterface = get(SettingsInterface);

		// const response = await fetch.POSTJSON("usersTransactionApprovalRules", {})
		const response = await fetch.POST('getApprovalRules', {}, false, { cache: true, cacheMaxAgeSeconds: 30 });
		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.approvalRules = res;
			_updateStore(_SettingsInterface);
		}
	};

	editApproval = (approval = {}) => {
		const _SettingsInterface = get(SettingsInterface);
		if (Object.keys(approval).length !== 0) {
			_SettingsInterface.states.approvalEdit = true;
			_SettingsInterface.objects.approval = approval;
		} else {
			_SettingsInterface.objects.approval = {
				ToType: 0,
				DayInterval: 1,
				AmountFiat: 0
			};
		}

		_SettingsInterface.states.approvalForm = true;

		_updateStore(_SettingsInterface);
	};

	resetUsers = () => {
		const _SettingsInterface = get(SettingsInterface);
		if (_SettingsInterface.objects.approval) {
			if (_SettingsInterface.objects.approval.ApproveBy1a == undefined || _SettingsInterface.objects.approval.ApproveBy1a == 0) {
				_SettingsInterface.objects.approval.ApproveBy2a = 0;
				_SettingsInterface.objects.approval.ApproveBy3 = 0;
				_SettingsInterface.objects.approval.ApproveBy4 = 0;
				_SettingsInterface.objects.approval.ApproveBy5 = 0;
			} else if (_SettingsInterface.objects.approval.ApproveBy2a == 0) {
				_SettingsInterface.objects.approval.ApproveBy3 = 0;
				_SettingsInterface.objects.approval.ApproveBy4 = 0;
				_SettingsInterface.objects.approval.ApproveBy5 = 0;
			} else if (_SettingsInterface.objects.approval.ApproveBy3 == 0) {
				_SettingsInterface.objects.approval.ApproveBy4 = 0;
				_SettingsInterface.objects.approval.ApproveBy5 = 0;
			} else if (_SettingsInterface.objects.approval.ApproveBy4 == 0) {
				_SettingsInterface.objects.approval.ApproveBy5 = 0;
			}
		}
		_updateStore(_SettingsInterface);
	};

	saveRulesData = async () => {
		const _SettingsInterface = get(SettingsInterface);
		if (_SettingsInterface.objects.approval.ID > 0) {
			_SettingsInterface.objects.approval.status = 3; // updated status
		} else {
			_SettingsInterface.objects.approval.ID = 0;
			_SettingsInterface.objects.approval.status = 2; // new added status
		}
		// required to parse due to text type
		if (typeof _SettingsInterface.objects.approval.AmountFiat == 'string') {
			_SettingsInterface.objects.approval.AmountFiat = number(_SettingsInterface.objects.approval.AmountFiat);
		}
		// _SettingsInterface.objects.approval.AmountFiat = parseFloat(_SettingsInterface.objects.approval.AmountFiat.replace('$', ''));

		const response = await fetch.POST('saveApprovalRules', _SettingsInterface.objects.approval, false);
		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.states.approvalSaved = true;
			//   _SettingsInterface.data.approvalRules = res;
			_updateStore(_SettingsInterface);
			this.getRulesData();
		}
	};
}

export class Billing {
	getTransactionFees = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POST('getTransactionFees', {}, false, { cache: true, cacheMaxAgeSeconds: 60 });

		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.transactionFees = res.terms;
			_SettingsInterface.data.transactions = res.transactions;
			_updateStore(_SettingsInterface);
		}
	};

	getTransactionFeeDetails = async (event: any) => {
		if (!event) return;
		const _SettingsInterface = get(SettingsInterface);

		const fullTR = event.fullTR;
		const transactionID = fullTR.querySelector('#transactionID').textContent;

		if (transactionID) {
			const response = await fetch.POSTJSON('getTransactionFeeDetails', transactionID);
			// let res = { "fromAmount": 7551.2000, "toAmount": 7772.3142, "fee": 0.4900, "withdrawLoss": -221.1142,
			// 	"fees": [
			// 		{
			// 			"Type": "Service Fee",
			// 			"Cost": 0.4900,
			// 			"From": null,
			// 			"To": null
			// 		},
			// 		{
			// 			"Type": "Network Transfer",
			// 			"Cost": 3.66,
			// 			"From": "1HGg...NH2U",
			// 			"To": "1DsD...ZHr4"
			// 		},
			// 		{
			// 			"Type": "Transaction Cost",
			// 			"Cost": 3.671,
			// 			"From": null,
			// 			"To": null
			// 		},
			// 		{
			// 			"Type": "Exchange",
			// 			"Cost": 5.8605,
			// 			"From": null,
			// 			"To": null
			// 		}
			// 	],
			// 	"transactions": null
			// };
			if (response.ok) {
				const res = await response.json();
				_SettingsInterface.data.transactionID = transactionID;
				_SettingsInterface.data.singleTransaction = res;
				_updateStore(_SettingsInterface);
			}
		}
	};

	clearTransactionID = () => {
		const _SettingsInterface = get(SettingsInterface);
		_SettingsInterface.data.transactionID = null;
		_SettingsInterface.data.singleTransaction = null;
		_updateStore(_SettingsInterface);
	};

	openModal = (modalName: string) => {
		const _SettingsInterface = get(SettingsInterface);
		if (modalName) {
			_SettingsInterface.modal.open = true;
			_SettingsInterface.modal.name = modalName;
			_updateStore(_SettingsInterface);
		}
	};
	saveReplenishAmount = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const replenishAmount = _SettingsInterface.data.customer.feeReplenishAmount;
		const response = await fetch.POSTJSON('saveReplenishAmount', replenishAmount);

		if (response.ok) {
			const res = await response;
			_SettingsInterface.states.saveReplenish = true;
			_updateStore(_SettingsInterface);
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
		const response = await fetch.POSTJSON('replenishFeeAccount', { replenishAmount: amount, fromAccountID });

		if (response.ok) {
			//   let res = await response.json();
			_SettingsInterface.states.saveReplenish = true;
		} else {
			const res = await response.json();
			_SettingsInterface.modal.text = res[0].Value;
			_SettingsInterface.modal.type = 'error';
			_SettingsInterface.modal.open = true;
			_SettingsInterface.modal.error = true;
		}

		_updateStore(_SettingsInterface);
	};

	getMerchantSettings = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POST('getMerchantSettings');

		if (response.ok) {
			const res = await response.json();
			_SettingsInterface.data.gateway = res.Settings;
			_updateStore(_SettingsInterface);
		}
	};

	saveMerchantSettings = async () => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POSTJSON('saveMerchantSettings', _SettingsInterface.data.gateway);

		if (response.ok) {
			_SettingsInterface.states.saveMerchantSettings = true;
			_updateStore(_SettingsInterface);
		}
	};

	generateMerchantAPI = async (authenticated = false) => {
		const _SettingsInterface = get(SettingsInterface);
		const response = await fetch.POSTJSON('generateMerchantAPI', { authentication: _SettingsInterface.gateway.authentication });

		if (response.ok) {
			const res = await response.json();
			if (res.authentication?.success) {
				_SettingsInterface.gateway.authenticate = false;
				_SettingsInterface.gateway.authentication = {};
				_SettingsInterface.gateway.key = res.apikey;
				_SettingsInterface.gateway.secret = res.secretKey;
			} else {
				_SettingsInterface.gateway.authenticate = true;
				_SettingsInterface.gateway.authentication = res.authentication;
			}

			storeUpdate(SettingsInterface, _SettingsInterface);
			console.log(res);
			//   _updateStore(_SettingsInterface);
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
export const prepareAccountDelete = () => {
	const _AccountControl = new AccountControl();
	_AccountControl.getCoinBalances();
	storeUpdate(AccountControlInterface, { 'accountDelete.open': true }, { replace: false });
};
export const removeAccount = async (confirmed = false) => {
	if (!confirmed) {
		recurringModals.confirmAction({
			title: 'Are You Sure You Want To Delete Your Account?',
			text: 'By proceeding, you are confirming that you have entered the correct wallet addresses for each coin and that they are on the correct networks. This action cannot be undone.',
			OnSubmitRun: async () => await removeAccount(true)
			// onCloseRun: () => storeUpdate(AccountControlInterface, new AccountControlMethods())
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
					storeUpdate(AccountControlInterface, new AccountControlMethods());
					setTimeout(() => {
						goto('/farewell');
					}, 500);
				} else {
					_authenticate.open = true;
					_authenticate.response = res.authentication;
					_authenticate.OnSubmitRun = async () => await removeAccount(true);
					storeUpdate(authenticate, _authenticate);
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
				storeUpdate(AccountControlInterface, { 'accountDelete.balanceGroups': res }, { replace: false });
			}
		}
	};
}
