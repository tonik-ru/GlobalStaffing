<script lang="ts">
	import { eInvestmentTypeByID } from '$lib/services/misc/types';
	import { InvestmentsServices, ActiveInvestmentsStore, InvestmentsUIData } from './services';
	import { onMount } from 'svelte';
	import Button from '$components/elements/Button.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import { FormatString } from '$services/utilities/format';
	import { calculatePercentDifference } from '$services/utilities/math';
	import PNLText from './components/PNLText.svelte';
	import Grid from '$components/elements/DataGrid/Grid.svelte';
	import InvestmentPair from './components/InvestmentPair.svelte';
	import { goto } from '$app/navigation';
	import { permissions } from '$lib/services/utilities/permissions';
	import GridLoader from '$components/loaders/components/GridLoader.svelte';

	let isLoading = false;
	const investmentsServices = new InvestmentsServices();
	const investmentsUIData = new InvestmentsUIData();

	onMount(async () => {
		isLoading = true;
		await investmentsServices.getInvestPositions({});
		isLoading = false;
	});
</script>

{#if isLoading}
	<GridLoader columns={4} rows={4} className="mb-4" />
{:else if $ActiveInvestmentsStore.positions.length}
	<div class="!w-full mb-4 flex flex-col gap-2 pb-2">
		<div class="bg-frame b-r ss flex flex-col">
			<div class="!w-full flex flex-row py-2">
				<div class="flex flex-1 flex-col items-center justify-center gap-2 p-2">
					<span class="t-6 text-default fs75 lh-1">Staking Balance</span>
					<span class="t-6 fs120 lh-1">
						{FormatString.Currency($ActiveInvestmentsStore.todayBalanceFiat)}
					</span>
				</div>
				<!-- <div class="flex flex-col items-center justify-center flex-1 gap-2 p-3">
					<span class="t-6 fs100 lh-1">
						{$ActiveInvestmentsStore.positions.length}
					</span>
					<span class="t-5 text-neutral fs80 lh-1">Active</span>
				</div> -->

				<div class="flex flex-1 flex-col items-center justify-center gap-2">
					<span class="t-5 text-default fs75 lh-1">PnL 1D</span>
					<span class="t-6 fs90 lh-1">
						{#if $ActiveInvestmentsStore.yesterdayBalanceFiat > 0 && calculatePercentDifference($ActiveInvestmentsStore.yesterdayBalanceFiat, $ActiveInvestmentsStore.todayBalanceFiat) < 200}
							<PNLText previousValue={$ActiveInvestmentsStore.yesterdayBalanceFiat} currentValue={$ActiveInvestmentsStore.todayBalanceFiat} />
						{:else}
							<span class="">--</span>
						{/if}
					</span>
				</div>
				<div class="flex flex-1 flex-col items-center justify-center gap-2">
					<span class="t-5 text-default fs75 lh-1">PnL 30D</span>
					<span class="t-6 fs90 lh-1">
						{#if $ActiveInvestmentsStore.monthBalanceFiat > 0 && calculatePercentDifference($ActiveInvestmentsStore.monthBalanceFiat, $ActiveInvestmentsStore.todayBalanceFiat) < 200}
							<PNLText previousValue={$ActiveInvestmentsStore.monthBalanceFiat} currentValue={$ActiveInvestmentsStore.todayBalanceFiat} />
						{:else}
							<span>--</span>
						{/if}
					</span>
				</div>
			</div>

			<Grid
				className="mb-0"
				modeMobile="table"
				sortable
				thClass="fs90"
				maxHeight={200}
				rowClass="fs90"
				items={$ActiveInvestmentsStore.positions}
				headerItems={investmentsUIData.activeInvestmentsDashboardTableHeaders}
				rowClick={(item) => {
					if ($permissions.payment) {
						goto(`/earn`);
					}
				}}
			>
				<div slot="customCell" class="fs95 text-left" let:header let:item>
					{#if header?.customCellID === 'name'}
						<div class="!w-full flex items-center gap-1">
							<InvestmentPair coin1={item.coin1} coin2={item.coin2} size={16} />
							<div class="flex flex-col items-start justify-start">
								<span class="t-5 fs90">{item.name}</span>
								<span class="fs70 text-neutral lh-1">{item.protocol}</span>
							</div>
						</div>

						<!-- {:else if header?.customCellID === '_1d'}
						{#if (item.yesterdayEarnFiat > 0 || item.yesterdayEarnFiat < 0) && calculatePercentDifference(item.yesterdayEarnFiat, item.todayEarnFiat) < 200}
							<PNLText className="t-5 fs85" showZero previousValue={item.yesterdayEarnFiat} currentValue={item.todayEarnFiat} />
						{:else}
							<span class="t-5 fs85">--</span>
						{/if}
					{:else if header?.customCellID === '_30d'}
						{#if (item.monthEarnFiat > 0 || item.monthEarnFiat < 0) && item.prevMonthEarnFiat > 0}
							<PNLText className="t-5 fs85" showZero previousValue={item.prevMonthEarnFiat} currentValue={item.monthEarnFiat} />
						{:else}
							<span class="t-5 fs85">--</span>
						{/if} -->
					{:else if header?.customCellID === 'type'}
						<span class="t-5 fs90 bg-default fs85 b-r inline-flex items-center justify-center px-1" style="min-width:50px">{eInvestmentTypeByID[item.type]}</span>
					{:else if header?.customCellID === 'todayPrincipalFiat'}
						<span class="t-6 nowrap">
							{FormatString.Currency(item.todayBalanceFiat)}
							<PNLText className="t-5 fs90" showIcon={false} previousValue={item.todayDepositFiat - item.todayWithdrawFiat} currentValue={item.todayBalanceFiat} />
						</span>
					{/if}
				</div>
			</Grid>
			{#if $permissions.payment}
				<div class="bt-1 b-light flex flex-row items-center justify-between gap-2 p-1">
					<span class="t-4 fs80 ps-2">Active Positions: {$ActiveInvestmentsStore.positions.length}</span>
					<Button text="Manage Staking Positions" size="xxs" kind="default round" className="fs80 px-3" icon="arrow-right" iconAlign="right" iconSize={4} onClick={() => goto('/earn')} />
				</div>
			{/if}
		</div>
	</div>
{/if}
