import { cUserDetails } from '$lib/services/misc/types';
import { writable, get } from 'svelte/store';
import fetch from '$lib/services/utilities/fetch';
import { UpdateStore, storeUpdate } from '$lib/services/utilities/stores';
import { permissions } from '$lib/services/utilities/permissions';
import { ModalCreate } from '../modals/modalHandler';
import { RecurringModals } from '../modals/recurringModals';
import { UserSettings } from '../Settings/services';

class GetUsers {
	name = '';
	email = '';
	phone = '';
	registerFrom = '';
	registerTo = '';
	blocked = false;
	active = true;
}

class SuperUser {
	newCustomer: CreateNewCustomerInput = {
		Name: '',
		ServiceFee: 0,
		TaxFee: 0,
		ExchangeFee: 0,
		Tag: '',
		company: '',
		address1: '',
		address2: '',
		city: '',
		state: '',
		zip: '',
		country: '',
		phone: '',
		mining: false
	};
}

class GetUsersResult {
	ui_searchTriggered = false; // will show results (not) found if true
	errors: tDataItems | undefined = undefined;
	users: tUserViewBackoffices | undefined = undefined;
}

class VIUI {
	open = false;
	method: number | number[] = 1;
	user: iUserViewBackoffice = {} as iUserViewBackoffice;
	code: number | undefined;
}

class VerifyPhoneEmail {
	open = false;
	type: number | undefined;
	user: iUserViewBackoffice | undefined = undefined;
	send = false;
	verifyPhoneEmailInput: tVerifyPhoneEmailInput = {
		userID: 0,
		emailAddress: undefined,
		phone: undefined,
		emailCode: undefined,
		phoneCode: undefined
	};
}
class UnblockUserClass {
	open = false;
	user: iUserViewBackoffice | undefined = undefined;
	userID = -1;
	ipAddress: string | undefined = undefined;
}

class TierChange {
	id: number | undefined;
	tierLevel: number | undefined;
	open: boolean | undefined;
}

type tVerifiedByIDType = {
	id: number | string;
};

type tVerifyPhoneEmailInput = {
	userID: number;
	authentication?: iUserAuthenticationResult;
	phoneCountry?: string;
	phone?: string;
	emailAddress?: string;
	emailCode?: string;
	phoneCode?: string;
};

const updateStore = new UpdateStore();
const modal = new ModalCreate();
const recurringModals = new RecurringModals();

export const BackofficeInterface = writable(new GetUsers());
export const UsersResult = writable(new GetUsersResult());
export const UserDetails: Writable<cUserDetails> = writable(new cUserDetails());
export const SelectedUser: Writable<iUserViewBackoffice> = writable({});
export const VerifyIdentityUI = writable(new VIUI());
export const VerifiedIdentities = writable([]);
export const ChangePhoneEmail = writable(new VerifyPhoneEmail());
export const UnblockUserInterface = writable(new UnblockUserClass());
export const TierChangeInterface = writable(new TierChange());

export const BackofficeSuperUser = writable(new SuperUser());

type userDetailsInput = {
	user: iUserViewBackoffice;
	skipVerify?: boolean;
	includeApplicant?: boolean;
};

export class Backoffice {
	getUsers = async () => {
		const _BackofficeInterface = get(BackofficeInterface);
		const response = await fetch.POSTJSONSILENT('backofficeGetUsers', _BackofficeInterface);
		let _getUsersResult = new GetUsersResult();
		if (response.ok) {
			const res: iBackofficeGetUsersResult = await response.json();
			_getUsersResult = new GetUsersResult();
			_getUsersResult.errors = res.errors;
			_getUsersResult.users = res.users;
			_getUsersResult.ui_searchTriggered = true;

			updateStore.store = UsersResult;
			updateStore.value = _getUsersResult;
			await updateStore.update();
		}
		return _getUsersResult;
	};

