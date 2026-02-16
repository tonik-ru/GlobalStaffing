import fetch from '$lib/services/utilities/fetch';

export async function fetchAvailableExchangeProviders(
	input: availableExchangeProvidersInput,
	options: { forceNewCache?: boolean } = {}
): Promise<tAvailableExchangeProvidersResult> {
	const empty: tAvailableExchangeProvidersResult = {
		exchangeTypes: [],
		exchangeProviders: [],
		directRoute: false
	};
	const response = await fetch.POSTJSONSILENT('AvailableExchangeProviders', input, {
		cache: true,
		forceNewCache: options.forceNewCache ?? false,
		cacheMaxAgeSeconds: 60,
		singleInstance: true
	});
	if (!response.ok) return empty;
	const res = await response.json();
	return res && Array.isArray(res.exchangeProviders)
		? {
				exchangeTypes: res.exchangeTypes ?? [],
				exchangeProviders: res.exchangeProviders,
				directRoute: res.directRoute ?? false
			}
		: empty;
}
