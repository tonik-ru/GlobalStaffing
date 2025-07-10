import type { PageLoad } from './$types';
import { goto } from '$app/navigation';

export const load = (async () => {
	return {
		wide: false,
		title: 'Liquid Staking',
		// contentPadding: 0,
		background: false,
		action: [
			{
				text: 'Back to Investments',
				kind: 'default ',
				callback: () => goto('/investments') //investmentServices.initNewInvestment(eInvestmentType.LIQUID_STAKING)
			}
		]
	};
}) satisfies PageLoad;
