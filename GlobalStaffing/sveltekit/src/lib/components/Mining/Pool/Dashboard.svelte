<script lang="ts">
	import { eGetNFTStatsType, eNftContractType } from '$lib/services/misc/types';
	import { onMount } from 'svelte';
	import { hover } from '$lib/services/utilities/general';
	import { device } from '$lib/services/utilities/general';
	import { PoolUIData, PoolService, PoolStore, PoolUIStore } from './services';
	import { AssetDetailInterface } from '../Assets/services';
	import { accountInformation } from '$services/utilities/stores';
	import { permissions } from '$services/utilities/permissions';
	import Label from '$components/elements/Label.svelte';

	import Progress from '$components/elements/Progress.svelte';
	import Charts from '$lib/components/elements/Charts.svelte';
	import ToggleButton from '$components/elements/ToggleButton.svelte';
	import Grid from '$components/elements/DataGrid/Grid.svelte';
	import PNLText from '$components/Earn/components/PNLText.svelte';
	import Button from '$components/elements/Button.svelte';
	import Tabs from '$components/elements/Tabs.svelte';
	import GridVirtualUnframed from '$components/elements/DataGrid/GridVirtualUnframed.svelte';
	import Dropdown from '$components/elements/Dropdown.svelte';
	import WorkersGridCellItem from '../Assets/elements/WorkersGridCellItem.svelte';
	import AssetDetailsPanel from '../Assets/elements/AssetDetailsPanel.svelte';
	import SideModal from '$components/elements/SideModal.svelte';

	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import GridLoader from '$components/loaders/components/GridLoader.svelte';
	import ChartLoader from '$components/loaders/components/ChartLoader.svelte';
	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';

	const poolUIData = new PoolUIData();
	const poolService = new PoolService();

	let isMounted = false;
	onMount(async () => {
		await poolService.poolPackages();
		isMounted = true;
		await poolService.init();
		console.log('Pool Dashboard');
	});

	const handleTimelineSeries = () => {
		const nftStats = $PoolStore.nftStats?.hashrateData || [500, 950, 1100, 1050, 1200, 1150, 1300, 1250, 1400, 1350];
		return nftStats;
	};

	const handleTimelineCategories = () => {
		const nftStats = $PoolStore.nftStats?.categories || ['Aug 1', 'Aug 2', 'Aug 3', 'Aug 4', 'Aug 5', 'Aug 6', 'Aug 7', 'Aug 8', 'Aug 9', 'Aug 10'];
		return nftStats;
	};

	$: totalWorkers = $PoolStore.assets?.assets?.length || 0;
	$: onlineWorkers = $PoolStore.assets?.assets?.filter((asset) => asset.activeStatus === 1).length || 0;
	$: partialOnlineWorkers = $PoolStore.assets?.assets?.filter((asset) => asset.activeStatus === 2).length || 0;
	$: downWorkers = $PoolStore.assets?.assets?.filter((asset) => asset.activeStatus === 3 || asset.activeStatus === 4 || asset.activeStatus === 0).length || 0;
	// $: inactiveWorkers = $PoolStore.assets?.assets?.filter((asset) => asset.activeStatus > 4).length || 0;

	const handleRowClick = (e: any) => {
		if ($accountInformation.isLoggedIn && $permissions.backoffice_mining && $permissions.NFTEdit && e.item?.id) {
			poolService.openAssetDetails(e.item.id ?? 0);
		}
	};
</script>

