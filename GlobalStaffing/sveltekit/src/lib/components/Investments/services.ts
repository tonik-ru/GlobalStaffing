import { get, writable } from 'svelte/store';
import fetch from '$services/utilities/fetch';
import { accountInformation, storeUpdate } from '$services/utilities/stores';
import { permissions } from '$services/utilities/permissions';
import { goto } from '$app/navigation';
import { gotoAdvanced } from '$services/utilities/urls';

export enum ActiveInvestmentsView {
	BY_ASSET = 0,
	BY_TYPE = 1,
	BY_BALANCE = 2,
	BY_PERFORMANCE = 3
}

export enum eInvestmentsType {
	'LP' = 'LP',
	'Stake' = 'Stake'
}

export enum eInvestChartType {
	None = 0,
	Balance = 1,
	Assets = 2
}

export class InvestmentsServices {
	permissions = get(permissions);
	accountInformation = get(accountInformation);

	async getActiveInvestments() {
		const positions = await fetch.POSTJSONSILENT('GetInvestPositions', {}, { cache: true, cacheMaxAgeSeconds: 30 });
		const timeline = await fetch.POSTJSONSILENT('GetInvestTimeline', { type: eInvestChartType.Balance }, { cache: true, cacheMaxAgeSeconds: 30 });

		const positionsData = await positions.json();
		const timelineData = await timeline.json();

		console.log('positionsData', positionsData);
		console.log('timelineData', timelineData);
		await storeUpdate(ActiveInvestmentsStore, { positions: positionsData, timeline: timelineData }, { replace: true });
	}

	async initNewInvestment(type: eInvestmentsType) {
		const state = get(InvestmentsUIStore);
		state.newInvestment.type = type ?? eInvestmentsType.LP;

		if (state.newInvestment.type === eInvestmentsType.LP) {
			const LP = await this.getSwapLiquiditiyOffers();
			state.liquidityPools = LP;
		}

		await storeUpdate(InvestmentsUIStore, state, { replace: true });
	}

	async resetNewInvestment() {
		await storeUpdate(InvestmentsUIStore, new InvestmentsUIState(), { replace: true });
	}

	async getSwapLiquiditiyOffers() {
		const response = await fetch.POSTJSONSILENT('getSwapLiquiditiyOffers', {});
		if (response.ok) {
			const res = await response.json();
			return res;
		}
		return undefined;
	}

	async selectOffer(offer: Investments.SwapLiquiditiyOffer) {
		const state = get(InvestmentsUIStore);
		state.newInvestment.offerID = offer.id;
		state.newInvestment.offer = offer;
		await storeUpdate(InvestmentsUIStore, state, { replace: true });
	}
}

export class InvestmentState {
	activeInvestments: any[] = [];
	activeInvestmentsView = ActiveInvestmentsView.BY_ASSET;
}
export const InvestmentsStore = writable<InvestmentState>(new InvestmentState());

export class InvestmentsUIData {
	investmentTypes = [
		{ text: 'Liquid Staking', value: eInvestmentsType.LP },
		{ text: 'Staking', value: eInvestmentsType.Stake }
	];
	activeInvestmentsViews = [
		{ text: 'By Asset', value: ActiveInvestmentsView.BY_ASSET },
		{ text: 'By Type', value: ActiveInvestmentsView.BY_TYPE },
		{ text: 'By Balance', value: ActiveInvestmentsView.BY_BALANCE },
		{ text: 'By Performance', value: ActiveInvestmentsView.BY_PERFORMANCE }
	];

	liquidityPoolsTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Pool', id: 'pool', width: 200, sortable: false, customCellID: 'pool' },
		{ text: 'APY', id: 'apy', dataType: 'percentage', sortable: true },
		{ text: 'Reward APY', id: 'rewardAPY', dataType: 'percentage', sortable: true },
		{ text: 'TVL', id: 'tvl', dataType: 'currencyShort', sortable: true },
		{ text: 'Fee Tier', id: 'feeTier', dataType: 'percentage', sortable: true },
		{ text: '1D Vol', id: 'vol1', dataType: 'currencyShort', sortable: true },
		{ text: '30D Vol', id: 'vol30', dataType: 'currencyShort', sortable: true }
	];
}

export class InvestmentsUIState {
	newInvestment = {
		type: eInvestmentsType.LP,
		sourceID: 0,
		offerID: 0,
		offer: null as Investments.SwapLiquiditiyOffer | null,
		amount: null as number | null
	};
	liquidityPools: Investments.GetSwapLiquiditiyOffersResult = {} as Investments.GetSwapLiquiditiyOffersResult;
}
export const InvestmentsUIStore = writable<InvestmentsUIState>(new InvestmentsUIState());

export class ActiveInvestmentsState {
	positions: Investments.GetInvestPositionsResult | undefined = undefined;
	timeline: Investments.GetInvestTimelineResult | undefined = undefined;
}
export const ActiveInvestmentsStore = writable<ActiveInvestmentsState>(new ActiveInvestmentsState());
