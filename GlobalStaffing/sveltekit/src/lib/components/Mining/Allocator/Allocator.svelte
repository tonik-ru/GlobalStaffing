<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { eNFTInvoiceCostType, eTransactionStatus } from '$lib/services/misc/types';
	import { cancelFetch } from '$lib/services/utilities/fetch';
	import { MiningPrepaymentStore, MiningPrepaymentUIStore, MiningPrepaymentUIData, MiningPrepaymentServices, MiningPaymentTransactionProgressUIStore } from './services';
	import { accounts, accountsIncludingSub, storeUpdate } from '$services/utilities/stores';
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
	import { MiningInvoiceUIStore } from '../Invoice/services';
	import { Payments, PaymentsStore } from '$components/Payments3/services';
	import TransactionStatus from '$components/Transactions/elements/TransactionStatus.svelte';

	import Daterange from '$components/elements/Daterange.svelte';
	import GridLoader from '$components/loaders/components/GridLoader.svelte';
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';
	import SlideWrapper from '$elements/MobileSlidePages/SlideWrapper.svelte';
	import Slide from '$elements/MobileSlidePages/Slide.svelte';
	import Checkbox from '$elements/Checkbox.svelte';
	const miningPrepaymentUIData = new MiningPrepaymentUIData();
	const miningPrepaymentServices = new MiningPrepaymentServices();
	const paymentsService = new Payments();

	let isMounted = false;
	let wrapEl: HTMLDivElement;
	let summaryWrapHeight: number;
	let summaryWrapEl: HTMLDivElement;

	$: _UIMobile = ($device.width <= 992 && $navigationInterface.navigationFull) || ($device.width <= 992 && !$navigationInterface.navigationFull) ? true : false;
	$: mainActionDisabled = true;
	$: if (
		$MiningPrepaymentStore.invoices?.filter((invoice) => invoice['_checked'] === true).length > 0 &&
		$MiningPrepaymentStore.invoices?.filter((invoice) => invoice['_checked'] === true).every((invoice) => invoice.ruleID > 0) &&
		$MiningPrepaymentStore.invoiceAmount > 0
	) {
		mainActionDisabled = false;
	} else {
		mainActionDisabled = true;
	}
	$: summaryWrapElWidth = summaryWrapEl?.offsetWidth;

	let items = [] as any[];
	let mobileStep = 0;
	const numSlides = 2;

	$: hasSelectedInvoices = ($MiningPrepaymentStore.invoices ?? []).some((inv) => inv._checked);
	$: mainActionText = mobileStep === 0 ? 'Continue' : 'Confirm';

	onMount(async () => {
		await miningPrepaymentServices.init();
		isMounted = true;
	});
	onDestroy(async () => {
		mobileStep = 0;
	});

	const handleCheckUpdate = async () => {
		await miningPrepaymentServices.handleInvoiceAmount();
	};

	const handleMobileSubmit = async () => {
		if (mobileStep === 0) {
			mobileStep = 1;
		} else {
			await miningPrepaymentServices.createTransaction();
		}
	};
</script>

