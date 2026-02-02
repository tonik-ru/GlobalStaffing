<script lang="ts">
	import { eGetNFTStatsType, eNftContractType, eNFTHarvestDataType } from '$lib/services/misc/types';
	import { onMount } from 'svelte';
	import { hover } from '$lib/services/utilities/general';
	import { device } from '$lib/services/utilities/general';
	import { PoolUIData, PoolService, PoolStore, PoolUIStore, PoolAllPackagesStore, PoolAllPackagesUIStore, PoolAllPackagesManageService } from './services';
	import { AssetDetailInterface } from '../Assets/services';
	import { accountInformation, accountsIncludingSub } from '$services/utilities/stores';
	import { permissions } from '$services/utilities/permissions';
	import Label from '$components/elements/Label.svelte';
	import { calculatePercentDifference } from '$services/utilities/math';
	import { isProduction } from '$lib/services/utilities/general';

	import Charts from '$lib/components/elements/Charts.svelte';
	import ToggleButton from '$components/elements/ToggleButton.svelte';
	import Grid from '$components/elements/DataGrid/Grid.svelte';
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
	import DaysSelect from '$components/elements/DaysSelect.svelte';
	import SvgIcon from '$components/elements/SvgIcon.svelte';
	import Row from '$components/elements/DataGrid/Row.svelte';
	import Cell from '$components/elements/DataGrid/Cell.svelte';
	import Note from '$components/elements/Note.svelte';
	import Link from '$components/elements/Link.svelte';
	import AllPackages from './AllPackages.svelte';
	import Clipboard from '$components/elements/Clipboard.svelte';
	import PayoutOriginVisualizer from './elements/PayoutOriginVisualizer.svelte';
	import LocationEditModal from './elements/LocationEditModal.svelte';
	import PackageEditModal from './elements/PackageEditModal.svelte';

	const poolUIData = new PoolUIData();
	const poolService = new PoolService();
	const poolAllPackagesManageService = new PoolAllPackagesManageService();

	const handleEditLocation = async () => {
		debugger
		const locations = await poolAllPackagesManageService.loadLocations();
		const location = locations.find((l: iAccountNFTLocation) => l.id === $PoolStore.selectedPackage?.locationID);
		if (location) {
			poolAllPackagesManageService.openEditLocationModal(location);
		}
	};

	const handleEditPackage = async () => {
		if ($PoolStore.selectedPackage) {
			await poolAllPackagesManageService.openEditModal($PoolStore.selectedPackage);
		}
	};

	let isMounted = false;
	let URLView: 'workers' | 'earnings' | 'payments' = 'workers';
	onMount(async () => {
		URLView = getParam('view') || 'workers';
		$PoolUIStore.view = URLView;
		await poolService.parseWatcherInfo();
		await poolService.initDefaultDateRange();
		await poolService.poolPackages(true, true);
		isMounted = true;
		await poolService.init();
	});

	$: totalWorkers = $PoolStore?.selectedPackage?.countAll || 0;
	$: onlineWorkers = $PoolStore?.selectedPackage?.countActive || 0;
	$: partialOnlineWorkers = $PoolStore?.selectedPackage?.countPartial || 0;
	$: downWorkers = $PoolStore?.selectedPackage?.countAll - $PoolStore?.selectedPackage?.countActive - $PoolStore?.selectedPackage?.countPartial || 0;

	const handleRowClick = (item: any) => {
		if ($accountInformation.isLoggedIn && $permissions.backoffice_mining && $permissions.NFTEdit && item?.id) {
			poolService.openAssetDetails(item.id ?? 0);
		} else if (item?.id) {
			poolService.openAssetViewOnlyDetails(item.id ?? 0);
		}
	};

	let tabs: HTMLDivElement | null = null;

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

	const handleAllPackagesManageTabJump = () => {
		$PoolUIStore.view = 'manage';
		tabs?.scrollIntoView({ behavior: 'smooth', block: 'start' });
	};

	const dailyProfitChartCategories = (candles: iBlockchainStatsResult['candles']) => {
		if (!candles?.length) return [];
		const uniqueLabels: string[] = [];
		const seenLabels = new Set<string>();
		candles.forEach((candle) => {
			if (!seenLabels.has(candle.label)) {
				seenLabels.add(candle.label);
				uniqueLabels.push(candle.label);
			}
		});
		return uniqueLabels;
	};

	const dailyProfitChartSeries = (candles: iBlockchainStatsResult['candles']) => {
		const multiCoins: boolean = candles?.some((candle) => candle.coinCode !== candles[0].coinCode);
		if (multiCoins) {
			const uniqueLabels = dailyProfitChartCategories(candles);
			const _candles: Record<string, (number | typeof NaN)[]> = {};

			// Collect all unique coins
			const uniqueCoins = new Set<string>();
			candles?.forEach((candle) => uniqueCoins.add(candle.coinCode));

			// Initialize arrays with NaN for all positions
			uniqueCoins.forEach((coin) => {
				_candles[coin] = new Array(uniqueLabels.length).fill(NaN);
			});

			// Map each candle to its correct position based on label
			candles?.forEach((candle) => {
				const labelIndex = uniqueLabels.indexOf(candle.label);
				if (labelIndex !== -1) {
					_candles[candle.coinCode][labelIndex] = candle.profit;
				}
			});

			return _candles;
		} else {
			return candles?.map((candle) => candle.profit);
		}
	};
	const dailyProfitChartSuffixes = (candles: iBlockchainStatsResult['candles']): string | string[] => {
		if (!candles?.length) return '';
		const multiCoins: boolean = candles.some((candle) => candle.coinCode !== candles[0].coinCode);
		if (multiCoins) {
			const _suffixes = candles.reduce(
				(acc, candle) => {
					if (!acc[candle.coinCode]) {
						acc[candle.coinCode] = candle.pm;
					}
					return acc;
				},
				{} as Record<string, string>
			);
			return Object.values(_suffixes);
		}
		return candles[0]?.pm || '';
	};

	const dailyDifficultyChartSeries = (candles: iBlockchainStatsResult['candles']) => {
		// if (!candles?.length) return [];
		// return candles?.map((candle) => candle.difficulty);
		const multiCoins: boolean = candles?.some((candle) => candle.coinCode !== candles[0].coinCode);
		if (multiCoins) {
			const uniqueLabels = dailyProfitChartCategories(candles);
			const _candles: Record<string, (number | typeof NaN)[]> = {};

			// Collect all unique coins
			const uniqueCoins = new Set<string>();
			candles?.forEach((candle) => uniqueCoins.add(candle.coinCode));

			// Initialize arrays with NaN for all positions
			uniqueCoins.forEach((coin) => {
				_candles[coin] = new Array(uniqueLabels.length).fill(NaN);
			});

			// Map each candle to its correct position based on label
			candles?.forEach((candle) => {
				const labelIndex = uniqueLabels.indexOf(candle.label);
				if (labelIndex !== -1) {
					_candles[candle.coinCode][labelIndex] = candle.difficulty;
				}
			});

			return _candles;
		} else {
			return candles?.map((candle) => candle.difficulty);
		}
	};

	const dailyDifficultyChartSuffixes = (candles: iBlockchainStatsResult['candles']): string | string[] => {
		if (!candles?.length) return '';
		const multiCoins: boolean = candles.some((candle) => candle.coinCode !== candles[0].coinCode);
		if (multiCoins) {
			const _suffixes = candles.reduce(
				(acc, candle) => {
					if (!acc[candle.coinCode]) {
						acc[candle.coinCode] = candle.dm;
					}
					return acc;
				},
				{} as Record<string, string>
			);
			return Object.values(_suffixes);
		}
		return candles[0]?.dm || '';
	};

	let payouts_dailyIncomeChartType: number = 0;

	$: filteredPayouts =
		($PoolUIStore.payoutsCustomRangeDays,
		$PoolUIStore.payoutsCustomStartDate,
		$PoolUIStore.payoutsCustomEndDate,
		$PoolUIStore.payoutsIsCustomSelected,
		poolService.filterPayoutsByTimeRange($PoolStore.payouts));
