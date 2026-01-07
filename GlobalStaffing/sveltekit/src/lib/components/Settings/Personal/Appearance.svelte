<script context="module" lang="ts">
	import { writable } from 'svelte/store';
	import Storage from '$lib/services/utilities/storage';
	import { RecurringModals } from '$components/modals/recurringModals';
	const _Storage = new Storage();
	const recurringModals = new RecurringModals();

	export const schemeMode = writable('system');

	export const changeColorMode = async (mode: 'system' | 'light' | 'dark') => {
		let html = document.getElementsByTagName('html')[0];
		let m = _Storage.setCookie('dark', mode, 60 * 60 * 24 * 365);
		schemeMode.set(mode);
		await readColorScheme();
		recurringModals.hellobar_info({ open: true, message: 'The theme has been changed to <b>' + mode + '</b> mode', title: 'Theme Changed', timeout: 3000 });
	};
</script>

<script lang="ts">
	import { ToggleButton, ToggleSwitch } from '$lib/services/elements';
	import { readColorScheme } from './readColorScheme';
	import { onMount } from 'svelte';
	import { storage } from '$components/Login/services';
	import { reducedMotionStore } from '$lib/services/misc/reducedMotion';

	let isMounted = false;
	let displayBalances = true;
	let reducedMotion = false;

	onMount(async () => {
		schemeMode.set(_Storage.getCookie('dark'));
		displayBalances = _Storage.getCookie('displayBalances') === '0' ? false : true;
		reducedMotion = _Storage.getCookie('reducedMotion') === '1' ? true : false;
		reducedMotionStore.set(reducedMotion);
		isMounted = true;
	});

	$: console.log($schemeMode);

	const toggleDarkMode = () => {
		let html = document.getElementsByTagName('html')[0];
		let mode = _Storage.setCookie('dark', $schemeMode, 60 * 60 * 24 * 365);
		readColorScheme();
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
	const handleReducedMotion = () => {
		if (reducedMotion) {
			_Storage.setCookie('reducedMotion', '1', 60 * 60 * 24 * 365);
		} else {
			_Storage.deleteCookie('reducedMotion');
		}
		reducedMotionStore.set(reducedMotion);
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
					{ text: 'Light Mode', value: 'light' },
					{ text: 'Dark Mode', value: 'dark' },
					{ text: 'System Default', value: 'system' }
				]}
				bind:selectedValue={$schemeMode}
				on:select={toggleDarkMode}
			/>
		</div>
		<span class="fs80 flex flex-row items-center gap-1">
			<span class="shortcut">Shortcut</span>
			Press <span class="shortcut-key">[SHIFT]</span> key twice to cycle through themes
		</span>
		<h6 class="mt-5">Other Settings</h6>
		<div class="col-12">
			<ToggleSwitch label="Display Balances" bind:checked={displayBalances} on:change={handleDisplayBalances} />
		</div>
		<div class="col-12">
			<ToggleSwitch label="Reduced Motion" bind:checked={reducedMotion} on:change={handleReducedMotion} />
		</div>
	</div>
{/if}
