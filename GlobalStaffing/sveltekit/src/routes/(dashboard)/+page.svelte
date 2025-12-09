<script>
	import { onMount } from 'svelte';
	import Wallets from '$lib/components/Dashboard/Wallets.svelte';
	import Activity from '$lib/components/Dashboard/Activity.svelte';
	import { permissions } from '$lib/services/utilities/permissions';
	import { device, isProduction } from '$lib/services/utilities/general';

	import { ActivityAndGasLoader, WalletGroupLoader, WalletMenuLoader } from '$lib/services/loaders';
	import DashboardLoader from '$lib/components/loaders/layouts/DashboardLoader.svelte';
	import { goto } from '$app/navigation';
	import AddTransferRule from '$lib/components/Settings/TransferRules/AddTransferRule.svelte';
	import { TransferRulesInterface } from '$lib/components/Settings/TransferRules/services';
	import { AccountsBalancesClearCache } from '$lib/components/Dashboard/services';
	import { sentrySetTag } from '$lib/services/sentry';
	import { accountInformation } from '$lib/services/utilities/stores';

	let isMounted = false;
	onMount(async () => {
		await AccountsBalancesClearCache();
		isMounted = true;

		if (isProduction && !location.hostname.includes('globaltest')) {
			sentrySetTag('customername', `${$accountInformation.customerName} - ${$accountInformation.cid}`);
			sentrySetTag('username', `${$accountInformation.firstName} - ${$accountInformation.uid}`);
		}
	});
</script>

{#if $permissions.isLoggedIn}
	<div class="d-flex gap-{$device.deviceSizeID > 3 ? '5' : '4'} w100 {$device.desktop ? 'flex-row' : 'flex-column p-3'}">
		<div class="dash_accounts position-relative flex-1">
			{#if isMounted}
				<Wallets />
			{:else}
				<WalletMenuLoader />
				<WalletGroupLoader />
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
	@media (max-width: 992px) {
		:global(.dash_activity) {
			width: 100%;
			max-width: 100%;
			min-width: 100%;
		}
	}
	/* MOBILE ONLY */
	@media (max-width: 992px) {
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
