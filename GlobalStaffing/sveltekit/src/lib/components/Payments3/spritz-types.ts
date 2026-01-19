import { eBankAccountType } from '$lib/services/misc/types';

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
		institutionName: '',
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
