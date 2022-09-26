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
