import { writable, derived, get } from 'svelte/store';
import { accountInformation, menus } from './stores';

const _ai = get(accountInformation)
const _m = get(menus)

const setPermissions = {
	// GENERAL
	

	// WATTUM
	NFTView: _m['NFT Assets'] && _ai.cid == 195,
	NFTEdit: _m['NFT Assets Edit'] && _ai.cid == 195,
};

export const permissions = writable(setPermissions);