{#if isMounted}
	<div class="d-flex flex-column flex-md-row gap-4 ai-e mb-4 w100 bg-frame ss b-r p-3">
		<Dropdown
			width={$device.desktop ? 250 : undefined}
			dropdownMinWidth={500}
			label="Package"
			required
			search
			size="sm"
			items={$PoolStore.poolPackages?.packages ?? []}
			bind:selectedValue={$PoolStore.selectedPackageID}
			itemsConstructor="text:name, value:id"
			on:select={() => poolService.init()}
		>
			<div slot="dropdownItem" let:item>
				{#if item}
					<div class="d-flex flex-row gap-2 w100 ai-c py-1">
						<div class="flex-1 d-flex flex-column gap-1">
							<span class="fs100 lh-sm">
								{item.name}
							</span>
							<span class="fs75 t-5">Location: {item.location} | {item.algorithm} </span>
						</div>
						<div class="d-flex flex-row gap-2 fs90" style="width:200px;">
							<div class="d-flex flex-column lh-sm ai-c flex-1 gap-1">
								<span class="text-default">{item.countAll}</span>
								<span class="fs70 text-muted t-4">Workers</span>
							</div>
							<div class="d-flex flex-column lh-sm ai-c flex-1 gap-1">
								<span class="text-default">{item.countActive}</span>
								<span class="fs70 text-muted t-4">Active</span>
							</div>
							<div class="d-flex flex-column lh-sm ai-c flex-1 gap-1">
								<span class={item.countPartial > 0 ? 'text-warning' : 'text-default'}>{item.countPartial}</span>
								<span class="fs70 text-muted t-4">Partial</span>
							</div>
							<div class="d-flex flex-column lh-sm ai-c flex-1 gap-1">
								<span class={item.countAll - item.countActive - item.countPartial > 0 ? 'text-danger' : 'text-default'}>{item.countAll - item.countActive - item.countPartial}</span>
								<span class="fs70 text-muted t-4">Down</span>
							</div>
						</div>
					</div>
				{/if}
			</div>
		</Dropdown>
		{#if $PoolStore.selectedPackageID}
			{#if $device.desktop}
				<div class="separator-vertical" style="max-height:40px;"></div>
			{/if}
			<div class="d-flex flex-column w100 align-self-end">
				<!-- <Label text="Hashrate" className="fs80" /> -->
				<div class="d-flex flex-row gap-2 w100">
					<div class="flex-1" style="max-width:180px;">
						<span class="{$device.deviceSizeID > 4 ? 'fs100' : 'fs90'} t-6 lh-sm">
							{#if $PoolUIStore.loadingAssets}
								<ContentLoader width={90} height={14} />
							{:else}
								{totalWorkers}
							{/if}
						</span>
						<Label text="Total Workers" className="{$device.deviceSizeID > 4 ? 'fs75' : 'fs70'} m0 nowrap" />
					</div>
					<div class="flex-1" style="max-width:180px;">
						<span class="{$device.deviceSizeID > 4 ? 'fs100' : 'fs90'} t-6 lh-sm">
							{#if $PoolUIStore.loadingAssets}
								<ContentLoader width={90} height={14} />
							{:else}
								{Number($PoolStore.selectedPackage?.dailyHashrate).toFixed(2)} {$PoolStore.selectedPackage?.hashratePresentation}H/s
							{/if}
						</span>
						<Label text="1D Hashrate" className="{$device.deviceSizeID > 4 ? 'fs75' : 'fs70'} m0 nowrap" />
					</div>
					<div class="flex-1" style="max-width:180px;">
						<span class="{$device.deviceSizeID > 4 ? 'fs100' : 'fs90'} t-6 lh-sm">
							{#if $PoolUIStore.loadingAssets}
								<ContentLoader width={90} height={14} />
							{:else}
								{Number($PoolStore.selectedPackage?.hourHashrate).toFixed(2)} {$PoolStore.selectedPackage?.hashratePresentation}H/s
							{/if}
						</span>
						<Label text="1H Hashrate" className="{$device.deviceSizeID > 4 ? 'fs75' : 'fs70'} m0 nowrap" />
					</div>

					<div class="flex-1" style="max-width:180px;">
						<span class="{$device.deviceSizeID > 4 ? 'fs100' : 'fs90'} t-6 lh-sm">
							{#if $PoolUIStore.loadingAssets}
								<ContentLoader width={90} height={14} />
							{:else}
								{Number($PoolStore.selectedPackage?.currentHashrate).toFixed(2)} {$PoolStore.selectedPackage?.hashratePresentation}H/s
							{/if}
						</span>
						<Label text="Current Hashrate" className="{$device.deviceSizeID > 4 ? 'fs75' : 'fs70'} m0 nowrap" />
					</div>
					<div class="flex-1 d-none d-xl-block" style="max-width:180px;">
						<span class="fs90 t-6 lh-sm nowrap">
							{#if $PoolUIStore.loadingAssets}
								<ContentLoader width={90} height={14} />
							{:else}
								{$PoolStore.selectedPackage?.algorithm}
							{/if}
						</span>
						<Label text="Algorithm" className="{$device.deviceSizeID > 4 ? 'fs75' : 'fs70'} m0 nowrap" />
					</div>
					<div class="flex-1" style="max-width:180px;">
						<span class="fs90 t-6 lh-sm nowrap">
							{#if $PoolUIStore.loadingAssets}
								<ContentLoader width={90} height={14} />
							{:else}
								{eNftContractType[$PoolStore.selectedPackage?.currentPool] ?? 'Unknown Pool'}
							{/if}
						</span>
						<Label text="Pool" className="{$device.deviceSizeID > 4 ? 'fs75' : 'fs70'} m0 nowrap" />
					</div>
				</div>
			</div>
			<!-- <div class="separator-vertical" style="max-height:40px;"></div> -->
		{/if}
	</div>

	{#if $PoolStore.selectedPackageID}
		<div class="d-flex flex-column-reverse flex-md-row gap-4 mb-4">
			<div class="d-flex flex-column gap-4 w100">
				<div class="d-flex flex-column bg-frame ss flex-1 b-r w100">
					<div class="d-flex flex-column gap-2 p-3 w100">
						<div class="d-flex flex-row w100 jc-between ai-c mb-1">
							<span class="fs110 t-6">Hashrate</span>
							<div>
								<ToggleButton
									nav
									size="sm"
									items={[
										// { text: '10-Min', value: '10' },
										{ text: 'Hourly', value: eGetNFTStatsType.Hourly },
										{ text: 'Daily', value: eGetNFTStatsType.Daily }
									]}
									bind:selectedValue={$PoolStore.nftStatsType}
									on:select={() => poolService.chartReload()}
								/>
							</div>
						</div>
						{#if $PoolUIStore.loadingAssets || $PoolUIStore.loadingNftStats}
							<ChartLoader height={262} />
						{:else}
							{#key $PoolUIStore.nftStatsKey}
								<Charts
									height={262}
									width="100%"
									dataColors="primaryBigMonochromeOther"
									responsive={true}
									showXScale={false}
									singleScale
									showCheckboxes
									series={handleTimelineSeries()}
									categories={handleTimelineCategories()}
									seriesDisplayFormat="number"
									seriesDisplayFormatSuffix="{$PoolStore.nftStats?.hashratePresentation}H/s"
								/>
							{/key}
						{/if}
					</div>
				</div>
			</div>
			<div id="poolDash_WE_panel" class="d-flex flex-column w100 ai-s gap-4">
				<div class="d-flex flex-column bg-frame ss p-3 b-r gap-1 w100">
					<div class="d-flex flex-row ai-c gap-1 mb-2 mt-2">
						<span class="fs90 t-6 lh-1">Workers Status</span>
						<!-- {#if $PoolUIStore.loadingAssets}
							<ContentLoader width={40} height={12} />
						{:else}
							<span class="fs100 t-6 lh-1">{totalWorkers}</span>
						{/if} -->
					</div>
					<div class="workerStatusBarContainer d-flex w100 br-100 c-p" style="height: 20px;">
						{#if $PoolUIStore.loadingAssets}
							<span class="workerStatusBar d-flex flex-column h-100 ai-c p-r w100">
								<ContentLoader width="100%" height={8} className="my-auto" />
							</span>
						{:else}
							{#if onlineWorkers > 0}
								<div
									class="workerStatusBar d-flex flex-column h-100 ai-c p-r"
									data-tip="Online {onlineWorkers}"
									style="width: {(onlineWorkers / totalWorkers) * 100}%;"
									use:hover={{ enabled: true, delayIn: 0, delayOut: 0 }}
								>
									<div class="bg-success w-100 my-auto" style="height:5px;"></div>
								</div>
							{/if}
							{#if partialOnlineWorkers > 0}
								<div
									class="workerStatusBar d-flex flex-column h-100 ai-c p-r"
									data-tip="Offline {downWorkers}"
									style="width: {(downWorkers / totalWorkers) * 100}%; "
									use:hover={{ enabled: true, delayIn: 0, delayOut: 0 }}
								>
									<div class="bg-success w-100 my-auto" style=" height:5px; opacity: 0.5;"></div>
								</div>
							{/if}
							{#if downWorkers > 0}
								<div
									class="workerStatusBar d-flex flex-column h-100 ai-c p-r"
									data-tip="Down {downWorkers}"
									style="width: {(downWorkers / totalWorkers) * 100}%; "
									use:hover={{ enabled: true, delayIn: 0, delayOut: 0 }}
								>
									<div class="bg-warning w-100 my-auto" style=" height:5px;"></div>
								</div>
							{/if}
						{/if}
					</div>
					<div class="d-flex flex-row gap-1 fs90">
						<span class="d-flex flex-row ai-c fs90 t-5 gap-1 flex-1 jc-c h-default c-p br-100 py-1">
							{#if $PoolUIStore.loadingAssets}
								<ContentLoader width={60} height={17} className="my-auto" />
							{:else}
								<span class="bg-success br-100" style="width:8px;height:8px;"></span>
								<span class="">Online: {onlineWorkers}</span>
							{/if}
						</span>
						<span class="d-flex flex-row ai-c fs90 t-5 gap-1 flex-1 jc-c h-default c-p br-100 py-1">
							{#if $PoolUIStore.loadingAssets}
								<ContentLoader width={60} height={17} className="my-auto" />
							{:else}
								<span class="bg-warning br-100" style="width:8px;height:8px;"></span>
								<span>Offline: {partialOnlineWorkers}</span>
							{/if}
						</span>

						<span class="d-flex flex-row ai-c fs90 t-5 gap-1 flex-1 jc-c h-default c-p br-100 py-1">
							{#if $PoolUIStore.loadingAssets}
								<ContentLoader width={60} height={17} className="my-auto" />
							{:else}
								<span class="bg-default-dark br-100" style="width:8px;height:8px;"></span>
								<span>Inactive: {downWorkers}</span>
							{/if}
						</span>
					</div>
				</div>

				<div class="d-flex flex-column bg-frame ss p-3 b-r gap-3 w100">
					<div class="d-flex flex-row gap-2 ai-c jc-between">
						<h6 class="m0 p0 lh-1">Earnings</h6>
						<Button text="All Earnings" size="xs" kind="default" iconSize={11} icon="outline/coins" className="lh-1 py-15 ha fs80 t-6" />
					</div>

					<!-- <div class="d-flex flex-row w100 ai-c jc-c">
						<div class="d-flex flex-column flex-1 jc-c ai-c">
							<span class="fs100 t-6 lh-sm">
								{#if $PoolUIStore.loadingAssets}
									<ContentLoader width={90} height={14} />
								{:else}
									$0
								{/if}
							</span>
							<Label text="Total Earnings" className="fs75 m0" />
						</div>
						<div class="d-flex flex-column flex-1 jc-c ai-c bl-1 br-1 b-light">
							<div class="d-flex flex-row gap-1 ai-c jc-c">
								<span class="fs100 t-6 lh-sm">
									{#if $PoolUIStore.loadingAssets}
										<ContentLoader width={90} height={14} />
									{:else}
										$0
										<span class="fs75">
											<PNLText previousValue={1000} currentValue={1345.67} />
										</span>
									{/if}
								</span>
							</div>
							<Label text="1D Earnings" className="fs75 m0" />
						</div>
						<div class="d-flex flex-column flex-1 jc-c ai-c">
							<div class="d-flex flex-row gap-1 ai-c jc-c">
								<span class="fs100 t-6 lh-sm">
									{#if $PoolUIStore.loadingAssets}
										<ContentLoader width={90} height={14} />
									{:else}
										$0
										<span class="fs75">
											<PNLText previousValue={10000} currentValue={10345.67} />
										</span>
									{/if}
								</span>
							</div>
							<Label text="30D Earnings" className="fs75 m0" />
						</div>
					</div> -->

					{#if $PoolUIStore.loadingAssets}
						<GridLoader columns={3} rows={5} height="130px" />
					{:else}
						<Grid
							className="mb-0 m0 fs90"
							height={130}
							stickyHeader
							items={$PoolStore.selectedPackage?.coinCodes ?? []}
							headerItems={poolUIData.earningsQuickViewTableHeaders}
							allowHorizontalScroll={false}
							zeroValues={false}
						></Grid>
					{/if}
				</div>
			</div>
		</div>
		<div class="d-flex flex-column w100 gap-0 mt-2">
			<div class="d-flex flex-row gap-1 ai-s jc-s">
				<ToggleButton
					pill
					kind="default"
					size="sm"
					items={[
						{
							text: 'Workers',
							value: 'workers'
						},
						{
							text: 'Earnings',
							value: 'earnings'
						},
						{
							text: 'Payment History',
							value: 'payments'
						}
					]}
					bind:selectedValue={$PoolUIStore.view}
					on:select={() => poolService.viewInit()}
				/>
				<!-- <Tabs {tabs} bind:activePath full={false} /> -->
				<!-- <Button text="Workers" size="sm" kind="primary round" className=" " />
				<Button text="Earnings" size="sm" kind="default round" className=" " />
				<Button text="Payment History" size="sm" kind="default round" className=" " /> -->
			</div>
			<!-- <Tabs {tabs} bind:activePath full={false} /> -->
			<div class="d-flex flex-column flex-1 w100 p-0">
				<!-- <Grid className="mb-0 m0 fs90" stickyHeader items={testWorkersGridItems} headerItems={poolUIData.workersTableHeaders} allowHorizontalScroll={false} sortable search searchSize="sm">
			<div slot="toolbar-left">
				<ToggleButton
					nav
					size="sm"
					items={[
						{ text: 'All', value: 'all' },
						{ text: 'Online', value: 'online' },
						{ text: 'Offline', value: 'offline' },
						{ text: 'Inactive', value: 'inactive' }
					]}
				/>
			</div>
		</Grid> -->
				{#if $PoolUIStore.view === 'workers'}
					{#if $PoolUIStore.loadingAssets}
						<GridLoader rows={30} />
						<!-- <ContentLoader width="100%" height={100} className="my-auto" /> -->
					{:else if $PoolStore?.assets?.assets?.length}
						<GridVirtualUnframed
							search
							headerItems={poolUIData.workersTableHeaders}
							showCheckboxes={false}
							enableReordering={false}
							showActionsColumn={false}
							enableResizing={false}
							showGridLines={false}
							items={$PoolStore.assets.assets}
							customCellComponent={WorkersGridCellItem}
							customCellValueKey="id"
							customCellData={{ poolMode: true }}
							on:rowClick={(e) => handleRowClick(e.detail)}
							tableClassName="bg-frame ss b-r"
						></GridVirtualUnframed>
					{/if}
				{:else if $PoolUIStore.view === 'earnings'}
					<div class="d-flex flex-column bg-frame ss p-3 b-r gap-3 w100">
						<div class="d-flex flex-row gap-2 ai-c jc-between">
							<h6 class="m0 p0 lh-1">Earnings</h6>
						</div>
					</div>
				{:else if $PoolUIStore.view === 'payments'}
					<div class="d-flex flex-column bg-frame ss p-3 b-r gap-3 w100">
						<div class="d-flex flex-row gap-2 ai-c jc-between">
							<h6 class="m0 p0 lh-1">Payment History</h6>
						</div>
					</div>
				{/if}
			</div>
		</div>
	{/if}
{:else}
	<ActivityLoader />

	<GridLoader />
{/if}

{#if $AssetDetailInterface.open}
	<SideModal bind:open={$AssetDetailInterface.open} action={false} contentClass="p0" header={false}>
		<AssetDetailsPanel floatingWindow={false} />
	</SideModal>
{/if}

<style>
	.workerStatusBarContainer .workerStatusBar:first-child div {
		border-top-left-radius: 100px;
		border-bottom-left-radius: 100px;
	}
	.workerStatusBarContainer .xcscfworkerStatusBar:last-child div {
		border-top-right-radius: 100px;
		border-bottom-right-radius: 100px;
	}
	.workerStatusBar {
		min-width: 10px;
	}

	/* desktop only */
	@media (min-width: 992px) {
		#poolDash_WE_panel {
			min-width: 420px;
			max-width: 450px;
		}

		.workerStatusBar div {
			will-change: height;
			transition: height 0.2s ease;
		}
		:global(.workerStatusBar.active div) {
			height: 10px !important;
			border-radius: 100px;
		}
	}
</style>
