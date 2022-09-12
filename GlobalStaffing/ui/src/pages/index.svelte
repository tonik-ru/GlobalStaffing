<!-- routify:meta wide=false -->
<script>
	import { onMount } from 'svelte';
	// import Dashboard from '../components/Dashboard/Dashboard.svelte';
	import Wallets from '../components/Dashboard/Wallets.svelte';
	import Activity from '../components/Dashboard/Activity.svelte';
	import WalletLoader from '../components/loaders/WalletLoader.svelte';
	import { accountInformation } from '../services/utilities/stores';
	import { goto } from '@roxi/routify';

	if (!$accountInformation || $accountInformation.loginStatus != 200) {
		$goto('/login');
	}

	$: walletsMounted = false;
</script>

<div class="row g-0 gy-sm-3 g-lg-4 g-xl-5 pb-5">
	<div class="dash_accounts p-r col col-12 col-sm-12 col-md-12 col-lg-7 col-xl-7 col-xxl-7"><Wallets bind:walletsMounted /></div>
	<div class="dash_activity col col-12 col-sm-12 col-md-12 col-lg-5 col-xl-5 col-xxl-5 body-bg">
		{#if walletsMounted}
			<Activity />
		{/if}
	</div>
</div>

<style>
	/* MOBILE ONLY */
	@media (max-width: 767px) {
		.dash_accounts {
			background: var(--bg-body);
		}

		:global(body.dashboard .page_main) {
			position: relative;
		}
		:global(body.dashboard .page_main:before) {
			content: '';
			position: absolute;
			top: 0;
			left: 0;
			width: 100%;
			height: 23vh;
			z-index: -1;
			background: var(--color-primary);
			display: block;
		}
	}
</style>