	//{user: iUserViewBackoffice | undefined, skipVerify = false}
	userDetails = async (config: userDetailsInput = { user: {} as iUserViewBackoffice, skipVerify: false, includeApplicant: false }) => {
		let isVerified = false;
		const _VerifiedIdentities: number[] = get(VerifiedIdentities);
		const _permissions = get(permissions);
		if (_permissions.compliance || (config.user && _VerifiedIdentities?.includes(config.user.id))) {
			isVerified = true; // KYC-compliance permission can skip identity verification
		}

		if (config.user && (isVerified || config.skipVerify)) {
			const response = await fetch.POSTJSONSILENT('backofficeGetUserDetails', { userID: config.user.id, kycID: config.user.kycID, includeApplicant: config.includeApplicant });
			if (response.ok) {
				const res: iBackofficeGetUserDetailsResult = await response.json();
				debugger;
				const _userDetails = new cUserDetails();
				_userDetails.open = true;
				_userDetails.data = res;
				_userDetails.verified = isVerified;
				// GATHER ALL USER DOCUMENTS AND IMAGES
				if (Array.isArray(res.kyc.documents) && res.kyc.documents.length) {
					_userDetails.documents = res.kyc.documents;
				}

				// GATHER ALL ACCOUNTS WHERE USER IS MASTER
				let masterAccounts = undefined;
				if (Array.isArray(res.kyc.customerLookup) && res.kyc.customerLookup.length) {
					masterAccounts = Object.assign({}, ...res.kyc.customerLookup.map((x: User.kycCustomer) => ({ [x.id]: x })));
				}
				if (masterAccounts) {
					_userDetails.masterAccounts = masterAccounts;
				}

				await storeUpdate(UserDetails, _userDetails);
			}
		} else {
			this.verifyIdentity(config.user);
		}
	};

	verifyIdentity = async (user: iUserViewBackoffice, method?: number | number[], code?: number) => {
		if (user && ((typeof method === 'object' ? method.length > 0 : method) || code)) {
			const isMethodOne = typeof method === 'object' ? method.includes(1) : method === 1;
			const isMethodTwo = typeof method === 'object' ? method.includes(2) : method === 2;
			const pass = {
				userID: user.id,
				kycID: user.kycID,
				email: isMethodOne ? true : false,
				phone: isMethodTwo ? true : false,
				emailCode: code && isMethodOne ? code : undefined,
				phoneCode: code && isMethodTwo ? code : undefined
			};
			const response = await fetch.POSTJSON('verifyIdentity', pass);
			if (response.ok) {
				const res: iDataItem[] = await response.json();
				if (code) {
					const _VerifiedIdentities: number[] = get(VerifiedIdentities);
					_VerifiedIdentities.push(user.id);
					await storeUpdate(VerifiedIdentities, _VerifiedIdentities);
					await this.userDetails({ user: user });
				} else {
					await storeUpdate(VerifyIdentityUI, { open: true, user: user, method: method });
				}
			}
		} else {
			await storeUpdate(VerifyIdentityUI, { open: true, user: user });
		}
	};
	VIUIReset = async () => {
		await storeUpdate(VerifyIdentityUI, new VIUI());
	};

