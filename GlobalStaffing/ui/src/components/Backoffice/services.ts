import { writable, get } from 'svelte/store';
import clone from 'just-clone';
import fetch from '../../services/utilities/fetch';
import { MultiUpdateStore, UpdateStore, storeUpdate } from '../../services/utilities/stores';
import { permissions } from '../../services/utilities/permissions';
import { ModalCreate } from '../modals/modalHandler';
import { RecurringModals } from '../modals/recurringModals';

const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();
const modal = new ModalCreate();
const recurringModals = new RecurringModals();

class getUsers {
	name: string = '';
	email: string = '';
	phone: string = '';
	registerFrom: string = '';
	registerTo: string = '';
	blocked: boolean = false;
	active: boolean = true;
}

class getUsersResult {
	ui_searchTriggered: boolean = false; // will show results (not) found if true
	user: object = undefined;
	users: Array<[]> = [];
}

class userDetails {
	open: boolean = false;
	data: any = undefined;
	documents: any = [];
	masterAccounts: undefined;
}

class VIUI {
	open: boolean = false;
	method: number = 1;
	user: object;
	code: number;
}

type VerifiedByIDType = {
	id: number | string;
};

export const BackofficeInterface = writable(new getUsers());
export const UsersResult = writable(new getUsersResult());
export const UserDetails = writable(new userDetails());
export const VerifyIdentityUI = writable(new VIUI());
export const VerifiedIdentities = writable([]);

export class Backoffice {
	getUsers = async () => {
		let _BackofficeInterface = get(BackofficeInterface);
		let response = await fetch.POSTJSON('backofficeGetUsers', _BackofficeInterface);
		if (response.ok) {
			let res = await response.json();
			let _getUsersResult = new getUsersResult();
			_getUsersResult.user = res.user;
			_getUsersResult.users = res.users;
			_getUsersResult.ui_searchTriggered = true;

			updateStore.store = UsersResult;
			updateStore.value = _getUsersResult;
			updateStore.update();
		}
	};

	userDetails = async (user) => {
		let isVerified = false;
		let _VerifiedIdentities = get(VerifiedIdentities);
		let _permissions = get(permissions);
		if (_permissions.compliance || _VerifiedIdentities.includes(user.id)) {
			isVerified = true; // KYC-compliance permission can skip identity verification
		}

		if (isVerified) {
			let response = await fetch.POSTJSON('backofficeGetUserDetails', { userID: user.id, kycID: user.kycID });
			if (response.ok) {
				let res = await response.json();
				let _userDetails = new userDetails();
				_userDetails.open = true;
				_userDetails.data = res;

				// GATHER ALL USER DOCUMENTS AND IMAGES
				if (Array.isArray(res.kyc.documents) && res.kyc.documents.length) {
					let docs = [];
					for (let document of res.kyc.documents) {
						docs.push({ filename: document.Value2, ID: document.ID });
					}
					_userDetails.documents = docs;
				}

				// GATHER ALL ACCOUNTS WHERE USER IS MASTER
				let masterAccounts = undefined;
				if (Array.isArray(res.kyc.customerLookup) && res.kyc.customerLookup.length) {
					masterAccounts = Object.assign({}, ...res.kyc.customerLookup.map((x) => ({ [x.id]: x })));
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

	verifyIdentity = async (user, method?, code?) => {
		if (method || code) {
			let pass = {
				userID: user.id,
				kycID: user.kycID,
				email: method === 1 ? true : false,
				phone: method === 2 ? true : false,
				emailCode: code && method === 1 ? code : undefined,
				phoneCode: code && method === 2 ? code : undefined,
			};
			let response = await fetch.POSTJSON('verifyIdentity', pass);
			if (response.ok) {
				let res = await response.json();
				if (code) {
					let _VerifiedIdentities = get(VerifiedIdentities);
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

	changePhoneEmail = async (type) => {};
}
