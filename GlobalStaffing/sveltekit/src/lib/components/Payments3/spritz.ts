import { eNetworkProvider, eBankAccountType, eStatus } from '$lib/services/misc/types';
import { get } from 'svelte/store';
import fetch from '$services/utilities/fetch';
import { storeUpdate } from '$lib/services/utilities/stores';
import { windowOpen } from '$lib/services/utilities/general';
import { PaymentsState, PaymentsStore, NewProfile, getWizardApps, Payments } from './services';

export enum eSpritzUI {
	None = 0,
	CreateApp = 1,
	SelectApp = 2,
	SelectProfile = 3,
	SelectSpritzPayType = 4,
	SpritzEnterAccount = 5,
	EditProfile = 6,
	EnterBankingInformation = 7,
	LinkAccountEnterCode = 8
}

export class SpritzAppObject {
	ui = {
		step: 0 as eSpritzUI,
		stepModal: false,
		newBillAccount: true,
		kyc: {
			showNotification: false,
			kycURL: '',
			appID: 0
		}
	};
	id: number = 0;
	userData: tSpritzAccountData = {} as tSpritzAccountData;
	spritzApps: AddressBook.app[] = [] as AddressBook.app[];
	spritzConstructor = {
		accountEmail: '',
		billTypes: [] as Array<iDataItem>,
		billTypeID: -1,
		billTypeName: '',
		searchPhrase: '',
		searchedPhrase: '',
		billAccounts: [] as Array<iDataItem>,
		billAccountID: -1,
		institutions: [] as Array<iDataItem>,
		institutiontID: '',
		institutionSelected: {} as iDataItem,
		toAddress: '',
		destinationName: '',
		bankInformation: {
			accountNumber: '',
			routingNumber: '',
			subType: eBankAccountType.Checking as eBankAccountType,
			holder: '',
			ownedByUser: false
		},
		linkExisting: false,
		linkExistingCode: ''
	};
}
//loadInvoices = async (config: { state?: Payments; purgeCache?: boolean } = {}) => {
// let { state = get(PaymentsInterface), purgeCache = false } = config;

export const createSpritzUser = async (config: { state: PaymentsState }) => {
	const { state } = config;
	const _SpritzApp = state.spritz;
	const payload = {
		Email: _SpritzApp.spritzConstructor.accountEmail,
		useExisting: undefined as boolean | undefined,
		otp: undefined as string | undefined
	};
	if (_SpritzApp.spritzConstructor.linkExisting && _SpritzApp.spritzConstructor.linkExistingCode) {
		payload.useExisting = true;
		payload.otp = _SpritzApp.spritzConstructor.linkExistingCode.trim();
	}

	const response = await fetch.POSTJSONSILENT('createSpritzUser', payload, { cache: true, cacheMaxAgeSeconds: 10 });
	let spritzRes: iSaveAppResult | undefined = undefined;
	if (response.ok) {
		const res: iSaveAppResult = await response.json();
		spritzRes = res;
	}
	return spritzRes;
};

export const getSpritzApps = async (config: { apps?: AddressBook.app[]; forcePull?: boolean } = {}) => {
	const { apps = config.apps ?? (await getWizardApps(config.forcePull)), forcePull = false } = config;

	const spritzApps = Array.isArray(apps) ? (apps?.filter((i) => i.provider === eNetworkProvider.Spritz) ?? []) : (apps?.apps?.filter((i) => i.provider === eNetworkProvider.Spritz) ?? []);
	for (let i in spritzApps) {
		if (spritzApps[i].providerSpritzData?.id) {
			spritzApps[i]['_providerSpritzDataID'] = spritzApps[i].providerSpritzData.id;
			spritzApps[i]['_providerSpritzDataEmail'] = spritzApps[i].providerSpritzData.email;
		}
	}
	return spritzApps;
};

export const refreshSpritzUser = async (config: { AppId?: number; purgeCache?: boolean }) => {
	const { AppId = 0, purgeCache = false } = config;
	const response = await fetch.POSTJSONSILENT('RefreshSpritzUser', { AppId: AppId }, { cache: true, cacheMaxAgeSeconds: 15, forceNewCache: purgeCache });
	if (response.ok) {
		const res = await response.json();
		return res;
	}
};

export const getSpritzBillTypes = async () => {
	const response = await fetch.POSTJSONSILENT('getSpritzBillTypes', {}, { cache: true, cacheMaxAgeSeconds: 60 * 10 });
	if (response.ok) {
		const res = await response.json();
		// for each of list find item and look for Value and captialize letters in the string and put space between words example  Value: "AutoLoan" -> Value: "Auto Loan"
		const billTypes = res.map((item: any) => {
			return {
				...item,
				Value: item.Value.replace(/([A-Z])/g, ' $1').trim()
			};
		});
		return billTypes;
	}
};

