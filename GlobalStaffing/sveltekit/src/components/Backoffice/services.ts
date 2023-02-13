import { writable, get } from 'svelte/store';
import clone from 'just-clone';
import fetch from '../../services/utilities/fetch';
import { MultiUpdateStore, UpdateStore, storeUpdate } from '../../services/utilities/stores';
import { permissions } from '../../services/utilities/permissions';
import { ModalCreate } from '../modals/modalHandler';
import { RecurringModals } from '../modals/recurringModals';
import { UserSettings } from '../Settings/services';

const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();
const modal = new ModalCreate();
const recurringModals = new RecurringModals();

class getUsers {
	name = '';
	email = '';
	phone = '';
	registerFrom = '';
	registerTo = '';
	blocked = false;
	active = true;
}

class getUsersResult {
	ui_searchTriggered = false; // will show results (not) found if true
	user: any = undefined;
	users: Array<any> = [];
}

class userDetails {
	open = false;
	data: any = undefined;
	documents: any = [];
	masterAccounts: undefined;
	activityLog: undefined;
	verified = false;
}

class VIUI {
	open = false;
	method = 1;
	user: any;
	code: number | undefined;
}

type VerifiedByIDType = {
	id: number | string;
};

type VerifyPhoneEmailInput = {
	userID: number;
	authentication?: any;
	phoneCountry?: string;
	phone?: string;
	emailAddress?: string;
	emailCode?: string;
	phoneCode?: string;
};
class VerifyPhoneEmailClass {
	open = false;
	type: number | undefined;
	user: any;
	send = false;
	verifyPhoneEmailInput: VerifyPhoneEmailInput = {
		userID: 0,
		emailAddress: undefined,
		phone: undefined,
		emailCode: undefined,
		phoneCode: undefined,
	};
}
class UnblockUserClass {
	open = false;
	user: any;
	userID = -1;
	ipAddress: string | undefined = undefined;
}

class TierChange {
	id: number | undefined;
	tierLevel: number | undefined;
	open: boolean | undefined;
}

export const BackofficeInterface = writable(new getUsers());
export const UsersResult = writable(new getUsersResult());
export const UserDetails = writable(new userDetails());
export const SelectedUser: any = writable(undefined);
export const VerifyIdentityUI = writable(new VIUI());
export const VerifiedIdentities = writable([]);
export const ChangePhoneEmail = writable(new VerifyPhoneEmailClass());
export const UnblockUserInterface = writable(new UnblockUserClass());
export const TierChangeInterface = writable(new TierChange());

export class Backoffice {
	getUsers = async () => {
		const _BackofficeInterface = get(BackofficeInterface);
		const response = await fetch.POSTJSON('backofficeGetUsers', _BackofficeInterface);
		let _getUsersResult = new getUsersResult();
		if (response.ok) {
			const res = await response.json();
			_getUsersResult = new getUsersResult();
			_getUsersResult.user = res.user;
			_getUsersResult.users = res.users;
			_getUsersResult.ui_searchTriggered = true;

			updateStore.store = UsersResult;
			updateStore.value = _getUsersResult;
			updateStore.update();
		}
		return _getUsersResult;
	};

	userDetails = async (user: any, skipVerify = false) => {
		let isVerified = false;
		const _VerifiedIdentities: any = get(VerifiedIdentities);
		const _permissions = get(permissions);
		if (_permissions.compliance || _VerifiedIdentities?.includes(user.id)) {
			isVerified = true; // KYC-compliance permission can skip identity verification
		}

		if (isVerified || skipVerify) {
			const response = await fetch.POSTJSON('backofficeGetUserDetails', { userID: user.id, kycID: user.kycID });
			if (response.ok) {
				const res = await response.json();
				const _userDetails = new userDetails();
				_userDetails.open = true;
				_userDetails.data = res;
				_userDetails.verified = isVerified;
				// GATHER ALL USER DOCUMENTS AND IMAGES
				if (Array.isArray(res.kyc.documents) && res.kyc.documents.length) {
					const docs = [];
					for (const document of res.kyc.documents) {
						docs.push({ filename: document.Value2, ID: document.ID });
					}
					_userDetails.documents = docs;
				}

				// GATHER ALL ACCOUNTS WHERE USER IS MASTER
				let masterAccounts = undefined;
				if (Array.isArray(res.kyc.customerLookup) && res.kyc.customerLookup.length) {
					masterAccounts = Object.assign({}, ...res.kyc.customerLookup.map((x: any) => ({ [x.id]: x })));
				}
				if (masterAccounts) {
					_userDetails.masterAccounts = masterAccounts;
				}

				storeUpdate(UserDetails, _userDetails);
			}
		} else {
			this.verifyIdentity(user);
		}
	};