{#if !$device.desktop && isProduction}
	<div class="fs150 t-6 flex !h-full w-full! items-center justify-center text-center">Staking is currently only available on desktop.</div>
{/if}

{#if $device.desktop || !isProduction}
	<div id="payWrapSlot" class="w-full! {_UIMobile ? '!h-full' : 'flex flex-col items-start gap-0 md:flex-row '}">
		<div
			id="payWrapContainer"
			bind:this={wrapEl}
			class="flex flex-col {_UIMobile ? 'full-content-height p-0' : 'p-4 pe-0'}  "
			style="max-width:100%; width: calc(100% - {summaryWrapElWidth}px)"
			bind:clientHeight={summaryWrapHeight}
		>
			{#if $device.desktop}
				<!-- ====== DESKTOP VIEW ====== -->
				<div id="payWrapContainerS1" class="flex w-full! flex-col items-start gap-6 pe-5">
					{#if isMounted}
						<div class="bg-frame b-r ss b-1 flex w-full! flex-row items-end justify-between gap-1 p-3">
							<div id="payWrapContainerS1Filters" class="flex w-full! flex-row flex-wrap items-end justify-start gap-1">
								<Dropdown
									label="Type"
									size="sm"
									className="t-5 "
									elementClass="fs90"
									items={miningPrepaymentUIData.typeOptions}
									dropdownMinWidth={250}
									width={90}
									itemsConstructor="text:Value, value:ID"
									bind:selectedValue={$MiningPrepaymentStore.selectedFilters.typeID}
								/>
								{#if $MiningPrepaymentUIStore.loadingFilters}
									<ContentLoader width={140} height={30} />
									<ContentLoader width={140} height={30} />
									<ContentLoader width={140} height={30} />
								{:else}
									{#each $MiningPrepaymentStore.filters as filter}
										<Dropdown
											label={filter.Name}
											size="sm"
											className="t-5 "
											width={140}
											search
											dropdownMinWidth={250}
											elementClass="fs90"
											placeholder="Select {filter.Name}"
											items={filter.Tags}
											itemsConstructor="text:tag, value:id"
											forceDefault={[{ tag: 'Any', id: 0 }]}
											bind:selectedValue={$MiningPrepaymentStore.selectedFilters[filter.Name]}
										/>
									{/each}
								{/if}
								<Daterange
									label="Date Range"
									size="sm"
									width={180}
									componentClass="fs80"
									labelClass="fs80 mb-1"
									bind:startDate={$MiningPrepaymentStore.selectedFilters.fromDt}
									bind:endDate={$MiningPrepaymentStore.selectedFilters.toDt}
								/>
							</div>

							<div class="flex flex-row items-center gap-1.5">
								<Button text="Rules" size="xs" kind="default" icon="pencil-square-o" iconSize={12} className="fs90 px-2" onClick={() => miningPrepaymentServices.showPaymentRules()} />
								<Button text="Search" size="xs" kind="primary" className="fs90 px-3" validate="payWrapContainerS1Filters" on:submit={() => miningPrepaymentServices.getInvoices()} />
							</div>
						</div>

						{#if $MiningInvoiceUIStore.loadingInvoices}
							<GridLoader />
						{:else}
							<GridVirtualUnframed
								tableClassName="w-full! mb0"
								items={$MiningPrepaymentStore.invoices ?? []}
								headerItems={$MiningPrepaymentStore.dynamicInvoiceTableHeaders}
								itemHeight={40}
								enableReordering={false}
								showActionsColumn={false}
								showGridLines={false}
								showCheckboxes={true}
								rowSelectable={false}
								itemRowClassName="fs90"
								overscanRows={5}
								search={false}
								checkedKey="_checked"
								on:checkUpdate={handleCheckUpdate}
								noDataMessage={$MiningInvoiceUIStore.invoicesKey === 0 ? 'Please apply filters to search for invoices' : 'No invoices found'}
								rowClick={(item) => miningPrepaymentServices.showInvoiceDetails(item)}
							>
								<div slot="customCell" class="w-full!" let:item let:header let:hoverIndex let:index>
									{#if header.id === 'memo'}
										<div class="flex w-full! items-center justify-between">
											<span class="fs90 lh-sm">{item.memo}</span>
											{#if hoverIndex === index}
												<Button
													text=""
													size={14}
													kind="primary light wire "
													icon="eye"
													iconSize={11}
													className="fs80 ps-1 t-6 pe-1"
													onClick={() => miningPrepaymentServices.showInvoiceDetails(item)}
												/>
											{/if}
										</div>
									{:else if header.id === 'nftID'}
										<span class="fs90">{$MiningPrepaymentStore.filters.find((filter) => filter.Name === 'Package')?.Tags.find((tag) => tag.id === String(item.nftID))?.tag ?? '--'}</span>
									{:else if header.id === 'typeID'}
										<span class="fs90">{miningPrepaymentUIData.typeOptions.find((option) => option.value === item.typeID)?.text ?? '--'}</span>
									{:else if header.id === 'amount'}
										<span class="fs90">{FormatString.Currency(miningPrepaymentServices.invoiceTotalFiat(item))}</span>
									{:else if header.id === 'clientID'}
										<span class="fs90">{$MiningPrepaymentStore.filters.find((filter) => filter.Name === 'Client')?.Tags.find((tag) => tag.id === String(item.clientID))?.tag ?? '--'}</span>
									{:else if header.id === 'locationID'}
										<span class="fs90 flex items-center justify-start gap-1">
											{#if !item.ruleID}
												<SvgIcon icon="warning-black" size={12} className="fs90 text-warning" data-tip="No payment rule applied" />
											{/if}
											{$MiningPrepaymentStore.filters.find((filter) => filter.Name === 'Facility')?.Tags.find((tag) => tag.id === String(item.locationID))?.tag ?? '--'}
										</span>
									{/if}
								</div>
							</GridVirtualUnframed>
						{/if}
					{:else}
						<GridLoader />
					{/if}
				</div>
			{:else}
				<!-- ====== MOBILE VIEW (SLIDER) ====== -->
				<SlideWrapper bind:activeSlide={mobileStep} {numSlides} validate className="allocatorUISlideWrapper" let:isSwiping>
					<Slide index={0} slideWidthPercent={100 / numSlides}>
						<div class="flex w-full! flex-col gap-3 p-4">
							<div class="bg-frame b-r ss b-1 flex w-full! flex-col gap-2 p-3">
								<Dropdown
									label="Type"
									size="sm"
									className="t-5"
									elementClass="fs90"
									items={miningPrepaymentUIData.typeOptions}
									dropdownMinWidth={250}
									itemsConstructor="text:Value, value:ID"
									bind:selectedValue={$MiningPrepaymentStore.selectedFilters.typeID}
								/>
								{#if $MiningPrepaymentUIStore.loadingFilters}
									<ContentLoader width="100%" height={30} />
								{:else}
									{#each $MiningPrepaymentStore.filters as filter}
										<Dropdown
											label={filter.Name}
											size="sm"
											className="t-5"
											search
											dropdownMinWidth={250}
											elementClass="fs90"
											placeholder="Select {filter.Name}"
											items={filter.Tags}
											itemsConstructor="text:tag, value:id"
											forceDefault={[{ tag: 'Any', id: 0 }]}
											bind:selectedValue={$MiningPrepaymentStore.selectedFilters[filter.Name]}
										/>
									{/each}
								{/if}
								<Daterange
									label="Date Range"
									size="sm"
									componentClass="fs80"
									labelClass="fs80 mb-1"
									bind:startDate={$MiningPrepaymentStore.selectedFilters.fromDt}
									bind:endDate={$MiningPrepaymentStore.selectedFilters.toDt}
								/>
								<div class="mt-2 flex flex-row items-center gap-2">
									<Button text="Rules" size="sm" kind="default" icon="pencil-square-o" iconSize={12} className="fs90 flex-1" onClick={() => miningPrepaymentServices.showPaymentRules()} />
									<Button text="Search" size="sm" kind="primary" className="fs90 flex-1" validate="allocatorUISlideWrapper" on:submit={() => miningPrepaymentServices.getInvoices()} />
								</div>
							</div>

							{#if isMounted}
								{#if $MiningInvoiceUIStore.loadingInvoices}
									<GridLoader />
								{:else if ($MiningPrepaymentStore.invoices ?? []).length > 0}
									<div class="flex w-full! flex-col gap-2">
										{#each $MiningPrepaymentStore.invoices ?? [] as invoice, i}
											<button
												class="allocatorCard bg-frame b-1 b-r flex w-full! flex-row items-start gap-3 p-3 text-left"
												class:selected={invoice._checked}
												on:click={() => {
													invoice._checked = !invoice._checked;
													handleCheckUpdate();
												}}
											>
												<Checkbox checked={invoice._checked} size="sm" />
												<div class="flex w-full! flex-col gap-2">
													<div class="flex w-full! items-center justify-between gap-2">
														<span class="fs95 t-6 flex-1">{invoice.memo}</span>
														<span class="fs90 t-6">{FormatString.Currency(miningPrepaymentServices.invoiceTotalFiat(invoice))}</span>
														<button class="detailsBtn b-r flex items-center justify-center p-2.5" on:click|stopPropagation={() => miningPrepaymentServices.showInvoiceDetails(invoice)}>
															<SvgIcon icon="eye" size={18} />
														</button>
													</div>
													<div class="flex w-full! items-center justify-between gap-2">
														<span class="fs80 text-neutral flex items-center gap-1">
															{#if !invoice.ruleID}
																<SvgIcon icon="warning-black" size={12} className="text-warning" data-tip="No payment rule applied" />
															{/if}
															{$MiningPrepaymentStore.filters.find((f) => f.Name === 'Package')?.Tags.find((t) => t.id === String(invoice.nftID))?.tag ?? '--'}
														</span>
														<span class="fs80 text-neutral">{miningPrepaymentUIData.typeOptions.find((o) => o.value === invoice.typeID)?.text ?? '--'}</span>
													</div>
												</div>
											</button>
										{/each}
									</div>
								{:else}
									<div class="flex w-full! flex-col items-center justify-center gap-2 p-6">
										<span class="fs90 text-neutral">{$MiningInvoiceUIStore.invoicesKey === 0 ? 'Apply filters to search' : 'No invoices found'}</span>
									</div>
								{/if}
							{:else}
								<GridLoader />
							{/if}
						</div>
					</Slide>

					<Slide index={1} slideWidthPercent={100 / numSlides} className="relative">
						<div class="z3 relative flex h-full! flex-col items-start gap-5 p-4">
							<div class="bg-frame ss b-r flex w-full! flex-col p-3">
								<span class="t-6 lh-sm fs100 mb-3 flex w-full! items-center justify-start gap-2">
									<SvgIcon icon="outline/blocks" size={14} />
									Allocator Summary
								</span>
								<div class="flex flex-col gap-1">
									<div class="flex items-center justify-between">
										<span class="fs85 text-neutral">Selected Items</span>
										<span class="fs90 t-6">{($MiningPrepaymentStore.invoices ?? []).filter((i) => i._checked).length}</span>
									</div>
									<div class="flex items-center justify-between">
										<span class="fs85 text-neutral">Total Amount</span>
										<span class="fs100 t-6">{FormatString.Currency($MiningPrepaymentStore.invoiceAmount ?? 0)}</span>
									</div>
								</div>
							</div>
						</div>
					</Slide>
				</SlideWrapper>
			{/if}
		</div>

		{#if $device.desktop}
			<div
				id="summaryWrap"
				bind:this={summaryWrapEl}
				class="mW100 full-content-height sticky-container flex flex-col items-start self-stretch pb-3"
				style={_UIMobile ? 'width:100%;' : `width:380px; min-width:380px; max-width:380px; `}
				style:top="calc(var(--app-header-height) - 1px)"
			>
				<div id="paymentsSummaryWrap" class="overflow-y-a scrollbar-thin flex w-full! flex-1 flex-col gap-6 py-4 pe-4">
					<div class="bg-frame ss b-r flex flex-col">
						<span class="t-6 lh-sm fs110 bb-1 b-light mb-0 flex w-full! items-center justify-between gap-1 p-0 p-4 pb-3">
							Allocator
							<SvgIcon icon="outline/blocks" size={16} />
						</span>
						<div class="fs95 t-4 flex flex-col gap-1 p-4 pt-4">
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $MiningPrepaymentStore.invoiceAmount > 0}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">1</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select items from the list</span>
							</span>
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $MiningPrepaymentStore.invoices?.filter((invoice) => invoice['_checked'] === true).length > 0 && $MiningPrepaymentStore.invoices
										?.filter((invoice) => invoice['_checked'] === true)
										.every((invoice) => invoice.ruleID > 0)}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">2</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Mapped to payment rules</span>
							</span>
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $MiningPrepaymentStore.invoiceAmount > 0}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">3</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Total amount automatically calculated</span>
							</span>
						</div>
					</div>
					<div class="flex flex-col gap-6">
						<!-- {#if $MiningPrepaymentUIStore.loadingWallets}
							<ContentLoader height={45} />
						{:else}
							<Dropdown
								label="Source Wallet"
								placeholder="Select a source wallet"
								portalToBody
								search
								accounts={$PaymentsStore.accounts.fromList}
								required
								dropdownMinWidth={400}
								bind:selectedValue={$PaymentsStore.transaction.fromAccountID}
								on:select={() => paymentsService.accountsInit(1)}
							/>
						{/if}
						{#if $MiningPrepaymentUIStore.loadingWallets}
							<ContentLoader height={45} />
						{:else}
							<Dropdown
								label="Destination Wallet"
								portalToBody
								search
								accounts={$PaymentsStore.accounts.toList}
								placeholder="Select a destination wallet"
								required
								bind:selectedValue={$PaymentsStore.transaction.toAccountID}
								on:select={() => paymentsService.accountsInit(2)}
							/>
						{/if} -->

						<Input label="Amount" format="currency" readonly bind:valueUnmasked={$MiningPrepaymentStore.invoiceAmount} />
					</div>
				</div>

				<div id="transactionMainAction" class="z3 bg-blur-nobg br-100 bottom-0 mt-auto flex w-full! items-center justify-center gap-2 pe-4" class:sticky-container={!mainActionDisabled}>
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
						on:submit={() => miningPrepaymentServices.createTransaction()}
					/>
				</div>
			</div>
		{:else}
			<!-- ====== MOBILE ACTION BUTTON ====== -->
			<div id="summaryWrapMobile" class="sticky-container bg-blur-nobg bottom-0 flex w-full! flex-col items-start px-3 py-2">
				<div class="dots-indicator mb-2 flex w-full! items-center justify-center gap-2">
					<span class="dot" class:active={mobileStep === 0}></span>
					<span class="dot" class:active={mobileStep === 1}></span>
				</div>
				<Button
					disabled={mobileStep === 0 ? !hasSelectedInvoices : mainActionDisabled}
					text={mainActionText}
					validate="allocatorUISlideWrapper"
					kind="primary round"
					size="xl"
					className="w-full! mb-2"
					icon={mobileStep === 0 ? 'arrow-right' : undefined}
					iconAlign="right"
					iconSize={6}
					iconClass="ms-4"
					on:submit={handleMobileSubmit}
				/>
			</div>
		{/if}
	</div>
{/if}

{#if $MiningPrepaymentUIStore.showInvoiceDetails}
	<Modal bind:open={$MiningPrepaymentUIStore.showInvoiceDetails} kind="crystal" message width={900}>
		<div class="flex flex-col gap-6">
			<div class="flex flex-col gap-1">
				<span class="fs90 t-6 lh-sm"> {$MiningPrepaymentUIStore.invoiceDetails.memo}</span>
				<span class="fs90 t-6 lh-sm"
					>{$MiningPrepaymentStore.filters.find((filter) => filter.Name === 'Package')?.Tags.find((tag) => tag.id === String($MiningPrepaymentUIStore.invoiceDetails.nftID))?.tag ?? '--'}</span
				>
			</div>
			<Grid
				items={$MiningPrepaymentUIStore.invoiceDetails.items.every((item) => item.items.length > 0)
					? $MiningPrepaymentUIStore.invoiceDetails.items.flatMap((item) => item.items)
					: ($MiningPrepaymentUIStore.invoiceDetails.items?.[0]?.items ?? [])}
				headerItems={miningPrepaymentUIData.invoiceTableDetailsHeaders}
				cellClass="fs90"
				height={400}
			>
				<div slot="customCell" class="w-full!" let:item let:header>
					{#if header?.id === 'amountFiat'}
						<span class="fs90">{FormatString.Currency(item.amountFiat ?? 0, { minDecimals: 4 })}</span>
					{:else if header?.id === 'subTotal'}
						<span class="fs90">{FormatString.Currency(item.amountFiat * (item.qty ?? 1))}</span>
					{/if}
				</div>
			</Grid>
		</div>
	</Modal>
{/if}

{#if $MiningPrepaymentUIStore.showPaymentRules}
	<Modal
		bind:open={$MiningPrepaymentUIStore.showPaymentRules}
		kind="crystal"
		message
		width={800}
		on:close={() => {
			miningPrepaymentServices.clearPaymentRules();
			miningPrepaymentServices.getInvoices();
		}}
		contentClass="p-0"
	>
		<div class="flex flex-col gap-6">
			<div class="bb-1 b-light flex flex-row items-center justify-between gap-1 p-3">
				<span class="fs110 t-6 lh-1">Payment Rules</span>
				<Button text="Add Rule" size="xs" kind="primary" icon="add-plus" iconSize={12} className="fs90 " onClick={() => miningPrepaymentServices.addPaymentRule()} />
			</div>

			<div class="flex flex-col gap-1 p-3 pt-0">
				{#if $MiningPrepaymentStore.paymentNewRule && $MiningPrepaymentStore.paymentNewRule.id !== undefined}
					{#if $MiningPrepaymentStore.paymentNewRule.id > 1}
						<span class="fs90 t-6 lh-sm">
							Editing Rule ID: {$MiningPrepaymentStore.paymentNewRule.id}
						</span>
					{/if}
					<div
						class="maxW100 bg-frame ss b-r b-1 b-light mb-3 grid w-full grid-cols-1 items-end gap-2 overflow-visible p-2 sm:grid-cols-2 lg:grid-cols-[auto_minmax(0,1fr)_minmax(0,1fr)_minmax(0,1fr)_auto]"
					>
						<div class="fs90 t-6 lh-sm">
							<Dropdown
								label="Type"
								required
								size="xs"
								className=""
								elementClass="fs90"
								disabled={$MiningPrepaymentStore.paymentNewRule.id > 0}
								items={miningPrepaymentUIData.typeOptions.filter((option) => option.value !== eNFTInvoiceCostType.Any)}
								dropdownMinWidth={250}
								search
								itemsConstructor="text:Value, value:ID"
								bind:selectedValue={$MiningPrepaymentStore.paymentNewRule.typeID}
							/>
						</div>
						<div class="fs90 t-6 lh-sm">
							<Dropdown
								label="Facility"
								placeholder="Select a facility"
								className=""
								size="xs"
								disabled={$MiningPrepaymentStore.paymentNewRule.id > 0}
								search
								dropdownMinWidth={250}
								items={$MiningPrepaymentStore.filters.find((filter) => filter.Name === 'Facility')?.Tags ?? []}
								itemsConstructor="text:tag, value:id"
								bind:selectedValue={$MiningPrepaymentStore.paymentNewRule.locationID}
							/>
						</div>
						<div class="fs90 t-6 lh-sm">
							<Dropdown
								label="Source Wallet"
								placeholder="Source Wallet"
								className=""
								size="xs"
								search
								accounts={$accountsIncludingSub}
								minimal
								required
								dropdownMinWidth={400}
								bind:selectedValue={$MiningPrepaymentStore.paymentNewRule.sourceAccountID}
								on:select={() => paymentsService.accountsInit(1)}
							/>
						</div>
						<div class="fs90 t-6 lh-sm">
							<Dropdown
								label="Destination Wallet"
								className=""
								size="xs"
								search
								accounts={$accountsIncludingSub}
								minimal
								placeholder="Destination Wallet"
								dropdownMinWidth={400}
								required
								bind:selectedValue={$MiningPrepaymentStore.paymentNewRule.destinationAccountID}
								on:select={() => paymentsService.accountsInit(2)}
							/>
						</div>
						<div class="flex flex-row items-end gap-1 whitespace-nowrap sm:col-span-2 sm:justify-end lg:col-span-1">
							<Button text="Save" size="xs" kind="primary light" className="fs90" onClick={() => miningPrepaymentServices.savePaymentRules()} />
							<Button icon="close" size="xs" iconSize={10} kind="default" className="fs90 text-default" onClick={() => miningPrepaymentServices.cancelNewPaymentRule()} />
						</div>
					</div>
				{/if}

				{#key $MiningPrepaymentUIStore.rulesKey}
					{#if $MiningPrepaymentStore.paymentRules.length > 0}
						{#if $device.desktop}
							<Grid
								headerItems={miningPrepaymentUIData.paymentRulesTableHeaders}
								sortable
								items={$MiningPrepaymentStore.paymentRules}
								actionCellClass="p0 m0"
								itemHeight={40}
								search
								searchSize="xs"
								className="mb-0"
								searchClass="w-full! dw100"
							>
								<div slot="customCell" class="fs85 w-full!" let:item let:header>
									{#if header?.id === 'typeID'}
										<span class="fs90 t-5">{miningPrepaymentUIData.typeOptions.find((option) => option.value === item.typeID)?.text ?? '--'}</span>
									{:else if header?.id === 'locationID'}
										<span class="fs90 t-5">{$MiningPrepaymentStore.filters.find((filter) => filter.Name === 'Facility')?.Tags.find((tag) => tag.id === String(item.locationID))?.tag ?? '--'}</span>
									{:else if header?.id === 'sourceAccountID'}
										<span class="fs90 t-5" data-tip={$accountsIncludingSub.find((account) => account.id === item.sourceAccountID)?.displayName ?? undefined}
											>{$accountsIncludingSub.find((account) => account.id === item.sourceAccountID)?.displayNameShort ?? `Missing Wallet ID ${item.sourceAccountID}`}</span
										>
									{:else if header?.id === 'destinationAccountID'}
										<span class="fs90 t-5" data-tip={$accountsIncludingSub.find((account) => account.id === item.destinationAccountID)?.displayName ?? undefined}
											>{$accountsIncludingSub.find((account) => account.id === item.destinationAccountID)?.displayNameShort ?? `Missing Wallet ID ${item.destinationAccountID}`}</span
										>
									{/if}
								</div>
								<div slot="actions" class="fs85 p0 m0 w-full!" style="height: 40px;" let:item>
									<Button
										icon="pencil-square-o"
										iconSize={12}
										size={22}
										kind="transparent"
										className="fs90 p-2 wa"
										style="height: 40px; max-height:40px !important;"
										onClick={() => miningPrepaymentServices.editPaymentRule(item.id)}
									/>
									<Button
										icon="trash-o"
										iconSize={12}
										size={22}
										kind="transparent"
										className="fs90 p-2 wa"
										style="height: 40px; max-height:40px !important;"
										onClick={() => miningPrepaymentServices.deletePaymentRule(item.id)}
									/>
								</div>
							</Grid>
						{:else}
							<div class="flex flex-col gap-2">
								{#each $MiningPrepaymentStore.paymentRules as rule}
									<div class="ruleCard bg-frame b-1 b-r ss flex w-full! flex-col gap-3 p-3">
										<div class="flex w-full! items-start justify-between gap-2">
											<div class="flex flex-col gap-1">
												<span class="fs80 text-neutral">Type</span>
												<span class="fs95 t-6">{miningPrepaymentUIData.typeOptions.find((o) => o.value === rule.typeID)?.text ?? '--'}</span>
											</div>
											<div class="flex flex-row items-center gap-1">
												<Button icon="pencil-square-o" iconSize={14} size={28} kind="default light" onClick={() => miningPrepaymentServices.editPaymentRule(rule.id)} />
												<Button icon="trash-o" iconSize={14} size={28} kind="danger light" onClick={() => miningPrepaymentServices.deletePaymentRule(rule.id)} />
											</div>
										</div>
										<div class="flex flex-col gap-1">
											<span class="fs80 text-neutral">Facility</span>
											<span class="fs90 t-6">{$MiningPrepaymentStore.filters.find((f) => f.Name === 'Facility')?.Tags.find((t) => t.id === String(rule.locationID))?.tag ?? '--'}</span>
										</div>
										<div class="grid grid-cols-2 gap-3">
											<div class="flex flex-col gap-1">
												<span class="fs80 text-neutral">Source Wallet</span>
												<span class="fs90 t-6">{$accountsIncludingSub.find((a) => a.id === rule.sourceAccountID)?.displayNameShort ?? `ID ${rule.sourceAccountID}`}</span>
											</div>
											<div class="flex flex-col gap-1">
												<span class="fs80 text-neutral">Destination Wallet</span>
												<span class="fs90 t-6">{$accountsIncludingSub.find((a) => a.id === rule.destinationAccountID)?.displayNameShort ?? `ID ${rule.destinationAccountID}`}</span>
											</div>
										</div>
									</div>
								{/each}
							</div>
						{/if}
						<!-- {#each $MiningPrepaymentStore.paymentRules as rule}
						<div class="flex flex-row justify-between items-end gap-2 w-full! maxW100 grow-0">
							<div class="flex-1 flex flex-row gap-2 w-full! items-end">
								<div class="fs90 t-6 lh-sm w25 grow-0 flex">
									<Dropdown
										label="Type"
										required
										size="xs"
										className="t-5 grow-0"
										elementClass="fs90"
										items={miningPrepaymentUIData.typeOptions}
										dropdownMinWidth={250}
										search
										itemsConstructor="text:Value, value:ID"
										bind:selectedValue={rule.typeID}
									/>
								</div>
								<div class="fs90 t-6 lh-sm w25 grow-0 flex">
									<Dropdown
										label="Location"
										placeholder="Select a location"
										className="grow-0"
										size="xs"
										search
										dropdownMinWidth={400}
										items={$MiningPrepaymentStore.filters.find((filter) => filter.Name === 'Facility')?.Tags ?? []}
										itemsConstructor="text:tag, value:id"
										bind:selectedValue={rule.locationID}
									/>
								</div>
								<div class="fs90 t-6 lh-sm w25 grow-0 flex">
									<Dropdown
										label="Source Wallet"
										placeholder="Source Wallet"
										className="grow-0"
										size="xs"
										minimal
										search
										accounts={$PaymentsStore.accounts.fromList}
										required
										dropdownMinWidth={400}
										bind:selectedValue={rule.sourceAccountID}
										on:select={() => paymentsService.accountsInit(1)}
									/>
								</div>
								<div class="fs90 t-6 lh-sm w25 grow-0 flex">
									<Dropdown
										label="Destination Wallet"
										className="grow-0"
										size="xs"
										search
										minimal
										accounts={$PaymentsStore.accounts.toList}
										placeholder="Destination Wallet"
										dropdownMinWidth={400}
										required
										bind:selectedValue={rule.destinationAccountID}
										on:select={() => paymentsService.accountsInit(2)}
									/>
								</div>
							</div>
							<div class="ms-auto">
								<Button icon="trash-o" size="xs" kind="default" className="fs90" onClick={() => miningPrepaymentServices.deletePaymentRule(rule.id)} />
							</div>
						</div>
					{/each} -->
					{:else if $MiningPrepaymentStore.paymentNewRule && $MiningPrepaymentStore.paymentNewRule.id === undefined}
						<span class="fs90 t-6 lh-sm bg-frame ss b-r b-1 b-light p-3 text-center">No payment rules found</span>
					{/if}
				{/key}
			</div>
		</div>
	</Modal>
{/if}

{#if $MiningPaymentTransactionProgressUIStore.open}
	<Modal
		bind:open={$MiningPaymentTransactionProgressUIStore.open}
		kind="crystal"
		actionKind="primary"
		singleAction={false}
		actionText="Bulk Approve & Sign"
		contentClass="b-r"
		hidePrimaryButton={$MiningPaymentTransactionProgressUIStore.transactions.filter(
			(item) => item?.details?.transactions?.[0]?.confirmStatus === eTransactionStatus.AdminConfirmation || item?.details?.transactions?.[0]?.confirmStatus === eTransactionStatus.MPCSignature
		).length <= 1}
		on:submit={() => goto('/approvals')}
		on:close={() => miningPrepaymentServices.getInvoices()}
		width={600}
	>
		<slot name="background" class="b-r">
			<CanvasBlobBackground blur={4} className="absolute top-0 left-0 w-full! !h-full b-r z1" width="100%" height="100%" opacity={0.3} />
		</slot>
		<div class="z2 relative flex flex-col gap-6">
			<div class="flex flex-row items-center justify-between gap-1">
				<span class="fs120 t-6 lh-sm">Processing Transactions</span>
				<span class="fs85 t-4 lh-1 bg-default b-r t-6 p-2">Total: {$MiningPaymentTransactionProgressUIStore.transactions.length}</span>
			</div>
			<div class="flex flex-col gap-2">
				{#if Array.isArray($MiningPaymentTransactionProgressUIStore?.transactions) && $MiningPaymentTransactionProgressUIStore?.transactions?.length > 0}
					{#each $MiningPaymentTransactionProgressUIStore.transactions as item, index}
						<div
							class="maxW100 bg-blur ss b-r c-p h-default relative flex w-full! grow-0 flex-row items-center justify-between gap-2 p-3"
							on:click={() => item && item.transaction?.transactionID && miningPrepaymentServices.showTransactionDetails(item)}
							on:keyup={(e) => e.key === 'Enter' && item && item.transaction?.transactionID && miningPrepaymentServices.showTransactionDetails(item)}
							role="button"
							tabindex="0"
						>
							<div class="flex flex-row items-center justify-center gap-2">
								<div class="flex flex-row items-center justify-center gap-2">
									<span class="fs75 t-6 lh-1 br-100 ss flex items-center justify-center bg-white" style="width: 26px; height: 26px;">{index + 1}</span>
								</div>
								<div class="flex flex-col gap-1">
									{#if item}
										<span class="fs90 t-6 lh-1">{item.group?.[0]?.memo || item.details?.transactions?.[0]?.description || ''}</span>
										{#if item.details?.transactions?.[0]?.id}
											<span class="fs80 t-4 lh-1">
												Transaction ID:
												{item.details?.transactions?.[0]?.id}
											</span>
										{:else if Array.isArray(item.transaction?.errors) && item.transaction?.errors.length}
											<span class="fs80 t-4 lh-1 flex flex-row items-center gap-1">
												<SvgIcon icon="warning-red" size={12} />
												{item.transaction?.errors?.[0]?.Value}
											</span>
										{/if}
									{:else}
										<span class="fs90 t-6 lh-1">Preparing Transaction #{index + 1}</span>
									{/if}
								</div>
							</div>
							<div class="flex flex-col items-end justify-end gap-1">
								<div class="fs80 t-6 lh-1 flex flex-row items-center justify-end gap-2">
									{#if item && item.transaction?.transactionID}
										{#if item.details?.transactions?.[0]}
											<TransactionStatus transaction={item.details?.transactions?.[0] ?? {}} loaderPosition="right" />
										{:else}
											<span class="">In Progress</span>
											<SpinLoader size={20} />
										{/if}
									{:else if Array.isArray(item?.transaction?.errors) && item?.transaction?.errors?.length > 0}
										<span></span>
									{:else}
										<span class="fs80 t-6 lh-1">Preparing</span>
										<SpinLoader size={20} />
									{/if}
									<!-- {#if item}
										{#if item.details?.transactions?.[0]?.confirmStatus === eTransactionStatus.Complete}
											<span class="fs80 t-6 lh-1">Success</span>
											<SvgIcon icon="check-circle-green" size={20} />
										{:else}
											<span class="fs80 t-6 lh-1">In Progress</span>
											<SpinLoader size={20} />
										{/if}
									{:else}
										<span class="fs80 t-6 lh-1">In Progress</span>
										<SpinLoader size={20} />
									{/if} -->
								</div>
							</div>
						</div>
					{/each}
				{/if}
			</div>

			<!-- <div class="flex flex-row justify-center items-center gap-2">
				<Button text="Bulk Approve & Sign" kind="primary" size="lg round" className="" onClick={() => goto('/approvals')} />
			</div> -->
		</div>
	</Modal>
{/if}

<style>
	.ruleCard {
		transition: border-color 0.2s ease;
	}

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

		:global(.allocatorUISlideWrapper) {
			background: linear-gradient(320deg, rgba(9, 137, 249, 0.15) -100%, rgba(255, 255, 255, 0) 60%, var(--bg-frame) 100%);
		}

		.allocatorCard {
			transition:
				border-color 0.2s ease,
				background-color 0.2s ease;
		}

		.allocatorCard.selected {
			border-color: var(--bba-primary);
		}

		.detailsBtn {
			border: 1px solid var(--border-color);
			background: var(--bg-white);
			color: var(--text-color);
		}
	}
</style>
