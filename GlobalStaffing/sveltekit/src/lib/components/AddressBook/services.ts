import { writable, get } from 'svelte/store';
import fetch from '$lib/services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, storeUpdate } from '$lib/services/utilities/stores';
import { ModalCreate } from '../modals/modalHandler';
import { eDestinationTypes } from '$lib/services/misc/types';
import { NewRecipient } from '$lib/components/Payments/services';
import { eStatus } from '$lib/services/misc/types';

const updateStore = new UpdateStore();
const modal = new ModalCreate();

export const profilesGet = async () => {
	let profile = [] as Array<iProfileViewFull>;
	const response: Response = await fetch.POSTJSON('getProfiles', {});
	if (response.ok) {
		const res = await response.json();
		profile = res.profiles;
	}
	return profile;
};

export const profileRemove = async (profile: any) => {
	const response = await fetch.POSTJSON('saveProfile', { data: { ...profile, status: eStatus.Deleted, type: 1 } }); //harcoded type:1 until server code is fixed because it's brining type 0
	let res = undefined;
	if (response.ok) {
		res = await response.json();
	}
	return res;
};

export const profileArchive = async (profile: iProfileViewFull) => {
	profile.active = !profile.active; // allows toggle
	const response = await fetch.POSTJSON('saveProfile', { data: { ...profile, status: eStatus.Updated } }); //harcoded type:1 until server code is fixed because it's brining type 0
	let res = undefined;
	if (response.ok) {
		res = await response.json();
	}
	return res;
};

export const recipientsGet = async (configCache = { cache: true, cacheMaxAgeSeconds: 60, forceNewCache: false } as fetchOptions) => {
	const response = await fetch.POSTJSON('recipientsGet', {}, configCache);
	let r;
	if (response.ok) {
		const res = await response.json();
		r = res;
	}
	return r;
};

const AddressBookMethods: iAddressBookMethods = {
	states: {
		editRecipeint: false,
		missingData: true,
		isLoad: false,
		modalOpen: false,
		isNew: false,
		qboExists: false,
		editProfile: false
	},
	objects: {
		income: {
			addressID: 0,
			name: '',
			description: '',
			incomingWallet: '',
			type: 1,
			toCoinCode: '',
			anonymous: 0,
			status: 2,
			segment: 2,
			id: -1,
			isClone: false,
			active: true
		},
		addressCategories: [] as iLookupItem[]
	},
	modal: {
		type: undefined,
		title: 'Add Recipient',
		modalData: undefined
	},
	customers: {} as iCustomer[],
	recipients: {} as iAddress[]
};
export const AddressBookInterface = writable(clone(AddressBookMethods));

export class Customers {
	loadCustomers = async () => {
		const _AddressBookInterface = get(AddressBookInterface);
		const response = await fetch.POSTJSON('getProfiles', { profileType: 'Customer' }, { cache: true, cacheMaxAgeSeconds: 60, forceNewCache: true });
		if (response.ok) {
			const customers = await response.json();
			if (!customers.profiles.length) {
				_AddressBookInterface.states.missingData = true;
				updateStore.store = AddressBookInterface;
				updateStore.value = _AddressBookInterface;
				updateStore.update();
				return;
			}
			_AddressBookInterface.customers = customers.profiles;
			_AddressBookInterface.states.isLoad = true;

			updateStore.store = AddressBookInterface;
			updateStore.value = _AddressBookInterface;
			updateStore.update();
		}
	};

	loadRecipients = async () => {
		const response = await fetch.POSTJSON('recipientsGet', { id: 0 });
		if (response.ok) {
			const fullRecipient: iGetRecipientsResult = await response.json();
			storeUpdate(AddressBookInterface, { 'states.qboExists': fullRecipient.qboExists, 'objects.addressCategories': fullRecipient.addressCategories }, { replace: false });
			const recipient = fullRecipient.recipients ? fullRecipient.recipients : undefined;
			debugger;
			return [fullRecipient, recipient];
		}
		return undefined;
	};

