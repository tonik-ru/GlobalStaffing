import { writable, derived, get } from 'svelte/store';
import { accountInformation, menus } from './stores';

const _ai = get(accountInformation);
const _m = get(menus);

const setPermissions = {
	// GENERAL
	isLoggedIn: _ai.isLoggedIn,
	isMasterUser: _ai.isMasterUser,
	dashboard: _m['Dashboard'],
	activity: _m['Transaction'],
	pay: _m['Pay Bills'],
	transfer: _m['Transfer Funds'],
	wire: _m['Send Wire Transfer'],
	bankWithdrawal: _m['Withdraw To Bank'],
	accounts: _m['Accounts'],
	recipients: _m['Recipients'],
	giftCards: _m['Gift Cards'],
	invoices: _m['Invoices'],
	deposit: _m['Onetime Deposit'],
	recurringDeposits: _m['Recurring Deposits'],
	reports: _m['Reports'],
	users: _m['Users'],

	// BACKOFFICE
	clients: _m['Clients'],
	adhoc: _m['Adhoc Reports'],
	blockedIPs: _m['Blocked IPs'],
	cashflow: _m['Cashflow'],
	compliance: _m['Compliance'],
	exchanges: _m['Exchanges'],
	newCustomer: _m['New Customer'],
	proxies: _m['Proxies'],
	reserves: _m['Reserves'],

	// WATTUM
	NFTView: _m['NFT Assets'] && _ai.cid == 195,
	NFTEdit: _m['NFT Assets Edit'] && _ai.cid == 195,
};

export const permissions = writable(setPermissions);
