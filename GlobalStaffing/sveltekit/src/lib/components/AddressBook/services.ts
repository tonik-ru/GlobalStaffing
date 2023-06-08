import { writable, get } from 'svelte/store';
import fetch from '$lib/services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, storeUpdate } from '$lib/services/utilities/stores';
import { ModalCreate } from '../modals/modalHandler';

const updateStore = new UpdateStore();
const modal = new ModalCreate();

const AddressBookMethods: iAddressBookMethods = {
	states: {
		editRecipeint: false,
		missingData: true,
		isLoad: false,
		modalOpen: false,
		isNew: false,
		qboExists: false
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
		const response = await fetch.POSTJSON('getProfiles', { profileType: 'Customer' }, { cache: true, cacheMaxAgeSeconds: 60 });
		if (response.ok) {
			const customers = await response.json();
			if (!customers.profiles.length) {
				debugger;
				_AddressBookInterface.states.missingData = true;
				updateStore.store = AddressBookInterface;
				updateStore.value = _AddressBookInterface;
				updateStore.update();
				return;
			}
			console.log(customers);
			_AddressBookInterface.customers = customers;
			_AddressBookInterface.states.isLoad = true;

			updateStore.store = AddressBookInterface;
			updateStore.value = _AddressBookInterface;
			updateStore.update();
		}
	};

	loadNewRecipients = async (id: string | number, isClone = false) => {
		const response = await fetch.POSTJSON('recipientsGet', { id: id, details: 1, status: id == -1 ? 0 : 1 });
		if (response.ok) {
			const fullRecipient = await response.json();
			const recipient = fullRecipient.recipients ? fullRecipient.recipients[0] : undefined;
			storeUpdate(AddressBookInterface, { 'states.qboExists': fullRecipient.qboExists, 'objects.addressCategories': fullRecipient.addressCategories }, { replace: false });
			if (recipient !== undefined) {
				if (isClone) {
					recipient.id = -1;
				}
			}
			return recipient;
		}
		return undefined;
	};

	loadRecipients = async () => {
		const response = await fetch.POSTJSON('recipientsGet', { id: 0 });
		if (response.ok) {
			const fullRecipient: iGetRecipientsResult = await response.json();
			storeUpdate(AddressBookInterface, { 'states.qboExists': fullRecipient.qboExists, 'objects.addressCategories': fullRecipient.addressCategories }, { replace: false });
			const recipient = fullRecipient.recipients ? fullRecipient.recipients : undefined;
			return [fullRecipient, recipient];
		}
		return undefined;
	};

	saveProfile = async () => {
		const _AddressBookInterface = get(AddressBookInterface);
		const data = _AddressBookInterface.objects.income;
		console.log(data);
		const res = await fetch.POSTJSON('saveProfile', { data });
		if (res.ok) {
			modal.modalType = 'success';
			modal.modalOpen = true;
			modal.modalTitle = `Customer ${data.id > -1 ? 'Updated' : 'Created'} Successfully.`;
			modal.modalOnClose = async () => {
				await this.clearStore();
				await this.loadCustomers();
			};
			modal.create();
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
}