export const spritzConstruct = async (state: PaymentsState) => {
	const $payments = state;
	const _SpritzApp = $payments.spritz;

	if (!$payments.ui.settings?.apps?.length) {
		const apps = await getSpritzApps();
		$payments.ui.settings.apps = apps ?? ([] as AddressBook.app[]);
	}
	const spritzApps = await getSpritzApps({ apps: $payments.ui.settings.apps });
	_SpritzApp.userData = spritzApps.find((i) => i.id === _SpritzApp.id)?.providerSpritzData ?? ({} as tSpritzAccountData);

	if (!_SpritzApp.spritzConstructor.billTypes.length) {
		_SpritzApp.spritzConstructor.billTypes = await getSpritzBillTypes();
	}

	return _SpritzApp;
};

export const getSpritzInstitutions = async (searchPhrase: string, billTypeID?: number) => {
	const $payments = get(PaymentsStore);
	const _SpritzApp = $payments.spritz;
	let payload = {
		Keyword: searchPhrase,
		BillType: Number(billTypeID) ?? undefined
	};
	let institutions: Array<iDataItem> = [] as Array<iDataItem>;
	const response = await fetch.POSTJSONSILENT('getSpritzInstitutions', payload, { cache: true, cacheMaxAgeSeconds: 10 });
	if (response.ok) {
		const res = await response.json();
		institutions = res;
	}
	$payments.spritz.spritzConstructor.institutions = institutions;
	$payments.spritz.spritzConstructor.searchedPhrase = searchPhrase;
	await storeUpdate(PaymentsStore, $payments, { replace: true });
	return institutions;
};

export const spritzInstitutionsSearch = async () => {
	const $payments = get(PaymentsStore);
	const _SpritzApp = $payments.spritz;
	if (_SpritzApp.spritzConstructor.searchPhrase) {
		await getSpritzInstitutions(_SpritzApp.spritzConstructor.searchPhrase, _SpritzApp.spritzConstructor.billTypeID);
	}
};

export const getSpritzBillAccounts = async (appID) => {
	const response = await fetch.POSTJSONSILENT('getSpritzBillAccounts', { AppId: appID }, { cache: true, cacheMaxAgeSeconds: 60 * 5 });
	let billAccounts = [];
	if (response.ok) {
		const res = await response.json();
		billAccounts = res;
		await storeUpdate(SpritzApp, { 'spritzConstructor.billAccounts': res }, { replace: false });
	}
	return billAccounts;
};

export const spritzSaveProfile = async (_SpritzApp: SpritzAppObject) => {
	const _NewProfile = get(NewProfile);
	_NewProfile.name = _SpritzApp.spritzConstructor.destinationName;
	_NewProfile.status = eStatus.Updated;
	let res;
	const response: Response = await fetch.POSTJSON('saveProfile', {
		data: _NewProfile
	});
	if (response.ok) {
		res = response.json();
	}
	return res;
};

export const spritzDestinationName = async () => {
	const $payments = get(PaymentsStore);
	const _SpritzApp = $payments.spritz;
	const toAddress = _SpritzApp.spritzConstructor.toAddress;
	const toAddressProcess = toAddress ? toAddress.substring(toAddress.length - 4) : '';
	const destName = `${_SpritzApp.spritzConstructor.institutionSelected.Value}${toAddressProcess ? ' (' + toAddressProcess + ')' : ''}`;
	$payments.spritz.spritzConstructor.destinationName = destName;
	await storeUpdate(PaymentsStore, $payments, { replace: true });
	return destName;
};

export const wizardRemoveSpritzApp = async (spritzApp) => {
	// const res = await deleteApp(spritzApp);
	// let _spritzApps = await this.getSpritzApps(undefined, true);
	// const _SpritzApp = get(SpritzApp);
	// _SpritzApp.spritzApps = _spritzApps;
	// if (!_spritzApps.length) {
	// 	_SpritzApp.ui.step = eSpritzUI.CreateApp;
	// } else {
	// 	_SpritzApp.ui.step = eSpritzUI.SelectApp;
	// }
	// await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
	// return res;
};

export const spritzUINewApp = async (type) => {
	// const _SpritzApp = get(SpritzApp);
	// const _PaymentsInterface = get(PaymentsInterface);
	// const SpritzDestintations = _PaymentsInterface.recipient.data.recipients[0].profilesFull.filter(
	// 	(i) => i.type === eDestinationTypes.SpritzBill || i.type === eDestinationTypes.SpritzBank || i.type === eDestinationTypes.SpritzCard
	// );
	// const spritzApps = await this.getSpritzApps(undefined, true);
	// _SpritzApp.spritzApps = spritzApps;
	// if (spritzApps.length && type !== 'app') {
	// 	_SpritzApp.ui.step = eSpritzUI.SelectApp;
	// } else {
	// 	_SpritzApp.ui.step = eSpritzUI.CreateApp;
	// }
	// await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
};

export const spritzBankMode = async () => {
	const _SpritzApp = get(SpritzApp);
	const _PaymentsInterface = get(PaymentsInterface);
	_SpritzApp.ui.step = eSpritzUI.EnterBankingInformation;
	await storeUpdate(SpritzApp, _SpritzApp, { replace: true });
};
