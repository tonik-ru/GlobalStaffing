<script>
	import { onMount } from 'svelte';
	import Wallets from '$lib/components/Dashboard/Wallets.svelte';
	import Activity from '$lib/components/Dashboard/Activity.svelte';
	import { permissions } from '$lib/services/utilities/permissions';
	import { getAccounts } from '$lib/components/Dashboard/services';
	import { ActivityAndGasLoader, WalletGroupLoader, WalletMenuLoader } from '$lib/services/loaders';
	import DashboardLoader from '$lib/components/loaders/layouts/DashboardLoader.svelte';
	import { goto } from '$app/navigation';
	import AddTransferRule from '$lib/components/Settings/TransferRules/AddTransferRule.svelte';
	import ViewTransferRules from '$lib/components/Settings/TransferRules/ViewTransferRules.svelte';
	import { TransferRulesInterface } from '$lib/components/Settings/TransferRules/services';
	import {generateAndDownloadTXT} from '$lib/services/utilities/general';

	if (!$permissions.isLoggedIn) {
		goto('/login');
	}

	let isMounted = false;
	onMount(async () => {
		await getAccounts({ cache: true });
		isMounted = true;
	});
</script>

{#if $permissions.isLoggedIn}
	<div class="row g-0 gy-sm-3 g-lg-4 g-xl-5 pb-5">
		<div class="dash_accounts p-r col col-12 col-sm-12 col-md-12 col-lg-7 col-xl-7 col-xxl-7">
			{#if isMounted}
				<Wallets />
			{:else}
				<WalletMenuLoader />
				<WalletGroupLoader />
			{/if}
		</div>
		<div class="dash_activity col col-12 col-sm-12 col-md-12 col-lg-5 col-xl-5 col-xxl-5">
			{#if isMounted}
				<Activity />
			{:else}
				<ActivityAndGasLoader />
			{/if}
		</div>
	</div>
{:else}
	<DashboardLoader />
{/if}

{#if !$TransferRulesInterface.ui.viewRules}
	<AddTransferRule />
{/if}

<ViewTransferRules />

<style>
	/* MOBILE ONLY */
	@media (max-width: 767px), only screen and (max-width: 991px) and (orientation: landscape) {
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
