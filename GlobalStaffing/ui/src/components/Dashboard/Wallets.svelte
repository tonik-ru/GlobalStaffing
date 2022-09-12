<script lang="ts">
	import WalletLoader from '../loaders/WalletLoader.svelte';
	import { onMount } from 'svelte';
	import { accounts } from '../../services/utilities/stores';
	import { getAccounts } from './services';

	export let walletsMounted = false;

	// DYNAMIC LOAD OF COMPONENT
	let Component;
	const loadComponent = async () => {
		const component = './DashboardWallets.svelte';
		await import(component).then((res) => (Component = res.default));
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
	<WalletLoader width="100%" />
	<WalletLoader width="100%" />
	<WalletLoader width="100%" />
{/if}
