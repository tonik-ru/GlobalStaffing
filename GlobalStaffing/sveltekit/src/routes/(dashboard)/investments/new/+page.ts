import type { PageLoad } from './$types';
import { goto } from '$app/navigation';

export const load = (async () => {
	return {
		wide: false,
		title: 'Liquid Staking',
		background: false,
		action: [
			{
				text: 'My Investments',
				callback: () => goto('/investments') //investmentServices.initNewInvestment(eInvestmentType.LIQUID_STAKING)
			}
		]
	};
}) satisfies PageLoad;
