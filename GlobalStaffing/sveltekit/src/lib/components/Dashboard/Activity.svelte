<script lang="ts">
	import { eTransactionStatus } from '$lib/services/misc/types';
	import { onDestroy, onMount, type ComponentType } from 'svelte';
	import { goto } from '$app/navigation';
	import { accountsIncludingSub, pendingInvoices, accounts } from '$lib/services/utilities/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import Data from '$lib/services/utilities/data';
	import { Transactions, AccountsInterface } from './services';
	import { getAccounts } from '../Dashboard/services';
	import { Approvals } from '../Header/services';
	import { handleInit } from '$lib/main-shared';
	import { DashboardGroups } from './services';

	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import PendingTransaction from './PendingTransaction.svelte';
	import RecentTransaction from './RecentTransaction.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import NFTPerformanceChart from './components/NFTPerformanceChart.svelte';
	import GasStation from './GasStation.svelte';
	import StatsForNerds from './components/StatsForNerds.svelte';
	import DashboardInvestmentsModule from '$lib/components/Earn/DashboardInvestmentsModule.svelte';
	import money from '$lib/money.mp3';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import GridLoader from '$components/loaders/components/GridLoader.svelte';
	import { beforeNavigate } from '$app/navigation';
	import { route } from '$lib/services/utilities/stores';

	const core = new Transactions();
	const approvals = new Approvals();
	const dashboardGroups = new DashboardGroups();
	let miningComponent: ComponentType;
	let isMounted = false;
	let refreshTimer: NodeJS.Timeout;
	let previousTransactions: iDashboardTransactions | undefined = undefined;
	let tempFindMiningWallet: iAccountView3 = {} as iAccountView3;

	onMount(async () => {
		if ($permissions.payment) {
			await handleInit({ SSPayload: { pendingInvoices: true } });
		}
		if (!$accountsIncludingSub.length) {
			$accountsIncludingSub = (await getAccounts({ forceRerender: false, loader: false, returnIncludingSubAccounts: true, cache: true })) || [];
		}
		if ($accountsIncludingSub && $accountsIncludingSub.length) {
			if ($accountsIncludingSub.findIndex((i: iAccountView3) => i.nftStore) > -1) {
				miningComponent = await loadMiningModule();
			}
		}

		tempFindMiningWallet = $accounts.find((i: iAccountView3) => i.nftStore) || ({} as iAccountView3);

		const t = await core.dashboardRecentTransactions({ clearCache: false });

		if (t) {
			startTransactionsTimer(t.nextUpdate);
		}

		isMounted = true;

		if (document.visibilityState) {
			document.addEventListener('visibilitychange', handleVisibilityChange, false);
		}
	});

	let previousActivityIDs: string[] = [];
	const updateDashboardTransactions = async () => {
		clearTimeout(refreshTimer);
		if (!$permissions.isLoggedIn) {
			return;
		}
		console.log('updateDashboardTransactions');
		let transactions = await core.dashboardRecentTransactions({ clearCache: true, onErrorClose: () => startTransactionsTimer() });

		if (transactions) {
			if (previousTransactions !== undefined) {
				let updateAccounts = false;
				updateAccounts = transactions.recent.length !== previousTransactions.recent.length || transactions.recent[0]?.id !== previousTransactions.recent[0]?.id ? true : false;
				updateAccounts = transactions.pending.length !== previousTransactions.pending.length || transactions.pending[0]?.id !== previousTransactions.pending[0]?.id ? true : updateAccounts;
				updateAccounts = transactions.lastOutgoingDate !== previousTransactions.lastOutgoingDate || transactions.lastIncomingDate !== previousTransactions.lastIncomingDate ? true : updateAccounts;
				updateAccounts =
					transactions.firstItem?.id === previousTransactions.firstItem?.id &&
					transactions.firstItem?.confirmStatus === eTransactionStatus.Cancelled &&
					previousTransactions.firstItem?.confirmStatus !== eTransactionStatus.Cancelled
						? true
						: updateAccounts;

				// let lastTXTransactionActivityID =  `${transactions.firstItem?.id}-${transactions.firstItem?.confirmStatus}-${transactions.firstItem?.lastErrorSeverity}`;
				let activityIDs = transactions.transactions.map((i) => `${i.id}-${i.confirmStatus}-${i.lastErrorSeverity}`);
				if (previousActivityIDs.length) {
					// compare previousActivityIDs with activityIDs
					let newActivityIDs = activityIDs.filter((i) => !previousActivityIDs.includes(i));
					if (!newActivityIDs.length) {
						updateAccounts = false;
					}
				}

				/* REFRESH DASHBOARD ACCOUNTS IF NEW TRANSACTION FOUND */
				if (updateAccounts || new Date(transactions.lastIncomingDate) > new Date(previousTransactions.lastIncomingDate)) {
					console.log('updateAccounts');
					await getAccounts({ forceRerender: true, cache: true, forceNewCache: true });
					await approvals.getApprovals(true);
					await dashboardGroups.initGroups();
				}
				if (new Date(transactions.lastIncomingDate) > new Date(previousTransactions.lastIncomingDate) && transactions.lastIncomingAccountID !== previousTransactions.lastIncomingAccountID) {
					playNotificationSound();
				}
			}
			previousTransactions = transactions;
			previousActivityIDs = previousTransactions.transactions.map((i) => `${i.id}-${i.confirmStatus}-${i.lastErrorSeverity}`);

			startTransactionsTimer(transactions.nextUpdate);
		}
	};

	const startTransactionsTimer = async (timer?) => {
		const t = timer || 30;
		refreshTimer = setTimeout(async () => {
			await updateDashboardTransactions();
		}, 1000 * t);
	};

	function handleVisibilityChange() {
		if (document.visibilityState == 'visible') {
			updateDashboardTransactions();
		} else {
			clearTimeout(refreshTimer);
		}
	}
	onDestroy(() => {
		document.removeEventListener('visibilitychange', handleVisibilityChange, false);
		clearTimeout(refreshTimer);
	});

	beforeNavigate(async () => {
		if ($route.navigation?.to?.url.pathname !== $route.navigation?.from?.url.pathname) {
			console.log('beforeNavigate dashboard activity');
			clearTimeout(refreshTimer);
		}
	});

	let showMoreTransactions = false;
	const openTransactions = async () => {
		if ($permissions.activity) {
			goto('/activity');
		}
	};

	const loadMiningModule = async () => {
		let res = (await import('./MiningMachines.svelte')).default;
		return res;
	};

	const playNotificationSound = () => {
		let song = new Audio(money);
		song.volume = 0.5;
		song.play();
	};
