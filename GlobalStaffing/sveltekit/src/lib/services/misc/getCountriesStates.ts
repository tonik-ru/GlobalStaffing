import fetch from '../utilities/fetch';
import Storage from '../utilities/storage';
import { codes } from './phoneCodes.json';
const storage = new Storage();

export const getCountries = async () => {
	const stored = storage.get('countryList');
	let countries = stored ? JSON.parse(stored) : undefined;
	if (!countries) {
		const c = await fetch.POST('getCountries', {});
		countries = await c.json();
		storage.set('countryList', JSON.stringify(countries));
	}
	return countries;
};

export const getStates = async (countryCode = 'US') => {
	if (!countryCode) return;
	const s = await fetch.POST('getStatesByCountry', { code: countryCode }, false);
	const states = await s.json();
	return states.states;
};

export const countryCodeToPhoneCode = (countryCode: string) => {
	const selected = codes[countryCode.toUpperCase() as never];
	return selected;
};
