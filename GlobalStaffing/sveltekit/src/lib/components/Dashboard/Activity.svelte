<script lang="ts">
	import { eTransactionStatus, eTestingLevel } from '$lib/services/misc/types';
	import Button from '$lib/components/elements/Button.svelte';
	import { accountsIncludingSub, accountInformation, pendingInvoices, accounts, route, themeID } from '$lib/services/utilities/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import Data from '$lib/services/utilities/data';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { Transactions, AccountsInterface } from './services';
	import GasStation from './GasStation.svelte';
	import PendingTransaction from './PendingTransaction.svelte';
	import RecentTransaction from './RecentTransaction.svelte';
	import { getAccounts } from '../Dashboard/services';
	import { onDestroy, onMount, type ComponentType } from 'svelte';
	import { goto } from '$app/navigation';
	import ActivityDetails from '$lib/components/Transactions/ActivityDetails.svelte';
	import NFTPerformanceChart from './components/NFTPerformanceChart.svelte';
	import { isProduction } from '$lib/services/utilities/general';
	import { version } from '$app/environment';
	import { assets } from '$lib/services/utilities/general';
	import { Approvals, AnnouncementsInterface } from '../Header/services';
	import money from '$lib/money.mp3';

	const core = new Transactions();
	const approvals = new Approvals();
	let data = new Data();
	let miningComponent: ComponentType;
	let isMounted = false;

	let refreshTimer: NodeJS.Timeout;
	let previousTransactions: iDashboardTransactions | undefined = undefined;

	let tempFindMiningWallet: iAccountView3 = {} as iAccountView3;

	onMount(async () => {
		if (!$accountsIncludingSub.length) {
			$accountsIncludingSub = (await getAccounts({ forceRerender: false, loader: false, returnIncludingSubAccounts: true, cache: true })) || [];
		}
		if ($accountsIncludingSub && $accountsIncludingSub.length) {
			if ($accountsIncludingSub.findIndex((i: iAccountView3) => i.nftStore) > -1) {
				miningComponent = await loadMiningModule();
			}
		}

		tempFindMiningWallet = $accounts.find((i: iAccountView3) => i.nftStore) || ({} as iAccountView3);

		const t = await core.dashboardRecentTransactions();

		if (t) {
			startTransactionsTimer(t.nextUpdate);
		}

		isMounted = true;
	});

	const updateDashboardTransactions = async () => {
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

				/* REFRESH DASHBOARD ACCOUNTS IF NEW TRANSACTION FOUND */
				if (updateAccounts) {
					console.log('updateAccounts');
					await getAccounts({ forceRerender: true, cache: true, forceNewCache: true });
					await approvals.getApprovals(true);
				}
				if (transactions.lastIncomingDate > previousTransactions.lastIncomingDate) {
					playNotificationSound();
				}
			}
			previousTransactions = transactions;

			startTransactionsTimer(transactions.nextUpdate);
		}
	};

	const startTransactionsTimer = async (timer?) => {
		const t = timer ?? 30;
		refreshTimer = setTimeout(async () => {
			await updateDashboardTransactions();
		}, 1000 * t);
	};

	const handleActivityDetailsCloseEvents = () => {
		updateDashboardTransactions();
	};

	if (document.visibilityState) {
		document.addEventListener('visibilitychange', handleVisibilityChange, false);
	}
	function handleVisibilityChange() {
		if (document.visibilityState == 'visible') {
			updateDashboardTransactions();
		} else {
			clearTimeout(refreshTimer);
		}
	}
	onDestroy(() => {
		clearTimeout(refreshTimer);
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

	// let retryC = 0;
</script>

<div id="rcTr" class="mb-4_5 px-3 px-lg-0">
	{#if isMounted}
		{#if tempFindMiningWallet?._coins?.length > 0}
			<NFTPerformanceChart className="mb-4" coinCodes={tempFindMiningWallet._coins} />
		{/if}

		{#if $pendingInvoices && $permissions.payment}
			<div
				class="d-flex flex-row gap-1 ai-c bg-white shadow-ticket msn br-100 p-1 c-p h-default mb-4_5"
				on:click={() => goto('/invoices')}
				on:keyup={() => goto('/invoices')}
				role="button"
				tabindex="0"
			>
				<span class="ms-1 br-100 t-6 d-flex ai-c jc-c bg-warning" style="width:24px; height:24px;">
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
						<span class="t-6 mb-2 dt w100">Pending Transactions</span>
						<div class="d-flex flex-column gap-2 mb-4_5">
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
						<span class="t-6 mb-2 dt w100">Recent Activity</span>
						<div class="d-flex flex-column gap-2 mb-4_5">
							{#each $AccountsInterface.objects.transactions.recent as p, i}
								<RecentTransaction className={i > 4 && !showMoreTransactions ? 'd-none' : 'd-flex'} data={p} {core} />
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
					<span class="t-6 mb-2 dt w100">Recent Activity</span>
					<span class="bg-white shadow_s br-100 db w100 p5 text-center fs90 my-2">No Recent Transactions</span>
					<Button text="See All Transactions" size="md" kind="default round" className="w100 mb-4_5" onClick={openTransactions} />
				{/if}
			{:else}
				<ActivityLoader height="160" contentR={25} />
			{/if}
		{:else}
			<span class="t-6 mb-2 dt w100">Recent Activity</span>
			<span class="bg-white shadow_s br-100 db w100 p5 text-center fs90 mt-2 mb-4">No Permissions to View Transactions</span>
		{/if}

		{#if miningComponent}
			<svelte:component this={miningComponent} />
		{/if}
	{:else}
		<ActivityLoader height="160" contentR={25} />
	{/if}

	<GasStation />

	{#if !isProduction || window?.location.host.startsWith('stage.') || window?.location.host.indexOf('globaltest') > -1 || $accountInformation.testingLevel === eTestingLevel.Alpha}
		<div
			class="bg-white p-3 ss b-r statsfornerds"
			style="background:url({assets}/content/images/nocache/circuit.gif) white !important;background-size: cover !important;background-position-x: 285px !important;"
		>
			<span class="t-6 fs100 db lh-sm">Stats For Nerds</span>
			<span class="t-6 fs80 db lh-1 mb-2">Not visible to others</span>
			<div class="d-flex flex-column fs80">
				<span>Version: {process.env.__AppVersionView__ ?? process.env.__AppVersion__} | {version}</span>
				<span>{$accountInformation.customerName} ({$accountInformation.cid})</span>
				<span>{$accountInformation.firstName} ({$accountInformation.uid})</span>
				<span>ThemeID: {$themeID}</span>
				<span>IconsHash: {process.env.__ICONSVERSION__}</span>
			</div>
		</div>
	{/if}
</div>

<ActivityDetails
	on:open={() => {
		clearTimeout(refreshTimer);
	}}
	on:close={handleActivityDetailsCloseEvents}
/>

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

	/* .trans_p {
		transition: border-radius 0.19s ease, padding 0.2s ease;
	}
	:global(.trans_p.hover) {
		border-radius: 23px !important;
		padding: 15px !important;
	}
	:global(.trans_p.hover .transactionExtras, .trans_p.active .transactionExtras) {
		visibility: visible;
		height: 32px;
		margin-top: 5px;
	}

	:global(.trans_p_prog) {
		margin-top: 2px;
		top: 2px;
	}
	:global(.details .trans_p_prog) {
		margin-top: 5px;
	} */
</style>