	verifyIdentity = async (user: any, method?: any, code?: any) => {
		if (method || code) {
			const pass = {
				userID: user.id,
				kycID: user.kycID,
				email: method === 1 ? true : false,
				phone: method === 2 ? true : false,
				emailCode: code && method === 1 ? code : undefined,
				phoneCode: code && method === 2 ? code : undefined,
			};
			const response = await fetch.POSTJSON('verifyIdentity', pass);
			if (response.ok) {
				const res = await response.json();
				if (code) {
					const _VerifiedIdentities: any = get(VerifiedIdentities);
					_VerifiedIdentities.push(user.id);
					await storeUpdate(VerifiedIdentities, _VerifiedIdentities);
					await this.userDetails(user);
				} else {
					storeUpdate(VerifyIdentityUI, { open: true, user: user, method: method });
				}
			}
		} else {
			storeUpdate(VerifyIdentityUI, { open: true, user: user });
		}
	};
	VIUIReset = () => {
		storeUpdate(VerifyIdentityUI, new VIUI());
	};

	changePhoneEmail = async (config: { type: number; user: any; code?: string; send?: boolean }) => {
		const pass = get(ChangePhoneEmail);
		if (!pass.verifyPhoneEmailInput.emailCode && !pass.verifyPhoneEmailInput.phoneCode) {
			pass.open = true;
			pass.type = config.type;
			pass.user = config.user;
			pass.verifyPhoneEmailInput.userID = config.user.id;
			if (config.send) {
				const response = await fetch.POSTJSON('verifyPhoneEmail', pass.verifyPhoneEmailInput);
				pass.open = true;
				pass.verifyPhoneEmailInput.emailCode = undefined;
				pass.verifyPhoneEmailInput.phoneCode = undefined;
				if (response.ok) {
					const res = await response.json();
					pass.send = true;
					storeUpdate(ChangePhoneEmail, pass);
				} else {
					pass.send = false;
					storeUpdate(ChangePhoneEmail, pass);
				}
			} else {
				storeUpdate(ChangePhoneEmail, pass);
			}
		} else {
			const response = await fetch.POSTJSON('verifyPhoneEmail', pass.verifyPhoneEmailInput);
			pass.verifyPhoneEmailInput.emailCode = undefined;
			pass.verifyPhoneEmailInput.phoneCode = undefined;
			pass.open = true;
			if (response.ok) {
				const res = await response.json();
				const _UserDetails = get(UserDetails);
				modal.modalType = 'Success';
				modal.modalOpen = true;
				if (pass.type === 1) {
					modal.modalTitle = 'Email Change Successful';
					modal.modalText = `User's email address was changed to ${pass.verifyPhoneEmailInput.emailAddress}`;
					_UserDetails.data.kyc.emailAddress = pass.verifyPhoneEmailInput.emailAddress;
					_UserDetails.data.kyc.emailVerified = 1;
				} else {
					modal.modalTitle = 'Email Phone Number Successful';
					modal.modalText = `User's phone number was changed to ${pass.verifyPhoneEmailInput.phone}`;
					_UserDetails.data.kyc.mobile = pass.verifyPhoneEmailInput.phone;
					_UserDetails.data.kyc.mobileVerified = 1;
				}
				modal.create();
				await this.resetChangePhoneEmail();
				storeUpdate(UserDetails, _UserDetails);
			} else {
				pass.send = false;
				storeUpdate(ChangePhoneEmail, pass);
			}
		}
	};
	resetChangePhoneEmail = async () => {
		const r = new VerifyPhoneEmailClass();
		storeUpdate(ChangePhoneEmail, r);
	};

	reset2FA = async (user: any) => {
		const _Settings = new UserSettings();
		await _Settings.reset2FA(user);
	};

	resetQuestions = async (user: any) => {
		const _Settings = new UserSettings();
		await _Settings.resetQuestions(user);
	};

	unblockUser = async (user: any, send = false) => {
		if (send) {
			const _UnblockUserInterface = get(UnblockUserInterface);
			const userID = user ? user.id : '-1';
			const response = await fetch.POSTJSON('unblockUser', { userID, ipAddress: _UnblockUserInterface.ipAddress });
			if (response.ok) {
				modal.modalOpen = true;
				modal.modalType = 'success';
				modal.modalTitle = 'User Unblocked';
				modal.create();
			}
		} else {
			storeUpdate(UnblockUserInterface, { open: true, user: user });
		}
	};

	getTransactionFees = async (customerID: string | number) => {
		const response = await fetch.POSTJSON('getTransactionFees', { customerID });
		let res = undefined;
		if (response.ok) {
			res = await response.json();
		}
		return res;
	};

	tierChange = async (account: any, save: boolean) => {
		if (!save) {
			const _TierChangeInterface: TierChange = {
				open: true,
				id: account.id,
				tierLevel: account.tierID,
			};
			storeUpdate(TierChangeInterface, _TierChangeInterface);
		} else {
			const _TierChangeInterface = get(TierChangeInterface);
			const response = await fetch.POSTJSON('saveCustomerTier', { id: _TierChangeInterface.id, tierId: _TierChangeInterface.tierLevel });
			if (response.ok) {
				await recurringModals.success();
				storeUpdate(TierChangeInterface, [{ open: false }]);
				const _getUsersResult = await this.getUsers();
				const _SelectedUser: any = get(SelectedUser);
				const _getUsersResultFindById: any = _getUsersResult.users.find((i: any) => i['id'] == _SelectedUser.id);
				_SelectedUser.customerList = _getUsersResultFindById?.customerList;
				storeUpdate(SelectedUser, _SelectedUser);
			}
		}
	};
}
