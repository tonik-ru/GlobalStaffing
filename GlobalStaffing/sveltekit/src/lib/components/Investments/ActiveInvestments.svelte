<script lang="ts">
	import { eInvestmentType } from '$services/misc/types';
	import { InvestmentsStore, InvestmentsUIStore, InvestmentsServices, eInvestmentsType, InvestmentsUIData, ActiveInvestmentsStore, eInvestChartType } from './services';
	import { calculatePercentDifference } from '$services/utilities/math';
	import Dropdown from '$elements/Dropdown.svelte';
	import Charts from '$components/elements/Charts.svelte';
	import Pie from '$components/elements/Pie.svelte';
	import Grid from '$components/elements/DataGrid/Grid.svelte';
	import Row from '$components/elements/DataGrid/Row.svelte';
	import Cell from '$components/elements/DataGrid/Cell.svelte';
	import Button from '$components/elements/Button.svelte';
	import SvgIcon from '$components/elements/SvgIcon.svelte';
	import RainbowLoader from '$components/loaders/RainbowLoader.svelte';
	import InView from '$components/elements/InView.svelte';
	import { gotoAdvanced } from '$services/utilities/urls';
	import { onMount } from 'svelte';
	import ChartsPie from '$components/elements/ChartsPie.svelte';
	import ToggleButton from '$components/elements/ToggleButton.svelte';
	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import PNLText from './components/PNLText.svelte';
	import { goto } from '$app/navigation';
	import GridWavesBackground from '$components/loaders/GridWavesBackground.svelte';
	const investmentsServices = new InvestmentsServices();
	const investmentsUIData = new InvestmentsUIData();

	let isMounted = false;
	onMount(async () => {
		await investmentsServices.getActiveInvestments();
		isMounted = true;
	});

	const handleTimelineSeries = () => {
		if ($ActiveInvestmentsStore.timeline) {
			if ($ActiveInvestmentsStore.timelineView === eInvestChartType.Balance) {
				return $ActiveInvestmentsStore.timeline.positions.flatMap((position) => position.candles.map((candle) => candle.principalFiat));
			} else if ($ActiveInvestmentsStore.timelineView === eInvestChartType.Assets) {
				const obj = $ActiveInvestmentsStore.timeline.positions.reduce((acc, position) => {
					acc[position.name] = position.candles.map((candle) => candle.principalFiat);
					return acc;
				}, {});

				return obj;
			}
		}
		return [];
	};

	const handleTimelineCategories = () => {
		if ($ActiveInvestmentsStore.timeline) {
			let map = $ActiveInvestmentsStore.timeline.positions.flatMap((position) => position.candles.map((candle) => candle.label));
			let set = new Set(map);
			return Array.from(set);
		}
		return [];
	};
</script>

