/// <reference types="svelte" />

// import { SvelteComponentTyped } from 'svelte';

declare namespace svelte.JSX {
	type dateComponent = {
		min18Years: boolean;
	};

	type inputConfig = {
		date: dateComponent;
	};
}
