import { writable, get } from 'svelte/store';
import fetch, { purgeCacheByEndpoint } from '$lib/services/utilities/fetch';
import { UpdateStore, storeUpdate } from '$lib/services/utilities/stores';
import { ModalCreate } from '../modals/modalHandler';
import { eDestinationTypes } from '$lib/services/misc/types';
import { eStatus } from '$lib/services/misc/types';
import { SpritzAppObject } from '$lib/components/Payments3/spritz';

const updateStore = new UpdateStore();
const modal = new ModalCreate();

export const profilesGet = async (config: { cache?: boolean; cacheMaxAgeSeconds?: number; forceNewCache?: boolean } = {}) => {
	let { cache = true, cacheMaxAgeSeconds = 60 * 3, forceNewCache = false } = config;
	let profile = [] as Array<iProfileViewFull>;
	const response: Response = await fetch.POSTJSONSILENT('getProfiles', {}, { cache, cacheMaxAgeSeconds, forceNewCache });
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
		await purgeCacheByEndpoint('getProfiles');
	}
	return res;
};

export const profileArchive = async (profile: iProfileViewFull) => {
	profile.active = !profile.active; // allows toggle
	const response = await fetch.POSTJSON('saveProfile', { data: { ...profile, status: eStatus.Updated } }); //harcoded type:1 until server code is fixed because it's brining type 0
	let res = undefined;
	if (response.ok) {
		res = await response.json();
		await purgeCacheByEndpoint('getProfiles');
	}
	return res;
};

export const recipientsGet = async (configCache = { cache: true, cacheMaxAgeSeconds: 60, forceNewCache: false, silent: true } as Fetch.FetchOptions) => {
	const response = await fetch.POSTJSONSILENT('recipientsGet', { details: true }, configCache);
	let r;
	if (response.ok) {
		const res = await response.json();
		r = res;
	}
	return r as iGetRecipientsResult;
};

export const recipientGet = async (id: string | number, config: { cache?: boolean; cacheMaxAgeSeconds?: number; forceNewCache?: boolean } = {}) => {
	let { cache = true, cacheMaxAgeSeconds = 60 * 3, forceNewCache = false } = config;
	const response = await fetch.POSTJSONSILENT('recipientsGet', { id, details: true }, { cache, cacheMaxAgeSeconds, forceNewCache });
	let r: iGetRecipientsResult = {} as iGetRecipientsResult;
	if (response.ok) {
		const res = await response.json();
		if (id === -1) {
			res.recipients = [];
		} else {
			res.recipients = res.recipients.filter((i: any) => i.id == id);
		}

		if (Array.isArray(res.recipients) && res.recipients.length) {
			for (const recipient of res.recipients) {
				if (recipient.profilesFull && Array.isArray(recipient.profilesFull)) {
					recipient['_addresses'] = recipient.profilesFull.map((i: any) => i.toAddress).join(' ');
				}
			}
		}
		r = res;
	}
	return r;
};

export const recipientRemove = async (id: number) => {
	const response = await fetch.POSTJSON('recipientSave', { id, status: 4 });
	let res = undefined;
	if (response.ok) {
		res = await response.json();
		await purgeCacheByEndpoint('recipientsGet');
	}
	return res;
};

export const recipientSave = async (recipient: iAddress) => {
	const newRecipient = recipient;
	if (newRecipient.id > 0) {
		newRecipient.status = eStatus.Updated;
	} else {
		newRecipient.status = eStatus.NewAdded;
	}
	const response = await fetch.POSTJSON('recipientSave', newRecipient);
	let res: AddressBook.SaveRecipientResult | undefined = undefined;
	if (response.ok) {
		res = await response.json();
		await purgeCacheByEndpoint('recipientsGet');
	}
	return res;
};

