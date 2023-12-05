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
</script>

{#if isMounted}
	<svelte:component this={Component} />
{:else}
	<WalletMenuLoader />
	<WalletGroupLoader />
{/if}