</script>

<div class="flex h-full w-full! flex-col p-0 md:p-3">
	{#if isMounted}
		<div class="flex w-full! flex-col px-3 pt-3 pb-1 md:p-0">
			<div class="bg-frame ss b-r mb-0 flex w-full! flex-col items-end gap-0 p-3 md:mb-4 md:flex-row md:gap-5">
				{#if $accountInformation.isLoggedIn}
					<div class="mb-3 flex w-full flex-row items-end gap-1 md:mb-0 md:w-auto">
						{#if $PoolAllPackagesUIStore.clientItems.length > 2}
							<Dropdown
								label="Clients"
								size="sm"
								className="me-1"
								minWidth={150}
								items={$PoolAllPackagesUIStore.clientItems}
								bind:selectedValue={$PoolAllPackagesUIStore.selectedClientID}
								on:select={() => poolService.selectClient($PoolAllPackagesUIStore.selectedClientID)}
							/>
						{/if}
						<div class="flex flex-1 flex-col md:flex-initial">
							<Label text="Package *" className="fs80" />
							{#if $PoolUIStore.loadingPackagesInit}
								<ContentLoader width={$device.desktop ? 170 : '100%'} height={38} />
							{:else}
								<Dropdown
									width={$device.desktop ? 170 : undefined}
									dropdownMinWidth={$device.desktop ? 500 : 320}
									required
									search
									size="sm"
									forceDefault={$PoolStore.poolPackages?.packages?.length > 1 ? [{ name: 'All Packages', id: 0 }] : []}
									items={$PoolStore.poolPackages?.packages ?? []}
									bind:selectedValue={$PoolStore.selectedPackageID}
									itemsConstructor="text:name, value:id"
									on:select={() => poolService.init()}
								>
									<div slot="dropdownItem" let:item>
										{#if item}
											<div class="flex w-full! flex-row items-center gap-2 py-1">
												<div class="flex flex-1 flex-col gap-1">
													<span class="fs100 lh-sm">
														{item.name}
													</span>
													{#if item.id > 0}
														<span class="fs75 t-5">Location: {item.location} | {item.algorithm} </span>
													{/if}
												</div>
												<div class="fs90 hidden flex-row gap-2 md:flex" style="width:200px;">
													{#if item.id > 0}
														<div class="lh-sm flex flex-1 flex-col items-center gap-1">
															<span class="text-default">{item.countAll}</span>
															<span class="fs70 text-muted t-4">Workers</span>
														</div>
														<div class="lh-sm flex flex-1 flex-col items-center gap-1">
															<span class="text-default">{item.countActive}</span>
															<span class="fs70 text-muted t-4">Active</span>
														</div>
														<div class="lh-sm flex flex-1 flex-col items-center gap-1">
															<span class={item.countPartial > 0 ? 'text-warning' : 'text-default'}>{item.countPartial}</span>
															<span class="fs70 text-muted t-4">Partial</span>
														</div>
														<div class="lh-sm flex flex-1 flex-col items-center gap-1">
															<span class={item.countAll - item.countActive - item.countPartial > 0 ? 'text-danger' : 'text-default'}>{item.countAll - item.countActive - item.countPartial}</span>
															<span class="fs70 text-muted t-4">Down</span>
														</div>
													{/if}
												</div>
											</div>
										{/if}
									</div>
								</Dropdown>
							{/if}
						</div>
						{#if $PoolStore.selectedPackageID && $permissions.isLoggedIn && ($permissions.wallets || $permissions.payment) && !$PoolStore.watcher && $PoolStore.poolPackages?.packages?.length}
							<Button text="Manage" icon="outline/wand" iconSize={12} size="sm" kind="default" className="fs80 px-3" onClick={handleManageTabJump} />
						{:else if !$PoolStore.selectedPackageID && $PoolStore.poolPackages?.packages?.length && $permissions.isLoggedIn && !$PoolStore.watcher && $PoolStore.mode === 0}
							<Button text="Manage" icon="outline/wand" iconSize={12} size="sm" kind="default" className="fs80 px-3" onClick={handleAllPackagesManageTabJump} />
						{/if}
					</div>
				{/if}
				{#if $PoolStore.selectedPackageID && $PoolStore.poolPackages?.packages?.length}
					{#if $accountInformation.isLoggedIn}
						<div class="separator-vertical hidden md:block" style="height:38px;"></div>
					{/if}
					<div class="ms-auto flex w-full! flex-col self-end overflow-x-auto">
						<!-- <Label text="Hashrate" className="fs80" /> -->
						<div class="flex w-full! flex-row gap-3 md:gap-2">
							<div class="min-w-[70px] flex-shrink-0 md:min-w-0 md:flex-1" style="max-width:180px;">
								<span class="fs85 md:fs100 t-6 lh-sm">
									{#if $PoolUIStore.loadingPackages}
										<ContentLoader width={70} height={14} />
									{:else}
										{totalWorkers}
									{/if}
								</span>
								<Label text="Total Workers" className="fs70 md:fs75 m0 nowrap" />
							</div>

							<div class="min-w-[90px] flex-shrink-0 md:min-w-0 md:flex-1" style="max-width:180px;">
								<span class="fs85 md:fs100 t-6 lh-sm">
									{#if $PoolUIStore.loadingPackages}
										<ContentLoader width={70} height={14} />
									{:else}
										{Number($PoolStore.selectedPackage?.currentHashrate).toFixed(2)} {$PoolStore.selectedPackage?.hashratePresentation}H/s
									{/if}
								</span>
								<Label text="Current Hashrate" className="fs70 md:fs75 m0 nowrap" />
							</div>
							<div class="min-w-[90px] flex-shrink-0 md:min-w-0 md:flex-1" style="max-width:180px;">
								<span class="fs85 md:fs100 t-6 lh-sm">
									{#if $PoolUIStore.loadingPackages}
										<ContentLoader width={70} height={14} />
									{:else}
										{Number($PoolStore.selectedPackage?.hourHashrate).toFixed(2)} {$PoolStore.selectedPackage?.hashratePresentation}H/s
									{/if}
								</span>
								<Label text="1H Hashrate" className="fs70 md:fs75 m0 nowrap" />
							</div>

							<div class="hidden min-w-[90px] flex-shrink-0 sm:block md:min-w-0 md:flex-1" style="max-width:180px;">
								<span class="fs85 md:fs100 t-6 lh-sm">
									{#if $PoolUIStore.loadingPackages}
										<ContentLoader width={70} height={14} />
									{:else}
										{Number($PoolStore.selectedPackage?.dailyHashrate).toFixed(2)} {$PoolStore.selectedPackage?.hashratePresentation}H/s
									{/if}
								</span>
								<Label text="1D Hashrate" className="fs70 md:fs75 m0 nowrap" />
							</div>
							<div class="hidden flex-1 xl:block" style="max-width:180px;">
								<span class="fs90 t-6 lh-sm nowrap">
									{#if $PoolUIStore.loadingPackages}
										<ContentLoader width={70} height={14} />
									{:else}
										{$PoolStore.selectedPackage?.algorithm ?? '--'}
									{/if}
								</span>
								<Label text="Algorithm" className="fs70 md:fs75 m0 nowrap" />
							</div>

							<div class="hidden flex-1 lg:block" style="max-width:180px;">
								<span class="fs90 t-6 lh-sm nowrap">
									{#if $PoolUIStore.loadingPackages}
										<ContentLoader width={70} height={14} />
									{:else}
										{$PoolStore.selectedPackage?.currentPool && $PoolStore.selectedPackage?.currentPool > 0 ? eNftContractType[$PoolStore.selectedPackage?.currentPool] : '--'}
									{/if}
								</span>
								<Label text="Pool" className="fs70 md:fs75 m0 nowrap" />
							</div>
						</div>
					</div>
				{:else if $PoolStore.selectedPackageID === 0}
					<div class="separator-vertical hidden md:block" style="height:38px;"></div>
					<div class="ms-auto flex w-full! flex-col self-end overflow-x-auto">
						<div class="flex w-full! flex-row gap-3 md:gap-2">
							<div class="min-w-[80px] flex-shrink-0 md:min-w-0 md:flex-1" style="max-width:180px;">
								<span class="fs85 md:fs100 t-6 lh-sm">
									{#if $PoolUIStore.loadingPackages}
										<ContentLoader width={70} height={14} />
									{:else}
										{$PoolAllPackagesStore.totalsCurrent.avgProduction.toFixed(1)}%
									{/if}
								</span>
								<Label text="Miners Performance" className="fs70 md:fs75 m0 nowrap" />
							</div>

							<div class="min-w-[60px] flex-shrink-0 md:min-w-0 md:flex-1" style="max-width:180px;">
								<span class="fs85 md:fs100 t-6 lh-sm">
									{#if $PoolUIStore.loadingPackages}
										<ContentLoader width={70} height={14} />
									{:else}
										{FormatString.Number($PoolAllPackagesStore.totalsCurrent.totalPackages)}
									{/if}
								</span>
								<Label text="Total Packages" className="fs70 md:fs75 m0 nowrap" />
							</div>

							<div class="hidden min-w-[70px] flex-shrink-0 sm:block md:min-w-0 md:flex-1" style="max-width:180px;">
								<span class="fs85 md:fs100 t-6 lh-sm">
									{#if $PoolUIStore.loadingPackages}
										<ContentLoader width={70} height={14} />
									{:else}
										{FormatString.Energy($PoolAllPackagesStore.totalsCurrent.totalKwh, 2, 'K')}
									{/if}
								</span>
								<Label text="Total Power Usage" className="fs70 md:fs75 m0 nowrap" />
							</div>

							<div class="min-w-[60px] flex-shrink-0 md:min-w-0 md:flex-1" style="max-width:180px;">
								<span class="fs85 md:fs100 t-6 lh-sm">
									{#if $PoolUIStore.loadingPackages}
										<ContentLoader width={70} height={14} />
									{:else}
										{FormatString.Number($PoolAllPackagesStore.totalsCurrent.workers.total)}
									{/if}
								</span>
								<Label text="Total Workers" className="fs70 md:fs75 m0 nowrap" />
							</div>

							<div class="min-w-[80px] flex-shrink-0 md:min-w-0 md:flex-1" style="max-width:180px;">
								<span class="fs85 md:fs100 t-6 lh-sm">
									{#if $PoolUIStore.loadingPackages}
										<ContentLoader width={70} height={14} />
									{:else}
										{FormatString.NumberToHashrate($PoolAllPackagesStore.totalsCurrent.avgHashrate, $PoolAllPackagesStore.totalsCurrent.unit, 2)}
									{/if}
								</span>
								<Label text="Hashrate (Avg)" className="fs70 md:fs75 m0 nowrap" />
							</div>
						</div>
					</div>
				{/if}
			</div>
		</div>
		{#if $PoolStore.poolPackages?.packages?.length}
			{#if $PoolStore.selectedPackageID}
				<div class="flex w-full! flex-col px-3 py-1 md:p-0">
					<div class="mb-4 flex flex-col-reverse gap-2 md:flex-row md:gap-6">
						<div class="flex w-full! flex-col gap-0 md:gap-6">
							<div class="bg-frame ss b-r flex w-full! flex-1 flex-col">
								<div class="flex w-full! flex-col gap-2 p-2 md:p-3">
									<div class="mb-1 flex w-full! flex-row items-center justify-between gap-2">
										<span class="fs100 md:fs110 t-6">Hashrate</span>
										<div>
											<ToggleButton
												nav
												size={$device.desktop ? 'sm' : 'xs'}
												items={[
													{ text: 'Hourly', value: eGetNFTStatsType.Hourly },
													{ text: 'Daily', value: eGetNFTStatsType.Daily }
												]}
												bind:selectedValue={$PoolStore.nftStatsType}
												on:select={() => poolService.chartReload()}
											/>
										</div>
									</div>
									{#if $PoolUIStore.loadingPackages || $PoolUIStore.loadingNftStats}
										<ChartLoader height={$device.desktop ? 262 : 200} />
									{:else}
										{#key $PoolUIStore.nftStatsKey}
											<div class="relative mt-0 flex w-full lg:-mt-11">
												<Charts
													id="miningpooldash-01"
													height={$device.desktop ? 282 : 220}
													width="100%"
													borderColors={['#040b27de', '#2563eb', '#ff9d00e3']}
													responsive={true}
													showXScale={false}
													showGrid={true}
													suggestedMin={0}
													suggestedMax={[5, undefined, Math.max(($PoolStore.nftStats?.kWUsed ?? []).length ? Math.max(...$PoolStore.nftStats.kWUsed) * 1.6 : 0)]}
													showCheckboxes={false}
													showLegend="top"
													legendPadding={{ bottom: 20 }}
													series={{ 'Reject Rate': $PoolStore.nftStats?.rejectRateData, Hashrate: $PoolStore.nftStats?.hashrateData, 'Kw Used': $PoolStore.nftStats?.kWUsed ?? [] }}
													categories={$PoolStore.nftStats?.categories}
													seriesDisplayFormat={['percentage', 'number', 'number']}
													suggestedMaxZoom={[false, true]}
													seriesDisplayFormatSuffix={['%', `${$PoolStore.nftStats?.hashratePresentation}H/s`, 'Kw']}
													lineOptions={{
														scales: {
															y0: {
																ticks: {
																	display: false
																},
																grid: {
																	display: false
																}
															}
														}
													}}
												/>
											</div>
										{/key}
									{/if}
								</div>
							</div>
						</div>
						<div id="poolDash_WE_panel" class="flex w-full! flex-col items-start gap-2 md:gap-6">
							<div class="bg-frame ss b-r flex w-full! flex-col gap-1 p-2 md:p-3">
								<div class="mt-1 mb-2 flex flex-row items-center gap-1 md:mt-2">
									<span class="fs85 md:fs90 t-6 lh-1">Workers Status</span>
									<!-- {#if $PoolUIStore.loadingPackages}
							<ContentLoader width={40} height={12} />
						{:else}
							<span class="fs100 t-6 lh-1">{totalWorkers}</span>
						{/if} -->
								</div>
								<div class="workerStatusBarContainer br-100 c-p flex w-full!" style="height: 20px;">
									{#if $PoolUIStore.loadingPackages}
										<span class="workerStatusBar relative flex h-full! w-full! flex-col items-center">
											<ContentLoader width="100%" height={8} className="my-auto" />
										</span>
									{:else}
										{#if onlineWorkers > 0}
											<div
												class="workerStatusBar relative flex h-full! flex-col items-center"
												data-tip="Online {onlineWorkers}"
												style="width: {(onlineWorkers / totalWorkers) * 100}%;"
												use:hover={{ enabled: true, delayIn: 0, delayOut: 0 }}
											>
												<div class="bg-success my-auto w-full!" style="height:5px;"></div>
											</div>
										{/if}
										{#if partialOnlineWorkers > 0}
											<div
												class="workerStatusBar relative flex h-full! flex-col items-center"
												data-tip="Offline {downWorkers}"
												style="width: {(downWorkers / totalWorkers) * 100}%; "
												use:hover={{ enabled: true, delayIn: 0, delayOut: 0 }}
											>
												<div class="bg-warning my-auto w-full!" style=" height:5px; opacity: 0.5;"></div>
											</div>
										{/if}
										{#if downWorkers > 0}
											<div
												class="workerStatusBar relative flex h-full! flex-col items-center"
												data-tip="Down {downWorkers}"
												style="width: {(downWorkers / totalWorkers) * 100}%; "
												use:hover={{ enabled: true, delayIn: 0, delayOut: 0 }}
											>
												<div class="bg-danger my-auto w-full!" style=" height:5px;"></div>
											</div>
										{/if}
									{/if}
								</div>
								<div class="fs90 flex flex-row gap-1">
									<span class="fs90 t-5 h-default c-p br-100 flex flex-1 flex-row items-center justify-center gap-1 py-1">
										{#if $PoolUIStore.loadingPackages}
											<ContentLoader width={60} height={17} className="my-auto" />
										{:else}
											<span class="bg-success br-100" style="width:8px;height:8px;"></span>
											<span class="">Online: {onlineWorkers}</span>
										{/if}
									</span>
									<span class="fs90 t-5 h-default c-p br-100 flex flex-1 flex-row items-center justify-center gap-1 py-1">
										{#if $PoolUIStore.loadingPackages}
											<ContentLoader width={60} height={17} className="my-auto" />
										{:else}
											<span class="bg-warning br-100" style="width:8px;height:8px;"></span>
											<span>Partial: {partialOnlineWorkers}</span>
										{/if}
									</span>

									<span class="fs90 t-5 h-default c-p br-100 flex flex-1 flex-row items-center justify-center gap-1 py-1">
										{#if $PoolUIStore.loadingPackages}
											<ContentLoader width={60} height={17} className="my-auto" />
										{:else}
											<span class="bg-danger br-100" style="width:8px;height:8px;"></span>
											<span>Inactive: {downWorkers}</span>
										{/if}
									</span>
								</div>
							</div>

							<div class="bg-frame ss b-r flex w-full! flex-col gap-4 p-2 md:gap-6 md:p-3">
								<div class="flex flex-row items-center justify-between gap-2">
									<h6 class="m0 p0 lh-1 fs90 md:fs100">Balances</h6>
								</div>

								{#if $PoolUIStore.loadingPackages}
									<GridLoader columns={3} rows={5} height="130px" />
								{:else}
									<Grid
										className="mb-0 m0 fs85 md:fs90"
										height={$device.desktop ? 130 : 110}
										stickyHeader
										items={$PoolStore.selectedPackage?.coinCodes ?? []}
										headerItems={poolUIData.earningsQuickViewTableHeaders}
										allowHorizontalScroll={true}
										zeroValues={false}
									>
										<div slot="customCell" let:item let:header>
											{#if header?.customCellID === 'balance'}
												<span class="fs90 db lh-1"
													>{FormatString.Number(item.balance) ?? 0}
													{#if item.balanceFiat > 0}
														<span class="text-neutral db lh-sm fs90 w-full!">≈{FormatString.Currency(item.balanceFiat)}</span>
													{/if}
												</span>
											{/if}
											{#if header?.customCellID === 'earning30coin'}
												<span class="fs90 db lh-1"
													>{FormatString.Number(item.earning30coin) ?? 0}
													{#if item.earning30fiat > 0}
														<span class="text-neutral db lh-sm fs90 w-full!">≈{FormatString.Currency(item.earning30fiat)}</span>
													{/if}
												</span>
											{/if}
										</div>
									</Grid>
								{/if}
							</div>
						</div>
					</div>
				</div>
				<div bind:this={tabs} class="mt-4 flex w-full! flex-col gap-0 md:mt-2">
					<div class="z2 relative flex flex-col items-start justify-start gap-1">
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
									name: 'manage',
									visibility: $permissions.isLoggedIn && ($permissions.wallets || $permissions.payment) && !$PoolStore.watcher ,
									icon: $device.desktop ? 'outline/wand' : undefined,
									iconSize: 12,
									classNames: $device.desktop ? 'ms-auto' : ''
								}
							]}
							bind:activeComponent={$PoolUIStore.view}
							bind:_activeInternal={$PoolUIStore.view}
							on:select={() => poolService.viewInit(true, { tabSwitch: true })}
						/>
					</div>
					<div class="z1 relative mt-2 flex w-full! flex-1 flex-col p-2 md:px-0" class:ps-2={$PoolStore.watcher && $device.desktop} style="min-height:80vh;">
						{#if $PoolUIStore.view === 'workers'}
							{#if $PoolUIStore.loadingAssets}
								<GridLoader rows={30} />
							{:else}
								<GridVirtualUnframed
									search
									headerItems={$PoolStore.watcher ? poolUIData.WATCHER_workersTableHeaders : poolUIData.workersTableHeaders}
									showCheckboxes={false}
									enableReordering={false}
									showActionsColumn={false}
									enableResizing={false}
									showGridLines={false}
									items={viewingAssets || $PoolStore.assets?.assets || []}
									customCellComponent={WorkersGridCellItem}
									customCellValueKey="id"
									customCellData={{ poolMode: true }}
									rowClick={(item) => ($PoolStore.watcher ? undefined : handleRowClick(item))}
									tableClassName="bg-frame ss b-r"
									toolbarClassName="flex-col items-stretch gap-2 md:flex-row md:items-end"
									toolBarSearchWrapperClassName="flex flex-row gap-2"
								>
									<div slot="toolbar-left">
										<div class="flex w-full! flex-col items-start gap-2 md:w-auto md:flex-row md:items-center">
											<div class="w-full! md:w-auto">
												<ToggleButton
													nav
													size="sm"
													className="w-full! md:w-auto"
													buttonClass="fs75 md:fs85"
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
											</div>

											<div class="grid w-full! grid-cols-2 gap-2 md:flex md:w-auto md:grid-cols-none md:flex-row md:gap-2">
												<Checkbox
													className="w-full!"
													pill
													size="xs"
													text="High Reject Rate"
													name="highRejectRate"
													bind:value={$PoolStore.assetsFilters.highRejectRate}
													on:change={() => handleAssets()}
												/>
												<Checkbox
													className="w-full!"
													pill
													size="xs"
													text="High Reconnects"
													name="highReconnects"
													bind:value={$PoolStore.assetsFilters.highReconnects}
													on:change={() => handleAssets()}
												/>
											</div>
										</div>
									</div>
									<div slot="toolbar-search-right">
										{#if !$PoolStore.watcher}
											<div class="flex w-full! justify-end md:w-auto">
												<Button text="Export" icon="outline/file-download" iconSize={9} size="xs" kind="default" className="" onClick={() => poolService.exportAssets('workers')} />
											</div>
										{/if}
									</div>
									<div slot="customCell" let:item let:header>
										{#if item}
											{#if header?.customCellID === 'lastShare'}
												<div class="flex flex-col">
													{#if item?.lastShare.startsWith('000')}
														<span class="lh-1">--</span>
													{:else if !String(item?.lastShare).startsWith('000')}
														<span class="lh-1">{FormatString.DateWithTime(item?.lastShare)}</span>
														{#if item?.lastShare && !String(item?.lastShare).startsWith('000') && Dates.HoursAgo(item?.lastShare) > 1.5}
															<span class="fs85 lh-sm text-danger">{Dates.TimeAgo(item?.lastShare)}</span>
														{/if}
													{/if}
												</div>
											{:else if header?.customCellID === 'currentHashrate'}
												<div class="fs85 flex flex-row items-center gap-1">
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
												<div class="fs85 flex flex-col">
													<span
														class="lh-1 {item?.reconnects > 3 && item?.reconnects <= 4
															? 'bg-warning b-r t-6 bg-warning-text px-1 py-1 text-center'
															: item?.reconnects > 4
																? 'bg-danger b-r t-6 bg-danger-text px-1 py-1 text-center'
																: ''}  "
														style="min-width:30px;">{item?.reconnects}</span
													>
												</div>
											{/if}
										{/if}
									</div>
								</GridVirtualUnframed>
							{/if}
						{:else if $PoolUIStore.view === 'earnings'}
							{#if $accountInformation.isLoggedIn && !$PoolStore.watcher}
								<div class="mb-2 flex w-full! flex-row flex-wrap items-center gap-2">
									<ToggleButton
										pill
										kind="default"
										size="xs"
										forceInitialRun={false}
										items={[{ text: 'All Coins', value: 'all' }]}
										bind:selectedValue={$PoolStore.filterCoinCode}
										on:select={() => poolService.viewInit(true)}
									/>
									<ToggleButton
										pill
										kind="default"
										coins
										size="xs"
										forceInitialRun={false}
										items={$PoolStore.selectedPackage?.coinCodes?.map((coin) => ({ text: coin.coinCode, value: coin.coinCode })) || []}
										bind:selectedValue={$PoolStore.filterCoinCode}
										on:select={() => poolService.viewInit(true)}
									/>
									<DaysSelect
										range={[7, 30, 90]}
										bind:customStartDate={$PoolUIStore.earningsCustomStartDate}
										bind:customEndDate={$PoolUIStore.earningsCustomEndDate}
										bind:isCustomSelected={$PoolUIStore.earningsIsCustomSelected}
										selectedValue={$PoolUIStore.earningsCustomRangeDays}
										bind:rangeDays={$PoolUIStore.earningsCustomRangeDays}
										className="ms-auto"
										on:select={() => poolService.setEarningsTimeRange()}
									/>
								</div>
								{#if $PoolUIStore.loadingAssets}
									<ChartLoader height={$device.desktop ? 240 : 200} />
								{:else}
									<div class="bg-frame ss b-r mb-2 flex w-full! flex-col gap-6 p-2 pt-2! md:flex-row md:gap-12 md:p-3 md:pt-3!">
										{#key $PoolUIStore.blockchainStatsKey}
											<div class="flex flex-1 flex-col gap-4 md:gap-6">
												<Label text="Daily Profit" className="fs90 m-0! p-0!" />
												<Charts
													id="miningpooldash-02"
													height={$device.desktop ? 220 : 180}
													width="100%"
													dataColors="primaryBigMonochromeOther"
													responsive={true}
													showXScale={false}
													singleScale
													showCheckboxes
													series={dailyProfitChartSeries($PoolStore.blockchainStats?.candles)}
													categories={dailyProfitChartCategories($PoolStore.blockchainStats?.candles)}
													seriesDisplayFormat="currency"
													seriesDisplayFormatSuffix={dailyProfitChartSuffixes($PoolStore.blockchainStats?.candles)}
												/>
											</div>
											<div class="flex flex-1 flex-col gap-4 md:gap-6">
												<div class="flex flex-row items-center justify-between gap-1">
													<Label text="Difficulty" className="fs90 m-0! p-0!" />
													{#if $PoolStore.filterCoinCode !== 'all'}
														<span class="fs75 md:fs90 t-5">
															Current Difficulty: {Number($PoolStore.blockchainStats?.candles?.[$PoolStore.blockchainStats?.candles?.length - 1]?.difficulty).toFixed(2) ?? 0}
															{$PoolStore.blockchainStats?.candles?.[0]?.dm ?? 'G'}
														</span>
													{/if}
												</div>
												<Charts
													id="miningpooldash-03"
													height={$device.desktop ? 220 : 180}
													width="100%"
													dataColors="primaryBigMonochromeOther"
													responsive={true}
													showXScale={false}
													singleScale
													showCheckboxes
													series={dailyDifficultyChartSeries($PoolStore.blockchainStats?.candles)}
													categories={dailyProfitChartCategories($PoolStore.blockchainStats?.candles)}
													seriesDisplayFormat="number"
													seriesDisplayFormatSuffix={dailyDifficultyChartSuffixes($PoolStore.blockchainStats?.candles)}
												/>
											</div>
										{/key}
									</div>
								{/if}
							{/if}

							{#if $PoolUIStore.loadingAssets}
								<GridLoader rows={15} />
							{:else}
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
									<div slot="toolbar-left">
										{#if $PoolStore.watcher}
											<div class="flex w-full! flex-row flex-wrap items-center gap-2">
												<ToggleButton
													pill
													kind="default"
													size="xs"
													forceInitialRun={false}
													items={[{ text: 'All Coins', value: 'all' }]}
													bind:selectedValue={$PoolStore.filterCoinCode}
													on:select={() => poolService.viewInit(true)}
												/>
												<ToggleButton
													pill
													kind="default"
													coins
													size="xs"
													forceInitialRun={false}
													items={$PoolStore.selectedPackage?.coinCodes?.map((coin) => ({ text: coin.coinCode, value: coin.coinCode })) || []}
													bind:selectedValue={$PoolStore.filterCoinCode}
													on:select={() => poolService.viewInit(true)}
												/>
												<DaysSelect
													range={[7, 30, 90]}
													bind:customStartDate={$PoolUIStore.earningsCustomStartDate}
													bind:customEndDate={$PoolUIStore.earningsCustomEndDate}
													bind:isCustomSelected={$PoolUIStore.earningsIsCustomSelected}
													selectedValue={$PoolUIStore.earningsCustomRangeDays}
													bind:rangeDays={$PoolUIStore.earningsCustomRangeDays}
													className="ms-auto"
													on:select={() => poolService.setEarningsTimeRange()}
												/>
											</div>
										{/if}
									</div>
									<div slot="toolbar-search-right">
										{#if !$PoolStore.watcher}
											<Button text="Export" icon="outline/file-download" iconSize={9} size="xs" kind="default" className="" onClick={() => poolService.exportAssets('earnings')} />
										{/if}
									</div>
									<div slot="customCell" let:item let:header>
										{#if header?.customCellID === 'poolTypeID'}
											<span class="">{eNftContractType[item.poolTypeID] ?? 'Unknown Pool'}</span>
										{/if}
									</div>
								</GridVirtualUnframed>
							{/if}
						{:else if $PoolUIStore.view === 'payments'}
							<div class="mb-3 flex w-full! flex-row flex-wrap items-center gap-1 md:mb-2">
								<ToggleButton
									pill
									kind="default"
									size="xs"
									forceInitialRun={false}
									items={[{ text: 'All Coins', value: 'all' }]}
									bind:selectedValue={$PoolStore.filterCoinCode}
									on:select={() => poolService.viewInit(true)}
								/>
								<ToggleButton
									pill
									kind="default"
									coins
									size="xs"
									forceInitialRun={false}
									items={$PoolStore.selectedPackage?.coinCodes?.map((coin) => ({ text: coin.coinCode, value: coin.coinCode })) || []}
									bind:selectedValue={$PoolStore.filterCoinCode}
									on:select={() => poolService.viewInit(true)}
								/>

								<DaysSelect
									range={[7, 30, 90]}
									bind:customStartDate={$PoolUIStore.payoutsCustomStartDate}
									bind:customEndDate={$PoolUIStore.payoutsCustomEndDate}
									bind:isCustomSelected={$PoolUIStore.payoutsIsCustomSelected}
									selectedValue={$PoolUIStore.payoutsCustomRangeDays}
									bind:rangeDays={$PoolUIStore.payoutsCustomRangeDays}
									className="ms-auto"
									on:select={() => poolService.setPayoutsTimeRange()}
								/>
							</div>

							{#if $PoolUIStore.loadingAssets}
								<div class="bg-frame ss b-r mb-3 flex w-full! flex-col items-start p-3 md:mb-2">
									<ChartLoader height={$device.desktop ? 240 : 200} />
								</div>
							{:else}
								<div class="bg-frame ss b-r mb-3 flex w-full! flex-col items-start md:mb-2">
									<div class="bb-1 b-light flex w-full! flex-col items-start justify-between gap-4 p-3 md:flex-row md:items-center md:gap-6">
										<div class="flex flex-row items-center gap-6">
											<div class="lh-1 flex flex-col gap-1">
												<span class="fs90 md:fs100 t-6">
													{#if $PoolStore.filterCoinCode === 'all'}
														{FormatString.Currency($PoolStore.selectedPackage?.coinCodes?.reduce((acc, coin) => acc + coin.earning30fiat, 0) ?? 0) ?? 0}
													{:else}
														{FormatString.Number($PoolStore.selectedPackage?.coinCodes?.find((coin) => coin.coinCode === $PoolStore.filterCoinCode)?.earning30coin ?? 0) ?? 0}
														{$PoolStore.filterCoinCode}
													{/if}

													{#if $PoolStore.selectedPackage?.coinCodes?.find((coin) => coin.coinCode === $PoolStore.filterCoinCode)?.earning30coin}
														<span class="text-neutral t-4">
															{FormatString.Currency($PoolStore.selectedPackage?.coinCodes?.find((coin) => coin.coinCode === $PoolStore.filterCoinCode)?.earning30fiat ?? 0, { approximate: true })}
														</span>
													{/if}
												</span>
												<Label text="30D Earnings" className="fs80 md:fs90" />
											</div>
											<div class="lh-1 flex flex-col gap-1">
												<span class="fs85 md:fs90 t-6">
													{#if $PoolStore.filterCoinCode === 'all'}
														{FormatString.Currency($PoolStore.selectedPackage?.coinCodes?.reduce((acc, coin) => acc + coin.earningLifefiat, 0) ?? 0) ?? 0}
													{:else}
														{FormatString.Number($PoolStore.selectedPackage?.coinCodes?.find((coin) => coin.coinCode === $PoolStore.filterCoinCode)?.earningLifecoin ?? 0) ?? 0}
														{$PoolStore.filterCoinCode}
													{/if}
													{#if $PoolStore.selectedPackage?.coinCodes?.find((coin) => coin.coinCode === $PoolStore.filterCoinCode)?.earningLifecoin}
														<span class="text-neutral t-4">
															{FormatString.Currency($PoolStore.selectedPackage?.coinCodes?.find((coin) => coin.coinCode === $PoolStore.filterCoinCode)?.earningLifefiat ?? 0, { approximate: true })}
														</span>
													{/if}
												</span>
												<Label text="Lifetime Earnings" className="fs80 md:fs90" />
											</div>
										</div>

										<div class="flex w-full flex-row items-center gap-2 md:w-auto">
											{#if !$PoolStore.watcher}
												<Button
													icon="outline/file-download"
													text="Export Charts"
													iconSize={10}
													size={$device.desktop ? 'xs' : 'xs'}
													kind="default"
													className="fs75 h-a "
													onClick={() => poolService.exportCharts()}
												/>
											{/if}
										</div>
									</div>

									<div class="flex w-full! flex-col gap-4 p-3 md:flex-row md:gap-12">
										{#key `${$PoolUIStore.payoutsKey}-${$PoolUIStore.payoutsTimeRangeChangeKey}`}
											<div class="flex w-full flex-1 flex-col gap-4 md:flex-row md:gap-6">
												<div class="flex flex-1 flex-col gap-2">
													<div class="flex w-full flex-row items-center justify-between gap-2">
														<span class="fs85 t-5 text-neutral md:fs90">Daily Income</span>
														<ToggleButton
															nav
															kind="default"
															size={$device.desktop ? 'xs' : 'xs'}
															buttonClass="fs70"
															className="ms-auto w-auto!"
															items={[
																{ text: 'Profit', value: 0 },
																{ text: 'Breakdown', value: 1 }
															]}
															bind:selectedValue={payouts_dailyIncomeChartType}
														/>
													</div>

													{#if payouts_dailyIncomeChartType === 0}
														<Charts
															id="miningpooldash-04"
															height={$device.desktop ? 220 : 160}
															width="100%"
															responsive={true}
															showXScale={false}
															showLegend={false}
															singleScale={true}
															series={{
																Profit: filteredPayouts?.candles?.map((candle) => candle.totalFiatNET)
															}}
															categories={filteredPayouts?.candles?.map((candle) => candle.label)}
															seriesDisplayFormat={['currency']}
															seriesDisplayFormatPrefix={['$']}
															borderColors={['profit']}
														/>
													{:else}
														<Charts
															id="miningpooldash-05"
															height={$device.desktop ? 220 : 160}
															width="100%"
															responsive={true}
															showXScale={false}
															showLegend={false}
															singleScale={true}
															series={{
																Income_bar: filteredPayouts?.candles?.map((candle) => candle.totalFiatGross),
																Expense_bar: filteredPayouts?.candles?.map((candle) => candle.totalFiatCost)
															}}
															categories={filteredPayouts?.candles?.map((candle) => candle.label)}
															seriesDisplayFormat={['currency', 'currency']}
															seriesDisplayFormatPrefix={['$', '$']}
															borderColors={['#0e7fffa1', '#FFC908A5']}
														/>
													{/if}
												</div>
												<div class="flex flex-1 flex-col gap-2">
													<span class="fs85 t-5 text-neutral md:fs90">Daily Coin per {filteredPayouts?.unit ?? 'G'}</span>
													<Charts
														id="miningpooldash-06"
														height={$device.desktop ? 220 : 160}
														width="100%"
														responsive={true}
														showXScale={false}
														showLegend={false}
														singleScale={false}
														series={{
															...($PoolStore.filterCoinCode !== 'all' ? { [`Coin per ${filteredPayouts?.unit ?? 'G'}`]: filteredPayouts?.candles?.map((candle) => candle.coinPerU) } : {}),
															[`Fiat per ${filteredPayouts?.unit ?? 'G'}`]: filteredPayouts?.candles?.map((candle) => candle.fiatPerU)
														}}
														categories={filteredPayouts?.candles?.map((candle) => candle.label)}
														seriesDisplayFormat={['number', 'currency']}
														seriesDisplayFormatPrefix={['', '$']}
													/>
												</div>
											</div>
										{/key}
									</div>
								</div>
							{/if}

							{#if $PoolUIStore.loadingAssets}
								<GridLoader rows={15} />
							{:else}
								<GridVirtualUnframed
									search
									headerItems={poolUIData.paymentsTableHeaders}
									showCheckboxes={false}
									enableReordering={false}
									showActionsColumn={false}
									enableResizing={false}
									showGridLines={false}
									items={filteredPayouts?.payouts ?? []}
									tableClassName="bg-frame ss b-r"
									itemRowClassName="fs90"
									rowClick={(item) => ($PoolStore.watcher ? undefined : poolService.getPoolPayoutOrigin(item))}
								>
									<div slot="toolbar-search-right">
										{#if !$PoolStore.watcher}
											<Button text="Export" icon="outline/file-download" iconSize={9} size="xs" kind="default" className="" onClick={() => poolService.exportAssets('payments')} />
										{/if}
									</div>

									<div slot="customCell" let:item let:header>
										{#if header?.customCellID === 'poolTypeID'}
											<span class="">{eNftContractType[item.poolTypeID] ?? 'Unknown Pool'}</span>
										{/if}
									</div>
								</GridVirtualUnframed>
							{/if}
						{:else if $PoolUIStore.view === 'manage' && $permissions.isLoggedIn && !$PoolStore.watcher}
							<div class="mt-2 flex flex-col gap-4 md:gap-6">
								<div class="row">
									<div class="col-lg-5 col-xl-4 col-12 mb-4 flex flex-col gap-2 md:mb-0">
										<h7>Information</h7>
										<Grid className="ss bg-frame b-r b-1 b-light fs85 md:fs90 w-full! m0 p0">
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
													<div class="flex items-center gap-2">
														<span>{$PoolStore.selectedPackage.location}</span>
														{#if $permissions.backoffice_mining && $PoolStore.mode === 0}
															<Button kind="transparent" icon="pencil-square-o" size="xxs" className="h-[20px]!" iconOnly iconSize={14} onClick={handleEditLocation} tip="Edit Location" />
														{/if}
													</div>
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
													<div class="flex items-center gap-2">
														<span>{Number($PoolStore.selectedPackage.locationCost) * 100}<span class="fs95 t-5 text-neutral">¢ /kw</span></span>
														{#if $permissions.backoffice_mining && $PoolStore.mode === 0}
															<Button kind="transparent" icon="pencil-square-o" size="xxs" className="h-[20px]!" iconOnly iconSize={14} onClick={handleEditPackage} tip="Edit Package" />
														{/if}
													</div>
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
										<div class="col-lg-5 col-xl-4 col-12 flex flex-col gap-2">
											<h7>Pools</h7>
											<Grid className="ss bg-frame b-r b-1 b-light fs85 md:fs90 w-full! m0 p0">
												<Row isHeader>
													<Cell className="w20">Type</Cell>
													<Cell className="w20">Coin</Cell>
													<Cell className="">Minimal Payment</Cell>
													<!-- <Cell className="">Explorer</Cell> -->
												</Row>
												{#each $PoolStore.selectedPackage.pools as pool}
													<Row>
														<Cell className="w-[20%]!">
															<div class="items-between flex w-full flex-row gap-1">
																{#if pool.type === eNFTHarvestDataType.TeaPool}
																	<span>{eNFTHarvestDataType[pool.type] ?? 'Unknown Pool'}</span>
																{:else}
																	<Link text={eNFTHarvestDataType[pool.type] ?? 'Unknown Pool'} href={pool.url} target="_blank" />
																{/if}
																<Clipboard clipboard={pool.url} className="ms-auto" />
															</div>
														</Cell>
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
								<div class="flex flex-col gap-2">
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
											{#if $PoolStore.selectedPackage && Array.isArray($PoolStore.selectedPackage.coinCodes) && $PoolStore.selectedPackage.coinCodes.length > 0 && $PoolStore.mode === 1 && ($permissions.wallets || $permissions.payment)}
												<Button text="Add Wallet" icon="outline/wallet" iconSize={12} size="xs" kind="primary" className="px-3 t-6" onClick={() => poolService.addDepositWallet()} />
											{/if}
										</div>
									</GridVirtualUnframed>
								</div>
							</div>
						{/if}
					</div>
				</div>
			{:else if $PoolStore.selectedPackageID === 0}
				<AllPackages />
			{/if}
		{/if}
	{:else}
		<ActivityLoader />
		<GridLoader />
	{/if}
</div>

{#if $AssetDetailInterface.open}
	<SideModal bind:open={$AssetDetailInterface.open} action={false} contentClass="p0" header={false}>
		<AssetDetailsPanel floatingWindow={false} />
	</SideModal>
{/if}

{#if $PoolUIStore.OpenAssetViewOnlyDetails}
	<Modal bind:open={$PoolUIStore.OpenAssetViewOnlyDetails} width={800} message kind="crystal">
		<div class="flex flex-col gap-2">
			<div class="flex flex-row items-center justify-between gap-2">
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
					id="miningpooldash-07"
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
		<div class="flex flex-col gap-2">
			<Daterange required label="Date Range of Export" bind:startDate={$PoolUIStore.exportDateFrom} bind:endDate={$PoolUIStore.exportDateTo} />
		</div>
	</Modal>
{/if}

{#if $PoolStore.payoutOriginShow}
	<Modal bind:open={$PoolStore.payoutOriginShow} width={1100} kind="crystal" message contentClass="p-0! b-1 b-light" hideAction on:close={() => poolService.closePayoutOrigin()}>
		{#if $PoolStore.payoutOriginLoading}
			<div class="bg-default-dotted b-r flex flex-col gap-3 p-4">
				<ActivityLoader width="100%" height={200} />
				<ActivityLoader width="100%" height={100} />
			</div>
		{:else}
			<PayoutOriginVisualizer data={$PoolStore.payoutOriginData} />
		{/if}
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
		<div class="flex flex-col gap-6">
			<ToggleButton
				label="Coin"
				preselectItem
				required
				items={$PoolStore.selectedPackage?.coinCodes?.map((coin) => ({ text: coin.coinCode, value: coin.coinCode })) || []}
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
			<div class="flex flex-col gap-2">
				<Note kind="info" text="Mapped wallets will moved into the Mining Assets section on the dashboard." className="fs90" />
				<Note kind="warning" text="This action cannot be undone." className="fs90" />
				{#if $PoolUIStore.addDepositWalletAccountID && $PoolUIStore.addDepositWalletsList.find((account) => account.id === $PoolUIStore.addDepositWalletAccountID)?.isPrivateKeyExists === false}
					<Note kind="warning" text="Selected monitored wallet is outside our system. Please ensure you can access and fully control this wallet." className="fs90" />
				{/if}
			</div>
		</div>
	</Modal>
{/if}

<LocationEditModal idPrefix="loc_dash" />
<PackageEditModal />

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

	/* removed unused #scrollablePane */

	/* mobile only */
	@media (max-width: 767px) {
		#poolDash_WE_panel {
			width: 100% !important;
		}
	}

	/* tablet */
	@media (min-width: 768px) and (max-width: 991px) {
		#poolDash_WE_panel {
			min-width: 320px;
			max-width: 380px;
		}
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