	saveProfile = async () => {
		alert(1);
		const _AddressBookInterface = get(AddressBookInterface);
		const data = _AddressBookInterface.objects.income;
		console.log(data);
		const res = await fetch.POSTJSON('saveProfile', { data });
		if (res.ok) {
			const response = await res.json();
			modal.modalType = 'success';
			modal.modalOpen = true;
			modal.modalTitle = `Customer ${data.id > -1 ? 'Updated' : 'Created'} Successfully.`;
			modal.modalOnClose = async () => {
				await this.clearStore();
				await this.loadCustomers();
			};
			modal.create();
			return response;
		} else {
			return false;
		}
	};

	clearStore = async () => {
		const _AddressBookMethods = clone(AddressBookMethods);
		updateStore.store = AddressBookInterface;
		updateStore.object = 'objects';
		updateStore.key = 'income';
		updateStore.value = _AddressBookMethods.objects.income;
		updateStore.update();
	};

	editCustomer = async (profile: iCustomer) => {
		const data = {
			addressID: profile.addressID,
			name: profile.name,
			description: profile.description,
			incomingWallet: profile.incomingWallet,
			type: profile.type,
			toCoinCode: profile.toCoinCode,
			anonymous: profile.Anonymous,
			status: profile.status == 1 ? 3 : 2,
			segment: profile.segment,
			id: profile.id,
			isClone: profile.isClone !== undefined ? profile.isClone : false,
			active: profile.active
		};

		updateStore.store = AddressBookInterface;
		updateStore.object = 'objects';
		updateStore.key = 'income';
		updateStore.value = data;
		updateStore.update();
	};

	removeCustomer = async (profile: iProfileViewFull) => {
		const data = {
			addressID: profile.addressID,
			name: profile.name,
			description: profile.description,
			incomingWallet: profile.incomingWallet,
			type: profile.type,
			toCoinCode: profile.toCoinCode,
			anonymous: profile.Anonymous,
			status: profile.status,
			segment: profile.segment,
			id: profile.id,
			isClone: profile.isClone !== undefined ? profile.isClone : false,
			active: profile.active
		};
		const res = await fetch.POSTJSON('saveProfile', { data });
		if (res.ok) {
			this.loadCustomers();
		}
	};

	destroyCustomers = async () => {
		updateStore.store = AddressBookInterface;
		updateStore.object = 'states';
		updateStore.key = 'isLoad';
		updateStore.value = false;
		updateStore.update();
	};
}

class Profile {
	ui = {
		editProfile: false as boolean,
		newProfile: false as boolean
	};
	profile = {} as iProfileViewFull;
	recipient: iAddress = {} as iAddress;
}
export const ProfileInterface = writable(new Profile());

export const profileGet = async (id: number | string = -1) => {
	let profile = [] as Array<iProfileViewFull>;
	const response: Response = await fetch.POSTJSON('getProfiles', { id: id });
	if (response.ok) {
		const res = await response.json();
		profile = res.profiles;
	}
	return profile;
};

export const createWyreUser = async () => {
	const response = await fetch.POSTJSON('createWyreUser', {}, { cache: true, cacheMaxAgeSeconds: 120 });
	let res;
	if (response.ok) {
		res = await response.json();
		// updateStore.store = PaymentsInterface;
		// updateStore.object = "objects.apps";
		// updateStore.value = res;
		// updateStore.update();
	} else {
		res = undefined;
	}
	return res;
};

type tProfileSaveConfig =
	| {
			recipient: tPaymentMethodsRecipient;
			profile: iProfileViewFull & { _dynamicWallet?: boolean };
			editProfile?: boolean;
			withdrawAppID?: number;
	  }
	| {
			recipient?: tPaymentMethodsRecipient;
			profile: iProfileViewFull & { _dynamicWallet?: boolean };
			editProfile: boolean;
			withdrawAppID?: number;
	  };

