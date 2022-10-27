<script>
	import { onMount } from 'svelte';
	// import Dashboard from '../components/Dashboard/Dashboard.svelte';
	import Wallets from '../components/Dashboard/Wallets.svelte';
	import Activity from '../components/Dashboard/Activity.svelte';
	import { accountInformation } from '../services/utilities/stores';
	import { device } from '../services/utilities/general';
	import { goto } from '@roxi/routify';
	import { getAccounts } from '../components/Dashboard/services';
	import WalletLoader from '../components/loaders/WalletLoader.svelte';
	import ActivityLoader from '../components/loaders/ActivityLoader.svelte';
	import LineLoader from '../components/loaders/LineLoader.svelte';

	if (!$accountInformation || $accountInformation.loginStatus != 200) {
		$goto('/login');
	}

	let isMounted = false;
	onMount(async () => {
		await getAccounts({ cache: true });
		isMounted = true;
	});
</script>

<!--routify:meta title="Dashboard" -->
<!--routify:meta wide=false -->

<div class="row g-0 gy-sm-3 g-lg-4 g-xl-5 pb-5">
	<div class="dash_accounts p-r col col-12 col-sm-12 col-md-12 col-lg-7 col-xl-7 col-xxl-7">
		{#if isMounted}
			<Wallets />
		{:else}
			{#if !$device.desktop}
				<div class="dash_m_balance d-flex flex-column jc-c ai-c bg-panels pb-4 pt-3">
					<span class="db fs120 mfs160 t-bold lh-1 mb-1 bg-panels-text"><LineLoader width="60%" /></span>
					<span class="db text-muted fs70 w100 lh-1 nowrap text-center text-md-start bg-panels-text">Total Available Balance</span>
					<div class="dash_toolbar d-flex flex-row gap-2 dash_settings_tb jc-between justify-content-md-end px-3 px-md-2 px-md-0 mb-2 mb-md-3 mb-md-0" style="height:40px;" />
				</div>
			{/if}
			<WalletLoader width="100%" />
			<WalletLoader width="100%" />
			<WalletLoader width="100%" />
		{/if}
	</div>
	<div class="dash_activity col col-12 col-sm-12 col-md-12 col-lg-5 col-xl-5 col-xxl-5 body-bg">
		{#if isMounted}
			<Activity />
		{:else}
			<ActivityLoader height="160" />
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
