<script lang="ts">
	import { ToggleButton, ToggleSwitch } from '$lib/services/elements';
	import Storage from '$lib/services/utilities/storage';
	import { readColorScheme } from './readColorScheme';
	const _Storage = new Storage();
	import { onMount } from 'svelte';

	let isMounted = false;
	let schemeMode = 'system';
	let displayBalances = true;

	onMount(async () => {
		schemeMode = _Storage.getCookie('dark');
		displayBalances = _Storage.getCookie('displayBalances') === '0' ? false : true;
		isMounted = true;
	});

	const toggleDarkMode = () => {
		let html = document.getElementsByTagName('html')[0];
		let mode = _Storage.setCookie('dark', schemeMode, 60 * 60 * 24 * 365);
		readColorScheme();

		// if (schemeMode === "system") {

		// }
		// let dark = storage.getCookie('dark');
		// darkActive = dark === 'true' ? true : false;
		// if (!darkActive && dark !== 'true' && dark !== 'false') {
		// 	darkActive = $prefersColorScheme === ColorScheme.Dark;
		// }
		// darkActive = !darkActive;
		// storage.setCookie('dark', darkActive ? 'true' : 'false, 60 * 60 * 24);
		// if (html) {
		// 	html.setAttribute('data-theme', darkActive ? 'dark' : 'light');
		// }
	};

	const handleDisplayBalances = () => {
		if (displayBalances) {
			_Storage.deleteCookie('displayBalances');
		} else {
			_Storage.setCookie('displayBalances', '0', 60 * 60 * 24 * 365);
		}

		setTimeout(() => {
			location.reload();
		}, 300);
	};
</script>

{#if isMounted}
	<h5 class="">Theme Settings</h5>

	<div class="row g-3">
		<div class="col-12">
			<ToggleButton
				label="Dark Mode"
				nav
				items={[
					{ text: 'System Default', value: 'system' },
					{ text: 'Light Mode', value: 'light' },
					{ text: 'Dark Mode', value: 'dark' }
				]}
				bind:selectedValue={schemeMode}
				on:select={toggleDarkMode}
			/>
		</div>

		<h6 class="mt-5">Other Settings</h6>

		<div class="col-12">
			<ToggleSwitch label="Display Balances" bind:checked={displayBalances} on:change={handleDisplayBalances} />
		</div>
	</div>
{/if}
