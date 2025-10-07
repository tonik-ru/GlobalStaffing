import { get, writable } from 'svelte/store';
import fetch from '$services/utilities/fetch';
import { accountInformation, accountsIncludingSub, authenticateInit, authenticateReset, authenticateRead, storeUpdate } from '$services/utilities/stores';
import { permissions } from '$services/utilities/permissions';
import { goto } from '$app/navigation';
import { getParam, gotoAdvanced } from '$services/utilities/urls';
import { calculatePercentDifference } from '$services/utilities/math';
import { Transaction } from '$lib/components/Payments3/services';
import { NewProfileObject, NewRecipientObject, profileSave, recipientSave, recipientsGet } from '$components/AddressBook/services';
import { RecurringModals } from '$components/modals/recurringModals';
import { authenticate } from '$services/utilities/stores';
import { eOfferProviderType, eOfferRisk, eOfferType, eStatus } from '$services/misc/types';
import { isProduction } from '$services/utilities/general';

export class MiningInvoiceState {}
export const MiningInvoiceStore = writable<MiningInvoiceState>(new MiningInvoiceState());

export class MiningInvoiceUIData {
	invoiceTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Pool', id: 'pool', width: 200, sortable: true },
		{ text: 'APY', id: 'apy', dataType: 'percentage', sortable: true },
		{ text: 'Reward', id: 'rewardAPY', dataType: 'percentage', sortable: true },
		{ text: 'TVL', id: 'tvl', dataType: 'currencyShort', sortable: true },
		{ text: 'Fee Tier', id: 'feeTier', dataType: 'percentage', sortable: true },
		{ text: '1D Vol', id: 'vol1', dataType: 'currencyShort', sortable: true },
		{ text: '30D Vol', id: 'vol30', dataType: 'currencyShort', sortable: true }
	];

	invoiceTableItems = [
		{
			pool: '12 3123 123123 ',
			apy: 10,
			rewardAPY: 10,
			tvl: 1000000,
			feeTier: 10
		},
		{
			pool: '12 3123 123123 ',
			apy: 10,
			rewardAPY: 10,
			tvl: 1000000,
			feeTier: 10
		}
	] as any[];
}

export class MiningInvoiceUIState {}
export const MiningInvoiceUIStore = writable<MiningInvoiceUIState>(new MiningInvoiceUIState());
