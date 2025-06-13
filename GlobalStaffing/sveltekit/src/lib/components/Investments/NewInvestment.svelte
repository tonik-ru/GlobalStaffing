<script lang="ts">
	import { onMount } from 'svelte';
	import { InvestmentsUIStore, InvestmentsUIData, InvestmentsServices, eInvestmentsType } from './services';
	import { device } from '$lib/services/utilities/general';
	import { navigationInterface } from '$components/Header/services';
	import Button from '$elements/Button.svelte';
	import Label from '$components/elements/Label.svelte';
	import Grid from '$components/elements/DataGrid/Grid.svelte';
	import Row from '$components/elements/DataGrid/Row.svelte';
	import Cell from '$components/elements/DataGrid/Cell.svelte';
	import SvgIcon from '$components/elements/SvgIcon.svelte';
	import { getParam } from '$services/utilities/urls';
	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
	import { FormatString } from '$services/utilities/format';
	const investmentsServices = new InvestmentsServices();
	const investmentsUIData = new InvestmentsUIData();
	let isMounted = false;
	let wrapEl: HTMLDivElement;
	let summaryWrapHeight: number;

	$: _UIMobile = ($device.width <= 992 && $navigationInterface.navigationFull) || ($device.width <= 992 && !$navigationInterface.navigationFull) ? true : false;
	$: mainActionDisabled = true;
	onMount(async () => {
		const type = getParam('type') as eInvestmentsType;
		await investmentsServices.initNewInvestment(type);
		isMounted = true;
	});
</script>

<div id="payWrapSlot" class="w100 {_UIMobile ? 'h-100' : 'd-flex flex-column flex-md-row gap-4 ai-s '}">
	<div
		id="payWrapContainer"
		bind:this={wrapEl}
		class="d-flex flex-column {_UIMobile ? 'p-0 full-content-height' : 'p-4 bg-frame-alt'} b-r ss w100"
		style="max-width:100%"
		bind:clientHeight={summaryWrapHeight}
	>
		{#if $device.desktop}
			<!-- ====== DESKTOP VIEW ====== -->
			<div id="payWrapContainerS1" class="d-flex flex-column gap-1 w100 ai-s">
				{#if isMounted}
					<Grid className="w100 mb0" componentClass="tlf" sortable dynamicHeaders={investmentsUIData.liquidityPoolsTableHeaders} allowToggle={false} search searchSize="sm">
						<div slot="toolbar-left">
							<Label text="Liquidity Pools" className="m0 p0" />
						</div>
						{#each $InvestmentsUIStore.liquidityPools.offers as offer}
							<Row className="fs90">
								<Cell className="fs100 t-5">
									<div class="d-flex ai-c gap-1 ai-c jc-s">
										<div class="d-flex ai-c">
											<div class="d-flex ai-s jc-s overflow-hidden" style="width: 11px; height: 22px; margin-right:1px;">
												<SvgIcon coinCode={offer.coin1} showCoinCode={false} size={22} />
											</div>
											<div class="d-flex ai-s jc-s overflow-hidden" style="width: 11px; height: 22px;">
												<SvgIcon coinCode={offer.coin2} showCoinCode={false} size={22} style="left:-11px; position: relative;" />
											</div>
										</div>
										<span>
											{offer.coin1}/{offer.coin2}
										</span>
									</div>
								</Cell>
								<Cell>{FormatString.Percentage(offer.apy)}</Cell>
								<Cell>{FormatString.CurrencyShort(offer.tvl)}</Cell>
								<Cell>{FormatString.Percentage(offer.feeTier)}</Cell>
								<Cell>{FormatString.CurrencyShort(offer.vol1)}</Cell>
								<Cell>{FormatString.CurrencyShort(offer.vol30)}</Cell>
							</Row>
						{/each}
					</Grid>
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
			class="d-flex flex-column gap-4 ai-s mW100 p-r align-self-stretch"
			style={_UIMobile ? 'width:100%;' : `width:380px; min-width:380px; max-width:380px; min-height: ${summaryWrapHeight}px;`}
		>
			<div id="transactionMainAction" class="d-flex ai-c jc-c w100 mt-auto bottom-0 z3 bg-blur-nobg br-100" class:sticky-container={!mainActionDisabled}>
				<Button
					disabled={mainActionDisabled}
					text="Invest"
					validate="payWrapSlot"
					kind="primary round"
					size="xl"
					className="w100"
					icon="arrow-right"
					iconAlign="right"
					iconSize={6}
					iconClass="ms-4"
					on:submit={() => alert('Invest')}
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
