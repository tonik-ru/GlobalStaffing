<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { cancelFetch } from '$lib/services/utilities/fetch';
	import { InvestmentsUIStore, InvestmentsUIData, InvestmentsServices, eInvestmentsType, InvestmentsTransactionStore, InvestmentsUIMiniStore } from './services';
	import { accounts, storeUpdate, route } from '$services/utilities/stores';
	import { device, isProduction } from '$lib/services/utilities/general';
	import { navigationInterface } from '$components/Header/services';
	import Button from '$elements/Button.svelte';
	import Label from '$components/elements/Label.svelte';
	import Grid from '$components/elements/DataGrid/Grid.svelte';
	import SvgIcon from '$components/elements/SvgIcon.svelte';
	import { getParam, gotoAdvanced } from '$services/utilities/urls';
	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
	import Format, { FormatString } from '$services/utilities/format';
	import Dropdown from '$components/elements/Dropdown.svelte';
	import Input from '$components/elements/Input.svelte';
	import InvestmentPair from './components/InvestmentPair.svelte';
	import AuthCheck from '$components/modals/AuthCheck.svelte';
	import { Approvals } from '$components/Header/services';
	import { goto } from '$app/navigation';
	import Slider from '$components/elements/Slider.svelte';
	import SlideWrapper from '$components/elements/MobileSlidePages/SlideWrapper.svelte';
	import Slide from '$components/elements/MobileSlidePages/Slide.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import GridVirtualUnframed from '$components/elements/DataGrid/GridVirtualUnframed.svelte';
	import MultiSelect from '$components/elements/MultiSelect.svelte';
	import ButtonDrawer from '$components/elements/ButtonDrawer.svelte';
	import SpinLoader from '$components/loaders/SpinLoader.svelte';
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';
	import { fade } from 'svelte/transition';

	const investmentsServices = new InvestmentsServices();
	const investmentsUIData = new InvestmentsUIData();
	const approvals = new Approvals();
	let isMounted = false;
	let wrapEl: HTMLDivElement;
	let summaryWrapHeight: number;
	let summaryWrapEl: HTMLDivElement;

	let mobileStep = 0;
	const numSlides = 2;

	$: _UIMobile = ($device.width <= 992 && $navigationInterface.navigationFull) || ($device.width <= 992 && !$navigationInterface.navigationFull) ? true : false;
	$: mainActionDisabled = true;
	$: amountError = false;
	$: if ($InvestmentsUIStore.newInvestment.amount && !$InvestmentsUIMiniStore.estimateLoading) {
		mainActionDisabled = false;
	} else {
		mainActionDisabled = true;
	}
	$: summaryWrapElWidth = summaryWrapEl?.offsetWidth;

	$: if (mobileStep === 1) {
		$route.data.title = 'Stake Details';
		if ($route.data.mobileUI) {
			$route.data.mobileUI.headerBackButton = () => {
				mobileStep = 0;
			};
		}
	} else {
		$route.data.title = undefined;
		if ($route.data.mobileUI) $route.data.mobileUI.headerBackButton = undefined;
	}

	$: mainActionText = $device.desktop ? 'Confirm' : mobileStep === 0 ? 'Continue' : 'Confirm';

	let items = [] as Investments.SwapLiquiditiyOffer[];
	onMount(async () => {
		const type = getParam('type') as eInvestmentsType;
		await investmentsServices.initNewInvestment(type);
		items = structuredClone($InvestmentsUIStore.liquidityPools?.offers) ?? [];
		isMounted = true;
	});
	onDestroy(async () => {
		mobileStep = 0;
		$route.data.title = undefined;
		if ($route.data.mobileUI) $route.data.mobileUI.headerBackButton = undefined;
		await investmentsServices.resetNewInvestment();
	});

	let estimateTmr: NodeJS.Timeout;
	let prevAmount: number | null = null;
	const estimateHandleInput = async (timeout = 700) => {
		clearTimeout(estimateTmr);
		if ($InvestmentsUIStore.estimate) {
			if (prevAmount && $InvestmentsUIStore.newInvestment.amount !== prevAmount) {
				$InvestmentsUIStore.estimate.estimateID = '';
			}
		}
		estimateTmr = setTimeout(async () => {
			if (amountError) {
				await cancelFetch('EstimateTransaction');
				await storeUpdate(InvestmentsUIMiniStore, { estimateLoading: false }, { replace: true });
				return;
			}
			if (!$InvestmentsUIStore.newInvestment.amount || $InvestmentsUIStore.newInvestment.amount <= 0) return;
			await investmentsServices.estimateTransaction();
			prevAmount = structuredClone($InvestmentsUIStore.newInvestment.amount);
			setTimeout(async () => {
				prevAmount = null;
			}, 2000);
		}, timeout);
	};

	const handleAuthSubmit = async () => {
		const result = await investmentsServices.createTransaction(true);
		debugger;
		if (!result) return;
		if (result.success && result.txID) {
			mobileStep = 0;
			await gotoAdvanced('/earn/status', { id: result.txID });
		}
	};

	const handleSubmit = async () => {
		if (!$device.desktop && mobileStep === 0) {
			mobileStep = 1;
		} else {
			const { success, txID } = await investmentsServices.invest();
			debugger;
			if (success) {
				if (!$InvestmentsUIStore.authOpen && txID) {
					mobileStep = 0;
					await gotoAdvanced('/earn/status', { id: txID });
				}
			}
		}
	};

	const handleMobileOfferSelect = (offer: Investments.SwapLiquiditiyOffer) => {
		investmentsServices.selectOffer(offer);
		mobileStep = 1;
	};

	let filterTmr: NodeJS.Timeout;
	let loadingFilters = false;
	const handleFilters = async () => {
		loadingFilters = true;
		clearTimeout(filterTmr);
		filterTmr = setTimeout(async () => {
			await investmentsServices.getSwapLiquiditiyOffers();
			items = structuredClone($InvestmentsUIStore.liquidityPools?.offers) ?? [];
			loadingFilters = false;
		}, 500);
	};
