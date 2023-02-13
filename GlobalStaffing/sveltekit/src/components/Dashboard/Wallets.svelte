<script lang="ts">
	import { WalletGroupLoader, WalletMenuLoader } from '../../services/loaders';
	import LineLoader from '../loaders/LineLoader.svelte';
	import { onMount } from 'svelte';
	import { accounts } from '../../services/utilities/stores';
	import { getAccounts } from './services';

	// DYNAMIC LOAD OF COMPONENT
	let Component: any;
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
