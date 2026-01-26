<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { storeUpdate } from '$services/utilities/stores';
	import { FormatString } from '$services/utilities/format';
	import { device, isProduction, jumpTo } from '$lib/services/utilities/general';
	import { permissions } from '$services/utilities/permissions';
	import { getCountries, getStates } from '$lib/services/misc/getCountriesStates';
	import { ePowerType } from '$lib/services/misc/types';
	import { PoolAllPackagesService, PoolAllPackagesStore, PoolAllPackagesUIData, PoolService, PoolStore, PoolAllPackagesUIStore, PoolAllPackagesManageStore, PoolAllPackagesManageService } from './services';

	import Charts from '$components/elements/Charts.svelte';
	import ChartsPie from '$components/elements/ChartsPie.svelte';
	import Label from '$components/elements/Label.svelte';
	import ToggleButton from '$components/elements/ToggleButton.svelte';
	import Tabs from '$components/elements/Tabs.svelte';
	import GridVirtualUnframed from '$components/elements/DataGrid/GridVirtualUnframed.svelte';
	import DaysSelect from '$components/elements/DaysSelect.svelte';
	import Dropdown from '$components/elements/Dropdown.svelte';
	import Toggle from '$components/elements/Toggle.svelte';
	import SideModal from '$components/elements/SideModal.svelte';
	import Input from '$components/elements/Input.svelte';
	import GridLoader from '$components/loaders/components/GridLoader.svelte';

	let locationCountries: any;
	let locationStates: any;

	const powerTypeItems = Object.keys(ePowerType)
		.filter(key => isNaN(Number(key)))
		.map(key => ({ text: key, value: ePowerType[key as keyof typeof ePowerType] }));

	const getLocationState = async (country: string) => {
		if (!country) return;
		locationStates = await getStates(country);
	};

	$: if ($PoolAllPackagesManageStore.editLocationModalOpen) {
		(async () => {
			if (!locationCountries) {
				locationCountries = await getCountries();
			}
			if ($PoolAllPackagesManageStore.editLocationCountry && !locationStates) {
				await getLocationState($PoolAllPackagesManageStore.editLocationCountry);
			}
		})();
	}

	$: if (!$PoolAllPackagesManageStore.editLocationModalOpen) {
		locationStates = undefined;
	}

	const poolService = new PoolService();
	const poolAllPackagesService = new PoolAllPackagesService();
	const poolAllPackagesManageService = new PoolAllPackagesManageService();
	const uiData = new PoolAllPackagesUIData();

	let lastPoolPackages: iPoolPackagesResult | undefined = undefined;

	onMount(async () => {
		await poolAllPackagesService.init();
	});

	onDestroy(() => {
		poolAllPackagesService.clear();
	});

	const openPackage = async (pkg: iPoolPackage) => {
		if (!pkg?.id) return;
		jumpTo(0);
		await storeUpdate(PoolStore, { selectedPackageID: pkg.id }, { replace: false });
		await poolService.init();
	};

	// Reactive recompute when poolPackages changes
	$: if ($PoolStore.poolPackages && lastPoolPackages !== $PoolStore.poolPackages) {
		lastPoolPackages = $PoolStore.poolPackages;
		poolAllPackagesService.recompute();
	}

	// Derive chartData from store and UI state
	$: chartData = poolAllPackagesService.getChartData($PoolAllPackagesUIStore.chartType);

	const onTabSelect = () => {
		if ($PoolAllPackagesUIStore.activeTab === 'manage' && !$PoolAllPackagesManageStore.locationsLoaded) {
			poolAllPackagesManageService.loadLocations();
		}
	};
</script>