	changePhoneEmail = async (config: { type: number | undefined; user: iUserViewBackoffice | undefined; code?: string; send?: boolean }) => {
		const pass = get(ChangePhoneEmail);
		if (!pass.verifyPhoneEmailInput.emailCode && !pass.verifyPhoneEmailInput.phoneCode) {
			pass.open = true;
			pass.type = config.type;
			pass.user = config.user;
			if (config.user?.id) pass.verifyPhoneEmailInput.userID = config.user?.id;
			if (config.send) {
				const response = await fetch.POSTJSON('verifyPhoneEmail', pass.verifyPhoneEmailInput);
				pass.open = true;
				pass.verifyPhoneEmailInput.emailCode = undefined;
				pass.verifyPhoneEmailInput.phoneCode = undefined;
				if (response.ok) {
					const res = await response.json();
					pass.send = true;
					await storeUpdate(ChangePhoneEmail, pass);
				} else {
					pass.send = false;
					await storeUpdate(ChangePhoneEmail, pass);
				}
			} else {
				await storeUpdate(ChangePhoneEmail, pass);
			}
		} else {
			const response = await fetch.POSTJSON('verifyPhoneEmail', pass.verifyPhoneEmailInput);
			pass.verifyPhoneEmailInput.emailCode = undefined;
			pass.verifyPhoneEmailInput.phoneCode = undefined;
			pass.open = true;
			if (response.ok) {
				const res = await response.json();
				const _UserDetails: cUserDetails = get(UserDetails);
				modal.modalKind = 'success';
				modal.modalOpen = true;
				if (pass.type === 1) {
					modal.modalTitle = 'Email Change Successful';
					modal.modalText = `User's email address was changed to ${pass.verifyPhoneEmailInput.emailAddress}`;
					if (_UserDetails.data && pass.verifyPhoneEmailInput.emailAddress) {
						_UserDetails.data.kyc.emailAddress = pass.verifyPhoneEmailInput.emailAddress;
						_UserDetails.data.kyc.emailVerified = 1;
					}
				} else {
					modal.modalTitle = 'Email Phone Number Successful';
					modal.modalText = `User's phone number was changed to ${pass.verifyPhoneEmailInput.phone}`;
					if (_UserDetails.data && pass.verifyPhoneEmailInput.phone) {
						_UserDetails.data.kyc.mobile = pass.verifyPhoneEmailInput.phone;
						_UserDetails.data.kyc.mobileVerified = 1;
					}
				}
				modal.create();
				await this.resetChangePhoneEmail();
				await storeUpdate(UserDetails, _UserDetails);
			} else {
				pass.send = false;
				await storeUpdate(ChangePhoneEmail, pass);
			}
		}
	};
	resetChangePhoneEmail = async () => {
		const r = new VerifyPhoneEmail();
		await storeUpdate(ChangePhoneEmail, r);
	};

	reset2FA = async (user: iUserViewBackoffice) => {
		const _Settings = new UserSettings();
		await _Settings.reset2FA(user);
	};

	resetQuestions = async (user: iUserViewBackoffice) => {
		const _Settings = new UserSettings();
		await _Settings.resetQuestions(user);
	};

	unblockUser = async (user: iUserViewBackoffice | undefined, send = false) => {
		if (send) {
			const _UnblockUserInterface = get(UnblockUserInterface);
			const userID = user ? user.id : '-1';
			const response = await fetch.POSTJSON('unblockUser', { userID, ipAddress: _UnblockUserInterface.ipAddress });
			if (response.ok) {
				modal.modalOpen = true;
				modal.modalKind = 'success';
				modal.modalTitle = 'User Unblocked';
				modal.create();
			}
		} else {
			await storeUpdate(UnblockUserInterface, { open: true, user: user });
		}
	};

	getTransactionFees = async (customerID: string | number) => {
		const response = await fetch.POSTJSONSILENT('getTransactionFees', { customerID });
		let res: iGetTransactionFeesResult | undefined = undefined;
		if (response.ok) {
			res = await response.json();
		}
		return res;
	};

	tierChange = async (account: iUserViewCustomerAccess | null, save: boolean) => {
		if (!save && account) {
			const _TierChangeInterface: TierChange = {
				open: true,
				id: account.id,
				tierLevel: account.tierID
			};
			await storeUpdate(TierChangeInterface, _TierChangeInterface);
		} else {
			const _TierChangeInterface = get(TierChangeInterface);
			const response = await fetch.POSTJSON('saveCustomerTier', { id: _TierChangeInterface.id, tierId: _TierChangeInterface.tierLevel });
			if (response.ok) {
				await recurringModals.success();
				await storeUpdate(TierChangeInterface, [{ open: false }]);
				const _getUsersResult = await this.getUsers();
				const _SelectedUser: iUserViewBackoffice = get(SelectedUser);
				const _getUsersResultFindById: iUserViewBackoffice | undefined = _getUsersResult.users?.find((i: iUserViewBackoffice) => i['id'] == _SelectedUser.id);
				_SelectedUser.customerList = _getUsersResultFindById?.customerList;
				await storeUpdate(SelectedUser, _SelectedUser);
			}
		}
	};

	newCustomerCreate = async () => {
		const _BackofficeSuperUser = get(BackofficeSuperUser);
		const response = await fetch.POSTJSON('createNewCustomer', _BackofficeSuperUser.newCustomer as CreateNewCustomerInput);
		let res;
		if (response.ok) {
			res = await response.json();
			await recurringModals.success();
		}
		return res;
	};
}
