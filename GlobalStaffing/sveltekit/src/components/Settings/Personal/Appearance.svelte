<script context="module">
	import { get } from 'svelte/store';
	import { ColorScheme, prefersColorScheme } from 'svelte-window-stores/appearance';
	import Storage from '../../../services/utilities/storage';
	import { themeData, storeUpdate } from '../../../services/utilities/stores';
	import { updateStatusBarColor } from '../../../services/misc/statusBarColor';

	const _Storage = new Storage();

	export const readColorScheme = async () => {
		let mode = _Storage.getCookie('dark');
		if ((mode !== 'dark' && mode !== 'light') || mode === 'system') {
			mode = get(prefersColorScheme) === ColorScheme.Dark ? 'dark' : 'light';
		}
		let html = document.getElementsByTagName('html')[0];
		if (html) {
			html.setAttribute('data-theme', mode);
		}
		storeUpdate(themeData, [{ darkMode: mode == 'dark' ? true : false }]);
		updateStatusBarColor();
	};
</script>

<script lang="ts">
	import { ToggleButton } from '../../../services/elements';
	import { onMount } from 'svelte';

	let isMounted = false;
	let schemeMode = 'system';
	onMount(async () => {
		schemeMode = _Storage.getCookie('dark');
		isMounted = true;
	});

	const toggleDarkMode = () => {
		let html = document.getElementsByTagName('html')[0];
		let mode = _Storage.setCookie('dark', schemeMode);
		readColorScheme();
		// if (schemeMode === "system") {

		// }
		// let dark = storage.getCookie('dark');
		// darkActive = dark === 'true' ? true : false;
		// if (!darkActive && dark !== 'true' && dark !== 'false') {
		// 	darkActive = $prefersColorScheme === ColorScheme.Dark;
		// }
		// darkActive = !darkActive;
		// storage.setCookie('dark', darkActive ? 'true' : 'false');
		// if (html) {
		// 	html.setAttribute('data-theme', darkActive ? 'dark' : 'light');
		// }
	};
</script>

{#if isMounted}
	<div class="bg-white">
		<div class="col-12 col-md-8">
			<h5 class="my-4">Theme Settings</h5>

			<ToggleButton
				label="Dark Mode"
				nav
				items={[
					{ text: 'System Default', value: 'system' },
					{ text: 'Light Mode', value: 'light' },
					{ text: 'Dark Mode', value: 'dark' },
				]}
				bind:selectedValue={schemeMode}
				on:select={toggleDarkMode}
			/>
		</div>
	</div>
{/if}