{#if $PoolStore.poolPackages?.dashboard}
	<div class="flex w-full! flex-col gap-0 md:gap-4">
		<!-- Mobile-only control bar (desktop layout remains unchanged) -->
		{#if !$device.desktop}
			<div class="flex w-full! flex-col px-3 py-1 md:p-0">
				<div class="bg-frame ss b-r flex w-full! flex-col items-start gap-3 p-2">
					<div class="flex w-full! flex-col gap-1">
						<span class="fs90 t-6 lh-1">Packages Overview</span>
						<span class="fs80 t-5 text-neutral">
							{#if $PoolAllPackagesUIStore.customStartDate && $PoolAllPackagesUIStore.customEndDate && $PoolAllPackagesUIStore.isCustomSelected}
								{FormatString.Date($PoolAllPackagesUIStore.customStartDate)} - {FormatString.Date($PoolAllPackagesUIStore.customEndDate)} ({$PoolAllPackagesUIStore.customRangeDays} days)
							{:else}
								{$PoolAllPackagesUIStore.customRangeDays} days
							{/if}
						</span>
					</div>
					<DaysSelect
						bind:customStartDate={$PoolAllPackagesUIStore.customStartDate}
						bind:customEndDate={$PoolAllPackagesUIStore.customEndDate}
						bind:isCustomSelected={$PoolAllPackagesUIStore.isCustomSelected}
						selectedValue={$PoolAllPackagesUIStore.customRangeDays}
						bind:rangeDays={$PoolAllPackagesUIStore.customRangeDays}
						className="w-full!"
						on:select={() => {
							poolAllPackagesService.init();
						}}
					/>
				</div>
			</div>
		{/if}
		<div class="flex w-full! flex-col px-3 py-1 md:p-0">
			<div class="grid w-full! grid-cols-1 items-start gap-0 md:gap-4 xl:grid-cols-[minmax(0,1fr)_420px]">
				<div class="flex w-full! flex-col gap-3 md:gap-4 xl:min-w-0">
					<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-2 md:p-3">
						<div class="flex flex-col items-start justify-between gap-2 md:flex-row md:items-center">
							<div class="flex flex-row items-center gap-2">
								<Label text={chartData.label} className="fs90 md:fs100 m0" />
								<span
									class="fs100 md:fs110 t-6"
									class:text-success={$PoolAllPackagesUIStore.chartType === 'profit' && chartData.total >= 0}
									class:text-danger={$PoolAllPackagesUIStore.chartType === 'profit' && chartData.total < 0}
								>
									{FormatString.Currency(chartData.total)}
								</span>
							</div>
							<ToggleButton
								nav
								size={$device.desktop ? 'sm' : 'xs'}
								items={[
									{ text: 'Revenue', value: 'revenue' },
									{ text: 'Cost', value: 'cost' },
									{ text: 'Profit', value: 'profit' }
								]}
								bind:selectedValue={$PoolAllPackagesUIStore.chartType}
							/>
						</div>
						{#key `${$PoolAllPackagesUIStore.timeRangeChangeKey}-${$PoolAllPackagesUIStore.chartType}`}
							<Charts
								id="miningpoolallpckgs-01"
								height={$device.desktop ? 260 : 320}
								width="100%"
								responsive={true}
								showXScale={false}
								showLegend={$PoolAllPackagesUIStore.chartType === 'revenue'}
								singleScale
								fillLines={true}
								borderColors={chartData.color}
								series={typeof chartData.series === 'object' && !Array.isArray(chartData.series) ? chartData.series : { [chartData.label]: chartData.series }}
								categories={$PoolAllPackagesStore.revenueCategories}
								seriesDisplayFormat="currency"
							/>
						{/key}
					</div>
					<div class="bg-frame ss b-r mb-2 flex w-full! flex-col gap-3 p-2 md:mb-0 md:p-3">
						<div class="scrollbar-thin w-full! overflow-x-auto md:overflow-auto">
							<div class=" flex w-max flex-row gap-3 md:grid md:w-full! md:grid-cols-5 md:gap-4">
								<div class="flex min-w-[150px] flex-col gap-2">
									<Label text="Revenue by Coin" className="fs80 md:fs90 m0" />
									<div class="flex w-full! justify-center">
										<div class="h-[110px] w-[110px] overflow-hidden md:h-[150px] md:w-[150px]">
											<ChartsPie
												type="doughnut"
												data={$PoolAllPackagesStore.revenueByCoin.data}
												labels={$PoolAllPackagesStore.revenueByCoin.labels}
												height={$device.desktop ? 150 : 110}
												width={$device.desktop ? 150 : 110}
												cutout={$device.desktop ? 30 : 20}
												gradients={false}
												seriesDisplayFormat="currency"
												dataColors="primaryBigMonochromeOther"
											/>
										</div>
									</div>
								</div>

								<div class="flex min-w-[150px] flex-col gap-2">
									<Label text="Cost by Coin" className="fs80 md:fs90 m0" />
									<div class="flex w-full! justify-center">
										<div class="h-[110px] w-[110px] overflow-hidden md:h-[150px] md:w-[150px]">
											<ChartsPie
												type="doughnut"
												data={$PoolAllPackagesStore.costByCoin.data}
												labels={$PoolAllPackagesStore.costByCoin.labels}
												height={$device.desktop ? 150 : 110}
												width={$device.desktop ? 150 : 110}
												cutout={$device.desktop ? 30 : 20}
												gradients={false}
												seriesDisplayFormat="currency"
												dataColors="primaryBigMonochromeOther"
											/>
										</div>
									</div>
								</div>

								<div class="flex min-w-[150px] flex-col gap-2">
									<Label text="Cost by Facility" className="fs80 md:fs90 m0" />
									<div class="flex w-full! justify-center">
										<div class="h-[110px] w-[110px] overflow-hidden md:h-[150px] md:w-[150px]">
											<ChartsPie
												type="doughnut"
												data={$PoolAllPackagesStore.costByFacility.data}
												labels={$PoolAllPackagesStore.costByFacility.labels}
												height={$device.desktop ? 150 : 110}
												width={$device.desktop ? 150 : 110}
												cutout={$device.desktop ? 30 : 20}
												gradients={false}
												seriesDisplayFormat="currency"
												dataColors="primaryBigMonochromeOther"
											/>
										</div>
									</div>
								</div>

								<div class="flex min-w-[150px] flex-col gap-2">
									<Label text="Revenue by Facility" className="fs80 md:fs90 m0" />
									<div class="flex w-full! justify-center">
										<div class="h-[110px] w-[110px] overflow-hidden md:h-[150px] md:w-[150px]">
											<ChartsPie
												type="doughnut"
												data={$PoolAllPackagesStore.revenueByFacility.data}
												labels={$PoolAllPackagesStore.revenueByFacility.labels}
												height={$device.desktop ? 150 : 110}
												width={$device.desktop ? 150 : 110}
												cutout={$device.desktop ? 30 : 20}
												gradients={false}
												seriesDisplayFormat="currency"
												dataColors="primaryBigMonochromeOther"
											/>
										</div>
									</div>
								</div>

								<div class="flex min-w-[150px] flex-col gap-2 md:col-span-1">
									<Label text="Production by Facility" className="fs80 md:fs90 m0" />
									<div class="flex w-full! justify-center">
										<div class="h-[110px] w-[110px] overflow-hidden md:h-[150px] md:w-[150px]">
											<ChartsPie
												type="doughnut"
												data={$PoolAllPackagesStore.productionByFacility.data}
												labels={$PoolAllPackagesStore.productionByFacility.labels}
												height={$device.desktop ? 150 : 110}
												width={$device.desktop ? 150 : 110}
												cutout={$device.desktop ? 30 : 20}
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
				</div>

				<div class="grid w-full! gap-3 md:gap-4 xl:min-w-0">
					<!-- Desktop/tablet control bar (original placement) -->
					{#if $device.desktop}
						<div class="bg-frame ss b-r flex w-full! flex-col items-start gap-3 p-2 md:flex-row md:items-end md:gap-8 md:p-3">
							<div class="flex flex-1 flex-col gap-1">
								<span class="fs90 md:fs100 t-6 lh-1">Packages Overview</span>
								<span class="fs80 md:fs85 t-5 text-neutral">
									{#if $PoolAllPackagesUIStore.customStartDate && $PoolAllPackagesUIStore.customEndDate && $PoolAllPackagesUIStore.isCustomSelected}
										{FormatString.Date($PoolAllPackagesUIStore.customStartDate)} - {FormatString.Date($PoolAllPackagesUIStore.customEndDate)} ({$PoolAllPackagesUIStore.customRangeDays} days)
									{:else}
										{$PoolAllPackagesUIStore.customRangeDays} days
									{/if}
								</span>
							</div>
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
					{/if}
					<div class="grid w-full! grid-cols-2 gap-2 md:gap-4">
						<div class="bg-frame ss b-r flex w-full! flex-col gap-1 p-2 md:p-3">
							<Label text="Net" className="fs80 md:fs90 text-neutral m0" />
							<span class="fs100 md:fs110 t-6 {($PoolAllPackagesStore.totals.totalNet ?? 0) >= 0 ? 'text-success' : 'text-danger'}">
								{FormatString.Currency($PoolAllPackagesStore.totals.totalNet)}
							</span>
							<span class="fs80 md:fs85 t-4 text-neutral">{Number($PoolAllPackagesStore.totals.marginPct).toFixed(1)}%</span>
						</div>

						<div class="bg-frame ss b-r flex w-full! flex-col gap-1 p-2 md:p-3">
							<Label text="Cost" className="fs80 md:fs90 text-neutral m0" />
							<span class="fs100 md:fs110 t-6">{FormatString.Currency($PoolAllPackagesStore.totals.totalCost)}</span>
							<span class="fs80 md:fs85 t-4 text-neutral">{FormatString.Energy($PoolAllPackagesStore.totals.totalKwh, 2, 'K')}</span>
						</div>

						<div class="bg-frame ss b-r flex w-full! flex-col gap-1 p-2 md:p-3">
							<Label text="Workers" className="fs80 md:fs90 text-neutral m0" />
							<span class="fs100 md:fs110 t-6">{FormatString.Number($PoolAllPackagesStore.totals.workers.total)}</span>
							<div class="flex flex-row flex-wrap gap-2 md:gap-3">
								<span class="fs75 md:fs85 t-4 text-neutral">
									<span class="text-success">{FormatString.Number($PoolAllPackagesStore.totals.workers.active)}</span>
									<span> ACTIVE</span>
								</span>
								<span class="fs75 md:fs85 t-4 text-neutral">
									<span class="text-warning">{FormatString.Number($PoolAllPackagesStore.totals.workers.partial)}</span>
									<span> PARTIAL</span>
								</span>
								<span class="fs75 md:fs85 t-4 text-neutral">
									<span class="text-danger">{FormatString.Number($PoolAllPackagesStore.totals.workers.down)}</span>
									<span> DOWN</span>
								</span>
							</div>
						</div>

						<div class="bg-frame ss b-r flex w-full! flex-col gap-1 p-2 md:p-3">
							<Label text="Hashrate" className="fs80 md:fs90 text-neutral m0" />
							<span class="fs100 md:fs110 t-6">
								<!-- {FormatString.Number($PoolAllPackagesStore.totals.avgHashrate, 2)} -->
								{FormatString.Number($PoolAllPackagesStore.totals.avgHashrate, 2)}
								{$PoolAllPackagesStore.totals.unit}H/s <span class="fs70 md:fs85 t-5 text-neutral">Average</span>
							</span>
							<span class="fs100 md:fs110 t-6">
								<!-- {FormatString.Number($PoolAllPackagesStore.totals.avgHashrate, 2)} -->
								{FormatString.Number($PoolAllPackagesStore.totals.currentHashrate, 2)}
								{$PoolAllPackagesStore.totals.hashrateUnit}H/s <span class="fs70 md:fs85 t-5 text-neutral">Current</span>
							</span>
						</div>

						<div class="bg-frame ss b-r col-span-2 flex w-full! flex-col gap-1 p-2 md:p-3">
							<Label text="Facility Uptime" className="fs80 md:fs90 text-neutral m0" />
							<div class="flex flex-row gap-3">
								{#if $PoolAllPackagesStore.bestFacility}
									<div class="flex flex-1 flex-col">
										<Label text="Best" className="fs70 md:fs75 m-0 p-0" />
										<div class="flex flex-row items-center gap-2">
											<span class="fs80 md:fs85 t-6 text-success lh-sm">{$PoolAllPackagesStore.bestFacility.name}</span>
											<span class="fs75 md:fs80 t-4 text-success lh-sm">{Number($PoolAllPackagesStore.bestFacility.upTime).toFixed(1)}%</span>
										</div>
									</div>
								{/if}
								{#if $PoolAllPackagesStore.worstFacility}
									<div class="flex flex-1 flex-col">
										<Label text="Worst" className="fs70 md:fs75 m-0 p-0" />
										<div class="flex flex-row items-center gap-2">
											<span class="fs80 md:fs85 t-6 text-danger-orange lh-sm">{$PoolAllPackagesStore.worstFacility.name}</span>
											<span class="fs75 md:fs80 t-4 text-danger-orange lh-sm">{Number($PoolAllPackagesStore.worstFacility.upTime).toFixed(1)}%</span>
										</div>
									</div>
								{/if}
							</div>
						</div>

						<div class="bg-frame ss b-r col-span-2 flex w-full! flex-col gap-1 p-2 md:p-3">
							<Label text="Algorithm Performance" className="fs80 md:fs90 text-neutral m0" />
							<div class="flex flex-row gap-3">
								{#if $PoolAllPackagesStore.bestAlgo}
									<div class="flex flex-1 flex-col">
										<Label text="Best" className="fs70 md:fs75 m-0 p-0" />
										<div class="flex flex-col items-start gap-1 sm:flex-row sm:items-center sm:gap-2">
											<span class="fs80 md:fs85 t-6 text-success lh-sm">{$PoolAllPackagesStore.bestAlgo.name}</span>
											<span class="fs75 md:fs80 t-4 {$PoolAllPackagesStore.bestAlgo.totalNet >= 0 ? 'text-success' : 'text-danger-orange'} lh-sm"
												>{FormatString.Currency($PoolAllPackagesStore.bestAlgo.totalNet)} ({Number($PoolAllPackagesStore.bestAlgo.marginPct).toFixed(1)}%)</span
											>
										</div>
									</div>
								{/if}
								{#if $PoolAllPackagesStore.worstAlgo}
									<div class="flex flex-1 flex-col">
										<Label text="Worst" className="fs70 md:fs75 m-0 p-0" />
										<div class="flex flex-col items-start gap-1 sm:flex-row sm:items-center sm:gap-2">
											<span class="fs80 md:fs85 t-6 text-danger-orange lh-sm">{$PoolAllPackagesStore.worstAlgo.name}</span>
											<span class="fs75 md:fs80 t-4 {$PoolAllPackagesStore.worstAlgo.totalNet >= 0 ? 'text-success' : 'text-danger-orange'} lh-sm"
												>{FormatString.Currency($PoolAllPackagesStore.worstAlgo.totalNet)} ({Number($PoolAllPackagesStore.worstAlgo.marginPct).toFixed(1)}%)</span
											>
										</div>
									</div>
								{/if}
							</div>
						</div>

						<div class="bg-frame ss b-r col-span-2 flex w-full! flex-col gap-1 p-2 md:p-3">
							<Label text="Hardware Performance" className="fs80 md:fs90 text-neutral m0" />
							<div class="flex flex-row gap-3">
								{#if $PoolAllPackagesStore.bestMiner}
									<div class="flex flex-1 flex-col">
										<Label text="Best" className="fs70 md:fs75 m-0 p-0" />
										<div class="flex flex-col items-start gap-1 sm:flex-row sm:items-center sm:gap-2">
											<span class="fs80 md:fs85 t-6 text-success lh-sm">{$PoolAllPackagesStore.bestMiner.name}</span>
											<span class="fs75 md:fs80 t-4 {$PoolAllPackagesStore.bestMiner.totalNet >= 0 ? 'text-success' : 'text-danger-orange'} lh-sm"
												>{FormatString.Currency($PoolAllPackagesStore.bestMiner.totalNet)} ({Number($PoolAllPackagesStore.bestMiner.marginPct).toFixed(1)}%)</span
											>
										</div>
									</div>
								{/if}
								{#if $PoolAllPackagesStore.worstMiner}
									<div class="flex flex-1 flex-col">
										<Label text="Worst" className="fs70 md:fs75 m-0 p-0" />
										<div class="flex flex-col items-start gap-1 sm:flex-row sm:items-center sm:gap-2">
											<span class="fs80 md:fs85 t-6 text-danger-orange lh-sm">{$PoolAllPackagesStore.worstMiner.name}</span>
											<span class="fs75 md:fs80 t-4 {$PoolAllPackagesStore.worstMiner.totalNet >= 0 ? 'text-success' : 'text-danger-orange'} lh-sm"
												>{FormatString.Currency($PoolAllPackagesStore.worstMiner.totalNet)} ({Number($PoolAllPackagesStore.worstMiner.marginPct).toFixed(1)}%)</span
											>
										</div>
									</div>
								{/if}
							</div>
						</div>
					</div>
				</div>
			</div>
		</div>

		<div class="flex min-h-[50vh] w-full! flex-col gap-0">
			<div class="z2 relative mt-2 flex w-full! flex-col items-start justify-start gap-1">
				<Tabs
					wideLayout={false}
					full={false}
					tabs={[
						{ title: 'Coins', name: 'coins' },
						{ title: 'Algos', name: 'algos' },
						{ title: 'Facilities', name: 'facilities' },
						{ title: 'Hardware', name: 'miners' },
						{ title: 'Packages', name: 'packages' },
						{
									title: 'Manage',
									name: 'manage',
									visibility: $permissions.isLoggedIn && ($permissions.wallets || $permissions.payment) && !$PoolStore.watcher && $PoolStore.mode === 0 && !isProduction,
									icon: $device.desktop ? 'outline/wand' : undefined,
									iconSize: 12,
									classNames: $device.desktop ? 'ms-auto' : ''
								}
					]}
					bind:activeComponent={$PoolAllPackagesUIStore.activeTab}
					bind:_activeInternal={$PoolAllPackagesUIStore.activeTab}
					on:select={onTabSelect}
				/>
			</div>

			{#key $PoolAllPackagesUIStore.timeRangeChangeKey}
				{#if $PoolAllPackagesUIStore.activeTab === 'coins'}
					<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-2 md:p-3">
						<div class="mt-3 mb-1 flex w-full items-end justify-end md:mt-0">
							<ToggleButton
								nav
								size={$device.desktop ? 'sm' : 'xs'}
								items={[
									{ text: 'Coin vs Difficulty', value: 1 },
									{ text: 'Fiat vs Difficulty', value: 2 }
								]}
								bind:selectedValue={$PoolAllPackagesUIStore.showDifficultyType}
							/>
						</div>
						<div class="mb-1 grid grid-cols-1 gap-3 md:grid-cols-2 md:gap-4 xl:grid-cols-3">
							{#each $PoolAllPackagesStore.coinCharts as coin, index}
								<div class="bg-frame-alt b-r flex flex-col gap-2 p-2 md:p-3">
									<Label text="{coin.name} Metrics" className="fs90 md:fs100 m0" />
									{#if $PoolAllPackagesUIStore.showDifficultyType === 1}
										<Charts
											id="miningpoolallpckgs-02-{coin.name || index}"
											height={$device.desktop ? 200 : 160}
											categories={coin.categories}
											showXScale={false}
											series={{
												Difficulty: coin.difficulty,
												'Expected Coin': coin.expectCoinPerU,
												'Actual Coin': coin.coinPerU
											}}
											showLegend="bottom"
											singleScale={false}
											seriesDisplayFormatSuffix={[coin.dm, `/${coin.unit}`, `/${coin.unit}`]}
											stacked={false}
											color={['#3b82f6', '#10b981']}
											lineOptions={{
												scales: {
													y2: {
														ticks: {
															display: false
														}
													}
												}
											}}
										/>
									{:else}
										<Charts
											id="miningpoolallpckgs-03"
											height={$device.desktop ? 200 : 160}
											categories={coin.categories}
											showXScale={false}
											series={{
												Difficulty: coin.difficulty,
												'Fiat Gross': coin.totalFiatGross
											}}
											singleScale={false}
											seriesDisplayFormatSuffix={[coin.dm, '']}
											seriesDisplayFormat={['number', 'currency']}
											stacked={false}
											color={['#3b82f6', '#10b981']}
											lineOptions={{
												scales: {
													y2: {
														ticks: {
															display: false
														}
													}
												}
											}}
										/>
									{/if}
								</div>
							{/each}
						</div>

						<GridVirtualUnframed
							search
							itemRowClassName="fs85 md:fs90"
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
								<div class="flex flex-col items-start">
									<Label text="Coins" className="fs90 md:fs100 m0" />
									<span class="fs80 md:fs85 t-4 text-neutral">
										Data sums and averages for period of

										{#if $PoolAllPackagesUIStore.customStartDate && $PoolAllPackagesUIStore.customEndDate && $PoolAllPackagesUIStore.isCustomSelected}
											<span class="t-6"
												>{FormatString.Date($PoolAllPackagesUIStore.customStartDate)} - {FormatString.Date($PoolAllPackagesUIStore.customEndDate)} ({$PoolAllPackagesUIStore.customRangeDays} days)</span
											>
										{:else}
											last <span class="t-6">{$PoolAllPackagesUIStore.customRangeDays} days</span>
										{/if}
									</span>
								</div>
							</div>
							<div slot="customCell" let:item let:header>
								{#if header?.customCellID === 'net'}
									<span class={item?.totalNet >= 0 ? 'text-success' : 'text-danger-orange'}>{FormatString.Currency(item.totalNet)}</span>
								{:else if header?.customCellID === 'margin'}
									<span class={item?.marginPct >= 0 ? 'text-success' : 'text-danger-orange'}>{Number(item.marginPct).toFixed(1)}%</span>
								{:else if header?.customCellID === 'hashrate'}
									<span>{FormatString.Number(item.avgHashrate, 2)} {item.unit}H/s</span>
								{/if}
							</div>
						</GridVirtualUnframed>
					</div>
				{:else if $PoolAllPackagesUIStore.activeTab === 'algos'}
					<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-2 md:p-3">
						<div class="grid grid-cols-1 gap-3 md:grid-cols-2 md:gap-4 xl:grid-cols-3">
							{#each $PoolAllPackagesStore.algoCharts as algo}
								<div class="bg-frame-alt b-r flex flex-col gap-2 p-2 md:p-3">
									<Label text="{algo.name} Difficulty" className="fs90 md:fs100 m0" />
									<Charts
										id="miningpoolallpckgs-04"
										height={$device.desktop ? 200 : 160}
										categories={algo.categories}
										singleScale
										showXScale={false}
										series={algo.series}
										seriesDisplayFormatSuffix={algo.dm}
										stacked={false}
										fillLines={false}
									/>
								</div>
							{/each}
						</div>

						<GridVirtualUnframed
							search
							itemRowClassName="fs85 md:fs90"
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
								<div class="flex flex-col items-start">
									<Label text="Algorithms" className="fs90 md:fs100 m0" />
									<span class="fs80 md:fs85 t-4 text-neutral">
										Data sums and averages for period of

										{#if $PoolAllPackagesUIStore.customStartDate && $PoolAllPackagesUIStore.customEndDate && $PoolAllPackagesUIStore.isCustomSelected}
											<span class="t-6"
												>{FormatString.Date($PoolAllPackagesUIStore.customStartDate)} - {FormatString.Date($PoolAllPackagesUIStore.customEndDate)} ({$PoolAllPackagesUIStore.customRangeDays} days)</span
											>
										{:else}
											last <span class="t-6">{$PoolAllPackagesUIStore.customRangeDays} days</span>
										{/if}
									</span>
								</div>
							</div>
							<div slot="customCell" let:item let:header>
								{#if header?.customCellID === 'net'}
									<span class={item?.totalNet >= 0 ? 'text-success' : 'text-danger-orange'}>{FormatString.Currency(item.totalNet)}</span>
								{:else if header?.customCellID === 'margin'}
									<span class={item?.marginPct >= 0 ? 'text-success' : 'text-danger-orange'}>{Number(item.marginPct).toFixed(1)}%</span>
								{:else if header?.customCellID === 'hashrate'}
									<span>{Number(item.avgHashrate).toFixed(2)} {item.hashrateUnit}H/s</span>
								{/if}
							</div>
						</GridVirtualUnframed>
					</div>
				{:else if $PoolAllPackagesUIStore.activeTab === 'facilities'}
					<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-2 md:p-3">
						<div class="mb-1 flex w-full items-end justify-end">
							<ToggleButton
								nav
								size="sm"
								items={[
									{ text: 'Percentage', value: 'percentage' },
									{ text: 'Active', value: 'active' },
									{ text: 'Down', value: 'down' }
								]}
								bind:selectedValue={$PoolAllPackagesUIStore.facilityChartType}
							/>
						</div>

						{#if $PoolAllPackagesStore.facilityCharts.length > 0}
							{@const consolidatedChart = poolAllPackagesService.getConsolidatedFacilityChart($PoolAllPackagesUIStore.facilityChartType)}
							{#key `${$PoolAllPackagesUIStore.facilityChartType}-${consolidatedChart.categories?.length}`}
								<div class="bg-frame-alt b-r flex flex-col gap-2 p-2 md:p-3">
									<Label
										text="Facilities - {$PoolAllPackagesUIStore.facilityChartType === 'percentage'
											? 'Active Miners %'
											: $PoolAllPackagesUIStore.facilityChartType === 'active'
												? 'Active Miners'
												: 'Down Miners'}"
										className="fs90 md:fs100 m0"
									/>
									<Charts
										id="miningpoolallpckgs-05"
										height={$device.desktop ? 330 : 220}
										showLegend="bottom"
										categories={consolidatedChart.categories}
										seriesDisplayFormat={$PoolAllPackagesUIStore.facilityChartType === 'percentage' ? 'percentage' : 'number'}
										showXScale={false}
										seriesDisplayFormatSuffix={$PoolAllPackagesUIStore.facilityChartType === 'percentage' ? '%' : ''}
										singleScale
										suggestedMin={0}
										series={consolidatedChart.series}
										fillLines={false}
									/>
								</div>
							{/key}
						{/if}

						<GridVirtualUnframed
							search
							itemRowClassName="fs85 md:fs90"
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
								<div class="flex flex-col items-start">
									<Label text="Facilities" className="fs90 md:fs100 m0" />
									<span class="fs80 md:fs85 t-4 text-neutral">
										Data sums and averages for period of

										{#if $PoolAllPackagesUIStore.customStartDate && $PoolAllPackagesUIStore.customEndDate && $PoolAllPackagesUIStore.isCustomSelected}
											<span class="t-6"
												>{FormatString.Date($PoolAllPackagesUIStore.customStartDate)} - {FormatString.Date($PoolAllPackagesUIStore.customEndDate)} ({$PoolAllPackagesUIStore.customRangeDays} days)</span
											>
										{:else}
											last <span class="t-6">{$PoolAllPackagesUIStore.customRangeDays} days</span>
										{/if}
									</span>
								</div>
							</div>
							<div slot="customCell" let:item let:header>
								{#if header?.customCellID === 'uptime'}
									<span>{FormatString.Number(item.avgUptime, 0)}%</span>
								{:else if header?.customCellID === 'net'}
									<span class={item?.totalNet >= 0 ? 'text-success' : 'text-danger-orange'}>{FormatString.Currency(item.totalNet)}</span>
								{:else if header?.customCellID === 'margin'}
									<span class={item?.marginPct >= 0 ? 'text-success' : 'text-danger-orange'}>{Number(item.marginPct).toFixed(1)}%</span>
								{:else if header?.customCellID === 'production'}
									<span>{Number(item.production).toFixed(1)}%</span>
								{:else if header?.customCellID === 'hashrate'}
									<span>{FormatString.Number(item.avgHashrate, 2)} {item.unit}H/s</span>
								{/if}
							</div>
						</GridVirtualUnframed>
					</div>
				{:else if $PoolAllPackagesUIStore.activeTab === 'miners'}
					<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-2 md:p-3">
						<GridVirtualUnframed
							search
							itemRowClassName="fs85 md:fs90"
							items={$PoolAllPackagesStore.miners}
							headerItems={uiData.breakdownHardwareHeaders}
							showCheckboxes={false}
							enableReordering={false}
							showActionsColumn={false}
							enableResizing={false}
							showGridLines={false}
							toolbarClassName="items-center!"
						>
							<div slot="toolbar-left">
								<div class="flex flex-col items-start">
									<Label text="Hardware" className="fs90 md:fs100 m0" />
									<span class="fs80 md:fs85 t-4 text-neutral">
										Data sums and averages for period of

										{#if $PoolAllPackagesUIStore.customStartDate && $PoolAllPackagesUIStore.customEndDate && $PoolAllPackagesUIStore.isCustomSelected}
											<span class="t-6"
												>{FormatString.Date($PoolAllPackagesUIStore.customStartDate)} - {FormatString.Date($PoolAllPackagesUIStore.customEndDate)} ({$PoolAllPackagesUIStore.customRangeDays} days)</span
											>
										{:else}
											last <span class="t-6">{$PoolAllPackagesUIStore.customRangeDays} days</span>
										{/if}
									</span>
								</div>
							</div>
							<div slot="customCell" let:item let:header>
								{#if header?.customCellID === 'workingMiners'}
									<span>{FormatString.Number(item.avgWorkingMiners, 0)}</span>
								{:else if header?.customCellID === 'net'}
									<span class={item?.totalNet >= 0 ? 'text-success' : 'text-danger-orange'}>{FormatString.Currency(item.totalNet)}</span>
								{:else if header?.customCellID === 'margin'}
									<span class={item?.marginPct >= 0 ? 'text-success' : 'text-danger-orange'}>{Number(item.marginPct).toFixed(1)}%</span>
								{:else if header?.customCellID === 'hashrate'}
									<span>{FormatString.Number(item.avgHashrate, 2)} {item.hashrateUnit}H/s</span>
								{/if}
							</div>
						</GridVirtualUnframed>
					</div>
				{:else if $PoolAllPackagesUIStore.activeTab === 'packages'}
					<div class="bg-frame ss b-r flex w-full! flex-col gap-2 p-2 md:p-3">
						<GridVirtualUnframed
							search
							itemRowClassName="fs85 md:fs90"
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
								<div class="flex flex-col items-start">
									<Label text="Packages" className="fs90 md:fs100 m0" />
									<span class="fs80 md:fs85 t-4 text-neutral">
										Data sums and averages for period of

										{#if $PoolAllPackagesUIStore.customStartDate && $PoolAllPackagesUIStore.customEndDate && $PoolAllPackagesUIStore.isCustomSelected}
											<span class="t-6"
												>{FormatString.Date($PoolAllPackagesUIStore.customStartDate)} - {FormatString.Date($PoolAllPackagesUIStore.customEndDate)} ({$PoolAllPackagesUIStore.customRangeDays} days)</span
											>
										{:else}
											last <span class="t-6">{$PoolAllPackagesUIStore.customRangeDays} days</span>
										{/if}
									</span>
								</div>
							</div>
							<div slot="customCell" let:item let:header>
								{#if header?.customCellID === 'down'}
									<span class={item?.statusDown > 0 ? 'text-danger-orange' : 'text-success'}>{item?.statusDown}</span>
								{:else if header?.customCellID === 'hashrate'}
									<span>{Number(item.currentHashrate).toFixed(2)} {item.hashratePresentation}H/s</span>
								{/if}
							</div>
						</GridVirtualUnframed>
					</div>

				{:else if $PoolAllPackagesUIStore.activeTab === 'manage' && $permissions.isLoggedIn && !$PoolStore.watcher && $PoolStore.mode === 0}
					<div class="bg-frame ss b-r flex w-full! flex-col p-2 md:p-3">
						<GridVirtualUnframed
							search
							itemRowClassName="fs85 md:fs90"
							items={$PoolAllPackagesStore.packages}
							headerItems={uiData.managePackagesHeaders}
							showCheckboxes={false}
							enableReordering={false}
							showActionsColumn={false}
							enableResizing={false}
							showGridLines={false}
							rowClick={(item) => poolAllPackagesManageService.openEditModal(item)}
							toolbarClassName="items-center!"
						>
							<div slot="toolbar-left">
								<Label text="Packages" className="fs90 md:fs100 m0" />
							</div>
							<div slot="customCell" let:item let:header>
								{#if header?.customCellID === 'down'}
									<span class={item?.statusDown > 0 ? 'text-danger-orange' : 'text-success'}>{item?.statusDown}</span>
								{:else if header?.customCellID === 'hashrate'}
									<span>{Number(item.currentHashrate).toFixed(2)} {item.hashratePresentation}H/s</span>
								{/if}
							</div>
						</GridVirtualUnframed>
					</div>
					<div class="bg-frame ss b-r flex w-full! flex-col  p-2 md:p-3">
						{#if $PoolAllPackagesManageStore.loading}
							<GridLoader columns={4} rows={5} />
						{:else}
							{#if $PoolAllPackagesManageStore.locations.length > 0}
								<GridVirtualUnframed
									search
									itemRowClassName="fs85 md:fs90"
									items={$PoolAllPackagesManageStore.locations}
									headerItems={uiData.manageLocationsHeaders}
									showCheckboxes={false}
									enableReordering={false}
									showActionsColumn={false}
									enableResizing={false}
									showGridLines={false}
									rowClick={(item) => poolAllPackagesManageService.openEditLocationModal(item)}
									toolbarClassName="items-center!"
								>
									<div slot="toolbar-left">	<Label text="Locations" className="fs90 md:fs100 m0" /></div>
									<div slot="customCell" let:item let:header>
										{#if header?.customCellID === 'stateCountry'}
											<span>{item?.state || ''}{item?.state && item?.country ? ', ' : ''}{item?.country || ''}</span>
										{/if}
									</div>
								</GridVirtualUnframed>
							{/if}
						{/if}
					</div>
				{/if}
			{/key}
		</div>
	</div>
{/if}

{#if $PoolAllPackagesManageStore.editModalOpen}
	<SideModal
		bind:open={$PoolAllPackagesManageStore.editModalOpen}
		title="Edit Package"
		actionText={$PoolAllPackagesManageStore.saving ? 'Saving...' : 'Save'}
		width={450}
		on:submit={() => poolAllPackagesManageService.savePackage($PoolAllPackagesManageStore.editPackage)}
	>
		<div class="flex flex-col gap-4">
			<Input
				label="Package Name"
				bind:value={$PoolAllPackagesManageStore.editName}
				placeholder="Enter package name"
			/>

			<Dropdown
				label="Facility Location"
				items={$PoolAllPackagesManageStore.locations}
				bind:selectedValue={$PoolAllPackagesManageStore.editLocationID}
				placeholder="Select facility"
				itemsConstructor="text:name, value:id"
				searchable
			/>

			<div class="flex flex-col gap-3">
				<Label text="Cost Settings (¢/kW)" className="fs90 m0" />
				
				<div class="grid grid-cols-2 gap-3">
					<Input
						label="Admin Cost"
						type="number"
						bind:valueUnmasked={$PoolAllPackagesManageStore.editCostAdmin}
						suffix="¢/kW"
					/>
					<Input
						label="Remote Cost"
						type="number"
						bind:valueUnmasked={$PoolAllPackagesManageStore.editCostRemote}
						suffix="¢/kW"
					/>
					<Input
						label="Onsite Cost"
						type="number"
						bind:valueUnmasked={$PoolAllPackagesManageStore.editCostOnsite}
						suffix="¢/kW"
					/>
					<Input
						label="Host Cost"
						type="number"
						bind:valueUnmasked={$PoolAllPackagesManageStore.editCostHost}
						suffix="¢/kW"
					/>
				</div>
			</div>
		</div>
	</SideModal>
{/if}

{#if $PoolAllPackagesManageStore.editLocationModalOpen}
	<SideModal
		bind:open={$PoolAllPackagesManageStore.editLocationModalOpen}
		title="Edit Location"
		actionText={$PoolAllPackagesManageStore.savingLocation ? 'Saving...' : 'Save'}
		width={450}
		on:submit={() => poolAllPackagesManageService.saveLocation()}
	>
		<div class="flex flex-col gap-4">
			<Input
				label="Location Name"
				bind:value={$PoolAllPackagesManageStore.editLocationName}
				placeholder="Enter location name"
			/>

			<Input
				label="Company"
				bind:value={$PoolAllPackagesManageStore.editLocationCompany}
				placeholder="Enter company name"
			/>

			<Input
				label="Contact Name"
				bind:value={$PoolAllPackagesManageStore.editLocationContactName}
				placeholder="Enter contact name"
			/>

			<Input
				label="Phone"
				bind:value={$PoolAllPackagesManageStore.editLocationPhone}
				placeholder="Enter phone number"
			/>

			{#if locationCountries}
				<Dropdown
					id="loc_country"
					allowInitialRun
					search
					flags
					addressAutocomplete={{
						addressInputID: 'loc_address1',
						postcodeInputID: 'loc_zip',
						stateSelectID: 'loc_state',
						cityInputID: 'loc_city'
					}}
					label="Country"
					bind:selectedValue={$PoolAllPackagesManageStore.editLocationCountry}
					placeholder="Choose a country"
					items={locationCountries}
					on:select={() => {
						getLocationState($PoolAllPackagesManageStore.editLocationCountry);
					}}
					itemsConstructor="text:name,value:code"
				/>
			{/if}

			<Input
				id="loc_address1"
				label="Address 1"
				bind:value={$PoolAllPackagesManageStore.editLocationAddress1}
				placeholder="Enter address"
			/>

			<Input
				label="Address 2"
				bind:value={$PoolAllPackagesManageStore.editLocationAddress2}
				placeholder="Enter address line 2"
			/>

			<Input
				id="loc_city"
				label="City"
				bind:value={$PoolAllPackagesManageStore.editLocationCity}
				placeholder="Enter city"
			/>

			{#if locationStates}
				<Dropdown
					id="loc_state"
					search
					allowProgrammaticUpdate
					label="State"
					items={locationStates}
					bind:selectedValue={$PoolAllPackagesManageStore.editLocationState}
					placeholder="Choose a state"
					itemsConstructor="text:Value,value:ID"
				/>
			{:else}
				<Input
					label="State"
					bind:value={$PoolAllPackagesManageStore.editLocationState}
					placeholder="Enter state"
				/>
			{/if}

			<Input
				id="loc_zip"
				label="Zip"
				bind:value={$PoolAllPackagesManageStore.editLocationZip}
				placeholder="Enter zip code"
			/>

		
		</div>
	</SideModal>
{/if}