</script>

<div id="rcTr" class="mb-4_5 px-0">
	{#if isMounted}
		{#if $permissions.activity || $permissions.payment}
			<DashboardInvestmentsModule />
		{/if}

		{#if tempFindMiningWallet?._coins?.length > 0}
			<NFTPerformanceChart className="mb-4" coinCodes={tempFindMiningWallet._coins} />
		{/if}

		{#if $pendingInvoices && $permissions.payment}
			<div
				class="shadow-ticket msn br-100 c-p h-default mb-4_5 flex flex-row items-center gap-1 bg-white p-1"
				on:click={() => goto('/invoices')}
				on:keyup={(e) => e.key === 'Enter' && goto('/invoices')}
				role="button"
				tabindex="0"
			>
				<span class="br-100 t-6 bg-warning ms-1 flex items-center justify-center" style="width:24px; height:24px;">
					<span class="lh-1">{$pendingInvoices}</span>
				</span>
				<span class="t-6 ms-1">
					<span class="db lh-1">Pending Payment Requests</span>
				</span>
				<Button text="View" kind="default" size="sm" className="round ms-auto" />
			</div>
		{/if}

		{#if $permissions.activity || $permissions.payment}
			{#if $AccountsInterface.objects.transactions?.processed}
				{#if $AccountsInterface.objects.transactions.transactionsExist}
					<!-- PENDING TRANSACTIONS -->
					{#if ($permissions.activity || $permissions.payment) && $AccountsInterface.objects.transactions.pending.length > 0}
						<div class="pendingTxsTitleBar mb-2 flex flex-row items-center justify-between gap-1" class:error={$AccountsInterface.objects.transactions.erroredTXs.length}>
							<span class="t-6 dt w-full!">Pending Transactions</span>
							{#if $AccountsInterface.objects.transactions.erroredTXs.length}
								<div class="flex items-center gap-1" data-tip="Error occurred in one or more transactions">
									<SvgIcon icon="warning-red" size={16} />
								</div>
							{/if}
						</div>
						<div class="mb-4_5 flex flex-col gap-2">
							{#each $AccountsInterface.objects.transactions.pending as p}
								<PendingTransaction data={p} {core} />
							{/each}
							{#if $AccountsInterface.objects.transactions.recent.length == 0 && $permissions.activity}
								<Button text="See All Transactions" size="md" kind="default round" onClick={openTransactions} />
							{/if}
						</div>
					{/if}

					<!-- RECENT TRANSACTIONS -->
					{#if $AccountsInterface.objects.transactions?.recent.length > 0}
						<span class="t-6 dt mb-2 w-full!">Recent Activity</span>
						<div class="mb-4_5 flex flex-col gap-2">
							{#each $AccountsInterface.objects.transactions.recent as p, i}
								<RecentTransaction className={i > 4 && !showMoreTransactions ? 'hidden' : 'flex'} data={p} {core} />
							{/each}
							{#if $AccountsInterface.objects.transactions.recent.length}
								{#if !showMoreTransactions && $AccountsInterface.objects.transactions.recent.length > 4}
									<Button text="Show More" size="md" kind="default round" onClick={() => (showMoreTransactions = true)} />
								{:else if $permissions.activity}
									<Button text="See All Transactions" size="md" kind="default round" onClick={openTransactions} />
								{/if}
							{/if}
						</div>
					{/if}
				{:else}
					<span class="t-6 dt mb-2 w-full!">Recent Activity</span>
					<span class="shadow_s br-100 db p5 fs90 my-2 w-full! bg-white text-center">No Recent Transactions</span>
					<Button text="See All Transactions" size="md" kind="default round" className="w-full! mb-4_5" onClick={openTransactions} />
				{/if}
			{:else}
				<ActivityLoader height="160" contentR={25} />
			{/if}
		{:else}
			<span class="t-6 dt mb-2 w-full!">Recent Activity</span>
			<span class="shadow_s br-100 db p5 fs90 mt-2 mb-4 w-full! bg-white text-center">No Permissions to View Transactions</span>
		{/if}

		<!-- {#if miningComponent}
			<svelte:component this={miningComponent} />
		{/if} -->
	{:else}
		<GridLoader columns={4} rows={4} className="mb-4" />
		<ActivityLoader height="160" contentR={25} />
		<ActivityLoader height="160" contentR={25} />
	{/if}

	<GasStation />
	<StatsForNerds />
</div>

<!-- <ActivityDetails
	on:open={() => {
		clearTimeout(refreshTimer);
	}}
	on:close={handleActivityDetailsCloseEvents}
/> -->

<style>
	:global(html[data-theme='dark'] .statsfornerds) {
		filter: invert(0.95);
		box-shadow: none !important;
	}
	:global(html[data-theme='dark'] .statsfornerds > *) {
		filter: invert(1);
		color: white !important;
		opacity: 1;
	}

	.pendingTxsTitleBar.error {
		background: #c601111d;
		border-radius: var(--border-radius);
		padding: 5px 10px;
	}
</style>
