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
	import Modal from '$components/elements/Modal.svelte';

	import Daterange from '$components/elements/Daterange.svelte';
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

	$: showDummyPopup = false;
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
							showCheckboxes={true}
							rowSelectable={false}
							itemRowClassName="fs90"
							overscanRows={5}
							search={false}
						>
							<!-- search={$InvestmentsUIStore.liquidityPools.offersVersionKey} -->
							<div slot="toolbar-left" class="d-flex flex-row flex-wrap gap-15 ai-e jc-s">
								<!-- <span>Filter: Client (if manager mode), Package, Facility, Date Range, Type of Invoice, Referral fee</span> -->

								<Dropdown
									label="Client *"
									required
									size="xs"
									className="t-5 "
									elementClass="fs90"
									items={[
										{ text: 'Client 1', value: '1' },
										{ text: 'Client 2', value: '2' }
									]}
									dropdownMinWidth={250}
									width={125}
									labelClass="fs70 mb-1"
									search
									itemsConstructor="text:Value, value:ID"
								/>

								<Dropdown
									label="Client"
									size="xs"
									className="t-5 "
									elementClass="fs90"
									items={[
										{ text: 'Client 1', value: '1' },
										{ text: 'Client 2', value: '2' }
									]}
									dropdownMinWidth={250}
									width={125}
									labelClass="fs70 mb-1"
									search
									itemsConstructor="text:Value, value:ID"
								/>
								<Dropdown
									label="Facility"
									size="xs"
									className="t-5 "
									elementClass="fs90"
									items={[
										{ text: 'SkyCore', value: '1' },
										{ text: '', value: '2' }
									]}
									dropdownMinWidth={250}
									width={125}
									labelClass="fs70 mb-1"
									search
									itemsConstructor="text:Value, value:ID"
								/>
								<Dropdown
									label="Package"
									size="xs"
									className="t-5 "
									elementClass="fs90"
									placeholder="Select a package"
									items={[
										{ text: 'Package 1', value: '1' },
										{ text: 'Package 2', value: '2' }
									]}
									dropdownMinWidth={250}
									width={130}
									labelClass="fs70 mb-1"
									search
									itemsConstructor="text:Value, value:ID"
								/>

								<Daterange label="Date Range" size="xs" width={180} componentClass="fs80" labelClass="fs70 mb-1" />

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
							</div>

							<div slot="customCell" class="w100" let:item let:header let:hoverIndex let:index>
								{#if header.id === 'item'}
									<div class="d-flex jc-between ai-c w100">
										<span class="fs90 t-5">{item.item}</span>
										{#if hoverIndex === index}
											<Button text="Details" size={14} kind="primary light wire round" icon="eye" iconSize={11} className="fs80 ps-2 t-6" onClick={() => (showDummyPopup = true)} />
										{/if}
									</div>
								{/if}
							</div>
						</GridVirtualUnframed>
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
					<span class="t-6 lh-sm mb-0 p-0 fs110 d-flex jc-s ai-c gap-2 w100">
						<SvgIcon icon="outline/invoice" size={16} />
						Invoice Details
					</span>
					<!-- <div class="d-flex flex-column bg-frame ss b-r">
						<span class="t-6 lh-sm mb-0 p-0 fs110 d-flex jc-between ai-c gap-1 w100 p-4 bb-1 b-light pb-3">
							Invoice
							<SvgIcon icon="outline/blocks" size={16} />
						</span>
						<div class="d-flex flex-column gap-1 p-4 pt-4 fs95 t-4">
							<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
								<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select items from the list</span>
							</span>
							<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
								<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">2</span>
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select source wallet</span>
							</span>
							<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
								<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">3</span>

								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select destination wallet</span>
							</span>
						</div>
					</div> -->
					<div class="d-flex flex-column gap-3">
						<div class="d-flex flex-column gap-1">
							<div class="d-flex flex-row gap-1 ai-c jc-between mb-1">
								<Label text="Client" className="m0 p0" />
								<Button text="Manage Clients" size={28} kind="default round" icon="outline/users" iconSize={12} className="fs80 px-25" />
							</div>
							<Dropdown placeholder="Select a recipient of the invoice" portalToBody search accounts={$accounts} required dropdownMinWidth={400} />
						</div>

						<div class="d-flex flex-row gap-1 fs90">
							<Input label="Invoice Date" size="xs" type="date" placeholder="Invoice Date..." componentClass="fs90" />
							<Input label="Due Date" size="xs" type="date" placeholder="Due Date..." componentClass="fs90" />
							<Input label="Expiration Date" size="xs" type="date" placeholder="Expiration Date..." componentClass="fs90" />
						</div>
						<Input label="Invoice Amount" format="currency" value={1700} readonly />

						<hr class="w100 my-1" />

						<Dropdown label="Receiving Wallet" portalToBody search accounts={$accounts} placeholder="Select a receiving wallet" required />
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

{#if showDummyPopup}
	<Modal bind:open={showDummyPopup} kind="crystal" message width={900}>
		<div class="d-flex flex-column gap-3">
			<div class="d-flex flex-row gap-2">
				<span class="fs90 t-6"> Hosting 40kW</span>
				<span class="fs90 t-6"> Date: 2021-01-01</span>
			</div>
			<Grid items={miningInvoiceUIData.invoiceTableDetailsItems} headerItems={miningInvoiceUIData.invoiceTableDetailsHeaders} height={400}></Grid>
		</div>
	</Modal>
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
