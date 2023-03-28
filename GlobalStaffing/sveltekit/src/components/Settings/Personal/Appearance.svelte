<script context="module">
	import Storage from '../../../services/utilities/storage';
	// import { readColorScheme } from './readColorScheme'; // yangqs

	const _Storage = new Storage();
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

	const toggleDarkMode = async () => {
		let html = document.getElementsByTagName('html')[0];
		let mode = _Storage.setCookie('dark', schemeMode);
		// await readColorScheme();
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
					{ text: 'Dark Mode', value: 'dark' }
				]}
				bind:selectedValue={schemeMode}
				on:select={toggleDarkMode}
			/>
		</div>
	</div>
{/if}
