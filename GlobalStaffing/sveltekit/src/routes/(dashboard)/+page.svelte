<script>
	import { onMount } from 'svelte';
	import Wallets from '$lib/components/Dashboard/Wallets.svelte';
	import Activity from '$lib/components/Dashboard/Activity.svelte';
	import { permissions } from '$lib/services/utilities/permissions';
	import { device } from '$lib/services/utilities/general';

	import { ActivityAndGasLoader, WalletGroupLoader, WalletMenuLoader } from '$lib/services/loaders';
	import DashboardLoader from '$lib/components/loaders/layouts/DashboardLoader.svelte';
	import { goto } from '$app/navigation';
	import AddTransferRule from '$lib/components/Settings/TransferRules/AddTransferRule.svelte';
	import ViewTransferRules from '$lib/components/Settings/TransferRules/ViewTransferRules.svelte';
	import { TransferRulesInterface } from '$lib/components/Settings/TransferRules/services';
	import { generateAndDownloadTXT } from '$lib/services/utilities/general';
	import { getSessionSettings } from '$lib/main-shared';
	if (!$permissions.isLoggedIn) {
		goto('/login');
	}

	let isMounted = false;
	onMount(async () => {
		isMounted = true;
	});
</script>

{#if $permissions.isLoggedIn}
	<div class="d-flex gap-{$device.deviceSizeID > 3 ? '5' : '4'} w100 {$device.desktop ? 'flex-row' : 'flex-column p-3'}">
		<div class="dash_accounts p-r flex-1">
			{#if isMounted}
				<Wallets />
			{:else}
				<WalletMenuLoader />
				<WalletGroupLoader />
			{/if}
		</div>
		<div class="dash_activity">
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

<style>
	:global(.dash_activity) {
		width: 100%;
		max-width: 400px;
		min-width: 450px;
	}
	@media (max-width: 991px) {
		:global(.dash_activity) {
			width: 100%;
			max-width: 100%;
			min-width: 100%;
		}
	}
	/* MOBILE ONLY */
	@media (max-width: 767px), only screen and (max-width: 991px) and (orientation: landscape) {
		:global(.dash_accounts) {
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