class AddressBookMethods {
	states = {
		editRecipeint: false,
		missingData: true,
		isLoad: false,
		modalOpen: false,
		isNew: false,
		qboExists: false,
		editProfile: false
	};
	objects = {
		income: {
			addressID: 0,
			name: '',
			description: '',
			incomingWallet: '',
			type: 1,
			toCoinCode: '',
			preferredNetwork: '',
			anonymous: 0,
			status: 2,
			segment: 2,
			id: -1,
			isClone: false,
			active: true,
			preferredExchangeProviderType:0,
			preferredExchangeProviderAppID:0

		},
		addressCategories: [] as iLookupItem[]
	};
	modal = {
		type: undefined,
		title: 'Add Recipient',
		modalData: undefined
	};
	customers = {} as iCustomer[];
	recipients = {} as iAddress[];
	newRecipient = {
		id: -1,
		modalOpen: false,
		isClone: false
	};
	newCustomer = {
		customerData: {} as iCustomer,
		title: '',
		isClone: false,
		modalOpen: false
	};
}

export const AddressBookInterface = writable(new AddressBookMethods());

export class Customers {
	loadCustomers = async () => {
		const _AddressBookInterface = get(AddressBookInterface);
		const response = await fetch.POSTJSONSILENT('getProfiles', { profileType: 'Customer' }, { cache: true, cacheMaxAgeSeconds: 60, forceNewCache: true });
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
		const response = await fetch.POSTJSONSILENT('recipientsGet', { id: 0, details: true });
		if (response.ok) {
			const fullRecipient: iGetRecipientsResult = await response.json();
			await storeUpdate(AddressBookInterface, { 'states.qboExists': fullRecipient.qboExists, 'objects.addressCategories': fullRecipient.addressCategories }, { replace: false });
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
			const response = await res.json();
			await purgeCacheByEndpoint('getProfiles');
			modal.modalKind = 'success';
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
		const _AddressBookMethods = new AddressBookMethods();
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
			await purgeCacheByEndpoint('getProfiles');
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

	newCustomer = async (data?: iCustomer, isClone?: boolean) => {
		const $AddressBookInterface = get(AddressBookInterface);
		if (!data) {
			$AddressBookInterface.newCustomer.customerData = {} as iCustomer;
			$AddressBookInterface.newCustomer.customerData.addressID = -1;
			$AddressBookInterface.newCustomer.title = 'New Customer';
			$AddressBookInterface.newCustomer.isClone = false;
		} else if (data && !isClone) {
			$AddressBookInterface.newCustomer.title = 'Edit Customer';
			this.editCustomer(data);
			$AddressBookInterface.newCustomer.customerData = data;
		} else {
			$AddressBookInterface.newCustomer.title = 'New Customer';
			$AddressBookInterface.newCustomer.customerData = data;
			$AddressBookInterface.newCustomer.isClone = true;
			$AddressBookInterface.newCustomer.customerData.id = -1;
			$AddressBookInterface.newCustomer.customerData.isClone = true;
			$AddressBookInterface.newCustomer.customerData.status = 2;
		}

		$AddressBookInterface.newCustomer.modalOpen = true;

		await storeUpdate(AddressBookInterface, $AddressBookInterface);
	};

	clearNewCustomerData = async () => {
		await storeUpdate(AddressBookInterface, { newCustomer: new AddressBookMethods().newCustomer });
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

export const profileGet = async (id: number | string = -1, configCache = {} as Fetch.FetchOptions) => {
	let { cache = true, cacheMaxAgeSeconds = 60, forceNewCache = false, purgeEndpointCache = false } = configCache;
	let profile = [] as Array<iProfileViewFull>;
	const response: Response = await fetch.POSTJSONSILENT('getProfiles', { id: id }, { singleInstance: true, cache, cacheMaxAgeSeconds, forceNewCache, purgeEndpointCache });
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
			// recipient: tPaymentMethodsRecipient;
			recipient: iAddress;
			profile: iProfileViewFull & { _dynamicWallet?: boolean };
			editProfile?: boolean;
			withdrawAppID?: number;
			spritz?: SpritzAppObject;
	  }
	| {
			// recipient?: tPaymentMethodsRecipient;
			recipient: iAddress;
			profile: iProfileViewFull & { _dynamicWallet?: boolean };
			editProfile: boolean;
			withdrawAppID?: number;
			spritz?: SpritzAppObject;
	  };

export class NewRecipientObject implements iAddress {
	id = -1;
	name = '';
	company = '';
	address1 = '';
	address2 = '';
	city = '';
	state = '';
	zip = '';
	country = '';
	phone = '';
	accountingVendor = '';
	accountingCategory = ''; // -1 new record
	emailAddress = '';
	ein = '';
	bankCompanyType = 0;
	bankAccountType = 0;
	bankCurrency = 'USD';
	bankFirstName = '';
	bankLastName = '';
	bankAccountNum = '';
	bankRoutingNum = '';
	bankSwiftBic = '';
	bankCountry = '';
	categoryID = 0;
	typeID = 1;
	triggerID = 0;
	linkedCustomerID = 0;
	status = 2;
	accountingVendorNewName = '';
	accountingCategoryNewName = '';
	lastTransactionDt = '';
	profiles = [];
	profilesFull = [];
	receipt = [];
	tag = '';
}

export class NewProfileObject implements iProfileViewFull {
	id = -1;
	type = 1; // None = 0 Wallet = 1 Exchange = 2 BitPay = 4 Withdraw = 5 BitRefill = 6
	segment = 1; // None = 0 Vendor = 1 Income = 2 Bank = 3 Wire = 4 GiftCard = 5 DebitCard = 6
	name = '';
	toAddress = '';
	description = '';
	addressID = 0;
	publicAddressID = 0;
	withdrawApiKey = '';
	withdrawBankName = '';
	withdrawAppID = 0;
	lastTransaction = '';
	lastAmount = 0;
	addressName = '';
	publicAddressName = '';
	withdrawExchangeID = 0;
	withdrawBankID = '';
	withdrawProxy = '';
	createDate = new Date().toUTCString();
	locked = false;
	bankSettings = {} as iBankSettings;
	withdrawSecretKeyID = '';
	isClone = false;
	recipient = {} as iAddress;
	availableExchangeProviderType = {} as iLookupItem2;
	destinationTransactionNote = '';
	toCoinCode = '';
	preferredNetwork = '';
	fiatLimit7Day = 0;
	fiatLimit30Day = 0;
	Anonymous = 0;
	exchangeDelay = 0;
	exchangeSplit = 0;
	accountingCompanySale = '';
	accountingCompanySaleProxyID = 0;
	preferredExchangeProviderAppID = 0;
	preferredExchangeProviderType = 0;
	destinationWalletOriginID = 0;
	incomingWallet = ''; // customer mapping (manual mapping from transactions, not used in wizard)
	status = eStatus.NewAdded;
	active = true; // will make profile active // 0 is deactivated
	_dynamicWallet = false;
	_toAddressRegexMatch = false;
}

export const profileSave = async (config: tProfileSaveConfig) => {
	let res: (SaveProfileResult & { existingAccount: boolean; wireApps?: any[] }) | undefined = undefined;
	let existingAccount = false;
	if (!config.recipient) {
		config.recipient = {} as iAddress;
	}
	const _NewProfile: iProfileViewFull = config.profile;
	let spritz: undefined | SpritzInput = undefined;
	let save: boolean = true;
	let wireApps: any[] = [];
	_NewProfile.active = true;
	debugger;
	if (!config.editProfile && config.recipient && config.recipient?.id) {
		const recipientData = config.recipient;
		_NewProfile.recipient = recipientData;
		if (Array.isArray(recipientData?.profilesFull) && recipientData?.profilesFull?.length) {
			const matchExistingProfile = recipientData.profilesFull.filter(
				(i: any) =>
					i.toAddress &&
					i.toAddress === _NewProfile.toAddress &&
					i.toCoinCode === _NewProfile.toCoinCode &&
					i.preferredNetwork === _NewProfile.preferredNetwork &&
					i.type === _NewProfile.type &&
					i.preferredExchangeProviderType === _NewProfile.preferredExchangeProviderType &&
					i.preferredExchangeProviderAppID === _NewProfile.preferredExchangeProviderAppID
			);
			if (matchExistingProfile.length && !existingAccount) {
				const nameUpdate = matchExistingProfile[0].name !== _NewProfile.name ? true : false;
				existingAccount = true;
				save = nameUpdate;
				config.editProfile = nameUpdate;
			}
		}
	}
	if (config.recipient && config.recipient.name === 'Generic' && !existingAccount) {
		_NewProfile.name = _NewProfile.name ?? `Generic | ${_NewProfile.toCoinCode} (${_NewProfile.preferredNetwork})`;
		_NewProfile.active = false;
		_NewProfile.addressID = config.recipient.id ?? _NewProfile.addressID;
	} else {
		if (_NewProfile.name == '' && !existingAccount) {
			_NewProfile.name = `${_NewProfile.toCoinCode} (${_NewProfile.preferredNetwork})`;
		}
		_NewProfile.addressID = config.recipient.id ?? _NewProfile.addressID;
	}
	if (config.editProfile) {
		_NewProfile.status = 3;
	}
	if (!_NewProfile.segment) {
		// FAILSAFE if segmant is 0 don't save!
		save = false;
	}

	let spritzPayload: any = undefined;
	if (config.spritz && (_NewProfile.type === eDestinationTypes.SpritzBank || _NewProfile.type === eDestinationTypes.SpritzCard || _NewProfile.type === eDestinationTypes.SpritzBill)) {
		if (config.editProfile) {
			_NewProfile.name = config.spritz.spritzConstructor.destinationName;
		} else {
			spritzPayload = {
				institutionId: config.spritz.spritzConstructor.institutiontID,
				accountNumber: config.spritz.spritzConstructor.toAddress,
				holder: config.spritz.spritzConstructor.bankInformation.holder ?? undefined,
				subType: config.spritz.spritzConstructor.bankInformation.subType ?? undefined,
				routingNumber: config.spritz.spritzConstructor.bankInformation.routingNumber ?? undefined,
				ownedByUser: config.spritz.spritzConstructor.bankInformation.ownedByUser ?? undefined
			};
			_NewProfile.type = eDestinationTypes.SpritzBill; // BILLS PAY. BANK AND CARD SUPPORT WILL BE ADDED LATER
			_NewProfile.name = config.spritz.spritzConstructor.destinationName; // SAVES ACCOUNT NUMBER TO DISPLAY ON SELECT
			_NewProfile.description = `${config.spritz.spritzConstructor.institutiontID}`;

			if (config.spritz.spritzConstructor.bankInformation.accountNumber && config.spritz.spritzConstructor.bankInformation.routingNumber && config.spritz.spritzConstructor.bankInformation.holder) {
				spritzPayload.accountNumber = config.spritz.spritzConstructor.bankInformation.accountNumber;
				_NewProfile.type = eDestinationTypes.SpritzBank;
				_NewProfile.name =
					config.spritz.spritzConstructor.bankInformation.holder +
					` (${config.spritz.spritzConstructor.bankInformation.accountNumber?.substring(config.spritz.spritzConstructor.bankInformation.accountNumber.length - 4)})`;
				_NewProfile.description = 'Bank Transaction';
			}

			_NewProfile.withdrawAppID = config.spritz.id;
			_NewProfile.addressID = config.recipient.id;
			_NewProfile.toCoinCode = 'USDC'; // TEMP - TODO: CHECK WHAT WE NEED LATER
			_NewProfile.preferredNetwork = 'ETH'; // TEMP - TODO: CHECK WHAT WE NEED LATER
			_NewProfile.status = eStatus.NewAdded;
		}
	}
	if (save) {
		const storeType = _NewProfile.type;
		const response: Response = await fetch.POSTJSON('saveProfile', { data: _NewProfile, spritz: spritzPayload });
		if (response.ok) {
			res = await response.json();
			await purgeCacheByEndpoint('getProfiles');
			if (!res) return undefined;
			if (wireApps.length) res.wireApps = wireApps;
		}
	} else if (existingAccount) {
		res = { errors: [], qbURL: '', profile: undefined, existingAccount };
	} else {
		res = undefined;
	}
	return res;
};

export const profileSaveWizard = async (config: tProfileSaveConfig) => {
	let res: (SaveProfileResult & { useExistingAccount: boolean; wireApps?: any[] }) | undefined = undefined;
	let useExistingAccount = false;
	if (!config.recipient) {
		config.recipient = {} as iAddress;
	}
	const _NewProfile = config.profile;
	let save = true;
	let wireApps: any[] = [];
	_NewProfile.active = true;
	if (!config.editProfile && config.recipient && config.recipient?.id) {
		const recipientData = config.recipient;
		if (Array.isArray(recipientData.profilesFull) && recipientData.profilesFull.length) {
			const matchExistingProfile = recipientData.profilesFull.filter(
				(i: any) =>
					i.toAddress &&
					i.toAddress === _NewProfile.toAddress &&
					i.toCoinCode === _NewProfile.toCoinCode &&
					i.preferredNetwork === _NewProfile.preferredNetwork &&
					i.preferredExchangeProviderType === _NewProfile.preferredExchangeProviderType &&
					i.preferredExchangeProviderAppID === _NewProfile.preferredExchangeProviderAppID
			);
			if (matchExistingProfile.length && !useExistingAccount) {
				const storeConfig = config;
				modal.modalKind = 'warning';
				modal.modalOpen = true;
				modal.modalTitle = 'Existing destination found';
				modal.modalText = "We've found a destination with the same wallet address, coin, network, and exchange preference.";
				modal.modalActionText = 'Use existing';
				modal.modalCloseOnSubmit = true;
				modal.modalOnSubmit = async () => {
					useExistingAccount = true;
					res = { errors: [], qbURL: '', profile: matchExistingProfile[0], useExistingAccount };
				};
				modal.create();
				save = false;
			}
		}
	}
	if (config.recipient && config.recipient.name === 'Generic') {
		_NewProfile.name = `Generic | ${_NewProfile.toCoinCode} (${_NewProfile.preferredNetwork})`;
		_NewProfile.active = false;
		_NewProfile.addressID = config.recipient.id ?? _NewProfile.addressID;
	} else {
		if (_NewProfile.name == '') {
			_NewProfile.name = `${_NewProfile.toCoinCode} (${_NewProfile.preferredNetwork})`;
		}
		_NewProfile.addressID = config.recipient.id ?? _NewProfile.addressID;
	}
	if (config.editProfile || useExistingAccount) {
		_NewProfile.status = 3;
	}
	if (!_NewProfile.segment) {
		// FAILSAFE if segmant is 0 don't save!
		save = false;
	}
	if (save) {
		const storeType = _NewProfile.type;
		const response: Response = await fetch.POSTJSON('saveProfile', { data: _NewProfile });
		if (response.ok) {
			res = await response.json();
			await purgeCacheByEndpoint('getProfiles');
			if (!res) return undefined;
			if (wireApps.length) res.wireApps = wireApps;
		}
	} else {
		res = undefined;
	}
	return res;
};

export class AddressBook {
	loadRecipients = async () => {
		const _AddressBookInterface = get(AddressBookInterface);
		const response = await fetch.POSTJSONSILENT('recipientsGet', { id: 0, details: true });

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
					// recipient._hidden = true;
				}
				recipient.profilesFull = recipient.profilesFull.sort((a, b) => {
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
		const response = await fetch.POSTJSONSILENT('recipientsRemove?id=' + id);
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
		await storeUpdate(ProfileInterface, _ProfileInterface);
	};

	saveProfile = async (profile: iProfileViewFull) => {
		await profileSave({ profile: profile, editProfile: true, recipient: {} as iAddress });
	};

	newRecipient = async (id?, clone?) => {
		const _AddressBookInterface = get(AddressBookInterface);
		_AddressBookInterface.newRecipient.id = id ? id : -1;
		_AddressBookInterface.newRecipient.modalOpen = true;
		_AddressBookInterface.newRecipient.isClone = clone ?? false;
		await storeUpdate(AddressBookInterface, _AddressBookInterface);
	};
}
