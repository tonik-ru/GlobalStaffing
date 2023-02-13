/// <reference types="svelte" />

// import { SvelteComponentTyped } from 'svelte';

declare namespace svelte.JSX {
	type HTMLAttrs<T> = {
		[key in keyof EventList as `on${key}`]?: CustomEventHandler<T, EventList[key]>;
	};
	interface HTMLAttributes<T> extends HTMLAttrs<T> {
		hover?: CompositionEventHandler<T>;
		leave?: CompositionEventHandler<T>;
		'overflow-y'?: any; // BottomPane component CupertinoPane
		'hide-on-bottom'?: any; // BottomPane component CupertinoPane
	}
}

interface Dictionary<T> {
	[Key: string]: T;
}

/* START: BBA GLOBALS */
declare interface SessionSettingsOutput {
	locale: string;
	currency: string;
	cryptoDefault: string;
	decimals: string;
	thousands: string;
	currencyFormat: string;
	theme: number;
	dictDt: string;
	isLoggedIn: boolean;
	isSuperUser: boolean;
	isMasterUser: boolean;
	tokenDt: string;
	publicTokens?: {
		coinCode: string;
		coinCodeDisplay: string;
		decimals: number;
		network: string;
		isCredit: boolean;
		displayName: string;
	}[];
	headerMenu?: {
		[key: string]: string;
	};
	customerName: string;
	startDate: string;
	firstName: string;
	emailAddress: string;
	countryCode: string;
	approvals: {
		id: string;
		transactionID: string;
		customer: string;
		triggerBy: string;
		amountFiat: string;
		type: string;
		detail: string;
	}[];
	notifications: {
		id: string;
		transactionID: string;
		customer: string;
		triggerBy: string;
		amountFiat: string;
		type: string;
		detail: string;
	}[];
	escrow: number;
	availableFunds: number;
	customerList: null;
	pendingInvoices: number;
	gasPrices: null;
	announcements: any[];
	customerState: number;
	publicInvoice: boolean;
	reserveID: number;
	systemState: number;
	accountingToken: boolean;
	kycLevel: number;
	uKycId: number;
	uid: number;
	cid: number;
	kycApproved: boolean;
	kycSubmitted: boolean;
	kycRejectReasons: null;
	loginStatus: number;
	captchaNeeded: boolean;
	advancedSettings: boolean;
}
/* END: BBA GLOBALS */

/* START: Payments */
interface User {
	name: string;
	age: number;
}
interface User2 {
	name: string;
	age: number;
}
/* END: Payments */
