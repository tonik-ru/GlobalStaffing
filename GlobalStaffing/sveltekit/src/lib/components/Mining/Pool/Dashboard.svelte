<script lang="ts">
	import { eGetNFTStatsType, eNftContractType, eNFTHarvestDataType } from '$lib/services/misc/types';
	import { onMount } from 'svelte';
	import { hover } from '$lib/services/utilities/general';
	import { device } from '$lib/services/utilities/general';
	import { PoolUIData, PoolService, PoolStore, PoolUIStore } from './services';
	import { AssetDetailInterface } from '../Assets/services';
	import { accountInformation, accountsIncludingSub } from '$services/utilities/stores';
	import { permissions } from '$services/utilities/permissions';
	import Label from '$components/elements/Label.svelte';
	import { calculatePercentDifference } from '$services/utilities/math';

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
	import Modal from '$components/elements/Modal.svelte';

	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import GridLoader from '$components/loaders/components/GridLoader.svelte';
	import ChartLoader from '$components/loaders/components/ChartLoader.svelte';
	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
	import { getParam } from '$services/utilities/urls';
	import { FormatString } from '$services/utilities/format';
	import { Dates } from '$services/utilities/dates';
	import Checkbox from '$components/elements/Checkbox.svelte';
	import Daterange from '$components/elements/Daterange.svelte';
	import Data from '$services/utilities/data';
	import Ticket from '$components/elements/Ticket.svelte';
	import SvgIcon from '$components/elements/SvgIcon.svelte';
	import WalletAddress from '$components/elements/WalletAddress.svelte';
	import Input from '$components/elements/Input.svelte';
	import Context from '$components/elements/Context.svelte';
	import Row from '$components/elements/DataGrid/Row.svelte';
	import Cell from '$components/elements/DataGrid/Cell.svelte';
	import HoverMenu from '$components/elements/HoverMenu.svelte';
	import Wizard from '$components/Accounts/Wizard.svelte';
	import Note from '$components/elements/Note.svelte';
	import Link from '$components/elements/Link.svelte';

	const poolUIData = new PoolUIData();
	const poolService = new PoolService();

	let isMounted = false;
	let URLView: 'workers' | 'earnings' | 'payments' = 'workers';
	onMount(async () => {
		URLView = getParam('view') || 'workers';
		$PoolUIStore.view = URLView;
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

	$: totalWorkers = $PoolStore?.selectedPackage?.countAll || 0;
	$: onlineWorkers = $PoolStore?.selectedPackage?.countActive || 0;
	$: partialOnlineWorkers = $PoolStore?.selectedPackage?.countPartial || 0;
	$: downWorkers = $PoolStore?.selectedPackage?.countAll - $PoolStore?.selectedPackage?.countActive - $PoolStore?.selectedPackage?.countPartial || 0;

	const handleRowClick = (item: any) => {
		// return poolService.openAssetViewOnlyDetails(item.id ?? 0);
		if ($accountInformation.isLoggedIn && $permissions.backoffice_mining && $permissions.NFTEdit && item?.id) {
			poolService.openAssetDetails(item.id ?? 0);
		} else if (item?.id) {
			poolService.openAssetViewOnlyDetails(item.id ?? 0);
		}
	};

	const handleEarningsHistoryClick = () => {
		$PoolUIStore.view = 'earnings';
	};

	let tabs: HTMLDivElement | null = null;
	let earningsQuickViewCoinCode: string = '';
	const earningsQuickViewClick = async (item: any) => {
		if ($PoolUIStore.view === 'earnings' && earningsQuickViewCoinCode === item.coinCode) {
			return;
		}

		if (tabs) {
			tabs.scrollIntoView({ behavior: 'smooth', block: 'start' });
		}

		$PoolUIStore.view = 'earnings';
		$PoolStore.filterCoinCode = item.coinCode;
		await poolService.viewInit(true);
		earningsQuickViewCoinCode = item.coinCode;
	};

	$: viewingAssets = undefined as iAccountNFTAsset[] | undefined;
	const handleAssets = () => {
		let assets = structuredClone($PoolStore.assets?.assets ?? ([] as iAccountNFTAsset[]));
		if ($PoolStore.assetsFilters?.activeStatus === 'online') {
			assets = assets.filter((asset) => asset.activeStatus === 1);
		} else if ($PoolStore.assetsFilters?.activeStatus === 'partial') {
			assets = assets.filter((asset) => asset.activeStatus === 2 || asset.activeStatus === 3);
		} else if ($PoolStore.assetsFilters?.activeStatus === 'inactive') {
			assets = assets.filter((asset) => asset.activeStatus > 3 || asset.activeStatus === 0 || !asset.activeStatus);
		}
		if ($PoolStore.assetsFilters?.highRejectRate) {
			assets = assets.filter((asset) => asset.rejectRate > 1);
		}
		if ($PoolStore.assetsFilters?.highReconnects) {
			assets = assets.filter((asset) => asset.reconnects > 3);
		}
		viewingAssets = assets;
	};

	const handleManageTabJump = () => {
		$PoolUIStore.view = 'manage';
		tabs?.scrollIntoView({ behavior: 'smooth', block: 'start' });
	};
</script>

{#if isMounted}
	<div class="d-flex flex-column flex-md-row gap-4 ai-e mb-4 w100 bg-frame ss b-r p-3">
		<div class="d-flex flex-row gap-1 ai-e">
			<Dropdown
				width={$device.desktop ? 200 : undefined}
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
			{#if $PoolStore.selectedPackageID && $permissions.isLoggedIn && ($permissions.wallets || $permissions.payment)}
				<Button text="Manage" size="sm" kind="default" className="fs80 px-3" onClick={handleManageTabJump} />
			{/if}
		</div>
		{#if $PoolStore.selectedPackageID}
			<div class="separator-vertical d-none d-md-block" style="height:38px;"></div>
			<div class="d-flex flex-column w100 align-self-end ms-auto">
				<!-- <Label text="Hashrate" className="fs80" /> -->
				<div class="d-flex flex-row gap-2 w100">
					<div class="flex-1" style="max-width:180px;">
						<span class="{$device.deviceSizeID > 4 ? 'fs100' : 'fs90'} t-6 lh-sm">
							{#if $PoolUIStore.loadingPackages}
								<ContentLoader width={90} height={14} />
							{:else}
								{totalWorkers}
							{/if}
						</span>
						<Label text="Total Workers" className="{$device.deviceSizeID > 4 ? 'fs75' : 'fs70'} m0 nowrap" />
					</div>

					<div class="flex-1" style="max-width:180px;">
						<span class="{$device.deviceSizeID > 4 ? 'fs100' : 'fs90'} t-6 lh-sm">
							{#if $PoolUIStore.loadingPackages}
								<ContentLoader width={90} height={14} />
							{:else}
								{Number($PoolStore.selectedPackage?.currentHashrate).toFixed(2)} {$PoolStore.selectedPackage?.hashratePresentation}H/s
							{/if}
						</span>
						<Label text="Current Hashrate" className="{$device.deviceSizeID > 4 ? 'fs75' : 'fs70'} m0 nowrap" />
					</div>
					<div class="flex-1" style="max-width:180px;">
						<span class="{$device.deviceSizeID > 4 ? 'fs100' : 'fs90'} t-6 lh-sm">
							{#if $PoolUIStore.loadingPackages}
								<ContentLoader width={90} height={14} />
							{:else}
								{Number($PoolStore.selectedPackage?.hourHashrate).toFixed(2)} {$PoolStore.selectedPackage?.hashratePresentation}H/s
							{/if}
						</span>
						<Label text="1H Hashrate" className="{$device.deviceSizeID > 4 ? 'fs75' : 'fs70'} m0 nowrap" />
					</div>

					<div class="flex-1" style="max-width:180px;">
						<span class="{$device.deviceSizeID > 4 ? 'fs100' : 'fs90'} t-6 lh-sm">
							{#if $PoolUIStore.loadingPackages}
								<ContentLoader width={90} height={14} />
							{:else}
								{Number($PoolStore.selectedPackage?.dailyHashrate).toFixed(2)} {$PoolStore.selectedPackage?.hashratePresentation}H/s
							{/if}
						</span>
						<Label text="1D Hashrate" className="{$device.deviceSizeID > 4 ? 'fs75' : 'fs70'} m0 nowrap" />
					</div>
					<div class="flex-1 d-none d-xl-block" style="max-width:180px;">
						<span class="fs90 t-6 lh-sm nowrap">
							{#if $PoolUIStore.loadingPackages}
								<ContentLoader width={90} height={14} />
							{:else}
								{$PoolStore.selectedPackage?.algorithm}
							{/if}
						</span>
						<Label text="Algorithm" className="{$device.deviceSizeID > 4 ? 'fs75' : 'fs70'} m0 nowrap" />
					</div>

					<div class="flex-1" style="max-width:180px;">
						<span class="fs90 t-6 lh-sm nowrap">
							{#if $PoolUIStore.loadingPackages}
								<ContentLoader width={90} height={14} />
							{:else}
								{$PoolStore.selectedPackage?.currentPool && $PoolStore.selectedPackage?.currentPool > 0 ? eNftContractType[$PoolStore.selectedPackage?.currentPool] : '--'}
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
						{#if $PoolUIStore.loadingPackages || $PoolUIStore.loadingNftStats}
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
									suggestedMin={0}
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
						<!-- {#if $PoolUIStore.loadingPackages}
							<ContentLoader width={40} height={12} />
						{:else}
							<span class="fs100 t-6 lh-1">{totalWorkers}</span>
						{/if} -->
					</div>
					<div class="workerStatusBarContainer d-flex w100 br-100 c-p" style="height: 20px;">
						{#if $PoolUIStore.loadingPackages}
							<span class="workerStatusBar d-flex flex-column h-100 ai-c position-relative w100">
								<ContentLoader width="100%" height={8} className="my-auto" />
							</span>
						{:else}
							{#if onlineWorkers > 0}
								<div
									class="workerStatusBar d-flex flex-column h-100 ai-c position-relative"
									data-tip="Online {onlineWorkers}"
									style="width: {(onlineWorkers / totalWorkers) * 100}%;"
									use:hover={{ enabled: true, delayIn: 0, delayOut: 0 }}
								>
									<div class="bg-success w-100 my-auto" style="height:5px;"></div>
								</div>
							{/if}
							{#if partialOnlineWorkers > 0}
								<div
									class="workerStatusBar d-flex flex-column h-100 ai-c position-relative"
									data-tip="Offline {downWorkers}"
									style="width: {(downWorkers / totalWorkers) * 100}%; "
									use:hover={{ enabled: true, delayIn: 0, delayOut: 0 }}
								>
									<div class="bg-warning w-100 my-auto" style=" height:5px; opacity: 0.5;"></div>
								</div>
							{/if}
							{#if downWorkers > 0}
								<div
									class="workerStatusBar d-flex flex-column h-100 ai-c position-relative"
									data-tip="Down {downWorkers}"
									style="width: {(downWorkers / totalWorkers) * 100}%; "
									use:hover={{ enabled: true, delayIn: 0, delayOut: 0 }}
								>
									<div class="bg-danger w-100 my-auto" style=" height:5px;"></div>
								</div>
							{/if}
						{/if}
					</div>
					<div class="d-flex flex-row gap-1 fs90">
						<span class="d-flex flex-row ai-c fs90 t-5 gap-1 flex-1 jc-c h-default c-p br-100 py-1">
							{#if $PoolUIStore.loadingPackages}
								<ContentLoader width={60} height={17} className="my-auto" />
							{:else}
								<span class="bg-success br-100" style="width:8px;height:8px;"></span>
								<span class="">Online: {onlineWorkers}</span>
							{/if}
						</span>
						<span class="d-flex flex-row ai-c fs90 t-5 gap-1 flex-1 jc-c h-default c-p br-100 py-1">
							{#if $PoolUIStore.loadingPackages}
								<ContentLoader width={60} height={17} className="my-auto" />
							{:else}
								<span class="bg-warning br-100" style="width:8px;height:8px;"></span>
								<span>Partial: {partialOnlineWorkers}</span>
							{/if}
						</span>

						<span class="d-flex flex-row ai-c fs90 t-5 gap-1 flex-1 jc-c h-default c-p br-100 py-1">
							{#if $PoolUIStore.loadingPackages}
								<ContentLoader width={60} height={17} className="my-auto" />
							{:else}
								<span class="bg-danger br-100" style="width:8px;height:8px;"></span>
								<span>Inactive: {downWorkers}</span>
							{/if}
						</span>
					</div>
				</div>

				<div class="d-flex flex-column bg-frame ss p-3 b-r gap-3 w100">
					<div class="d-flex flex-row gap-2 ai-c jc-between">
						<h6 class="m0 p0 lh-1">Balances</h6>
						<!-- <Button text="Earnings History" size="xs" kind="default" iconSize={11} icon="outline/coins" className="lh-1 py-15 ha fs80 t-6" onClick={handleEarningsHistoryClick} /> -->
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

					{#if $PoolUIStore.loadingPackages}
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
						>
							<div slot="customCell" let:item let:header>
								{#if header?.customCellID === 'balance'}
									<span class="fs90 db lh-1"
										>{FormatString.Number(item.balance) ?? 0}
										{#if item.balanceFiat > 0}
											<span class="text-neutral db w100 lh-sm fs90">≈{FormatString.Currency(item.balanceFiat)}</span>
										{/if}
									</span>
								{/if}
								{#if header?.customCellID === 'earning30coin'}
									<span class="fs90 db lh-1"
										>{FormatString.Number(item.earning30coin) ?? 0}
										{#if item.earning30fiat > 0}
											<span class="text-neutral db w100 lh-sm fs90">≈{FormatString.Currency(item.earning30fiat)}</span>
										{/if}
									</span>
								{/if}
							</div>
						</Grid>
					{/if}
				</div>
			</div>
		</div>
		<div bind:this={tabs} class="d-flex flex-column w100 gap-0 mt-2">
			<div class="d-flex flex-column gap-1 ai-s jc-s position-relative z2">
				<Tabs
					wideLayout={false}
					full={false}
					tabs={[
						{
							title: 'Workers',
							name: 'workers'
						},
						{
							title: 'Earnings',
							name: 'earnings'
						},
						{
							title: 'Payouts',
							name: 'payments'
						},
						{
							title: 'Manage',
							icon: 'outline/wand',
							iconSize: 12,
							name: 'manage',
							classNames: 'ms-auto ',
							visibility: $permissions.isLoggedIn && ($permissions.wallets || $permissions.payment)
						}
					]}
					bind:activeComponent={$PoolUIStore.view}
					bind:_activeInternal={$PoolUIStore.view}
					on:select={() => poolService.viewInit(true)}
				/>
			</div>
			<div class="d-flex flex-column flex-1 w100 p-0 position-relative z1 mt-2" style="min-height:80vh;">
				{#if $PoolUIStore.loadingAssets}
					<GridLoader rows={30} />
				{:else if $PoolUIStore.view === 'workers'}
					<GridVirtualUnframed
						search
						headerItems={poolUIData.workersTableHeaders}
						showCheckboxes={false}
						enableReordering={false}
						showActionsColumn={false}
						enableResizing={false}
						showGridLines={false}
						items={viewingAssets || $PoolStore.assets?.assets || []}
						customCellComponent={WorkersGridCellItem}
						customCellValueKey="id"
						customCellData={{ poolMode: true }}
						rowClick={(item) => handleRowClick(item)}
						tableClassName="bg-frame ss b-r"
					>
						<div slot="toolbar-left">
							<div class="d-flex flex-row gap-2 ai-c">
								<ToggleButton
									nav
									size="sm"
									buttonClass="fs85"
									forceInitialRun={false}
									iconSize={6}
									items={[
										{ text: `All (${totalWorkers})`, value: 'all' },
										{ text: `Active (${onlineWorkers})`, value: 'online', icon: 'dot', iconClass: 'text-success' },
										{ text: `Partial (${partialOnlineWorkers})`, value: 'partial', icon: 'dot', iconClass: 'text-warning' },
										{ text: `Down (${downWorkers})`, value: 'inactive', icon: 'dot', iconClass: 'text-danger' }
									]}
									bind:selectedValue={$PoolStore.assetsFilters.activeStatus}
									on:select={() => handleAssets()}
								/>
								<Checkbox pill size="xs" text="High Reject Rate" name="highRejectRate" bind:value={$PoolStore.assetsFilters.highRejectRate} on:change={() => handleAssets()} />
								<Checkbox pill size="xs" text="High Reconnects" name="highReconnects" bind:value={$PoolStore.assetsFilters.highReconnects} on:change={() => handleAssets()} />
							</div>
						</div>
						<div slot="toolbar-search-right">
							<Button text="Export" icon="outline/file-download" iconSize={9} size="xs" kind="default" className="" onClick={() => poolService.exportAssets('workers')} />
						</div>
						<div slot="customCell" let:item let:header>
							{#if item}
								{#if header?.customCellID === 'lastShare'}
									<div class="d-flex flex-column">
										<span class="lh-1">{FormatString.DateWithTime(item?.lastShare)}</span>
										{#if item?.lastShare && !String(item?.lastShare).startsWith('000') && Dates.HoursAgo(item?.lastShare) > 1.5}
											<span class="fs85 lh-sm text-danger">{Dates.TimeAgo(item?.lastShare)}</span>
										{/if}
									</div>
								{:else if header?.customCellID === 'currentHashrate'}
									<div class="d-flex flex-row gap-1 ai-c fs85">
										<span>
											{item?.currentHashrate}
											<span class="fs85">
												{item?.hashratePresentation}H/s
											</span>
										</span>
										{#if Math.abs(calculatePercentDifference(item?.avgHashrate, item?.currentHashrate)) > 15}
											{#if calculatePercentDifference(item?.avgHashrate, item?.currentHashrate) > 0}
												<SvgIcon icon="outline/trending-up" className="text-success" size={12} />
											{:else}
												<SvgIcon icon="outline/trending-down" className="text-danger" size={12} />
											{/if}
										{/if}
									</div>
								{:else if header?.customCellID === 'reconnects'}
									<div class="d-flex flex-column fs85">
										<span
											class="lh-1 {item?.reconnects > 3 && item?.reconnects <= 4
												? 'bg-warning px-1 py-1 b-r text-center t-6 bg-warning-text'
												: item?.reconnects > 4
													? 'bg-danger px-1 py-1 b-r text-center t-6 bg-danger-text'
													: ''}  "
											style="min-width:30px;">{item?.reconnects}</span
										>
									</div>
								{/if}
							{/if}
						</div>
					</GridVirtualUnframed>
				{:else if $PoolUIStore.view === 'earnings'}
					<div class="d-flex flex-row gap-2 ai-c w100 mb-2">
						<ToggleButton
							pill
							kind="default"
							coins
							size="xs"
							forceInitialRun={false}
							items={$PoolStore.selectedPackage?.coinCodes?.map((coin) => ({ text: coin.coinCode, value: coin.coinCode }))}
							bind:selectedValue={$PoolStore.filterCoinCode}
							on:select={() => poolService.viewInit(true)}
						/>
					</div>
					<div class="d-flex flex-row bg-frame ss p-3 b-r gap-5 w100 mb-2">
						{#key $PoolUIStore.blockchainStatsKey}
							<div class="flex-1 d-flex flex-column gap-3">
								<Label text="Daily Profit" className="fs90 " />
								<Charts
									height={180}
									width="100%"
									dataColors="primaryBigMonochromeOther"
									responsive={true}
									showXScale={false}
									singleScale
									showCheckboxes
									series={$PoolStore.blockchainStats?.candles?.map((candle) => candle.profit)}
									categories={$PoolStore.blockchainStats?.candles?.map((candle) => candle.label)}
									seriesDisplayFormat="currency"
									seriesDisplayFormatSuffix="/{$PoolStore.blockchainStats?.profitMeasure}"
								/>
							</div>
							<div class="flex-1 d-flex flex-column gap-1">
								<div class="d-flex flex-row gap-1 ai-c jc-between">
									<Label text="Difficulty" className="fs90 " />
									<span class="fs90 t-5">
										Current Difficulty: {Number($PoolStore.blockchainStats?.candles?.[$PoolStore.blockchainStats?.candles?.length - 1]?.difficulty).toFixed(2) ?? 0}
										{$PoolStore.blockchainStats?.difficultyMeassure}
									</span>
								</div>
								<Charts
									height={180}
									width="100%"
									dataColors="primaryBigMonochromeOther"
									responsive={true}
									showXScale={false}
									singleScale
									showCheckboxes
									series={$PoolStore.blockchainStats?.candles?.map((candle) => candle.difficulty)}
									categories={$PoolStore.blockchainStats?.candles?.map((candle) => candle.label)}
									seriesDisplayFormat="number"
									seriesDisplayFormatSuffix={$PoolStore.blockchainStats?.difficultyMeassure}
								/>
							</div>
						{/key}
					</div>

					<GridVirtualUnframed
						search
						headerItems={poolUIData.earningsTableHeaders}
						showCheckboxes={false}
						enableReordering={false}
						showActionsColumn={false}
						enableResizing={false}
						showGridLines={false}
						items={$PoolStore.earnings?.earnings ?? []}
						tableClassName="bg-frame ss b-r"
						itemRowClassName="fs90"
					>
						<div slot="toolbar-search-right">
							<Button text="Export" icon="outline/file-download" iconSize={9} size="xs" kind="default" className="" onClick={() => poolService.exportAssetsAssistant('earnings')} />
						</div>
						<div slot="customCell" let:item let:header>
							{#if header?.customCellID === 'poolTypeID'}
								<span class="">{eNftContractType[item.poolTypeID] ?? 'Unknown Pool'}</span>
							{/if}
						</div>
					</GridVirtualUnframed>
				{:else if $PoolUIStore.view === 'payments'}
					<div class="d-flex flex-row gap-2 ai-c w100 mb-2">
						<ToggleButton
							pill
							kind="default"
							coins
							size="xs"
							forceInitialRun={false}
							items={$PoolStore.selectedPackage?.coinCodes?.map((coin) => ({ text: coin.coinCode, value: coin.coinCode }))}
							bind:selectedValue={$PoolStore.filterCoinCode}
							on:select={() => poolService.viewInit(true)}
						/>
					</div>

					<div class="d-flex flex-column ai-s bg-frame ss b-r w100 mb-2">
						<div class="d-flex flex-row gap-4 ai-c bb-1 b-light w100 pb-2 p-3">
							<div class="d-flex flex-column lh-1 gap-1">
								<span class="fs100 t-6">
									{FormatString.Number($PoolStore.selectedPackage?.coinCodes?.find((coin) => coin.coinCode === $PoolStore.filterCoinCode)?.earning30coin ?? 0) ?? 0}
									{$PoolStore.filterCoinCode}
									{#if $PoolStore.selectedPackage?.coinCodes?.find((coin) => coin.coinCode === $PoolStore.filterCoinCode)?.earning30coin}
										<span class="text-neutral t-4">
											{FormatString.Currency($PoolStore.selectedPackage?.coinCodes?.find((coin) => coin.coinCode === $PoolStore.filterCoinCode)?.earning30fiat ?? 0, { approximate: true })}
										</span>
									{/if}
								</span>
								<Label text="30D Earnings" className="fs90 " />
							</div>
							<div class="d-flex flex-column lh-1 gap-1">
								<span class="fs90 t-6">
									{FormatString.Number($PoolStore.selectedPackage?.coinCodes?.find((coin) => coin.coinCode === $PoolStore.filterCoinCode)?.earningLifecoin ?? 0) ?? 0}
									{$PoolStore.filterCoinCode}
									{#if $PoolStore.selectedPackage?.coinCodes?.find((coin) => coin.coinCode === $PoolStore.filterCoinCode)?.earningLifecoin}
										<span class="text-neutral t-4">
											{FormatString.Currency($PoolStore.selectedPackage?.coinCodes?.find((coin) => coin.coinCode === $PoolStore.filterCoinCode)?.earningLifefiat ?? 0, { approximate: true })}
										</span>
									{/if}
								</span>
								<Label text="Lifetime Earnings" className="fs90 " />
							</div>
						</div>

						<div class="d-flex flex-row gap-5 w100 p-3">
							{#key $PoolUIStore.payoutsKey}
								<div class="flex-1 d-flex flex-column gap-1">
									<Label text="Daily Coin per GHz" className="fs90 " />
									<Charts
										height={200}
										width="100%"
										responsive={true}
										showXScale={false}
										showLegend="bottom"
										singleScale={false}
										series={{ 'Coin per G': $PoolStore.payouts?.candles?.map((candle) => candle.coinPerG), 'Fiat per G': $PoolStore.payouts?.candles?.map((candle) => candle.fiatPerG) }}
										categories={$PoolStore.payouts?.candles?.map((candle) => candle.label)}
										seriesDisplayFormat={['number', 'currency']}
										seriesDisplayFormatPrefix={['', '$']}
									/>
								</div>
								<div class="flex-1 d-flex flex-column gap-1">
									<Label text="Daily Average Hashrate" className="fs90 " />

									<Charts
										height={200}
										width="100%"
										responsive={true}
										showXScale={false}
										showLegend="bottom"
										series={{ 'Avg Hashrate': $PoolStore.payouts?.candles?.map((candle) => candle.avghashrate), 'Kw Used': $PoolStore.payouts?.candles?.map((candle) => candle.kwUsed) }}
										categories={$PoolStore.payouts?.candles?.map((candle) => candle.label)}
										seriesDisplayFormat="number"
										seriesDisplayFormatSuffix={['GH/s', 'Kw']}
									/>
								</div>
							{/key}
						</div>
					</div>
					<GridVirtualUnframed
						search
						headerItems={poolUIData.paymentsTableHeaders}
						showCheckboxes={false}
						enableReordering={false}
						showActionsColumn={false}
						enableResizing={false}
						showGridLines={false}
						items={$PoolStore.payouts?.payouts ?? []}
						tableClassName="bg-frame ss b-r"
						itemRowClassName="fs90"
					>
						<div slot="toolbar-search-right">
							<Button text="Export" icon="outline/file-download" iconSize={9} size="xs" kind="default" className="" onClick={() => poolService.exportAssetsAssistant('payments')} />
						</div>

						<div slot="customCell" let:item let:header>
							{#if header?.customCellID === 'poolTypeID'}
								<span class="">{eNftContractType[item.poolTypeID] ?? 'Unknown Pool'}</span>
							{/if}
						</div>
					</GridVirtualUnframed>
				{:else if $PoolUIStore.view === 'manage' && $permissions.isLoggedIn && ($permissions.wallets || $permissions.payment)}
					<div class="d-flex flex-column gap-4 mt-2">
						<div class="row">
							<div class="col-12 col-lg-5 col-xl-4 d-flex flex-column gap-2">
								<h7>Information</h7>

								<Grid className="ss bg-frame b-r b-1 b-light fs90 w100 m0 p0">
									{#if $PoolStore.mode === 0}
										<Row>
											<Cell className="w25">Client</Cell>
											<Cell>
												{$PoolStore.selectedPackage.clientNamte}
											</Cell>
										</Row>
									{:else}
										<Row>
											<Cell className="w25">Manager</Cell>
											<Cell>
												{$PoolStore.selectedPackage.managerName}
											</Cell>
										</Row>
									{/if}
									<Row>
										<Cell className="w20">Facility</Cell>
										<Cell>
											{$PoolStore.selectedPackage.location}
										</Cell>
									</Row>
									<Row>
										<Cell className="">Location</Cell>
										<Cell>
											{$PoolStore.selectedPackage.locationCountry} -
											{$PoolStore.selectedPackage.locationState}
										</Cell>
									</Row>
									<Row>
										<Cell className="">Cost</Cell>
										<Cell>
											{Number($PoolStore.selectedPackage.locationCost) * 100}<span class="fs95 t-5 text-neutral">¢ /kw</span>
										</Cell>
									</Row>
									{#if Array.isArray($PoolStore?.selectedPackage?.locationCostExtra) && $PoolStore?.selectedPackage?.locationCostExtra?.length > 0}
										{#each $PoolStore?.selectedPackage?.locationCostExtra as costExtra}
											{#if costExtra.Value && costExtra.Value !== '0'}
												<Row>
													<Cell className=" text-capitalize">{costExtra.ID}</Cell>
													<Cell>
														{Number(costExtra.Value) * 100}<span class="fs95 t-5 text-neutral">¢</span>
													</Cell>
												</Row>
											{/if}
										{/each}
									{/if}
								</Grid>
							</div>
							{#if Array.isArray($PoolStore.selectedPackage.pools) && $PoolStore.selectedPackage.pools.length > 0}
								<div class="col-12 col-lg-5 col-xl-4 d-flex flex-column gap-2">
									<h7>Pools</h7>

									<Grid className="ss bg-frame b-r b-1 b-light fs90 w100 m0 p0">
										<Row isHeader>
											<Cell className="w20">Type</Cell>
											<Cell className="w20">Coin</Cell>
											<Cell className="">Minimal Payment</Cell>
											<!-- <Cell className="">Explorer</Cell> -->
										</Row>
										{#each $PoolStore.selectedPackage.pools as pool}
											<Row>
												<Cell className="w20">{eNFTHarvestDataType[pool.type] ?? 'Unknown Pool'}</Cell>
												<Cell className="w20">{pool.coinCode}</Cell>
												<Cell>
													{pool.minimalPaymentAmount}
												</Cell>
												<!-- <Cell>
													<Link text="View" href={pool.poolURL} target="_blank" />
												</Cell> -->
											</Row>
										{/each}
									</Grid>
								</div>
							{/if}
						</div>
						<div class="d-flex flex-column gap-2">
							<GridVirtualUnframed
								search
								itemRowClassName="fs90"
								items={$PoolStore.selectedPackage.wallets ?? []}
								headerItems={poolUIData.depositWalletsTableHeaders}
								showCheckboxes={false}
								enableReordering={false}
								showActionsColumn={false}
								enableResizing={true}
								showGridLines={false}
							>
								<div slot="toolbar-left">
									<h7>Deposit Wallets</h7>
								</div>
								<div slot="toolbar-search-right">
									{#if $PoolStore.selectedPackage && Array.isArray($PoolStore.selectedPackage.coinCodes) && $PoolStore.selectedPackage.coinCodes.length > 0 && $PoolStore.mode === 1}
										<Button text="Add Wallet" icon="outline/wallet" iconSize={12} size="xs" kind="primary" className="px-3 t-6" onClick={() => poolService.addDepositWallet()} />
									{/if}
								</div>
							</GridVirtualUnframed>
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

{#if $PoolUIStore.OpenAssetViewOnlyDetails}
	<Modal bind:open={$PoolUIStore.OpenAssetViewOnlyDetails} width={800} message kind="crystal">
		<div class="d-flex flex-column gap-2">
			<div class="d-flex flex-row gap-2 ai-c jc-between">
				<div>
					<span class="fs110 t-6">{$PoolUIStore.assetViewOnlyAsset?.name} - {$PoolUIStore.assetViewOnlyAsset?.address}</span>
					<Label text="Hashrate" className="fs90 " />
				</div>
				<ToggleButton
					nav
					size="sm"
					items={[
						{ text: 'Hourly', value: eGetNFTStatsType.Hourly },
						{ text: 'Daily', value: eGetNFTStatsType.Daily }
					]}
					bind:selectedValue={$PoolUIStore.assetViewOnlyStatsType}
					on:select={() => poolService.openAssetViewOnlyDetailsData($PoolUIStore.assetViewOnlyAsset?.id ?? 0, $PoolUIStore.assetViewOnlyStatsType)}
				/>
			</div>
			{#key $PoolUIStore.assetViewOnlyStatsKey}
				<Charts
					height={300}
					width="100%"
					dataColors="primaryBigMonochromeOther"
					responsive={true}
					showXScale={true}
					singleScale
					showCheckboxes
					series={$PoolStore.assetViewOnlyStats?.hashrateData}
					categories={$PoolStore.assetViewOnlyStats?.categories}
					seriesDisplayFormat="number"
					seriesDisplayFormatSuffix="{$PoolStore.assetViewOnlyStats?.hashratePresentation}H/s"
				/>
			{/key}
		</div>
	</Modal>
{/if}

{#if $PoolUIStore.exportAssetsAssistant}
	<Modal
		bind:open={$PoolUIStore.exportAssetsAssistant}
		width={450}
		kind="crystal"
		title={$PoolUIStore.exportAssetsAssistantTitle}
		actionText="Export"
		validate
		on:submit={() => poolService.exportAssets($PoolUIStore.exportAssetsAssistantType)}
		on:close={() => poolService.closeExportAssetsAssistant()}
	>
		<div class="d-flex flex-column gap-2">
			<Daterange required label="Date Range of Export" bind:startDate={$PoolUIStore.exportDateFrom} bind:endDate={$PoolUIStore.exportDateTo} />
		</div>
	</Modal>
{/if}

{#if $PoolUIStore.openAddDepositWalletWizard && $PoolStore.mode === 1}
	<Modal
		bind:open={$PoolUIStore.openAddDepositWalletWizard}
		width={500}
		kind="crystal"
		title="Add Deposit Wallet"
		validate
		actionText="Confirm"
		on:submit={() => poolService.submitDepositWallet()}
		on:close={() => poolService.closeAddDepositWalletWizard()}
	>
		<div class="d-flex flex-column gap-3">
			<ToggleButton
				label="Coin"
				preselectItem
				required
				items={$PoolStore.selectedPackage?.coinCodes?.map((coin) => ({ text: coin.coinCode, value: coin.coinCode }))}
				coins
				bind:selectedValue={$PoolUIStore.addDepositWalletCoinCode}
			/>

			<Dropdown
				disabled={!$PoolUIStore.addDepositWalletCoinCode}
				label="Deposit {$PoolUIStore.addDepositWalletCoinCode} Wallet"
				required
				search
				placeholder="Select Deposit Wallet"
				accounts={$PoolUIStore.addDepositWalletsList.filter((account) => account.coins.length && account.coins?.[0]?.coinCode === $PoolUIStore.addDepositWalletCoinCode)}
				itemsConstructor="text:displayNameShort,value:id"
				bind:selectedValue={$PoolUIStore.addDepositWalletAccountID}
			/>
			<div class="d-flex flex-column gap-2">
				<Note kind="info" text="Mapped wallets will moved into the Mining Assets section on the dashboard." className="fs90" />
				<Note kind="warning" text="This action cannot be undone." className="fs90" />
				{#if $PoolUIStore.addDepositWalletAccountID && $PoolUIStore.addDepositWalletsList.find((account) => account.id === $PoolUIStore.addDepositWalletAccountID)?.isPrivateKeyExists === false}
					<Note kind="warning" text="Selected monitored wallet is outside our system. Please ensure you can access and fully control this wallet." className="fs90" />
				{/if}
			</div>
		</div>
	</Modal>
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

	#scrollablePane {
		overflow-y: auto;
		min-height: 250px;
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
