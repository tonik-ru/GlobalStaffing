<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { cancelFetch } from '$lib/services/utilities/fetch';
	import { MiningInvoiceStore, MiningInvoiceUIStore, MiningInvoiceUIData } from './services';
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
	import { Approvals } from '$components/Header/services';
	import { goto } from '$app/navigation';
	import Slider from '$components/elements/Slider.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import GridVirtualUnframed from '$components/elements/DataGrid/GridVirtualUnframed.svelte';
	import MultiSelect from '$components/elements/MultiSelect.svelte';
	import ButtonDrawer from '$components/elements/ButtonDrawer.svelte';
	import SpinLoader from '$components/loaders/SpinLoader.svelte';

	const miningInvoiceUIData = new MiningInvoiceUIData();

	let isMounted = false;
	let wrapEl: HTMLDivElement;
	let summaryWrapHeight: number;
	let summaryWrapEl: HTMLDivElement;

	$: _UIMobile = ($device.width <= 992 && $navigationInterface.navigationFull) || ($device.width <= 992 && !$navigationInterface.navigationFull) ? true : false;
	$: mainActionDisabled = true;
	$: if (true) {
		mainActionDisabled = false;
	} else {
		mainActionDisabled = true;
	}
	$: summaryWrapElWidth = summaryWrapEl?.offsetWidth;

	let items = [] as any[];
	onMount(async () => {
		// items = structuredClone($InvestmentsUIStore.liquidityPools?.offers) ?? [];
		items = miningInvoiceUIData.invoiceTableItems;
		isMounted = true;
	});
	onDestroy(async () => {});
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
							{items}
							headerItems={miningInvoiceUIData.invoiceTableHeaders}
							itemHeight={35}
							enableReordering={false}
							showActionsColumn={false}
							showGridLines={false}
							showCheckboxes={false}
							rowSelectable={true}
							itemRowClassName="fs90"
							rowClick={(item) => alert('click')}
							overscanRows={5}
							search
						>
							<!-- search={$InvestmentsUIStore.liquidityPools.offersVersionKey} -->
							<div slot="toolbar-left" class="d-flex flex-row flex-wrap gap-15 ai-e jc-s">
								<span>Filter: Client, Package, Date Range </span>

								<!-- {#each $InvestmentsUIStore?.liquidityPools?.filters as filter, i}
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
								{/each} -->
							</div></GridVirtualUnframed
						>
					{:else}
						<ActivityLoader />
					{/if}
				</div>
			{/if}
		</div>

		{#if $device.desktop}
			<div
				id="summaryWrap"
				bind:this={summaryWrapEl}
				class="d-flex flex-column ai-s mW100 align-self-stretch full-content-height sticky-container pb-3"
				style={_UIMobile ? 'width:100%;' : `width:380px; min-width:380px; max-width:380px; `}
				style:top="calc(var(--app-header-height) - 1px)"
			>
				<div id="paymentsSummaryWrap" class="d-flex flex-column gap-4 w100 flex-1 overflow-y-a py-4 scrollbar-thin pe-4">
					<div class="d-flex flex-column bg-frame ss b-r">
						<span class="t-6 lh-sm mb-0 p-0 fs110 d-flex jc-between ai-c gap-1 w100 p-4 bb-1 b-light pb-3">
							Invoice
							<SvgIcon icon="outline/blocks" size={16} />
						</span>
						<!-- <div class="d-flex flex-column gap-1 p-4 pt-4 fs95 t-4">
							{#if !$InvestmentsUIStore.newInvestment.offerID}
								<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
									{#if $InvestmentsUIStore.newInvestment.offerID}{:else}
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
									<div class="d-flex ai-c"></div>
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
						</div> -->
					</div>
					<div class="d-flex flex-column gap-3">
						<div class="d-flex flex-column">
							<Dropdown
								label="Receiving wallet"
								placeholder="Receiving wallet"
								portalToBody
								search
								accounts={$accounts.filter((account) => account.balanceFiat > 0 && account.coldStorageID && account.coins?.[0]?.network === 'ETH' && account.coins?.[0]?.coinCode !== 'ETH')}
								required
							/>
							<Dropdown
								label="Client"
								placeholder="Client"
								portalToBody
								search
								accounts={$accounts.filter((account) => account.balanceFiat > 0 && account.coldStorageID && account.coins?.[0]?.network === 'ETH' && account.coins?.[0]?.coinCode !== 'ETH')}
								required
							/>
						</div>

						<div class="d-flex flex-column gap-1">
							<Label text="Amount" />
							<div class="d-flex flex-row gap-0 ai-s">
								<!-- <Input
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
								{/if} -->
							</div>
						</div>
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