<div class="d-flex flex-column w100 gap-3 mb-4">
	<div class="d-flex flex-row gap-2">
		<div class="d-flex flex-column gap-1">
			<span class="t-6 fs140 lh-1">
				{#if isMounted}
					$65,032.87
				{:else}
					<ContentLoader width={120} height={19} />
				{/if}
			</span>
			<span class="t-5 text-neutral lh-1 fs80">Total Investments Balance</span>
		</div>
	</div>

	<div class="d-flex flex-row gap-4">
		<div class=" w100 p-4 b-r ss bg-white" style="flex:2.5;">
			<div class="d-flex flex-row gap-2 mb-2">
				<ToggleButton
					nav
					size="sm"
					items={[
						{ text: '1D', value: '1D' },
						{ text: '7D', value: '7D' },
						{ text: '30D', value: '30D' },
						{ text: '90D', value: '90D' }
					]}
					bind:selectedValue={$ActiveInvestmentsStore.timelinePeriod}
				/>
				<div class="ms-auto">
					<Dropdown
						size="md"
						items={investmentsUIData.activeInvestmentsViews}
						bind:selectedValue={$ActiveInvestmentsStore.timelineView}
						on:select={() => investmentsServices.getInvestTimeline({ type: $ActiveInvestmentsStore.timelineView, period: $ActiveInvestmentsStore.timelinePeriod })}
					/>
				</div>
			</div>
			{#if isMounted}
				{#key $ActiveInvestmentsStore._timelineRefreshKey}
					<Charts height={250} width="100%" series={handleTimelineSeries()} categories={handleTimelineCategories()} seriesDisplayFormat="currency" />
				{/key}
			{:else}
				<ContentLoader width="100%" height={250} />
			{/if}
		</div>
		<div class="d-flex flex-row gap-1 flex-1 p-4 b-r ss bg-white overflow-hidden p-r">
			{#if isMounted}
				{#if $ActiveInvestmentsStore.positions.length > 0}
					<ChartsPie
						legend
						legendPosition="bottom"
						height={200}
						width={280}
						labels={$ActiveInvestmentsStore.positions.map((position) => position.name) || []}
						data={$ActiveInvestmentsStore.positions.map((position) => position.todayPrincipalFiat) || []}
						dataSuffix=" USD"
						cutout={0}
						dataColors="primaryBigMonochromeOther"
						showDataLabels
						seriesDisplayFormat="currency"
						gradients
					/>
				{:else}
					<div class="d-flex flex-column gap-2 align-self-center justify-content-center w100 text-center p-r z2 py-4" style="backdrop-filter: blur(3px);">
						<span class="t-6 fs100">You have no active investments</span>
						<span class="t-5 fs90">
							<Button size="md" kind="primary wire" className="t-6 fs90 z2 p-r mt-auto" text="View Available Investments" onClick={() => goto('#available-investments')} />
						</span>
					</div>
					<GridWavesBackground className="p-a z1" style="top:-20px; left:-20px;" opacity={0.4} />
				{/if}
			{:else}
				<ContentLoader width="100%" height={250} className="align-self-center" />
			{/if}
		</div>
	</div>
</div>

<div class="bg-frame p-4 b-r ss w100 d-flex flex-column gap-2 mb-5">
	<h6>Active Investments</h6>
	{#if isMounted}
		{#if $ActiveInvestmentsStore.positions.length > 0}
			<Grid sortable search className="mb-0" items={$ActiveInvestmentsStore.positions} rowClass="fs90" dynamicHeaders={investmentsUIData.activeInvestmentsTableHeaders}>
				<div slot="toolbar-left">
					<span class="t-5 fs90">You have {$ActiveInvestmentsStore.positions.length || 0} active investments</span>
				</div>
				<div slot="customCell" let:item let:header>
					{#if header?.customCellID === 'type'}
						<span class="t-5 fs90 bg-default fs85 px-1 b-r d-inline-flex ai-c jc-c" style="min-width:50px"
							>{Object.keys(eInvestmentType).find((key) => eInvestmentType[key] === item.type) || item.type}</span
						>
					{:else if header?.customCellID === 'name'}
						<span class="t-5 fs90">{item.name}</span>
					{:else if header?.customCellID === '_1d'}
						<PNLText className="t-5" showIcon previousValue={item.yesterdayPrincipalFiat} currentValue={item.todayPrincipalFiat} />
					{:else if header?.customCellID === '_30d'}
						<PNLText className="t-5" showIcon previousValue={item.monthPrincipalFiat} currentValue={item.todayPrincipalFiat} />
					{/if}
				</div>
			</Grid>
		{:else}
			<div class="d-flex flex-column gap-1">
				<span class="t-5 fs90">You have no active investments</span>
			</div>
		{/if}
	{:else}
		<ActivityLoader width="100%" height={240} />
	{/if}
</div>

<div class="d-flex flex-column gap-2 mb-5" id="available-investments">
	<h6>Available Investments</h6>
	<div class="row g-4">
		<div class="col-6 col-md-4 col-lg-4 col-xl-4">
			<div class="bg-frame overflow-hidden p-3 h-100 b-r w100 d-flex flex-column gap-1 lh-sm pt-4 p-r shadow-ticket">
				<div class="av_inv_hline d-flex flex-row gap-2 p-r mb-2 z2">
					<div class="d-flex flex-row p-r" style="margin-top: -2px;">
						<SvgIcon icon="outline/layers" size={18} className="bba-primary" />
					</div>
					<div class="d-flex flex-column gap-1">
						<span class="t-6 fs100">Liquid Staking</span>
						<span class="fs80 t-5 mb-3 text-neutral">Earn rewards on your crypto while keeping it available to use or trade.</span>
						<div class="d-flex flex-column lh-sm mb-1">
							<span class="av_inv_hline_dot fs90 t-6 p-r">$5,000.00</span>
							<span class="fs75 t-5 text-neutral">Minimum Investment</span>
						</div>
						<div class="d-flex flex-column lh-sm mb-1">
							<span class="av_inv_hline_dot fs90 t-6 p-r">5% - 25%</span>
							<span class="fs75 t-5 text-neutral">APY Range</span>
						</div>
						<div class="d-flex flex-column lh-sm mb-1">
							<span class="av_inv_hline_dot fs90 t-6 p-r">Unlimited</span>
							<span class="fs75 t-5 text-neutral">Minimum Duration</span>
						</div>
						<div class="d-flex flex-column lh-sm mb-1">
							<span class="av_inv_hline_dot fs90 t-6 p-r">No Cooldown</span>
							<span class="fs75 t-5 text-neutral">Withdrawal</span>
						</div>
					</div>
				</div>
				<Button size="md" kind="white" className="t-6 fs90 z2 p-r mt-auto" text="View Liquid Staking Pools" onClick={() => gotoAdvanced('/investments/new', { type: eInvestmentsType.LP })} />
				<div class="av_inv_boxbg w100 h100 p-a z1 top-0 left-0 overflow-hidden">
					<InView let:isInView>
						{#if isInView}
							<RainbowLoader kind="blue" className="p-a z1" width={450} height={450} opacity={0.2} style="top:-50px" />
							<SvgIcon icon="outline/layers" className="bba-primary p-a z2" style="width: 250px; height: 250px; top:10px; left:-76px" />
						{/if}
					</InView>
				</div>
			</div>
		</div>

		<div class="col-6 col-md-4 col-lg-4 col-xl-4">
			<div class="bg-frame overflow-hidden p-3 b-r w100 h-100 d-flex flex-column gap-1 lh-sm pt-4 p-r shadow-ticket">
				<div class="av_inv_hline purple d-flex flex-row gap-2 p-r mb-2 z2">
					<div class="d-flex flex-row p-r" style="margin-top: -2px;">
						<SvgIcon icon="outline/blocks" size={18} className="bba-primary-alt" />
					</div>
					<div class="d-flex flex-column gap-1">
						<span class="t-6 fs100">Staking</span>
						<span class="fs80 t-5 mb-3 text-neutral">Lock your crypto to earn rewards over time.</span>
						<div class="d-flex flex-column lh-sm mb-1">
							<span class="av_inv_hline_dot fs90 t-6 p-r">$5,000.00</span>
							<span class="fs75 t-5 text-neutral">Minimum Investment</span>
						</div>
						<div class="d-flex flex-column lh-sm mb-1">
							<span class="av_inv_hline_dot fs90 t-6 p-r">5% - 11%</span>
							<span class="fs75 t-5 text-neutral">APY Range</span>
						</div>
						<div class="d-flex flex-column lh-sm mb-1">
							<span class="av_inv_hline_dot fs90 t-6 p-r">30 Days</span>
							<span class="fs75 t-5 text-neutral">Minimum Duration</span>
						</div>
						<div class="d-flex flex-column lh-sm mb-1">
							<span class="av_inv_hline_dot fs90 t-6 p-r">3 Days Cooldown</span>
							<span class="fs75 t-5 text-neutral">Withdrawal</span>
						</div>
					</div>
				</div>
				<Button size="md" kind="white" className="t-6 fs90 z2 p-r mt-auto" text="Coming Soon" disabled />
				<div class="av_inv_boxbg w100 h100 p-a z1 top-0 left-0 overflow-hidden">
					<InView let:isInView>
						{#if isInView}
							<RainbowLoader kind="purple" className="p-a z1 r180" width={450} height={450} opacity={0.2} style="top:-80px" />
							<SvgIcon icon="outline/blocks" className="bba-primary-alt p-a z2" style="width: 250px; height: 250px; top:10px; left:-76px" />
						{/if}
					</InView>
				</div>
			</div>
		</div>
	</div>
</div>

<style>
	.av_inv_hline:before {
		content: '';
		display: block;
		width: 1px;
		height: calc(100% - 25px - 22px);
		top: 25px;
		left: 8px;
		position: absolute;
		background-color: var(--bba-primary);
		opacity: 0.4;
		z-index: 1;
	}

	.av_inv_hline.purple:before {
		background-color: var(--bg-primary-alt) !important;
	}

	.av_inv_hline_dot:before {
		content: '';
		display: block;
		width: 8px;
		height: 8px;
		top: calc(50% - 4px);
		left: -21.5px;
		position: absolute;
		/* background-color: var(--bba-primary); */
		border-radius: 50%;
		z-index: 2;
		backdrop-filter: blur(10px);
		border: 1px solid var(--bba-primary);
	}

	.av_inv_hline.purple .av_inv_hline_dot:before {
		border-color: var(--bg-primary-alt) !important;
	}

	:global(.av_inv_boxbg svg) {
		opacity: 0.03;
		user-select: none;
		pointer-events: none;
	}
</style>
