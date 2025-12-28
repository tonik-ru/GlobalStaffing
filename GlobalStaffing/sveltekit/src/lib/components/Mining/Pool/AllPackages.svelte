<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { storeUpdate } from '$services/utilities/stores';
	import { FormatString } from '$services/utilities/format';

	import Charts from '$components/elements/Charts.svelte';
	import ChartsPie from '$components/elements/ChartsPie.svelte';
	import Label from '$components/elements/Label.svelte';
	import Button from '$components/elements/Button.svelte';
	import ToggleButton from '$components/elements/ToggleButton.svelte';
	import Tabs from '$components/elements/Tabs.svelte';
	import GridVirtualUnframed from '$components/elements/DataGrid/GridVirtualUnframed.svelte';
	import Daterange from '$components/elements/Daterange.svelte';
	import DaysSelect from '$components/elements/DaysSelect.svelte';

	import { PoolAllPackagesService, PoolAllPackagesStore, PoolAllPackagesUIData, PoolService, PoolStore, PoolAllPackagesUIStore } from './services';

	const poolService = new PoolService();
	const poolAllPackagesService = new PoolAllPackagesService();
	const uiData = new PoolAllPackagesUIData();

	let timeRange: '7d' | '30d' | '90d' | 'all' | 'custom' = '90d';
	let activeTab: 'overview' | 'coins' | 'algos' | 'facilities' | 'miners' | 'packages' = 'overview';
	let lastPoolPackages: iPoolPackagesResult | undefined = undefined;
	let chartType: 'revenue' | 'cost' | 'profit' = 'revenue';
	let showCustomDateRange = false;
	// let customStartDate: string = '';
	// let customEndDate: string = '';

	const formatDateForDisplay = (dateStr: string): string => {
		if (!dateStr) return '';
		const date = new Date(dateStr);
		const mm = String(date.getMonth() + 1).padStart(2, '0');
		const dd = String(date.getDate()).padStart(2, '0');
		const yyyy = date.getFullYear();
		return `${mm}/${dd}/${yyyy}`;
	};

	onMount(async () => {
		await poolAllPackagesService.init();
		// if ($PoolAllPackagesUIStore.timeRange === 'custom' && $PoolAllPackagesUIStore.customStartDate && $PoolAllPackagesUIStore.customEndDate) {
		// timeRange = 'custom';
		// customStartDate = formatDateForDisplay($PoolAllPackagesUIStore.customStartDate);
		// customEndDate = formatDateForDisplay($PoolAllPackagesUIStore.customEndDate);
		// }
		// await poolAllPackagesService.setTimeRange(timeRange);
	});

	onDestroy(() => {
		poolAllPackagesService.clear();
	});

	$: if ($PoolStore.poolPackages && lastPoolPackages !== $PoolStore.poolPackages) {
		lastPoolPackages = $PoolStore.poolPackages;
		poolAllPackagesService.recompute();
	}
	// $: timeRangeLabel = () => {
	// 	if (timeRange === '7d') return 'Last 7 days';
	// 	if (timeRange === '30d') return 'Last 30 days';
	// 	if (timeRange === '90d') return 'Last 90 days';
	// 	if (timeRange === 'custom' && $PoolAllPackagesStore.customStartDate && $PoolAllPackagesStore.customEndDate) {
	// 		const days = $PoolAllPackagesStore.customRangeDays;
	// 		return days > 0 ? `${days} days` : 'Custom range';
	// 	}
	// 	return 'All time';
	// };

	const parseDate = (dateStr: string | any): Date => {
		if (!dateStr || typeof dateStr !== 'string') return new Date();
		if (dateStr.includes('/')) {
			const parts = dateStr.split('/');
			return new Date(Number(parts[2]), Number(parts[0]) - 1, Number(parts[1]));
		}
		return new Date(dateStr);
	};

	const formatDateForAPI = (dateStr: string): string => {
		if (!dateStr || typeof dateStr !== 'string') return '';
		const date = parseDate(dateStr);
		const month = String(date.getMonth() + 1).padStart(2, '0');
		const day = String(date.getDate()).padStart(2, '0');
		const year = date.getFullYear();
		return `${year}-${month}-${day}`;
	};

	const calculateDays = (start: string | any, end: string | any): number => {
		if (!start || !end || typeof start !== 'string' || typeof end !== 'string') return 0;
		const startDate = parseDate(start);
		const endDate = parseDate(end);
		const days = Math.ceil((endDate.getTime() - startDate.getTime()) / (1000 * 60 * 60 * 24)) + 1;
		return isNaN(days) ? 0 : days;
	};

	// const handleCustomDateChange = async () => {
	// 	if (customStartDate && customEndDate && typeof customStartDate === 'string' && typeof customEndDate === 'string') {
	// 		const days = calculateDays(customStartDate, customEndDate);

	// 		if (days > 365) {
	// 			const startDate = parseDate(customStartDate);
	// 			const maxEndDate = new Date(startDate);
	// 			maxEndDate.setDate(maxEndDate.getDate() + 364);
	// 			const mm = String(maxEndDate.getMonth() + 1).padStart(2, '0');
	// 			const dd = String(maxEndDate.getDate()).padStart(2, '0');
	// 			customEndDate = `${mm}/${dd}/${maxEndDate.getFullYear()}`;
	// 		}

	// 		if (days > 0 && days <= 365) {
	// 			const formattedStart = formatDateForAPI(customStartDate);
	// 			const formattedEnd = formatDateForAPI(customEndDate);
	// 			if (formattedStart && formattedEnd) {
	// 				await poolAllPackagesService.setCustomDateRange(formattedStart, formattedEnd);
	// 				timeRange = 'custom';
	// 			}
	// 		}
	// 	}
	// };

	// const closeCustomDateRange = async () => {
	// 	showCustomDateRange = false;
	// 	if ($PoolAllPackagesStore.customStartDate && $PoolAllPackagesStore.customEndDate) {
	// 		await handleCustomDateChange();
	// 	}
	// };

	$: bestFacility =
		$PoolAllPackagesStore.facilities.length > 0 ? $PoolAllPackagesStore.facilities.reduce((best, f) => (f.totalNet > best.totalNet ? f : best), $PoolAllPackagesStore.facilities[0]) : null;

	$: worstFacility =
		$PoolAllPackagesStore.facilities.length > 0 ? $PoolAllPackagesStore.facilities.reduce((worst, f) => (f.totalNet < worst.totalNet ? f : worst), $PoolAllPackagesStore.facilities[0]) : null;

	$: bestAlgo = $PoolAllPackagesStore.algos.length > 0 ? $PoolAllPackagesStore.algos.reduce((best, a) => (a.totalNet > best.totalNet ? a : best), $PoolAllPackagesStore.algos[0]) : null;

	$: worstAlgo = $PoolAllPackagesStore.algos.length > 0 ? $PoolAllPackagesStore.algos.reduce((worst, a) => (a.totalNet < worst.totalNet ? a : worst), $PoolAllPackagesStore.algos[0]) : null;

	$: bestMiner = $PoolAllPackagesStore.miners.length > 0 ? $PoolAllPackagesStore.miners.reduce((best, m) => (m.totalNet > best.totalNet ? m : best), $PoolAllPackagesStore.miners[0]) : null;

	$: worstMiner = $PoolAllPackagesStore.miners.length > 0 ? $PoolAllPackagesStore.miners.reduce((worst, m) => (m.totalNet < worst.totalNet ? m : worst), $PoolAllPackagesStore.miners[0]) : null;

	$: chartData = (() => {
		if (chartType === 'revenue') return { series: $PoolAllPackagesStore.revenueSeries, label: 'Revenue', color: ['#10b981'], total: $PoolAllPackagesStore.totals.totalGross };
		if (chartType === 'cost') return { series: $PoolAllPackagesStore.costSeries, label: 'Cost', color: ['#FFC908'], total: $PoolAllPackagesStore.totals.totalCost };
		return { series: $PoolAllPackagesStore.profitSeries, label: 'Profit', color: ['profit'], total: $PoolAllPackagesStore.totals.totalNet };
	})();

	const openPackage = async (pkg: iPoolPackage) => {
		if (!pkg?.id) return;
		await storeUpdate(PoolStore, { selectedPackageID: pkg.id }, { replace: false });
		await poolService.init();
	};
