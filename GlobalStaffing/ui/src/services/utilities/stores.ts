import { writable } from 'svelte/store';

export const sessionSettings = writable(undefined);
export const balanceChange = writable(false);