export const profileSave = async (config: tProfileSaveConfig) => {
	debugger;
	let res: (SaveProfileResult & { useExistingAccount: boolean; wireApps?: any[] }) | undefined = undefined;
	let useExistingAccount = false;
	if (!config.recipient) {
		config.recipient = {} as tPaymentMethodsRecipient;
	}
	const _NewProfile = config.profile;
	// const _PaymentsInterface = get(PaymentsInterface);
	let save = true;

	// sometimes server returns recipient.recipient (I think if there is an error)
	// if (recipient && recipient.recipient) {
	// 	recipient = recipient.recipient;
	// }

	let wireApps: any[] = [];

	_NewProfile.active = true;

	if (_NewProfile.type == eDestinationTypes.Withdraw || _NewProfile.type == eDestinationTypes.Wire) {
		// WIRE TRANSFER
		if (_NewProfile.type == eDestinationTypes.Wire) {
			let recipientData = config.recipient.data.recipients[0];
			if (!recipientData.bankFirstName) {
				const _NewRecipient = get(NewRecipient);
				recipientData = _NewRecipient;
			}

			if (_NewProfile.name === '') {
				if (recipientData.company) {
					_NewProfile.name = recipientData.company;
				} else {
					_NewProfile.name = recipientData.bankFirstName + ' ' + recipientData.bankLastName + `(${recipientData.bankAccountNum.substr(recipientData.bankAccountNum.length - 4)})`;
				}
			}
			_NewProfile.addressID = config.recipient ? config.recipient.id : 0;
			_NewProfile.withdrawAppID = config.withdrawAppID ? config.withdrawAppID : 0; // PROFILE NEEDS WITHDRAWAPPID (APP that will be used to make transfer with, mostly "Generic" unless changed by user in advanced settings of wizard)
			if (!_NewProfile.withdrawAppID) {
				const genericWire = await createWyreUser();
				if (genericWire == undefined || !Array.isArray(genericWire) || (Array.isArray(genericWire) && !genericWire.length)) {
					save = false;
				} else if (Array.isArray(genericWire) && genericWire.length == 1 && genericWire[0].id) {
					_NewProfile.withdrawAppID = genericWire[0].id;
					wireApps = genericWire;
				}
			}
		} else {
			// BANK WITHDRAWAL
			if (!config.withdrawAppID) save = false;
			_NewProfile.addressID = config.recipient ? config.recipient.id : 0;
			_NewProfile.withdrawAppID = config.withdrawAppID ? config.withdrawAppID : 0;
		}
	} else {
		if (!config.editProfile && config.recipient && config.recipient.data && Array.isArray(config.recipient.data.recipients)) {
			const recipientData = config.recipient.data.recipients[0];
			if (Array.isArray(recipientData.profiles) && recipientData.profiles.length) {
				const matchExistingProfile = recipientData.profiles.filter(
					(i: any) => i.toAddress === _NewProfile.toAddress && i.toCoinCode === _NewProfile.toCoinCode && i.preferredNetwork === _NewProfile.preferredNetwork
				);
				if (matchExistingProfile.length && !useExistingAccount) {
					modal.modalType = 'warning';
					modal.modalOpen = true;
					modal.modalTitle = 'Existing destination found';
					modal.modalText = 'We detected a destination with identical wallet address, coin, and network. Proceed with the existing destination or add a new one.';
					modal.modalActionText = 'Use existing';
					modal.modalCloseOnSubmit = true;
					modal.modalOnSubmit = async () => {
						useExistingAccount = true;
						res = { errors: [], qbURL: '', profile: matchExistingProfile[0], useExistingAccount };
						// updateStore.store = PaymentsInterface;
						// updateStore.object = 'profile.id';
						// updateStore.value = matchExistingProfile[0].id; // set profile id so wizardPayAccountsSetup can find it if selection missing
						// updateStore.update();
						// await this.navigate(true);
						// this.useExistingAccount = false;
					};
					modal.create();
					save = false;
				}
			}
		}

		if (config.recipient && config.recipient.name === 'Generic') {
			_NewProfile.name = `Generic | ${_NewProfile.toCoinCode}`;
			_NewProfile.active = false;
			_NewProfile.addressID = config.recipient.id;
		} else {
			if (_NewProfile.name == '') {
				_NewProfile.name = `${_NewProfile.toCoinCode} (${_NewProfile.preferredNetwork})`;
			}
			_NewProfile.addressID = config.recipient ? config.recipient.id : 0;
		}
	}

	if (config.editProfile) {
		_NewProfile.status = 3; // update profile
	}

	if (!_NewProfile.segment) {
		// FAILSAFE if segmant is 0 don't save!
		save = false;
	}

	if (save) {
		const storeType = _NewProfile.type;
		if (_NewProfile.type == eDestinationTypes.Withdraw) {
			_NewProfile.type = eDestinationTypes.Wire; // 55 used by UI only, server reads 5, (wire/withdrawal is very similar, only ui changes)
		}

		const response: Response = await fetch.POSTJSON('saveProfile', { data: _NewProfile });
		if (response.ok) {
			res = await response.json();
			if (!res) return undefined;
			if (wireApps.length) res.wireApps = wireApps;

			// multiUpdateStore.store = PaymentsInterface;
			// multiUpdateStore.set = [
			// 	{ object: 'profile.id', value: res.profile.id },
			// 	{ object: 'profile.data', value: res.profile },
			// 	{ object: 'objects.withdrawalApps', value: withdrawalApps },
			// 	{ object: 'objects.wireApps', value: wireApps }
			// ];
			// multiUpdateStore.update();
		} else {
			if (storeType == eDestinationTypes.Withdraw) {
				_NewProfile.type = eDestinationTypes.Withdraw;
			}
		}
	}
	return res;
};