</script>

<div id="payWrapSlot" class="w-full! {_UIMobile ? 'h-full!' : 'flex flex-col items-start gap-0 md:flex-row '}">
	<div
		id="payWrapContainer"
		bind:this={wrapEl}
		class="flex flex-col {_UIMobile ? 'full-content-height p-0' : 'p-4 pe-0'}  "
		style="max-width:100%; width: calc(100% - {summaryWrapElWidth}px)"
		bind:clientHeight={summaryWrapHeight}
	>
		{#if $device.desktop}
			<!-- ====== DESKTOP VIEW ====== -->
			<div id="payWrapContainerS1" class="flex w-full! flex-col items-start gap-1 pe-5">
				{#if isMounted}
					<GridVirtualUnframed
						tableClassName="w-full! mb0"
						{items}
						headerItems={investmentsUIData.liquidityPoolsTableHeaders}
						itemHeight={35}
						enableReordering={false}
						showActionsColumn={false}
						showGridLines={false}
						showCheckboxes={false}
						rowSelectable={true}
						itemRowClassName="fs90"
						rowClick={(item) => investmentsServices.selectOffer(item)}
						overscanRows={5}
						search
					>
						<div slot="toolbar-left" class="flex flex-row flex-wrap items-end justify-start gap-1.5">
							{#each $InvestmentsUIStore?.liquidityPools?.filters ?? [] as filter, i}
								{#if filter.dataType === 4}
									<Dropdown
										size="xs"
										className="t-5 "
										elementClass="fs90"
										dropdownMinWidth={250}
										width={125}
										label={filter.name}
										labelClass="fs70 mb-1"
										search
										items={filter.dataValues}
										required={filter.required}
										itemsConstructor="text:Value, value:ID"
										bind:selectedValue={filter.value}
										on:select={() => {
											handleFilters();
										}}
									/>
								{:else if filter.dataType === 5}
									{#if filter.dataValues.length > 1}
										<MultiSelect
											size="xs"
											className="t-5 "
											elementClass="fs90"
											dropdownMinWidth={250}
											minWidth="100"
											width={145}
											label={filter.name}
											labelClass="fs70 mb-1"
											search
											items={filter.dataValues}
											required={filter.required}
											config={{ itemTextKey: 'Value', itemValueKey: 'ID' }}
											bind:selectedArray={filter.value}
											on:select={() => {
												handleFilters();
											}}
										/>
									{/if}
								{/if}
							{/each}
							{#if loadingFilters}
								<div class="mb-2 flex">
									<SpinLoader size={18} />
								</div>
							{/if}
						</div>
						<div slot="customCell" let:item let:header>
							{#if item && header?.customCellID === 'pool'}
								<div class="t-5 flex items-center justify-start gap-1">
									<InvestmentPair coin1={item.coin1} coin2={item.coin2} />
									<span class="lh-sm flex flex-col items-start justify-start">
										<span>
											{item.name}
										</span>
										<span class="fs80 text-neutral lh-1">
											{item.protocol} - {item.network}
										</span>
									</span>
								</div>
							{/if}
						</div>
					</GridVirtualUnframed>
				{:else}
					<ActivityLoader />
				{/if}
			</div>
		{:else}
			<!-- ====== MOBILE VIEW (SLIDER) ====== -->
			<SlideWrapper bind:activeSlide={mobileStep} {numSlides} validate className="earnUISlideWrapper" let:isSwiping>
				<Slide index={0} slideWidthPercent={100 / numSlides}>
					<div class="mt-3 mb-4 flex flex-col items-start gap-4 p-4">
						{#if isMounted}
							<div class="flex flex-row flex-wrap items-end justify-start gap-2">
								{#each $InvestmentsUIStore?.liquidityPools?.filters ?? [] as filter, i}
									{#if filter.dataType === 4}
										<Dropdown
											size="sm"
											className="t-5"
											elementClass="fs90"
											dropdownMinWidth={250}
											width={125}
											label={filter.name}
											labelClass="fs70 mb-1"
											search
											items={filter.dataValues}
											required={filter.required}
											itemsConstructor="text:Value, value:ID"
											bind:selectedValue={filter.value}
											on:select={() => handleFilters()}
										/>
									{:else if filter.dataType === 5}
										{#if filter.dataValues.length > 1}
											<MultiSelect
												size="sm"
												className="t-5"
												elementClass="fs90"
												dropdownMinWidth={250}
												minWidth="100"
												width={145}
												label={filter.name}
												labelClass="fs70 mb-1"
												search
												items={filter.dataValues}
												required={filter.required}
												config={{ itemTextKey: 'Value', itemValueKey: 'ID' }}
												bind:selectedArray={filter.value}
												on:select={() => handleFilters()}
											/>
										{/if}
									{/if}
								{/each}
								{#if loadingFilters}
									<div class="mb-2 flex">
										<SpinLoader size={18} />
									</div>
								{/if}
							</div>

							<div class="flex w-full! flex-col gap-2">
								{#each items ?? [] as item}
									<button
										class="earnPoolCard bg-frame b-1 b-r flex w-full! flex-col gap-2 p-3 text-left"
										class:selected={$InvestmentsUIStore.newInvestment.offerID === item.id}
										on:click={() => handleMobileOfferSelect(item)}
									>
										<div class="t-5 flex items-center justify-between gap-2">
											<div class="flex items-center gap-2">
												<InvestmentPair coin1={item.coin1} coin2={item.coin2} size={28} />
												<span class="lh-sm flex flex-col items-start justify-start">
													<span class="fs95 t-6">{item.name}</span>
													<span class="fs80 text-neutral lh-1">{item.protocol} - {item.network}</span>
												</span>
											</div>
											<span class="fs110 t-6 text-success">{FormatString.Percentage(item.apy ?? 0)}</span>
										</div>
										<div class="flex w-full! flex-row items-center justify-between gap-2 pt-1">
											<span class="fs75 text-neutral">Reward: {FormatString.Percentage(item.rewardAPY ?? 0)}</span>
											<span class="fs75 text-neutral">TVL: {FormatString.CurrencyShort(item.tvl ?? 0)}</span>
											<span class="fs75 text-neutral">Fee: {FormatString.Percentage(item.feeTier ?? 0)}</span>
										</div>
									</button>
								{/each}
							</div>
						{:else}
							<ActivityLoader />
						{/if}
					</div>
				</Slide>

				<Slide index={1} slideWidthPercent={100 / numSlides} className="relative" let:active>
					<div class="z3 relative flex h-full! flex-col items-start gap-6 p-4">
						{#if $InvestmentsUIStore.newInvestment.offerID}
							<div class="bg-frame ss b-r flex w-full! flex-col">
								<span class="t-6 lh-sm fs100 bb-1 b-light mb-0 flex w-full! items-center justify-between gap-1 p-3 pb-2">
									Pool Details
									<SvgIcon icon="outline/blocks" size={14} />
								</span>
								<div class="fs90 t-4 flex flex-col gap-1 p-3 pt-3">
									<div class="flex items-center justify-start gap-2">
										<InvestmentPair coin1={$InvestmentsUIStore.newInvestment.offer?.coin1 ?? ''} coin2={$InvestmentsUIStore.newInvestment.offer?.coin2 ?? ''} size={26} />
										<span class="lh-sm fs95 t-6 flex flex-col items-start justify-start">
											<span>{$InvestmentsUIStore.newInvestment.offer?.name}</span>
										</span>
										<span class="fs85 t-5 text-neutral lh-sm ms-auto flex flex-col text-right">
											<span>{$InvestmentsUIStore.newInvestment.offer?.network}</span>
											<span class="fs85 t-4 text-neutral">{$InvestmentsUIStore.newInvestment.offer?.protocol}</span>
										</span>
									</div>
									<div class="mt-3 flex w-full! flex-row items-start gap-4">
										<div class="lh-1 flex flex-1 flex-col items-center gap-1">
											<span class="fs110 t-6">{FormatString.Percentage($InvestmentsUIStore.newInvestment.offer?.apy ?? 0)}</span>
											<span class="fs75 t-4 text-neutral">APY</span>
										</div>
										<div class="lh-1 flex flex-1 flex-col items-center gap-1">
											<span class="fs110 t-6">{FormatString.Percentage($InvestmentsUIStore.newInvestment.offer?.rewardAPY ?? 0)}</span>
											<span class="fs75 t-4 text-neutral">Reward</span>
										</div>
										<div class="lh-1 flex flex-1 flex-col items-center gap-1">
											<span class="fs110 t-6">{FormatString.Percentage($InvestmentsUIStore.newInvestment.offer?.feeTier ?? 0)}</span>
											<span class="fs75 t-4 text-neutral">Fee</span>
										</div>
										<div class="lh-1 flex flex-1 flex-col items-center gap-1">
											<span class="fs110 t-6">{FormatString.CurrencyShort($InvestmentsUIStore.newInvestment.offer?.tvl ?? 0)}</span>
											<span class="fs75 t-4 text-neutral">TVL</span>
										</div>
									</div>
								</div>
							</div>

							<div class="flex w-full! flex-col gap-4">
								<div class="flex flex-col">
									<Label text="Funding Wallet" tip="Funding wallet is the wallet you are sending staking funds from. Withdrawals will be returned to the same wallet." />
									<Dropdown
										placeholder="Select a funding wallet"
										portalToBody
										search
										accounts={$accounts.filter((account) => account.balanceFiat > 0 && account.coldStorageID && account.coins?.[0]?.network === 'ETH' && account.coins?.[0]?.coinCode !== 'ETH')}
										bind:selectedValue={$InvestmentsUIStore.newInvestment.sourceID}
										on:select={() => {
											investmentsServices.resetEstimate();
											investmentsServices.extractAssets();
											investmentsServices.handleInitConfig();
										}}
										required
									/>
									{#if $accounts.filter((account) => account.balanceFiat > 0 && account.coldStorageID && account.coins?.[0]?.network === 'ETH' && account.coins?.[0]?.coinCode !== 'ETH').length <= 0}
										<span class="fs80 t-4 text-neutral">Investments feature requires MPC wallets with USDC or USDT on Ethereum network.</span>
									{/if}
								</div>

								<div class="flex flex-col gap-1" class:disabled={!$InvestmentsUIStore.newInvestment.sourceID}>
									<Label text="Amount" />
									<div class="flex flex-row items-start gap-0">
										<Input
											disabled={!$InvestmentsUIStore.newInvestment.sourceID}
											min={0}
											max={$InvestmentsUIStore.newInvestment.maxAvailableAmount}
											type="text"
											inputmode="decimal"
											required
											className="flex-3"
											componentClass="btr0 bbr0"
											format="currency-{$InvestmentsUIStore.newInvestment.coinCode}"
											placeholder="Enter the amount"
											bind:valueUnmasked={$InvestmentsUIStore.newInvestment.amount}
											bind:inErrorState={amountError}
											on:enterKey={() => estimateHandleInput(0)}
											onInput={() => estimateHandleInput()}
										/>
										{#if $InvestmentsUIStore.newInvestment.sourceID}
											<Dropdown
												disabled={!$InvestmentsUIStore.newInvestment.sourceID}
												className="flex-1"
												minWidth={120}
												elementClass="btl0 bbl0 ps-1"
												allowInitialRun
												preselectItem
												coins
												items={$InvestmentsUIStore.newInvestment.availableAssets.map((asset) => ({ text: asset, value: asset }))}
												bind:selectedValue={$InvestmentsUIStore.newInvestment.coinCode}
												on:select={async () => {
													await investmentsServices.extractMaxAvailableAmount();
													await estimateHandleInput(0);
												}}
											/>
										{/if}
									</div>
								</div>

								{#if $InvestmentsUIStore.newInvestment.sourceID}
									<div class="flex w-full! flex-col gap-1">
										{#if $InvestmentsUIStore.newInvestment.showSlippageController}
											<div class="routeSettingItem flex w-full! flex-row items-center gap-4">
												<span class="fs75 lh-1 db t-6 text-neutral routeSettingItemLabel mb-2">Slippage</span>
												<Slider
													bind:minValue={$InvestmentsUIStore.newInvestment.allowedSlippage}
													min={0}
													max={10}
													inputMax={100}
													step={0.1}
													range={false}
													showInputOnly
													showInput
													shortCuts={[0.1, 0.5, 1, 3, 5]}
													className="w-full!"
													inputSize="sm"
													inputSuffixSymbol="%"
													on:set={() => estimateHandleInput(0)}
												/>
											</div>
										{/if}
										{#if $InvestmentsUIMiniStore.estimateLoading}
											<div class="mt-2 flex w-full! flex-col items-center gap-2">
												<ContentLoader height="24" />
												<ContentLoader height="24" />
											</div>
										{:else if $InvestmentsUIStore.estimate}
											<div class="routeSettingItem mt-2 flex w-full! flex-row items-center gap-4">
												<span class="fs75 lh-1 db t-6 text-neutral routeSettingItemLabel pt-0">Est. Fees</span>
												<span class="fs90 t-6 text-neutral flex items-center gap-2">
													{FormatString.Currency($InvestmentsUIStore.estimate.toFees, {
														forceCrypto: true,
														currency: $InvestmentsUIStore.estimate.CoinTo?.coinCode ?? $InvestmentsUIStore.newInvestment.coinCode,
														showCurrency: true,
														maxDecimals: 8
													})}
												</span>
											</div>
											<div class="routeSettingItem mt-1 flex w-full! flex-row items-center gap-4">
												<span class="fs75 lh-1 db t-6 text-neutral routeSettingItemLabel pt-0">Est. Total*</span>
												<span class="fs90 t-6 text-neutral flex items-center gap-2">
													≈{FormatString.Currency($InvestmentsUIStore.estimate.toAmountFiat)}
													<span class="fs90 t-4 text-muted">
														({FormatString.Currency($InvestmentsUIStore.estimate.toAmount, {
															forceCrypto: true,
															currency: $InvestmentsUIStore.estimate.CoinTo?.coinCode ?? $InvestmentsUIStore.newInvestment.coinCode,
															showCurrency: true,
															maxDecimals: 8
														})})
													</span>
												</span>
											</div>
											<span class="fs75 t-4 text-muted mt-1">*Final amount might differ due to slippage, network fees and market conditions.</span>
										{/if}
									</div>
								{/if}
							</div>
						{:else}
							<div class="flex w-full! flex-col items-center justify-center gap-2 p-6">
								<span class="fs90 text-neutral">Select a pool to continue</span>
							</div>
						{/if}
					</div>
					{#if active && !isSwiping}
						<div transition:fade={{ duration: 500 }}>
							<CanvasBlobBackground alwaysInView blur={8} speed={0.3} className="absolute z1" style="top:0; right:0; left:0;" opacity={0.2} height={'50vh'} width={'100vw'} fadeOutBottom />
						</div>
					{/if}
				</Slide>
			</SlideWrapper>
		{/if}
	</div>

	{#if $device.desktop}
		<!-- ====== DESKTOP SUMMARY & ACTION ====== -->
		<div
			id="summaryWrap"
			bind:this={summaryWrapEl}
			class="mW100 full-content-height sticky-container flex flex-col items-start self-stretch pb-3"
			style={_UIMobile ? 'width:100%;' : `width:380px; min-width:380px; max-width:380px; `}
			style:top="calc(var(--app-header-height) - 1px)"
		>
			<div id="paymentsSummaryWrap" class="overflow-y-a scrollbar-thin flex w-full! flex-1 flex-col gap-6 py-4 pe-4">
				<div class="bg-frame ss b-r flex flex-col">
					<span class="t-6 lh-sm fs110 bb-1 b-light mb-0 flex w-full! items-center justify-between gap-1 p-4 pb-3">
						Pool Details
						<SvgIcon icon="outline/blocks" size={16} />
					</span>
					<div class="fs95 t-4 flex flex-col gap-1 p-4 pt-4">
						{#if !$InvestmentsUIStore.newInvestment.offerID}
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $InvestmentsUIStore.newInvestment.offerID}
									<!-- <SvgIcon icon="check-circle-green" size={20} className="svg-success" /> -->
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">1</span>
									<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select a pool to see details</span>
								{/if}
							</span>
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $InvestmentsUIStore.newInvestment.sourceID}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">2</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select a funding wallet</span>
							</span>
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $InvestmentsUIStore.newInvestment.amount}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">3</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Enter amount to stake</span>
							</span>
						{:else}
							<div class="flex items-center justify-start gap-1">
								<div class="flex items-center">
									<!-- <div class="flex items-start justify-start overflow-hidden" style="width: 15px; height: 30px; margin-right:1px;">
											<SvgIcon coinCode={$InvestmentsUIStore.newInvestment.offer?.coin1} showCoinCode={false} size={30} />
										</div>
										<div class="flex items-start justify-start overflow-hidden" style="width: 15px; height: 30px;">
											<SvgIcon coinCode={$InvestmentsUIStore.newInvestment.offer?.coin2} showCoinCode={false} size={30} style="left:-15px; position: relative;" />
										</div> -->
									<InvestmentPair coin1={$InvestmentsUIStore.newInvestment.offer?.coin1 ?? ''} coin2={$InvestmentsUIStore.newInvestment.offer?.coin2 ?? ''} size={30} />
								</div>
								<span class="lh-sm fs100 t-6 flex flex-col items-start justify-start">
									<span>
										{$InvestmentsUIStore.newInvestment.offer?.name}
									</span>
								</span>
								<span class="fs90 t-5 text-neutral lh-sm ms-auto flex flex-col text-right">
									<span>
										Network: {$InvestmentsUIStore.newInvestment.offer?.network}
									</span>
									<span class="fs90 t-4 text-neutral">
										Protocol: {$InvestmentsUIStore.newInvestment.offer?.protocol}
									</span>
								</span>
							</div>
							<div class="mt-3 flex w-full! flex-row items-start gap-6">
								<div class="lh-1 flex flex-1 flex-col items-center gap-1">
									<span class="fs120 t-6">{FormatString.Percentage($InvestmentsUIStore.newInvestment.offer?.apy ?? 0)}</span>
									<span class="fs80 t-4 text-neutral">APY</span>
								</div>
								<div class="lh-1 flex flex-1 flex-col items-center gap-1">
									<span class="fs120 t-6">{FormatString.Percentage($InvestmentsUIStore.newInvestment.offer?.rewardAPY ?? 0)}</span>
									<span class="fs80 t-4 text-neutral">Reward APY</span>
								</div>
								<div class="lh-1 flex flex-1 flex-col items-center gap-1">
									<span class="fs120 t-6">{FormatString.Percentage($InvestmentsUIStore.newInvestment.offer?.feeTier ?? 0)}</span>
									<span class="fs80 t-4 text-neutral">Fee Tier</span>
								</div>
								<div class="lh-1 flex flex-1 flex-col items-center gap-1">
									<span class="fs120 t-6">{FormatString.CurrencyShort($InvestmentsUIStore.newInvestment.offer?.tvl ?? 0)}</span>
									<span class="fs80 t-4 text-neutral">TVL</span>
								</div>
							</div>
						{/if}
					</div>
				</div>
				<div class="flex flex-col gap-6" class:disabled={!$InvestmentsUIStore.newInvestment.offerID}>
					<div class="flex flex-col">
						<Label
							text="Funding Wallet"
							tip="Funding wallet is the wallet you are sending staking funds from. Withdrawals will be returned to the same wallet.\n\nOnly USDC and USDT on Ethereum network are currently supported."
						/>
						<Dropdown
							placeholder="Select a funding wallet"
							portalToBody
							search
							accounts={$accounts.filter((account) => account.balanceFiat > 0 && account.coldStorageID && account.coins?.[0]?.network === 'ETH' && account.coins?.[0]?.coinCode !== 'ETH')}
							bind:selectedValue={$InvestmentsUIStore.newInvestment.sourceID}
							on:select={() => {
								investmentsServices.resetEstimate();
								investmentsServices.extractAssets();
								investmentsServices.handleInitConfig();
							}}
							required
						/>
						{#if $accounts.filter((account) => account.balanceFiat > 0 && account.coldStorageID && account.coins?.[0]?.network === 'ETH' && account.coins?.[0]?.coinCode !== 'ETH').length <= 0}
							<span class="fs80 t-4 text-neutral">Investments feature requires MPC wallets with USDC or USDT on Ethereum network.</span>
						{/if}
					</div>

					<div class="flex flex-col gap-1">
						<Label text="Amount" />
						<div class="flex flex-row items-start gap-0">
							<Input
								disabled={!$InvestmentsUIStore.newInvestment.sourceID}
								min={0}
								max={$InvestmentsUIStore.newInvestment.maxAvailableAmount}
								type="text"
								inputmode="decimal"
								required
								className="flex-3"
								componentClass="btr0 bbr0"
								format="currency-{$InvestmentsUIStore.newInvestment.coinCode}"
								placeholder="Enter the amount"
								bind:valueUnmasked={$InvestmentsUIStore.newInvestment.amount}
								bind:inErrorState={amountError}
								on:enterKey={() => {
									estimateHandleInput(0);
								}}
								onInput={() => {
									estimateHandleInput();
								}}
							/>
							{#if $InvestmentsUIStore.newInvestment.sourceID}
								<Dropdown
									disabled={!$InvestmentsUIStore.newInvestment.sourceID}
									className="flex-1"
									minWidth={120}
									elementClass="btl0 bbl0 ps-1"
									allowInitialRun
									preselectItem
									coins
									items={$InvestmentsUIStore.newInvestment.availableAssets.map((asset) => ({ text: asset, value: asset }))}
									bind:selectedValue={$InvestmentsUIStore.newInvestment.coinCode}
									on:select={async () => {
										await investmentsServices.extractMaxAvailableAmount();
										await estimateHandleInput(0);
									}}
								/>
							{/if}
						</div>
					</div>

					{#if $InvestmentsUIStore.newInvestment.sourceID}
						<div class="flex w-full! flex-col gap-1">
							{#if $InvestmentsUIStore.newInvestment.showSlippageController}
								<div class="routeSettingItem flex w-full! flex-row items-center gap-6">
									<span class="fs75 lh-1 db t-6 text-neutral routeSettingItemLabel mb-2">Slippage Tolerance</span>
									<Slider
										bind:minValue={$InvestmentsUIStore.newInvestment.allowedSlippage}
										min={0}
										max={10}
										inputMax={100}
										step={0.1}
										range={false}
										showInputOnly
										showInput
										shortCuts={[0.1, 0.5, 1, 3, 5]}
										className="w-full! "
										inputSize={$device.desktop ? 'xs' : 'sm'}
										inputSuffixSymbol="%"
										on:set={() => estimateHandleInput(0)}
									/>
								</div>
							{/if}
							{#if $InvestmentsUIMiniStore.estimateLoading}
								<div class="mt-2 flex w-full! flex-col items-center gap-2">
									<ContentLoader height="24" />
									<ContentLoader height="24" />
								</div>
							{:else if $InvestmentsUIStore.estimate}
								<div class="routeSettingItem mt-2 flex w-full! flex-row items-center gap-6">
									<span class="fs75 lh-1 db t-6 text-neutral routeSettingItemLabel pt-0">Estimated Fees</span>
									<span class="fs90 t-6 text-neutral flex items-center gap-2">
										{FormatString.Currency($InvestmentsUIStore.estimate.toFees, {
											forceCrypto: true,
											currency: $InvestmentsUIStore.estimate.CoinTo?.coinCode ?? $InvestmentsUIStore.newInvestment.coinCode,
											showCurrency: true,
											maxDecimals: 8
										})}
									</span>
								</div>
								<div class="routeSettingItem mt-1 flex w-full! flex-row items-center gap-6">
									<span class="fs75 lh-1 db t-6 text-neutral routeSettingItemLabel pt-0">Estimated Total*</span>
									<span class="fs90 t-6 text-neutral flex items-center gap-2">
										≈{FormatString.Currency($InvestmentsUIStore.estimate.toAmountFiat)}
										<span class="fs100 t-4 text-muted">
											({FormatString.Currency($InvestmentsUIStore.estimate.toAmount, {
												forceCrypto: true,
												currency: $InvestmentsUIStore.estimate.CoinTo?.coinCode ?? $InvestmentsUIStore.newInvestment.coinCode,
												showCurrency: true,
												maxDecimals: 8
											})})
										</span>
									</span>
								</div>
								<span class="fs80 t-4 text-muted mt-1">*Final amount might differ due to slippage, network fees and market conditions. </span>
							{/if}
						</div>
					{/if}
				</div>
			</div>

			<div id="transactionMainAction" class="z3 bg-blur-nobg br-100 bottom-0 mt-auto flex w-full! items-center justify-center gap-2 pe-4" class:sticky-container={!mainActionDisabled}>
				<Button text="Cancel" size="xl" kind="default round" className="fs90 minW25" onClick={() => goto('/earn')} />
				<Button
					disabled={mainActionDisabled}
					text="Confirm"
					validate="payWrapSlot"
					kind="primary round"
					size="xl"
					className="w-full!"
					icon="arrow-right"
					iconAlign="right"
					iconSize={6}
					iconClass="ms-4"
					on:submit={handleSubmit}
				/>
			</div>
		</div>
	{:else}
		<!-- ====== MOBILE ACTION BUTTON ====== -->
		<div id="summaryWrap" class="sticky-container bg-blur-nobg bottom-0 flex w-full! flex-col items-start px-3 py-2" style:bottom="calc(var(--app-mobile-bottom-navigation-height) + 1px)">
			<div class="dots-indicator AlignCenter">
				<span class="dot" class:active={mobileStep === 0}></span>
				<span class="dot" class:active={mobileStep === 1}></span>
			</div>
			<Button
				disabled={mobileStep === 1 ? mainActionDisabled : !$InvestmentsUIStore.newInvestment.offerID}
				text={mainActionText}
				validate="payWrapContainer"
				kind="primary round"
				size="xl"
				className="w-full! opacity-100! mb-2"
				icon={mobileStep === 0 ? 'arrow-right' : undefined}
				iconAlign="right"
				iconSize={6}
				iconClass="ms-4"
				on:submit={handleSubmit}
			/>
		</div>
	{/if}
</div>

{#if $InvestmentsUIStore.authOpen}
	<AuthCheck bind:open={$InvestmentsUIStore.authOpen} bind:data={$InvestmentsUIStore.transaction.authentication} on:submit={handleAuthSubmit} />
{/if}

<style>
	@media (min-width: 992px) {
		.routeSettingItem {
			width: 100%;
			min-width: 50px;
		}

		.routeSettingItemLabel {
			width: 130px;
			padding-top: 1em;
			flex: 1;
			max-width: 130px;
			min-width: 130px;
		}
	}

	@media (max-width: 992px) {
		#payWrapContainer {
			flex-grow: 1;
			position: relative;
			display: flex;
			flex-direction: column;
			min-height: 0;
		}

		#summaryWrap {
			flex-shrink: 0;
			position: sticky;
			bottom: 0;
			z-index: 3;
			width: 100%;
		}

		.dots-indicator {
			display: flex;
			justify-content: center;
			align-items: center;
			gap: 8px;
			margin-bottom: 10px;
		}

		.dot {
			display: block;
			width: 8px;
			height: 8px;
			border-radius: 50%;
			border: 1px solid var(--bba-primary);
			background-color: transparent;
			transition: background-color 0.3s ease;
		}

		.dot.active {
			background: var(--bba-primary);
			border-color: var(--bba-primary);
		}

		.routeSettingItem {
			width: 100%;
			align-items: center;
		}

		.routeSettingItemLabel {
			width: 100%;
			max-width: 40%;
			margin-bottom: 0 !important;
			margin-top: 0 !important;
		}

		.routeSettingItem > span + span {
			width: 100%;
		}

		:global(.earnUISlideWrapper) {
			background: linear-gradient(320deg, rgba(9, 137, 249, 0.15) -100%, rgba(255, 255, 255, 0) 60%, var(--bg-frame) 100%);
		}

		.earnPoolCard {
			transition:
				border-color 0.2s ease,
				background-color 0.2s ease;
		}

		.earnPoolCard:hover,
		.earnPoolCard.selected {
			border-color: var(--bba-primary);
		}
	}
</style>
