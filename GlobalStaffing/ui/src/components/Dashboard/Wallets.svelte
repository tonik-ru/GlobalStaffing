<script lang="ts">
	import WalletLoader from '../loaders/WalletLoader.svelte';
	import LineLoader from '../loaders/LineLoader.svelte';
	import { onMount } from 'svelte';
	import { accounts } from '../../services/utilities/stores';
	import { getAccounts } from './services';
	import { device } from '../../services/utilities/general';

	export let walletsMounted = false;

	// DYNAMIC LOAD OF COMPONENT
	let Component;
	const loadComponent = async () => {
		Component = (await import('./DashboardWallets.svelte')).default;
	};

	// EXECUTE DYNAMIC IMPORT
	let isMounted = false;
	onMount(async () => {
		if (!$accounts.length) {
			await getAccounts();
		}
		await loadComponent();
		isMounted = true;
		walletsMounted = true;
	});
</script>

{#if isMounted}
	<svelte:component this={Component} />
{:else}
	{#if !$device.desktop}
		<div class="dash_m_balance d-flex flex-column justify-content-center align-items-center bg-primary pb-4 pt-3">
			<span class="db fs120 mfs160 t-bold lh-1 mb-1 bg-primary-text"><LineLoader width="60%" /></span>
			<span class="db text-muted fs70 w100 lh-1 nowrap text-center text-md-start bg-primary-text">Total Available Balance</span>
			<div class="dash_toolbar d-flex flex-row gap-2 dash_settings_tb justify-content-between justify-content-md-end px-3 px-md-2 px-md-0 mb-2 mb-md-3 mb-md-0" style="height:40px;" />
		</div>
	{/if}
	<WalletLoader width="100%" />
	<WalletLoader width="100%" />
	<WalletLoader width="100%" />
{/if}