export class AddressBook {
	loadRecipients = async () => {
		const _AddressBookInterface = get(AddressBookInterface);
		const response = await fetch.POSTJSON('recipientsGet', { id: 0 });

		if (response.ok) {
			const recipients: iGetRecipientsResult = await response.json();
			if (recipients.recipients != undefined && recipients.recipients.length == 0) {
				_AddressBookInterface.states.missingData = true;

				updateStore.store = AddressBookInterface;
				updateStore.value = _AddressBookInterface;
				updateStore.update();
				return;
			}

			for (let recipient of recipients.recipients) {
				if (recipient.name === 'Generic') {
					recipient._hidden = true;
				}
				recipient.profiles = recipient.profiles.sort((a, b) => {
					if (a.active === b.active) {
						return 0; // Keep original order if both have the same active status
					}
					return a.active ? -1 : 1; // Push inactive profiles to the bottom
				});
			}

			_AddressBookInterface.recipients = recipients.recipients;
			_AddressBookInterface.states.isLoad = true;

			updateStore.store = AddressBookInterface;
			updateStore.value = _AddressBookInterface;
			updateStore.update();

			return recipients;
		}
	};
	removeRecipient = async (id: string | number) => {
		const response = await fetch.POSTJSON('recipientsRemove?id=' + id);
		if (response.ok) {
			this.loadRecipients();
		}
	};

	destroyRecipients = async () => {
		updateStore.store = AddressBookInterface;
		updateStore.object = 'states';
		updateStore.key = 'isLoad';
		updateStore.value = false;
		updateStore.update();
	};

	editProfile = async (id: number, recipient: iAddress, newProfile: boolean) => {
		const _ProfileInterface = get(ProfileInterface);
		_ProfileInterface.ui.editProfile = true;
		_ProfileInterface.ui.newProfile = newProfile;

		_ProfileInterface.recipient = recipient;

		const profile = await profileGet(id);
		_ProfileInterface.profile = profile[0];

		storeUpdate(ProfileInterface, _ProfileInterface);
	};

	saveProfile = async (profile: iProfileViewFull) => {
		profileSave({ profile: profile, editProfile: true });
	};
}
