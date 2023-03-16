import { writable, get } from 'svelte/store';
import { getSessionSettings } from '../../main-shared';

// const _ai: Partial<iSessionSettingsResult> = get(accountInformation);
// const _m: any = get(menus);
// console.log(_m);

class GetPermissions {
	isLoggedIn = false;
	isMasterUser = false;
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

	// BACKOFFICE
	clients = false; // can access backoffice users screen - identity verification is required to see user details (Pid1)
	compliance = false; // Pid1 extended -> such permission doesn't need identity verification to see the details
	adhoc = false;
	blockedIPs = false;
	cashflow = false;
	exchanges = false;
	newCustomer = false;
	proxies = false;
	reserves = false;

	// WATTUM
	NFTView = false;
	NFTEdit = false;

	constructor(sessionsettings?: iSessionSettingsResult) {
		const _ai: Partial<iSessionSettingsResult> = sessionsettings ? sessionsettings : {};
		const _m: tMenus = sessionsettings && sessionsettings.headerMenu ? sessionsettings.headerMenu : {};

		// this.staticReturnPermissions();
		this.isLoggedIn = Boolean(_ai['isLoggedIn']);
		this.isMasterUser = Boolean(_ai['isMasterUser']);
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

		// BACKOFFICE
		this.clients = Boolean(_m['Clients']); // can access backoffice users screen - identity verification is required to see user details (Pid1)
		this.compliance = Boolean(_m['Compliance']); // Pid1 extended -> such permission doesn't need identity verification to see the details
		this.adhoc = Boolean(_m['Adhoc Reports']);
		this.blockedIPs = Boolean(_m['Blocked IPs']);
		this.cashflow = Boolean(_m['Cashflow']);
		this.exchanges = Boolean(_m['Exchanges']);
		this.newCustomer = Boolean(_m['New Customer']);
		this.proxies = Boolean(_m['Proxies']);
		this.reserves = Boolean(_m['Reserves']);

		// WATTUM
		this.NFTView = Boolean(_m['NFT Assets'] && _ai && _ai.cid == 195);
		this.NFTEdit = Boolean(_m['NFT Assets Edit'] && _ai && _ai.cid == 195);
	}
}

export const permissions = writable<GetPermissions>(new GetPermissions());

export const updatePermissions = async (sessionSettings?: iSessionSettingsResult) => {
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
