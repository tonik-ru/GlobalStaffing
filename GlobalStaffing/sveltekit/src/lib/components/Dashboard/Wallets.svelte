<script lang="ts">
	import { WalletGroupLoader, WalletMenuLoader } from '$lib/services/loaders';
	import LineLoader from '../loaders/LineLoader.svelte';
	import { onMount, type ComponentType } from 'svelte';
	import { accounts } from '$lib/services/utilities/stores';
	import { getAccounts } from './services';
	import { Dropdown, MutliSelect } from '$lib/services/elements';

	// DYNAMIC LOAD OF COMPONENT
	let Component: ComponentType;
	const loadComponent = async () => {
		Component = (await import('./DashboardWallets.svelte')).default;
	};

	// EXECUTE DYNAMIC IMPORT
	let isMounted = false;
	onMount(async () => {
		if (!$accounts.length) {
			await getAccounts({ cache: true });
		}
		await loadComponent();
		isMounted = true;
	});

	let test = [];
	let test2 = [];
</script>

<!-- <MutliSelect
	label="Multi Item Dropdown"
	id="cboStatus"
	placeholder="Select..."
	search
	items={[
		{ text: 'Any', value: '' },
		{ text: 'Almost Complete', value: '8' },
		{ text: 'Cancelled', value: '3' },
		{ text: 'Cleanup', value: '9' },
		{ text: 'Complete', value: '2' },
		{ text: 'Pending', value: '1' },
		{ text: 'Preparing Reserve', value: '6' },
		{ text: 'Processing', value: '4' },
		{ text: 'Processing', value: '7' },
		{ text: 'Processing Int', value: '5' },
		{ text: 'Unknown', value: '0' },
		{ text: 'Waiting admin confirmation', value: '-1' }
	]}
	bind:selectedArray={test}
/>

<MutliSelect
	label="Multi Item Dropdown"
	id="cboStatus"
	search
	items={[
		{ text: 'Any', value: '' },
		{ text: 'Almost Complete', value: '8' },
		{ text: 'Cancelled', value: '3' },
		{ text: 'Cleanup', value: '9' },
		{ text: 'Complete', value: '2' },
		{ text: 'Pending', value: '1' },
		{ text: 'Preparing Reserve', value: '6' },
		{ text: 'Processing', value: '4' },
		{ text: 'Processing', value: '7' },
		{ text: 'Processing Int', value: '5' },
		{ text: 'Unknown', value: '0' },
		{ text: 'Waiting admin confirmation', value: '-1' }
	]}
	style="width:250px"
	bind:selectedArray={test}
/> -->

{#if isMounted}
	<svelte:component this={Component} />
{:else}
	<WalletMenuLoader />
	<WalletGroupLoader />
{/if}
