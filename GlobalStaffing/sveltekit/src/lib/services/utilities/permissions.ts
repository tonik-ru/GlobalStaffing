import { writable, get } from 'svelte/store';
import { getSessionSettings } from '$lib/main-shared';
import { eTestingLevel } from '../misc/types';
import { storeUpdate } from './stores';
import fetch from './fetch';
import { Settings } from '$lib/components/Settings/services';

export class GetPermissions {
	settingsData = {} as Settings.getSettingsDataResult;

	isLoggedIn = false;
	isMasterUser = false;
	isSuperUser = false;
	testingLevel = eTestingLevel.None;
	tester = false;
	dashboard = false;
	activity = false;
	payment = false;
	pay = false;
	transfer = false;
	wire = false;
	bankWithdrawal = false;
	anyTransaction = false;
	accounts = false;
	recipients = false;
	giftCards = false;
	invoices = false;
	deposit = false;
	recurringDeposits = false;
	reports = false;
	users = false;
	wallets = false;
	transferRules = false;

	backoffice = false;
	backoffice_accounting = false;
	backoffice_compliance = false;
	backoffice_accounts = false;
	backoffice_mining = false;

	// SUPERUSER
	clients = false; // can access backoffice users screen - identity verification is required to see user details (Pid1)
	compliance = false; // Pid1 extended -> such permission doesn't need identity verification to see the details
	adhoc = false;
	blockedIPs = false;
	cashflow = false;
	exchanges = false;
	newCustomer = false;
	proxies = false;
	reserves = false;

	backoffice_superuser = false;

	// WATTUM
	NFTView = false;
	NFTEdit = false;

	constructor(sessionsettings?: Session.sessionSettingsResult, settingsData?: Settings.getSettingsDataResult) {
		const _ai: Partial<Session.sessionSettingsResult> = sessionsettings ? sessionsettings : {};
		// const _m: UI.menus = sessionsettings && sessionsettings.headerMenu ? sessionsettings.headerMenu : {};
		const _permissions = sessionsettings && sessionsettings.permissions ? sessionsettings.permissions : ({} as Session.Permissions);

		this.settingsData = settingsData ? settingsData : ({} as Settings.getSettingsDataResult);

		this.isLoggedIn = Boolean(_ai['isLoggedIn']);
		this.isMasterUser = Boolean(_ai['isMasterUser']);
		this.isSuperUser = Boolean(_ai['isSuperUser']);
		this.testingLevel = _ai.testingLevel ?? eTestingLevel.None;
		this.tester = _ai.testingLevel === eTestingLevel.Alpha || _ai.testingLevel === eTestingLevel.Beta ? true : false;

		this.dashboard = true;
		this.activity = _permissions.activity;
		this.payment = _permissions.payment;
		this.accounts = _permissions.wallets;
		this.recipients = _permissions.recipient;
		this.giftCards = true;
		this.invoices = _permissions.activity;
		this.deposit = true;
		this.recurringDeposits = true;
		this.reports = _permissions.reports;
		this.users = _permissions.users;
		this.wallets = _permissions.wallets;
		this.transferRules = _permissions.transferRules;

		//BACKOFFICE ITEMS
		// this.backoffice_accounting = Boolean(_m['Reports']);
		this.backoffice_compliance = _permissions.globalKYC || _permissions.globalTransactions || _permissions.globalUsers ? true : false;
		this.backoffice_mining = _permissions.nftAssets || _permissions.nftAssetsEdit ? true : false;
		this.backoffice_accounts = this.isSuperUser || this.settingsData?.user?.id === 14 || this.settingsData?.user?.id === 15 || this.settingsData?.user?.id === 37 ? true : false;

		// SUPERUSER
		this.clients = _permissions.globalUsers;
		this.compliance = _permissions.globalKYC;
		this.adhoc = this.isMasterUser ? true : false; //Boolean(_m['Adhoc Reports']);
		this.blockedIPs = this.isMasterUser ? true : false; //Boolean(_m['Blocked IPs']);
		this.cashflow = this.isMasterUser ? true : false; //Boolean(_m['Cashflow']);
		this.exchanges = this.isMasterUser && this.isSuperUser ? true : false; //Boolean(_m['Exchanges']);
		this.newCustomer = this.isMasterUser && (this.isSuperUser || this.users) ? true : false; //Boolean(_m['New Customer']);
		this.proxies = this.isMasterUser ? true : false; //Boolean(_m['Proxies']);
		this.reserves = this.isMasterUser && this.isSuperUser ? true : false; //Boolean(_m['Reserves']);
		this.backoffice_superuser =
			this.isSuperUser ||
			this.backoffice_accounts ||
			this.clients ||
			this.compliance ||
			this.adhoc ||
			this.blockedIPs ||
			this.cashflow ||
			this.exchanges ||
			this.newCustomer ||
			this.proxies ||
			this.reserves
				? true
				: false;

		// NFTS ADMIN / MINING
		this.NFTView = _permissions.nftAssets; //Boolean(_m['NFT Assets']);
		this.NFTEdit = _permissions.nftAssetsEdit; //Boolean(_m['NFT Assets Edit']);

		// BACKOFFICE
		this.backoffice =
			this.reports || this.backoffice_compliance || this.backoffice_mining || this.backoffice_superuser || this.backoffice_accounts || this.testingLevel === eTestingLevel.Alpha || this.tester
				? true
				: false;
	}
}

export const permissions = writable<GetPermissions>(new GetPermissions());

export const updatePermissions = async (sessionSettings?: Session.sessionSettingsResult) => {
	const coreSettings = new Settings();
	let ss = sessionSettings;
	let cid = sessionSettings?.cid ?? -1;
	if (!ss) {
		const res = await getSessionSettings();
		if (typeof res !== 'boolean' && typeof res !== 'undefined') {
			ss = res;
			cid = ss.cid;
		}
	}
	const settingsData = ss?.isLoggedIn && ss.cid > 0 ? await coreSettings.getSettingsData() : ({} as Settings.getSettingsDataResult);
	await storeUpdate(permissions, new GetPermissions(ss, settingsData));
	return cid;
	// permissions.update((value) => (value = new GetPermissions(ss)));
};

export const clearPermissions = async () => {
	permissions.update((value) => (value = new GetPermissions()));
};