</script>

{#if $PoolStore.poolPackages?.dashboard}
	<div class="flex w-full! flex-col gap-4">
		<div class="grid w-full! grid-cols-1 items-start gap-4 xl:grid-cols-12">
			<div class="flex w-full! flex-col gap-4 xl:col-span-8">
				<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-3">
					<div class="flex flex-row items-center justify-between gap-2">
						<div class="flex flex-row items-center gap-2">
							<Label text={chartData.label} className="fs100 m0" />
							<span class="fs110 t-6" class:text-success={chartType === 'profit' && chartData.total >= 0} class:text-danger={chartType === 'profit' && chartData.total < 0}>
								{FormatString.Currency(chartData.total)}
							</span>
						</div>
						<ToggleButton
							nav
							size="sm"
							items={[
								{ text: 'Revenue', value: 'revenue' },
								{ text: 'Cost', value: 'cost' },
								{ text: 'Profit', value: 'profit' }
							]}
							bind:selectedValue={chartType}
						/>
					</div>
					{#key `${$PoolAllPackagesUIStore.timeRangeChangeKey}-${chartType}`}
						<Charts
							height={260}
							width="100%"
							responsive={true}
							showXScale={false}
							showLegend={false}
							singleScale
							fillLines={false}
							borderColors={chartData.color}
							series={{ [chartData.label]: chartData.series }}
							categories={$PoolAllPackagesStore.revenueCategories}
							seriesDisplayFormat="currency"
						/>
					{/key}
				</div>
				<div class="bg-frame ss b-r flex w-full! flex-col gap-3 p-3">
					<div class="grid w-full! grid-cols-2 gap-4 md:grid-cols-5">
						<div class="flex flex-col gap-2">
							<Label text="Revenue by Coin" className="fs90 m0" />
							<div class="flex w-full! justify-center">
								<div class="h-[150px] w-[150px] overflow-hidden">
									<ChartsPie
										type="doughnut"
										data={$PoolAllPackagesStore.revenueByCoin.data}
										labels={$PoolAllPackagesStore.revenueByCoin.labels}
										height={150}
										width={150}
										cutout={30}
										gradients={false}
										seriesDisplayFormat="currency"
										dataColors="primaryBigMonochromeOther"
									/>
								</div>
							</div>
						</div>

						<div class="flex flex-col gap-2">
							<Label text="Cost by Coin" className="fs90 m0" />
							<div class="flex w-full! justify-center">
								<div class="h-[150px] w-[150px] overflow-hidden">
									<ChartsPie
										type="doughnut"
										data={$PoolAllPackagesStore.costByCoin.data}
										labels={$PoolAllPackagesStore.costByCoin.labels}
										height={150}
										width={150}
										cutout={30}
										gradients={false}
										seriesDisplayFormat="currency"
										dataColors="primaryBigMonochromeOther"
									/>
								</div>
							</div>
						</div>

						<div class="flex flex-col gap-2">
							<Label text="Cost by Facility" className="fs90 m0" />
							<div class="flex w-full! justify-center">
								<div class="h-[150px] w-[150px] overflow-hidden">
									<ChartsPie
										type="doughnut"
										data={$PoolAllPackagesStore.costByFacility.data}
										labels={$PoolAllPackagesStore.costByFacility.labels}
										height={150}
										width={150}
										cutout={30}
										gradients={false}
										seriesDisplayFormat="currency"
										dataColors="primaryBigMonochromeOther"
									/>
								</div>
							</div>
						</div>

						<div class="flex flex-col gap-2">
							<Label text="Revenue by Facility" className="fs90 m0" />
							<div class="flex w-full! justify-center">
								<div class="h-[150px] w-[150px] overflow-hidden">
									<ChartsPie
										type="doughnut"
										data={$PoolAllPackagesStore.revenueByFacility.data}
										labels={$PoolAllPackagesStore.revenueByFacility.labels}
										height={150}
										width={150}
										cutout={30}
										gradients={false}
										seriesDisplayFormat="currency"
										dataColors="primaryBigMonochromeOther"
									/>
								</div>
							</div>
						</div>

						<div class="flex flex-col gap-2">
							<Label text="Production by Facility" className="fs90 m0" />
							<div class="flex w-full! justify-center">
								<div class="h-[150px] w-[150px] overflow-hidden">
									<ChartsPie
										type="doughnut"
										data={$PoolAllPackagesStore.productionByFacility.data}
										labels={$PoolAllPackagesStore.productionByFacility.labels}
										height={150}
										width={150}
										cutout={30}
										gradients={false}
										seriesDisplayFormat="number"
										dataSuffix="%"
										dataColors="primaryBigMonochromeOther"
									/>
								</div>
							</div>
						</div>
					</div>
				</div>
			</div>

			<div class="col-span-4 grid w-full! gap-4">
				<div class="bg-frame ss b-r flex w-full! flex-col items-end gap-4 p-3 md:flex-row md:gap-8">
					<div class="flex flex-1 flex-col gap-1">
						<span class="fs100 t-6 lh-1">Packages Overview</span>
						<span class="fs90 t-6 text-neutral">
							{#if $PoolAllPackagesUIStore.customStartDate && $PoolAllPackagesUIStore.customEndDate && $PoolAllPackagesUIStore.isCustomSelected}
								{FormatString.Date($PoolAllPackagesUIStore.customStartDate)} - {FormatString.Date($PoolAllPackagesUIStore.customEndDate)} ({$PoolAllPackagesUIStore.customRangeDays} days)
							{:else}
								{$PoolAllPackagesUIStore.customRangeDays} days
							{/if}
						</span>
					</div>
					<!-- <div class="relative flex flex-row items-end gap-2"> -->
					<!-- <ToggleButton
							nav
							size="sm"
							items={[
								{ text: '7D', value: '7d' },
								{ text: '30D', value: '30d' },
								{ text: '90D', value: '90d' },
								{
									text: customButtonText,
									value: 'custom',
									onClick: () => {
										showCustomDateRange = true;
									}
								}
							]}
							bind:selectedValue={timeRange}
							on:select={() => {
								if (timeRange === 'custom') {
									showCustomDateRange = true;
								} else {
									poolAllPackagesService.setTimeRange(timeRange);
								}
							}}
						/>
						{#if showCustomDateRange}
							<Daterange bind:startDate={customStartDate} bind:endDate={customEndDate} maxYear={0} size="md" onClose={closeCustomDateRange} />
						{/if} -->
					<!-- </div> -->
					<DaysSelect
						bind:customStartDate={$PoolAllPackagesUIStore.customStartDate}
						bind:customEndDate={$PoolAllPackagesUIStore.customEndDate}
						bind:isCustomSelected={$PoolAllPackagesUIStore.isCustomSelected}
						selectedValue={$PoolAllPackagesUIStore.customRangeDays}
						bind:rangeDays={$PoolAllPackagesUIStore.customRangeDays}
						on:select={() => {
							poolAllPackagesService.init();
						}}
					/>
				</div>

				<div class="grid w-full! grid-cols-2 gap-4">
					<div class="bg-frame ss b-r flex w-full! flex-col gap-1 p-3">
						<Label text="Net" className="fs90 text-neutral m0" />
						<span class="fs110 t-6 {($PoolAllPackagesStore.totals.totalNet ?? 0) >= 0 ? 'text-success' : 'text-danger'}">
							{FormatString.Currency($PoolAllPackagesStore.totals.totalNet)}
						</span>
						<span class="fs85 t-4 text-neutral">{Number($PoolAllPackagesStore.totals.marginPct).toFixed(1)}%</span>
					</div>

					<div class="bg-frame ss b-r flex w-full! flex-col gap-1 p-3">
						<Label text="Cost" className="fs90 text-neutral m0" />
						<span class="fs110 t-6">{FormatString.Currency($PoolAllPackagesStore.totals.totalCost)}</span>
						<span class="fs85 t-4 text-neutral">{FormatString.Number($PoolAllPackagesStore.totals.totalKwh)} kWh</span>
					</div>

					<div class="bg-frame ss b-r flex w-full! flex-col gap-1 p-3">
						<Label text="Workers" className="fs90 text-neutral m0" />
						<span class="fs110 t-6">{FormatString.Number($PoolAllPackagesStore.totals.workers.total)}</span>
						<div class="flex flex-row gap-3">
							<span class="fs85 t-4 text-neutral">
								<span class="text-success">{FormatString.Number($PoolAllPackagesStore.totals.workers.active)}</span>
								<span> ACTIVE</span>
							</span>
							<span class="fs85 t-4 text-neutral">
								<span class="text-warning">{FormatString.Number($PoolAllPackagesStore.totals.workers.partial)}</span>
								<span> PARTIAL</span>
							</span>
							<span class="fs85 t-4 text-neutral">
								<span class="text-danger">{FormatString.Number($PoolAllPackagesStore.totals.workers.down)}</span>
								<span> DOWN</span>
							</span>
						</div>
					</div>

					<div class="bg-frame ss b-r flex w-full! flex-col gap-1 p-3">
						<Label text="Hashrate" className="fs90 text-neutral m0" />
						<span class="fs110 t-6">
							{Number($PoolAllPackagesStore.totals.avgHashrate).toFixed(2)}
							{$PoolAllPackagesStore.totals.unit}H/s
						</span>
					</div>

					<div class="bg-frame ss b-r col-span-2 flex w-full! flex-col gap-1 p-3">
						<Label text="Facility Performance" className="fs90 text-neutral m0" />
						<div class="flex flex-row gap-6">
							{#if bestFacility}
								<div class="flex flex-1 flex-col">
									<Label text="Best" className="fs75 m-0 p-0" />
									<div class="flex flex-row items-center gap-2">
										<span class="fs85 t-6 text-success lh-sm">{bestFacility.name}</span>
										<span class="fs80 t-4 {bestFacility.totalNet >= 0 ? 'text-success' : 'text-danger'} lh-sm"
											>{FormatString.Currency(bestFacility.totalNet)} ({Number(bestFacility.marginPct).toFixed(1)}%)</span
										>
									</div>
								</div>
							{/if}
							{#if worstFacility}
								<div class="flex flex-1 flex-col">
									<Label text="Worst" className="fs75 m-0 p-0" />
									<div class="flex flex-row items-center gap-2">
										<span class="fs85 t-6 text-danger lh-sm">{worstFacility.name}</span>
										<span class="fs80 t-4 {worstFacility.totalNet >= 0 ? 'text-success' : 'text-danger'} lh-sm"
											>{FormatString.Currency(worstFacility.totalNet)} ({Number(worstFacility.marginPct).toFixed(1)}%)</span
										>
									</div>
								</div>
							{/if}
						</div>
					</div>

					<div class="bg-frame ss b-r col-span-2 flex w-full! flex-col gap-1 p-3">
						<Label text="Algorithm Performance" className="fs90 text-neutral m0" />
						<div class="flex flex-row gap-6">
							{#if bestAlgo}
								<div class="flex flex-1 flex-col">
									<Label text="Best" className="fs75 m-0 p-0" />
									<div class="flex flex-row items-center gap-2">
										<span class="fs85 t-6 text-success lh-sm">{bestAlgo.name}</span>
										<span class="fs80 t-4 {bestAlgo.totalNet >= 0 ? 'text-success' : 'text-danger'} lh-sm">{FormatString.Currency(bestAlgo.totalNet)} ({Number(bestAlgo.marginPct).toFixed(1)}%)</span>
									</div>
								</div>
							{/if}
							{#if worstAlgo}
								<div class="flex flex-1 flex-col">
									<Label text="Worst" className="fs75 m-0 p-0" />
									<div class="flex flex-row items-center gap-2">
										<span class="fs85 t-6 text-danger lh-sm">{worstAlgo.name}</span>
										<span class="fs80 t-4 {worstAlgo.totalNet >= 0 ? 'text-success' : 'text-danger'} lh-sm"
											>{FormatString.Currency(worstAlgo.totalNet)} ({Number(worstAlgo.marginPct).toFixed(1)}%)</span
										>
									</div>
								</div>
							{/if}
						</div>
					</div>

					<div class="bg-frame ss b-r col-span-2 flex w-full! flex-col gap-1 p-3">
						<Label text="Hardware Performance" className="fs90 text-neutral m0" />
						<div class="flex flex-row gap-6">
							{#if bestMiner}
								<div class="flex flex-1 flex-col">
									<Label text="Best" className="fs75 m-0 p-0" />
									<div class="flex flex-row items-center gap-2">
										<span class="fs85 t-6 text-success lh-sm">{bestMiner.name}</span>
										<span class="fs80 t-4 {bestMiner.totalNet >= 0 ? 'text-success' : 'text-danger'} lh-sm"
											>{FormatString.Currency(bestMiner.totalNet)} ({Number(bestMiner.marginPct).toFixed(1)}%)</span
										>
									</div>
								</div>
							{/if}
							{#if worstMiner}
								<div class="flex flex-1 flex-col">
									<Label text="Worst" className="fs75 m-0 p-0" />
									<div class="flex flex-row items-center gap-2">
										<span class="fs85 t-6 text-danger lh-sm">{worstMiner.name}</span>
										<span class="fs80 t-4 {worstMiner.totalNet >= 0 ? 'text-success' : 'text-danger'} lh-sm"
											>{FormatString.Currency(worstMiner.totalNet)} ({Number(worstMiner.marginPct).toFixed(1)}%)</span
										>
									</div>
								</div>
							{/if}
						</div>
					</div>
				</div>
			</div>
		</div>

		<div class="z2 relative mt-2 flex w-full! flex-col items-start justify-start gap-1">
			<Tabs
				wideLayout={false}
				full={false}
				tabs={[
					{ title: 'Overview', name: 'overview' },
					{ title: 'Coins', name: 'coins' },
					{ title: 'Algos', name: 'algos' },
					{ title: 'Facilities', name: 'facilities' },
					{ title: 'Hardware', name: 'miners' },
					{ title: 'Packages', name: 'packages' }
				]}
				bind:activeComponent={activeTab}
				bind:_activeInternal={activeTab}
			/>
		</div>

		{#if activeTab === 'overview'}
			<div class="grid w-full! grid-cols-1 gap-4 lg:grid-cols-2">
				<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-3">
					<GridVirtualUnframed
						search
						itemRowClassName="fs90"
						items={$PoolAllPackagesStore.coins}
						headerItems={uiData.breakdownHeaders}
						showCheckboxes={false}
						enableReordering={false}
						showActionsColumn={false}
						enableResizing={false}
						showGridLines={false}
						toolbarClassName="items-center!"
					>
						<div slot="toolbar-left">
							<Label text="Coins" className="fs100 m0" />
						</div>
						<div slot="customCell" let:item let:header>
							{#if header?.customCellID === 'net'}
								<span class={item?.totalNet >= 0 ? 'text-success' : 'text-danger'}>{FormatString.Currency(item.totalNet)}</span>
							{:else if header?.customCellID === 'margin'}
								<span class={item?.marginPct >= 0 ? 'text-success' : 'text-danger'}>{Number(item.marginPct).toFixed(1)}%</span>
							{:else if header?.customCellID === 'hashrate'}
								<span>{Number(item.avgHashrate).toFixed(2)} {item.unit}H/s</span>
							{/if}
						</div>
					</GridVirtualUnframed>
				</div>
				<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-3">
					<GridVirtualUnframed
						search
						itemRowClassName="fs90"
						items={$PoolAllPackagesStore.facilities}
						headerItems={uiData.breakdownHeaders}
						showCheckboxes={false}
						enableReordering={false}
						showActionsColumn={false}
						enableResizing={false}
						showGridLines={false}
						toolbarClassName="items-center!"
					>
						<div slot="toolbar-left">
							<Label text="Facilities" className="fs100 m0" />
						</div>
						<div slot="customCell" let:item let:header>
							{#if header?.customCellID === 'net'}
								<span class={item?.totalNet >= 0 ? 'text-success' : 'text-danger'}>{FormatString.Currency(item.totalNet)}</span>
							{:else if header?.customCellID === 'margin'}
								<span class={item?.marginPct >= 0 ? 'text-success' : 'text-danger'}>{Number(item.marginPct).toFixed(1)}%</span>
							{:else if header?.customCellID === 'hashrate'}
								<span>{Number(item.avgHashrate).toFixed(2)} {item.unit}H/s</span>
							{/if}
						</div>
					</GridVirtualUnframed>
				</div>
			</div>
		{:else if activeTab === 'coins'}
			<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-3">
				<GridVirtualUnframed
					search
					itemRowClassName="fs90"
					items={$PoolAllPackagesStore.coins}
					headerItems={uiData.breakdownHeaders}
					showCheckboxes={false}
					enableReordering={false}
					showActionsColumn={false}
					enableResizing={false}
					showGridLines={false}
					toolbarClassName="items-center!"
				>
					<div slot="toolbar-left">
						<Label text="Coins" className="fs100 m0" />
					</div>
					<div slot="customCell" let:item let:header>
						{#if header?.customCellID === 'net'}
							<span class={item?.totalNet >= 0 ? 'text-success' : 'text-danger'}>{FormatString.Currency(item.totalNet)}</span>
						{:else if header?.customCellID === 'margin'}
							<span class={item?.marginPct >= 0 ? 'text-success' : 'text-danger'}>{Number(item.marginPct).toFixed(1)}%</span>
						{:else if header?.customCellID === 'hashrate'}
							<span>{Number(item.avgHashrate).toFixed(2)} {item.unit}H/s</span>
						{/if}
					</div>
				</GridVirtualUnframed>
			</div>
		{:else if activeTab === 'algos'}
			<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-3">
				<GridVirtualUnframed
					search
					itemRowClassName="fs90"
					items={$PoolAllPackagesStore.algos}
					headerItems={uiData.breakdownHeaders}
					showCheckboxes={false}
					enableReordering={false}
					showActionsColumn={false}
					enableResizing={false}
					showGridLines={false}
					toolbarClassName="items-center!"
				>
					<div slot="toolbar-left">
						<Label text="Algorithms" className="fs100 m0" />
					</div>
					<div slot="customCell" let:item let:header>
						{#if header?.customCellID === 'net'}
							<span class={item?.totalNet >= 0 ? 'text-success' : 'text-danger'}>{FormatString.Currency(item.totalNet)}</span>
						{:else if header?.customCellID === 'margin'}
							<span class={item?.marginPct >= 0 ? 'text-success' : 'text-danger'}>{Number(item.marginPct).toFixed(1)}%</span>
						{:else if header?.customCellID === 'hashrate'}
							<span>{Number(item.avgHashrate).toFixed(2)} {item.unit}H/s</span>
						{/if}
					</div>
				</GridVirtualUnframed>
			</div>
		{:else if activeTab === 'facilities'}
			<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-3">
				<GridVirtualUnframed
					search
					itemRowClassName="fs90"
					items={$PoolAllPackagesStore.facilities}
					headerItems={uiData.breakdownFacilitiesHeaders}
					showCheckboxes={false}
					enableReordering={false}
					showActionsColumn={false}
					enableResizing={false}
					showGridLines={false}
					toolbarClassName="items-center!"
				>
					<div slot="toolbar-left">
						<Label text="Facilities" className="fs100 m0" />
					</div>
					<div slot="customCell" let:item let:header>
						{#if header?.customCellID === 'net'}
							<span class={item?.totalNet >= 0 ? 'text-success' : 'text-danger'}>{FormatString.Currency(item.totalNet)}</span>
						{:else if header?.customCellID === 'margin'}
							<span class={item?.marginPct >= 0 ? 'text-success' : 'text-danger'}>{Number(item.marginPct).toFixed(1)}%</span>
						{:else if header?.customCellID === 'production'}
							<span>{Number(item.production).toFixed(1)}%</span>
						{:else if header?.customCellID === 'hashrate'}
							<span>{Number(item.avgHashrate).toFixed(2)} {item.unit}H/s</span>
						{/if}
					</div>
				</GridVirtualUnframed>
			</div>
		{:else if activeTab === 'miners'}
			<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-3">
				<GridVirtualUnframed
					search
					itemRowClassName="fs90"
					items={$PoolAllPackagesStore.miners}
					headerItems={uiData.breakdownHeaders}
					showCheckboxes={false}
					enableReordering={false}
					showActionsColumn={false}
					enableResizing={false}
					showGridLines={false}
					toolbarClassName="items-center!"
				>
					<div slot="toolbar-left">
						<Label text="Hardware models" className="fs100 m0" />
					</div>
					<div slot="customCell" let:item let:header>
						{#if header?.customCellID === 'net'}
							<span class={item?.totalNet >= 0 ? 'text-success' : 'text-danger'}>{FormatString.Currency(item.totalNet)}</span>
						{:else if header?.customCellID === 'margin'}
							<span class={item?.marginPct >= 0 ? 'text-success' : 'text-danger'}>{Number(item.marginPct).toFixed(1)}%</span>
						{:else if header?.customCellID === 'hashrate'}
							<span>{Number(item.avgHashrate).toFixed(2)} {item.unit}H/s</span>
						{/if}
					</div>
				</GridVirtualUnframed>
			</div>
		{:else if activeTab === 'packages'}
			<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-3">
				<GridVirtualUnframed
					search
					itemRowClassName="fs90"
					items={$PoolAllPackagesStore.packages}
					headerItems={uiData.packagesHeaders}
					showCheckboxes={false}
					enableReordering={false}
					showActionsColumn={false}
					enableResizing={false}
					showGridLines={false}
					rowClick={(item) => openPackage(item)}
					toolbarClassName="items-center!"
				>
					<div slot="toolbar-left">
						<Label text="Packages" className="fs100 m0" />
					</div>
					<div slot="customCell" let:item let:header>
						{#if header?.customCellID === 'down'}
							<span class={item?.statusDown > 0 ? 'text-danger' : 'text-success'}>{item?.statusDown}</span>
						{:else if header?.customCellID === 'hashrate'}
							<span>{Number(item.currentHashrate).toFixed(2)} {item.hashratePresentation}H/s</span>
						{/if}
					</div>
				</GridVirtualUnframed>
			</div>
		{/if}
	</div>
{/if}
