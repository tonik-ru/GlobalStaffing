<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { cancelFetch } from '$lib/services/utilities/fetch';
	import { InvestmentsUIStore, InvestmentsUIData, InvestmentsServices, eInvestmentsType, InvestmentsTransactionStore, InvestmentsUIMiniStore } from './services';
	import { accounts, storeUpdate } from '$services/utilities/stores';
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
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import GridVirtualUnframed from '$components/elements/DataGrid/GridVirtualUnframed.svelte';
	import MultiSelect from '$components/elements/MultiSelect.svelte';
	import ButtonDrawer from '$components/elements/ButtonDrawer.svelte';

	const investmentsServices = new InvestmentsServices();
	const investmentsUIData = new InvestmentsUIData();
	const approvals = new Approvals();
	let isMounted = false;
	let wrapEl: HTMLDivElement;
	let summaryWrapHeight: number;
	let summaryWrapEl: HTMLDivElement;

	$: _UIMobile = ($device.width <= 992 && $navigationInterface.navigationFull) || ($device.width <= 992 && !$navigationInterface.navigationFull) ? true : false;
	$: mainActionDisabled = true;
	$: amountError = false;
	$: if ($InvestmentsUIStore.newInvestment.amount && !$InvestmentsUIMiniStore.estimateLoading) {
		mainActionDisabled = false;
	} else {
		mainActionDisabled = true;
	}
	$: summaryWrapElWidth = summaryWrapEl?.offsetWidth;

	onMount(async () => {
		const type = getParam('type') as eInvestmentsType;
		await investmentsServices.initNewInvestment(type);
		// handleOffers();
		isMounted = true;
	});
	onDestroy(async () => {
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
		const success = await investmentsServices.createTransaction(true);
		if (success) {
			// await sleep(1000);
			// await approvals.getApprovals(true);
			// destroyStore = false;
			// if (!isProduction) {
			// 	storage.set('$PaymentsStore', JSON.stringify($PaymentsStore));
			// }
			// mobileStep = 0;
			// goto('/payments/status');
			if ($InvestmentsTransactionStore.txID) {
				//await approvals.getApprovals(true);
				await gotoAdvanced('/earn/status', { id: $InvestmentsTransactionStore.txID });
			}
		}
	};

	let filterTmr: NodeJS.Timeout;
	const handleFilters = () => {
		clearTimeout(filterTmr);
		filterTmr = setTimeout(() => {
			investmentsServices.getSwapLiquiditiyOffers();
		}, 1000);
	};

	// let filteredOffers: Investments.InvestOfferView[] = [];
	// const handleOffers = () => {
	// 	// console.log('handleOffers');
	// 	// //$InvestmentsUIStore.liquidityPools?.offers.filter((i) => ($InvestmentsUIMiniStore.tempTypeFilter !== 0 ? i.provider === $InvestmentsUIMiniStore.tempTypeFilter : true)) ?? []
	// 	// if ($InvestmentsUIMiniStore.tempTypeFilter === 0) {
	// 	// 	filteredOffers = $InvestmentsUIStore.liquidityPools?.offers ?? [];
	// 	// } else if ($InvestmentsUIMiniStore.tempTypeFilter === 1) {
	// 	// 	filteredOffers = $InvestmentsUIStore.liquidityPools?.offers.filter((i) => i.provider === $InvestmentsUIMiniStore.tempTypeFilter) ?? [];
	// 	// } else if ($InvestmentsUIMiniStore.tempTypeFilter === 2) {
	// 	// 	if ($InvestmentsUIMiniStore.tempProviderFilter === 0) {
	// 	// 		filteredOffers = $InvestmentsUIStore.liquidityPools?.offers.filter((i) => i.provider === 2 || i.provider === 3) ?? [];
	// 	// 	} else {
	// 	// 		filteredOffers = $InvestmentsUIStore.liquidityPools?.offers.filter((i) => i.provider === $InvestmentsUIMiniStore.tempProviderFilter) ?? [];
	// 	// 	}
	// 	// }
	// 	// return filteredOffers;
	// };

	// $: maxSource = $PaymentsStore.ui.settings.balanceConvertedToWorkingCoin
	// 	? number($PaymentsStore.ui.settings.balanceConvertedToWorkingCoin)
	// 	: ($PaymentsStore.transaction._fromAccount?.balanceFiat ?? undefined);

	// $: availableBalance = $PaymentsStore.ui.settings.balanceConvertedToWorkingCoin
	// 	? FormatString.Currency($PaymentsStore.ui.settings.balanceConvertedToWorkingCoin, { forceCrypto: true, currency: $PaymentsStore.transaction.coinCurrency.coinCode })
	// 	: $PaymentsStore.transaction._fromAccount.coins?.[0]?.balanceFiat
	// 		? `${FormatString.Currency($PaymentsStore.transaction._fromAccount.coins?.[0]?.balanceFiat, { forceCrypto: true, currency: $PaymentsStore.transaction.coinCurrency.coinCode })}`
	// 		: '';
</script>

{#if !$device.desktop && isProduction}
	<div class="fs150 t-6 w100 h100 d-flex ai-c jc-c text-center">Staking is currently only available on desktop.</div>
{/if}

{#if $device.desktop || !isProduction}
	<div id="payWrapSlot" class="w100 {_UIMobile ? 'h-100' : 'd-flex flex-column flex-md-row gap-0 ai-s '}">
		<div
			id="payWrapContainer"
			bind:this={wrapEl}
			class="d-flex flex-column {_UIMobile ? 'p-0 full-content-height' : 'p-4 pe-0'}  "
			style="max-width:100%; width: calc(100% - {summaryWrapElWidth}px)"
			bind:clientHeight={summaryWrapHeight}
		>
			{#if $device.desktop}
				<!-- ====== DESKTOP VIEW ====== -->
				<div id="payWrapContainerS1" class="d-flex flex-column gap-1 w100 ai-s pe-5">
					{#if isMounted}
						<GridVirtualUnframed
							tableClassName="w100 mb0"
							items={$InvestmentsUIStore.liquidityPools?.offers}
							headerItems={investmentsUIData.liquidityPoolsTableHeaders}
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
							<div slot="toolbar-left" class="d-flex flex-row flex-wrap gap-15 ai-e jc-s">
								{#each $InvestmentsUIStore.liquidityPools.filters as filter, i}
									{#if filter.dataType === 4}
										<Dropdown
											size="xs"
											className="t-5 "
											elementClass="fs90"
											dropdownMinWidth={250}
											width={120}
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
										<MultiSelect
											size="xs"
											className="t-5 "
											elementClass="fs90"
											dropdownMinWidth={250}
											minWidth="100"
											width={140}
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
								{/each}
								<!-- <ButtonDrawer buttonClass="fs90" text="More Filters">
									<div class="d-flex flex-row gap-1">
										{#each $InvestmentsUIStore.liquidityPools.filters as filter, i}
											{#if i > 2}
												{#if filter.dataType === 4}
													<Dropdown
														size="sm"
														className="t-5 "
														elementClass="fs90"
														dropdownMinWidth={250}
														minWidth="140"
														label={filter.name}
														labelClass="fs70 mb-1"
														search
														items={filter.dataValues}
														required={filter.required}
														itemsConstructor="text:Value, value:ID"
														bind:selectedValue={filter.value}
														on:select={() => {
															investmentsServices.getSwapLiquiditiyOffers();
														}}
													/>
												{:else if filter.dataType === 5}
													<MultiSelect
														size="sm"
														className="t-5  "
														elementClass="fs90"
														dropdownMinWidth={250}
														minWidth="160"
														label={filter.name}
														labelClass="fs70 mb-1"
														search
														items={filter.dataValues}
														required={filter.required}
														config={{ itemTextKey: 'Value', itemValueKey: 'ID' }}
														bind:selectedArray={filter.value}
														on:select={() => {
															investmentsServices.getSwapLiquiditiyOffers();
														}}
													/>
												{/if}
											{/if}
										{/each}
									</div>
								</ButtonDrawer> -->
								<!-- <Label text="" className="m0 p0" /> -->
								<!-- <Dropdown
									size="sm"
									className="t-5"
									label="Type"
									labelClass="fs70 mb-1"
									minWidth="120"
									items={[
										{ text: 'Any Type', value: 0 },
										{ text: 'Liquidity Staking', value: 1 },
										{ text: 'Lending', value: 2 }
									]}
									on:select={() => {
										handleOffers();
									}}
									bind:selectedValue={$InvestmentsUIMiniStore.tempTypeFilter}
								/>
								{#if $InvestmentsUIMiniStore.tempTypeFilter === 2}
									<Dropdown
										size="sm"
										className="t-5"
										label="Provider"
										labelClass="fs70 mb-1"
										minWidth="110"
										on:select={() => {
											handleOffers();
										}}
										items={[
											{ text: 'Any', value: 0 },
											{ text: 'Aave', value: 2 },
											{ text: 'Morpho', value: 3 }
										]}
										bind:selectedValue={$InvestmentsUIMiniStore.tempProviderFilter}
									/>
								{/if} -->
							</div>
							<div slot="customCell" let:item let:header>
								{#if item && header?.customCellID === 'pool'}
									<div class="d-flex ai-c gap-1 ai-c jc-s t-5">
										<InvestmentPair coin1={item.coin1} coin2={item.coin2} />
										<span class="d-flex flex-column ai-s jc-s lh-sm">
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
							<!-- {#each $InvestmentsUIStore.liquidityPools.offers as offer}
							<Row className="fs90" active={offer.id === $InvestmentsUIStore.newInvestment.offerID} onClick={() => investmentsServices.selectOffer(offer)}>
								<Cell className="fs100 t-5 ">
									<div class="d-flex ai-c gap-1 ai-c jc-s">
										<div class="d-flex ai-c">
											<div class="d-flex ai-s jc-s overflow-hidden" style="width: 11px; height: 22px; margin-right:1px;">
												<SvgIcon coinCode={offer.coin1} showCoinCode={false} size={22} />
											</div>
											<div class="d-flex ai-s jc-s overflow-hidden" style="width: 11px; height: 22px;">
												<SvgIcon coinCode={offer.coin2} showCoinCode={false} size={22} style="left:-11px; position: relative;" />
											</div>
										</div>
										<span class="d-flex flex-column ai-s jc-s lh-sm">
											<span>
												{offer.coin1}/{offer.coin2}
											</span>
											<span class="fs80 text-neutral lh-1">
												{offer.protocol} - {offer.network}
											</span>
										</span>
									</div>
								</Cell>
								<Cell>{FormatString.Percentage(offer.apy)}</Cell>
								<Cell>{FormatString.Percentage(offer.rewardAPY)}</Cell>
								<Cell>{FormatString.CurrencyShort(offer.tvl)}</Cell>
								<Cell>{FormatString.Percentage(offer.feeTier)}</Cell>
								<Cell>{FormatString.CurrencyShort(offer.vol1)}</Cell>
								<Cell>{FormatString.CurrencyShort(offer.vol30)}</Cell>
							</Row>
						{/each} -->
						</GridVirtualUnframed>
					{:else}
						<ActivityLoader />
					{/if}
				</div>
			{:else}
				<!-- ====== MOBILE VIEW (SLIDER) ====== -->
				<!-- <SlideWrapper bind:activeSlide={mobileStep} {numSlides} validate className="payUISlideWrapper">
					<Slide index={0} slideWidthPercent={100 / numSlides}>
						<div class="d-flex flex-column gap-4 ai-s p-3 mt-3 mb-4">
							<div class="mw100 w100 mb-2">
								<ToggleButton
									nav
									className="w100"
									iconPosition="left"
									iconSize={18}
									forceInitialRun={false}
									spread
									equalButtonSize
									size="lg"
									items={$PaymentsStore.ui.wizardStepsBar.initial}
									bind:selectedValue={$PaymentsStore.ui.wizardType}
									on:select={() => initWizardType({ fresh: true })}
								/>
							</div>

							{#if $PaymentsStore.ui.wizardTypeLoading}
								<div class="d-flex flex-column gap-2 w100">
									<ContentLoader height="20" />
									<ContentLoader height="50" width="100%" />
									<ContentLoader height="20" className="mt-2" />
									<ContentLoader height="50" width="100%" />
								</div>
							{:else}
								<div class="d-flex flex-column gap-4 mb-3 w100">
									{#if $PaymentsStore.ui.wizardType === eWizardType.Transfer}
										<Transfer />
									{:else if $PaymentsStore.ui.wizardType === eWizardType.Pay}
										<Pay />
									{:else if $PaymentsStore.ui.wizardType === eWizardType.Invoices}
										<Invoices />
									{/if}
								</div>
							{/if}
						</div>
					</Slide>

					<Slide index={1} slideWidthPercent={100 / numSlides}>
						<div class="d-flex flex-column gap-4 ai-s h100 p-3">
							{#if $PaymentsStore.ui.wizardTypeLoading}
								<div class="d-flex flex-column gap-2 w100">
									<ContentLoader height="20" />
									<ContentLoader height="50" width="100%" />
									<ContentLoader height="20" className="mt-2" />
									<ContentLoader height="50" width="100%" />
								</div>
							{:else}
								<Amount />
							{/if}
						</div>
					</Slide>

					<Slide index={2} slideWidthPercent={100 / numSlides} className="">
						<div class="d-flex flex-column gap-4 ai-s h100 p-3 p-r z3">
							{#if $PaymentsStore.ui.wizardTypeLoading}
								<div class="d-flex flex-column gap-2 w100">
									<ContentLoader height="20" />
									<ContentLoader height="50" width="100%" />
									<ContentLoader height="20" className="mt-2" />
									<ContentLoader height="50" width="100%" />
								</div>
							{:else}
								<Summary device="mobile" />
							{/if}
						</div>
					</Slide>
				</SlideWrapper> -->
			{/if}
		</div>

		{#if $device.desktop}
			<!-- ====== DESKTOP SUMMARY & ACTION ====== -->
			<div
				id="summaryWrap"
				bind:this={summaryWrapEl}
				class="d-flex flex-column ai-s mW100 align-self-stretch full-content-height sticky-container pb-3"
				style={_UIMobile ? 'width:100%;' : `width:380px; min-width:380px; max-width:380px; `}
				style:top="calc(var(--app-header-height) - 1px)"
			>
				<div id="paymentsSummaryWrap" class="d-flex flex-column gap-4 w100 flex-1 overflow-y-a py-4 scrollbar-thin pe-4">
					<div class="d-flex flex-column bg-frame ss">
						<span class="t-6 lh-sm mb-0 p-0 fs110 d-flex jc-between ai-c gap-1 w100 p-4 bb-1 b-light pb-3">
							Pool Details
							<SvgIcon icon="outline/blocks" size={16} />
						</span>
						<div class="d-flex flex-column gap-1 p-4 pt-4 fs95 t-4">
							{#if !$InvestmentsUIStore.newInvestment.offerID}
								<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
									{#if $InvestmentsUIStore.newInvestment.offerID}
										<!-- <SvgIcon icon="check-circle-green" size={20} className="svg-success" /> -->
									{:else}
										<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">1</span>
										<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select a pool to see details</span>
									{/if}
								</span>
								<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
									{#if $InvestmentsUIStore.newInvestment.sourceID}
										<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
									{:else}
										<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">2</span>
									{/if}
									<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select a funding wallet</span>
								</span>
								<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
									{#if $InvestmentsUIStore.newInvestment.amount}
										<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
									{:else}
										<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">3</span>
									{/if}
									<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Enter amount to stake</span>
								</span>
							{:else}
								<div class="d-flex ai-c gap-1 ai-c jc-s">
									<div class="d-flex ai-c">
										<!-- <div class="d-flex ai-s jc-s overflow-hidden" style="width: 15px; height: 30px; margin-right:1px;">
											<SvgIcon coinCode={$InvestmentsUIStore.newInvestment.offer?.coin1} showCoinCode={false} size={30} />
										</div>
										<div class="d-flex ai-s jc-s overflow-hidden" style="width: 15px; height: 30px;">
											<SvgIcon coinCode={$InvestmentsUIStore.newInvestment.offer?.coin2} showCoinCode={false} size={30} style="left:-15px; position: relative;" />
										</div> -->
										<InvestmentPair coin1={$InvestmentsUIStore.newInvestment.offer?.coin1 ?? ''} coin2={$InvestmentsUIStore.newInvestment.offer?.coin2 ?? ''} size={30} />
									</div>
									<span class="d-flex flex-column ai-s jc-s lh-sm fs100 t-6">
										<span>
											{$InvestmentsUIStore.newInvestment.offer?.name}
										</span>
									</span>
									<span class="fs90 t-5 text-neutral ms-auto d-flex flex-column lh-sm text-end">
										<span>
											Network: {$InvestmentsUIStore.newInvestment.offer?.network}
										</span>
										<span class="fs90 t-4 text-neutral">
											Protocol: {$InvestmentsUIStore.newInvestment.offer?.protocol}
										</span>
									</span>
								</div>
								<div class="d-flex flex-row gap-3 w100 ai-s mt-3">
									<div class="d-flex flex-column gap-1 lh-1 ai-c flex-1">
										<span class="fs120 t-6">{FormatString.Percentage($InvestmentsUIStore.newInvestment.offer?.apy ?? 0)}</span>
										<span class="fs80 t-4 text-neutral">APY</span>
									</div>
									<div class="d-flex flex-column gap-1 lh-1 ai-c flex-1">
										<span class="fs120 t-6">{FormatString.Percentage($InvestmentsUIStore.newInvestment.offer?.rewardAPY ?? 0)}</span>
										<span class="fs80 t-4 text-neutral">Reward APY</span>
									</div>
									<div class="d-flex flex-column gap-1 lh-1 ai-c flex-1">
										<span class="fs120 t-6">{FormatString.Percentage($InvestmentsUIStore.newInvestment.offer?.feeTier ?? 0)}</span>
										<span class="fs80 t-4 text-neutral">Fee Tier</span>
									</div>
									<div class="d-flex flex-column gap-1 lh-1 ai-c flex-1">
										<span class="fs120 t-6">{FormatString.CurrencyShort($InvestmentsUIStore.newInvestment.offer?.tvl ?? 0)}</span>
										<span class="fs80 t-4 text-neutral">TVL</span>
									</div>
								</div>
							{/if}
						</div>
					</div>
					<div class="d-flex flex-column gap-3" class:disabled={!$InvestmentsUIStore.newInvestment.offerID}>
						<div class="d-flex flex-column">
							<Label
								text="Funding Wallet"
								tip="Funding wallet is the wallet you are sending staking funds from. Withdrawals will be returned to the same wallet.\n\nOnly USDC and USDT on Ethereum network are currently supported."
							/>
							<Dropdown
								placeholder="Select a funding wallet"
								search
								accounts={$accounts.filter((account) => account.balanceFiat > 0 && account.coldStorageID && account.coins?.[0]?.network === 'ETH' && account.coins?.[0]?.coinCode !== 'ETH')}
								bind:selectedValue={$InvestmentsUIStore.newInvestment.sourceID}
								on:select={() => {
									investmentsServices.resetEstimate();
									investmentsServices.extractAssets();
								}}
								required
							/>
						</div>

						<div class="d-flex flex-column gap-1">
							<Label text="Amount" />
							<div class="d-flex flex-row gap-0 ai-s">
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
										style="min-width:120px;"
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
							<div class="d-flex flex-column gap-1 w100">
								<!-- <Label text="Transaction Settings" className="" /> -->
								<div class="routeSettingItem d-flex flex-row ai-c gap-3 w100">
									<span class="fs75 lh-1 db mb-2 t-6 text-neutral routeSettingItemLabel">Slippage Tolerance</span>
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
										className="w100 "
										inputSize={$device.desktop ? 'xs' : 'sm'}
										inputSuffixSymbol="%"
										on:set={() => estimateHandleInput(0)}
									/>
								</div>

								{#if $InvestmentsUIMiniStore.estimateLoading}
									<div class="d-flex flex-column ai-c gap-2 w100 mt-2">
										<ContentLoader height="24" />
										<ContentLoader height="24" />
									</div>
								{:else if $InvestmentsUIStore.estimate}
									<div class="routeSettingItem d-flex flex-row ai-c gap-3 w100 mt-2">
										<span class="fs75 lh-1 db t-6 text-neutral routeSettingItemLabel pt-0">Estimated Fees</span>
										<span class="fs90 t-6 text-neutral d-flex gap-2 ai-c">
											{FormatString.Currency($InvestmentsUIStore.estimate.toFees, {
												forceCrypto: true,
												currency: $InvestmentsUIStore.estimate.CoinTo?.coinCode ?? $InvestmentsUIStore.newInvestment.coinCode,
												showCurrency: true,
												maxDecimals: 8
											})}
										</span>
									</div>
									<div class="routeSettingItem d-flex flex-row ai-c gap-3 w100 mt-1">
										<span class="fs75 lh-1 db t-6 text-neutral routeSettingItemLabel pt-0">Estimated Total*</span>
										<span class="fs90 t-6 text-neutral d-flex gap-2 ai-c">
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
						<!-- {#if $InvestmentsUIStore.estimate}
							<div class="d-flex flex-column gap-1 w100">
								<Label text="Estimate" className="" />
								<div class="d-flex flex-column gap-1 w100">
									<span class="fs80 t-4 text-neutral">
										{FormatString.Currency($InvestmentsUIStore.estimate.fromAmountFiat)}
									</span>
								</div>
							</div>
						{/if} -->
					</div>
				</div>

				<div id="transactionMainAction" class="d-flex ai-c jc-c w100 mt-auto bottom-0 z3 bg-blur-nobg br-100 gap-2 pe-4" class:sticky-container={!mainActionDisabled}>
					<Button text="Cancel" size="xl" kind="default round" className="fs90 minW25" onClick={() => goto('/earn')} />
					<Button
						disabled={mainActionDisabled}
						text="Confirm"
						validate="payWrapSlot"
						kind="primary round"
						size="xl"
						className="w100"
						icon="arrow-right"
						iconAlign="right"
						iconSize={6}
						iconClass="ms-4"
						on:submit={() => investmentsServices.invest()}
					/>
				</div>
			</div>
		{:else}
			<!-- ====== MOBILE ACTION BUTTON ====== -->
			<div id="summaryWrap" class="d-flex flex-column ai-s w100 sticky-container bottom-0 bg-blur-nobg px-3 py-2">
				<!-- <div class="dots-indicator AlignCenter">
					{#if $PaymentsStore.ui.wizardType !== eWizardType.Invoices}
						<span class="dot" class:active={mobileStep === 0}></span>
						<span class="dot" class:active={mobileStep === 1}></span>
						<span class="dot" class:active={mobileStep === 2}></span>
					{/if}
				</div>
				<Button
					disabled={mainActionDisabled}
					text={mainActionText}
					validate="payWrapContainer"
					kind="primary round"
					size="xl"
					className="w100 opacity-1 mb-2"
					icon={mobileStep === 0 || mobileStep === 1 ? 'arrow-right' : undefined}
					iconAlign="right"
					iconSize={6}
					iconClass="ms-4"
					on:submit={handleSubmit}
				/> -->
			</div>
		{/if}
	</div>
{/if}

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
	}
</style>
