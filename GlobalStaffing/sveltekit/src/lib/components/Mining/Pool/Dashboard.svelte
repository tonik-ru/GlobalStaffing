<script lang="ts">
	import { onMount } from 'svelte';
	import { hover } from '$lib/services/utilities/general';
	import { device } from '$lib/services/utilities/general';
	import { PoolUIData, PoolService, PoolStore } from './services';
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

	const poolUIData = new PoolUIData();
	const poolService = new PoolService();

	let isMounted = false;
	onMount(async () => {
		await poolService.init();
		console.log('Pool Dashboard');
		isMounted = true;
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
	$: offlineWorkers = $PoolStore.assets?.assets?.filter((asset) => asset.activeStatus <= 3).length || 0;
	$: inactiveWorkers = $PoolStore.assets?.assets?.filter((asset) => asset.activeStatus < 1 && asset.activeStatus > 3).length || 0;
	let tabs = [
		{
			title: 'Workers',
			name: 'dashboard'
		},
		{
			title: 'Earnings',
			name: 'earnings'
		},
		{
			title: 'Payment History',
			name: 'payments'
		}
	];
	let activePath = '';
	let testEarningsQuickViewItems: any[] = [
		{
			coin: 'LTC',
			balance: 1000,
			'1D': 100
		},
		{
			coin: 'DOGE',
			balance: 1000,
			'1D': 100
		},
		{
			coin: 'BELLS',
			balance: 1000,
			'1D': 100
		},
		{
			coin: 'LKY',
			balance: 1000,
			'1D': 100
		},
		{
			coin: 'PEP',
			balance: 1000,
			'1D': 100
		},
		{
			coin: 'JKC',
			balance: 1000,
			'1D': 100
		}
	];

	const handleRowClick = (e: any) => {
		if ($accountInformation.isLoggedIn && $permissions.backoffice_mining && $permissions.NFTEdit && e.item?.id) {
			poolService.openAssetDetails(e.item.id ?? 0);
		}
	};
</script>

{#if isMounted}
	<div class="d-flex flex-row gap-2 ai-c mb-4">
		<Dropdown
			label="Package"
			required
			width={400}
			items={[
				{ text: 'Package 1', value: 150 },
				{ text: 'Package 2', value: 151 },
				{ text: 'Package 3', value: 152 }
			]}
		/>
	</div>

	<div class="d-flex flex-row gap-4 ai-s mb-4">
		<div class="d-flex flex-column gap-4 w100">
			<div class="d-flex flex-column bg-frame ss flex-1 b-r w100">
				<div class="d-flex flex-column gap-3 p-3 w100">
					<span class="fs120 t-6">Hashrate</span>
					<div class="d-flex flex-row w100 jc-between ai-c mb-2">
						<div class="row w100">
							<div class="row col-6">
								<div class="col-6">
									<span class="fs110 t-6 lh-sm">7.25 TH/s</span>
									<Label text="Hashrate 1D Avg" className="fs80 m0 nowrap" />
								</div>
								<div class="col-6">
									<span class="fs110 t-6 lh-sm">7.01 TH/s</span>
									<Label text="Hashrate 1H Avg" className="fs80 m0 nowrap" />
								</div>
							</div>
							<div class="col-12 col-xl-4">
								<span class="fs110 t-6 lh-sm">7.15 TH/s</span>
								<Label text="Hashrate 10-Min Avg" className="fs80 m0 nowrap" />
							</div>
						</div>
						<div>
							<ToggleButton
								nav
								size="sm"
								items={[
									{ text: '10-Min', value: '10' },
									{ text: 'Hourly', value: '1h' },
									{ text: 'Daily', value: '1d' }
								]}
							/>
						</div>
					</div>
					<Charts
						height={327}
						width="100%"
						dataColors="primaryBigMonochromeOther"
						responsive={true}
						showXScale={$device.desktop}
						singleScale
						showCheckboxes
						series={handleTimelineSeries()}
						categories={handleTimelineCategories()}
						seriesDisplayFormat="currency"
					/>
				</div>
			</div>
		</div>
		<!-- <div class="d-flex flex-column bg-frame ss flex-1 p-3 b-r gap-1">
		<Label text="Last 24-Hour Profit" className="m0" />
		<span class="fs160 t-6 lh-1">0.00000104 LTC</span>
		<span class="fs100 t-5 lh-1">+ 0.0001234515 DOGE</span>
	</div>
	<div class="bg-frame ss flex-1 p-3 b-r">
		<Label text="Last 24-Hour Profit" className="m0" />
		<span class="fs150 t-6">0.00000104 LTC</span>
	</div> -->
		<div id="poolDash_WE_panel" class="d-flex flex-column w100 ai-s gap-4">
			<div class="d-flex flex-column bg-frame ss p-3 b-r gap-1 w100">
				<div class="d-flex flex-column mb-1">
					<span class="fs110 t-6">Workers</span>
					<span class="fs85 t-5 lh-1">Total Workers: {totalWorkers}</span>
				</div>
				<div class="workerStatusBarContainer d-flex w100 br-100 c-p" style="height: 20px;">
					{#if onlineWorkers > 0}
						<div
							class="workerStatusBar d-flex flex-column h-100 ai-c p-r"
							data-tip="Online {onlineWorkers}"
							style="width: {(onlineWorkers / totalWorkers) * 100}%;"
							use:hover={{ enabled: true, delayIn: 0, delayOut: 0 }}
						>
							<div class="bg-success w-100 my-auto" style="height:5px;"></div>
							<!-- <span class="fs70 text-neutral lh-1 p-a left-0" style="top:15px;">Online</span> -->
						</div>
					{/if}
					{#if offlineWorkers > 0}
						<div
							class="workerStatusBar d-flex flex-column h-100 ai-c p-r"
							data-tip="Offline {offlineWorkers}"
							style="width: {(offlineWorkers / totalWorkers) * 100}%; "
							use:hover={{ enabled: true, delayIn: 0, delayOut: 0 }}
						>
							<div class="bg-warning w-100 my-auto" style=" height:5px;"></div>
							<!-- <span class="fs70 text-neutral lh-1 p-a left-0" style="top:15px;">Offline</span> -->
						</div>
					{/if}
					{#if inactiveWorkers > 0}
						<div
							class="workerStatusBar d-flex flex-column h-100 ai-c p-r"
							data-tip="Inactive {inactiveWorkers}"
							style="width: {(inactiveWorkers / totalWorkers) * 100}%; "
							use:hover={{ enabled: true, delayIn: 0, delayOut: 0 }}
						>
							<div class="bg-default w-100 my-auto" style=" height:5px;"></div>
							<!-- <span class="fs70 text-neutral lh-1 p-a left-0" style="top:15px;">Inactive</span> -->
						</div>
					{/if}
				</div>
				<div class="d-flex flex-row gap-1 fs90">
					<span class="d-flex flex-row ai-c fs90 t-5 gap-1 flex-1 jc-c h-default c-p br-100 py-1">
						<span class="bg-success br-100" style="width:8px;height:8px;"></span>
						<span class="">Online: {onlineWorkers}</span></span
					>
					<span class="d-flex flex-row ai-c fs90 t-5 gap-1 flex-1 jc-c h-default c-p br-100 py-1">
						<span class="bg-warning br-100" style="width:8px;height:8px;"></span>
						<span>Offline: {offlineWorkers}</span></span
					>
					<span class="d-flex flex-row ai-c fs90 t-5 gap-1 flex-1 jc-c h-default c-p br-100 py-1">
						<span class="bg-default-dark br-100" style="width:8px;height:8px;"></span>
						<span>Inactive: {inactiveWorkers}</span></span
					>
				</div>
			</div>

			<div class="d-flex flex-column bg-frame ss p-3 b-r gap-3 w100">
				<h6 class="m0">Earnings</h6>

				<div class="d-flex flex-row w100 ai-c jc-c">
					<div class="d-flex flex-column flex-1 jc-c ai-c">
						<span class="fs100 t-6 lh-sm">$130,456.78</span>
						<Label text="Total Earnings" className="fs75 m0" />
					</div>
					<div class="d-flex flex-column flex-1 jc-c ai-c bl-1 br-1 b-light">
						<div class="d-flex flex-row gap-1 ai-c jc-c">
							<span class="fs100 t-6 lh-sm"> $1,345.67 </span>
							<span class="fs75">
								<PNLText previousValue={1000} currentValue={1345.67} />
							</span>
						</div>
						<Label text="1D Earnings" className="fs75 m0" />
					</div>
					<div class="d-flex flex-column flex-1 jc-c ai-c">
						<div class="d-flex flex-row gap-1 ai-c jc-c">
							<span class="fs100 t-6 lh-sm">$10,345.67</span>
							<span class="fs75">
								<PNLText previousValue={10000} currentValue={10345.67} />
							</span>
						</div>
						<Label text="30D Earnings" className="fs75 m0" />
					</div>
				</div>

				<Grid className="mb-0 m0 fs90" height={150} stickyHeader items={testEarningsQuickViewItems} headerItems={poolUIData.earningsQuickViewTableHeaders} allowHorizontalScroll={false}></Grid>
				<Button text="View All Earnings" size="xs" kind="default" className="w100" />
			</div>
		</div>
	</div>
	<div class="d-flex flex-column w100 gap-2 mt-2">
		<div class="d-flex flex-row gap-1 ai-s jc-s">
			<Button text="Workers" size="sm" kind="primary round" className="fs90 btn-w1" />
			<Button text="Earnings" size="sm" kind="default round" className="fs90 btn-w1" />
			<Button text="Payment History" size="sm" kind="default round" className="fs90 btn-w1" />
		</div>
		<!-- <Tabs {tabs} bind:activePath full={false} /> -->
		<div class="d-flex flex-column flex-1 w100 bg-frame p-0 ss b-r">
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
			{#if $PoolStore?.assets?.assets?.length}
				<GridVirtualUnframed
					headerItems={poolUIData.workersTableHeaders}
					showCheckboxes={false}
					enableReordering={false}
					showActionsColumn={false}
					showGridLines={false}
					items={$PoolStore.assets.assets}
					customCellComponent={WorkersGridCellItem}
					customCellValueKey="id"
					on:rowClick={(e) => handleRowClick(e.detail)}
				></GridVirtualUnframed>
			{/if}
		</div>
	</div>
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
