<script lang="ts">
	import WalletLoader from '../loaders/WalletLoader.svelte';
	import { onMount } from 'svelte';

	// DYNAMIC LOAD OF COMPONENT
	let Component;
	const loadComponent = async () => {
		const component = './DashboardWallets.svelte';
		await import(component).then((res) => (Component = res.default));
	};

	// EXECUTE DYNAMIC IMPORT
	let isMounted = false;
	onMount(async () => {
		await loadComponent();
		isMounted = true;
	});
</script>

{#if isMounted}
	<svelte:component this={Component} />
{:else}
	<WalletLoader width="100%" />
	<WalletLoader width="100%" />
	<WalletLoader width="100%" />
{/if}
