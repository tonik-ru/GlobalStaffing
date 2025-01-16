import { writable, get } from 'svelte/store';
import { getSessionSettings } from '$lib/main-shared';
import { eTestingLevel } from '../misc/types';

class GetPermissions {
	isLoggedIn = false;
	isMasterUser = false;
	isSuperUser = false;
	testingLevel = eTestingLevel.None;
	dashboard = false;
	activity = false;
	pay = false;
	transfer = false;
	wire = false;
	bankWithdrawal = false;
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

	constructor(sessionsettings?: Session.sessionSettingsResult) {
		const _ai: Partial<Session.sessionSettingsResult> = sessionsettings ? sessionsettings : {};
		const _m: UI.menus = sessionsettings && sessionsettings.headerMenu ? sessionsettings.headerMenu : {};

		// this.staticReturnPermissions();
		this.isLoggedIn = Boolean(_ai['isLoggedIn']);
		this.isMasterUser = Boolean(_ai['isMasterUser']);
		this.isSuperUser = Boolean(_ai['isSuperUser']);
		this.testingLevel = _ai.testingLevel ?? eTestingLevel.None;
		this.dashboard = Boolean(_m['Dashboard']);
		this.activity = Boolean(_m['Transaction']);
		this.pay = Boolean(_m['Pay Bills']);
		this.transfer = Boolean(_m['Transfer Funds']);
		this.wire = Boolean(_m['Send Wire Transfer']);
		this.bankWithdrawal = Boolean(_m['Withdraw To Bank']);
		this.accounts = Boolean(_m['Accounts']);
		this.recipients = Boolean(_m['Recipients']);
		this.giftCards = Boolean(_m['Gift Cards']);
		this.invoices = Boolean(_m['Invoices']);
		this.deposit = Boolean(_m['Onetime Depost']);
		this.recurringDeposits = Boolean(_m['Recurring Deposits']);
		this.reports = Boolean(_m['Reports']);
		this.users = Boolean(_m['Users']);
		this.wallets = Boolean(_m['Wallets']);
		this.transferRules = Boolean(_m['TransferRules']);

		//BACKOFFICE
		// this.backoffice_accounting = Boolean(_m['Reports']);
		this.backoffice_compliance = Boolean(_m['Clients']) || Boolean(_m['Compliance']) ? true : false;
		this.backoffice_mining = Boolean(_m['NFT Assets']) || Boolean(_m['NFT Assets Edit']) ? true : false;
		// this.backoffice = Boolean(_m['Reports']) || this.backoffice_compliance || this.backoffice_mining ? true : false;
		this.backoffice = true;

		// SUPERUSER
		this.clients = Boolean(_m['Clients']); // can access backoffice users screen - identity verification is required to see user details (Pid1)
		this.compliance = Boolean(_m['Compliance']); // Pid1 extended -> such permission doesn't need identity verification to see the details
		this.adhoc = Boolean(_m['Adhoc Reports']);
		this.blockedIPs = Boolean(_m['Blocked IPs']);
		this.cashflow = Boolean(_m['Cashflow']);
		this.exchanges = Boolean(_m['Exchanges']);
		this.newCustomer = Boolean(_m['New Customer']);
		this.proxies = Boolean(_m['Proxies']);
		this.reserves = Boolean(_m['Reserves']);
		this.backoffice_superuser = this.clients || this.compliance || this.adhoc || this.blockedIPs || this.cashflow || this.exchanges || this.newCustomer || this.proxies || this.reserves ? true : false;

		// NFTS ADMIN / MINING
		this.NFTView = Boolean(_m['NFT Assets']);
		this.NFTEdit = Boolean(_m['NFT Assets Edit']);
	}
}

export const permissions = writable<GetPermissions>(new GetPermissions());

export const updatePermissions = async (sessionSettings?: Session.sessionSettingsResult) => {
	let ss = sessionSettings;
	if (!ss) {
		const res = await getSessionSettings({ menu: true });
		if (typeof res !== 'boolean' && typeof res !== 'undefined') {
			ss = res;
		}
	}
	permissions.update((value) => (value = new GetPermissions(ss)));
};

export const clearPermissions = async () => {
	permissions.update((value) => (value = new GetPermissions()));
};
