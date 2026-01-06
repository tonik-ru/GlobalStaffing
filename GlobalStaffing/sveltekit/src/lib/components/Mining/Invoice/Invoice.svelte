<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { cancelFetch } from '$lib/services/utilities/fetch';
	import { MiningInvoiceServices, MiningInvoiceUIData, MiningInvoiceStore, MiningInvoiceUIStore, InvoiceCreatedModalStore } from './services';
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
	import GridLoader from '$components/loaders/components/GridLoader.svelte';
	import Link from '$components/elements/Link.svelte';
	import Clipboard from '$components/elements/Clipboard.svelte';
	import SlideWrapper from '$elements/MobileSlidePages/SlideWrapper.svelte';
	import Slide from '$elements/MobileSlidePages/Slide.svelte';
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';
	import Checkbox from '$elements/Checkbox.svelte';
	import { fade } from 'svelte/transition';

	const miningInvoiceUIData = new MiningInvoiceUIData();
	const miningInvoiceServices = new MiningInvoiceServices();

	let isMounted = false;
	let wrapEl: HTMLDivElement;
	let summaryWrapHeight: number;
	let summaryWrapEl: HTMLDivElement;

	let mobileStep = 0;
	const numSlides = 2;

	$: _UIMobile = ($device.width <= 992 && $navigationInterface.navigationFull) || ($device.width <= 992 && !$navigationInterface.navigationFull) ? true : false;
	$: summaryWrapElWidth = summaryWrapEl?.offsetWidth;

	$: hasSelectedInvoices = ($MiningInvoiceStore.invoices ?? []).some((inv) => inv._checked);
	$: formComplete = $MiningInvoiceStore.invoiceRecipientID && $MiningInvoiceStore.invoiceDate && $MiningInvoiceStore.dueDate && $MiningInvoiceStore.receivingWalletID;
	$: mainActionDisabled = mobileStep === 0 ? !hasSelectedInvoices : !formComplete;
	$: mainActionText = $device.desktop ? 'Confirm' : mobileStep === 0 ? 'Continue' : 'Create Invoice';

	$: if (mobileStep === 1) {
		$route.data.title = 'Invoice Details';
		$route.data.mobileUI.headerBackButton = () => {
			mobileStep = 0;
		};
	} else {
		$route.data.title = undefined;
		$route.data.mobileUI.headerBackButton = undefined;
	}

	onMount(async () => {
		await miningInvoiceServices.init();
		isMounted = true;
	});

	onDestroy(() => {
		mobileStep = 0;
		$route.data.title = undefined;
		$route.data.mobileUI.headerBackButton = undefined;
	});

	const handleSubmit = async () => {
		if (!$device.desktop && mobileStep === 0) {
			mobileStep = 1;
		} else {
			await miningInvoiceServices.createInvoice();
		}
	};

	const handleCheckUpdate = async () => {
		await miningInvoiceServices.handleInvoiceAmount();
	};

	const handleFilterSelect = async (filter: iAccountNFTAssetTagCategory) => {
		if (filter.Name === 'Client') {
			await miningInvoiceServices.clientSelection();
		}
	};
</script>

<div id="payWrapSlot" class="w-full! {_UIMobile ? 'h-full!' : 'flex flex-col items-start gap-0 md:flex-row '}">
	<div
		id="payWrapContainer"
		bind:this={wrapEl}
		class="flex flex-col {_UIMobile ? 'full-content-height p-0' : 'p-4 pe-0'}"
		style="max-width:100%; width: calc(100% - {summaryWrapElWidth}px)"
		bind:clientHeight={summaryWrapHeight}
	>
		{#if $device.desktop}
			<!-- ====== DESKTOP VIEW ====== -->
			<div id="payWrapContainerS1" class="flex w-full! flex-col items-start gap-6 pe-5">
				<div class="bg-frame b-r ss b-1 flex w-full! flex-row items-end justify-between gap-1 p-3">
					<div id="payWrapContainerS1Filters" class="flex w-full! flex-row flex-wrap items-end justify-start gap-2">
						{#if $MiningInvoiceUIStore.loadingFilters}
							<ContentLoader width={140} height={30} />
							<ContentLoader width={140} height={30} />
							<ContentLoader width={140} height={30} />
						{:else}
							{#each $MiningInvoiceStore.filters ?? [] as filter}
								<Dropdown
									label={filter.Name}
									size="sm"
									className="t-5 "
									width={140}
									dropdownMinWidth={250}
									elementClass="fs90"
									placeholder="Select {filter.Name}"
									items={filter.Tags}
									itemsConstructor="text:tag, value:id"
									required={filter.Name === 'Client'}
									bind:selectedValue={$MiningInvoiceStore.selectedFilters[filter.Name]}
									on:select={(e) => handleFilterSelect(filter)}
								/>
							{/each}
						{/if}
						<Daterange
							label="Date Range"
							size="sm"
							width={155}
							componentClass="fs80"
							labelClass="fs80"
							bind:startDate={$MiningInvoiceStore.selectedFilters.fromDt}
							bind:endDate={$MiningInvoiceStore.selectedFilters.toDt}
						/>
					</div>

					<div class="">
						<Button text="Search" size="xs" kind="primary" className="fs90 px-3" validate="payWrapContainerS1Filters" on:submit={() => miningInvoiceServices.getInvoices()} />
					</div>
				</div>

				{#if isMounted}
					{#if $MiningInvoiceUIStore.loadingInvoices}
						<GridLoader />
					{:else}
						<GridVirtualUnframed
							tableClassName="w-full! mb0"
							items={$MiningInvoiceStore.invoices ?? []}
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
							checkedKey="_checked"
							on:checkUpdate={handleCheckUpdate}
							noDataMessage={$MiningInvoiceUIStore.invoicesKey === 0 ? 'Please apply filters to search for invoices' : 'No invoices found'}
						>
							<div slot="customCell" class="w-full!" let:item let:header let:hoverIndex let:index>
								{#if header.id === 'memo'}
									<div class="flex w-full! items-center justify-between">
										<span class="fs90 t-5">{item.memo}</span>
										{#if hoverIndex === index}
											<Button
												text="Details"
												size={14}
												kind="primary light wire round"
												icon="eye"
												iconSize={11}
												className="fs80 ps-2 t-6"
												onClick={() => miningInvoiceServices.showInvoiceDetails(item)}
											/>
										{/if}
									</div>
								{/if}
								{#if header.id === 'nftID'}
									<span class="fs90 t-5">{$MiningInvoiceStore.filters.find((filter) => filter.Name === 'Package')?.Tags.find((tag) => tag.id === String(item.nftID))?.tag ?? '--'}</span>
								{/if}
								{#if header.id === 'amount'}
									<span class="fs90 t-5">{FormatString.Currency(miningInvoiceServices.invoiceTotalFiat(item))}</span>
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
			<SlideWrapper bind:activeSlide={mobileStep} {numSlides} validate className="invoiceUISlideWrapper" let:isSwiping>
				<Slide index={0} slideWidthPercent={100 / numSlides}>
					<div class="mt-3 mb-4 flex flex-col items-start gap-4 p-4">
						<div id="mobileFilters" class="flex w-full! flex-col gap-3">
							{#if $MiningInvoiceUIStore.loadingFilters}
								<ContentLoader width="100%" height={45} />
								<ContentLoader width="100%" height={45} />
							{:else}
								{#each $MiningInvoiceStore.filters ?? [] as filter}
									<Dropdown
										label={filter.Name}
										size="md"
										className="t-5"
										dropdownMinWidth={250}
										elementClass="fs90"
										placeholder="Select {filter.Name}"
										items={filter.Tags}
										itemsConstructor="text:tag, value:id"
										required={filter.Name === 'Client'}
										bind:selectedValue={$MiningInvoiceStore.selectedFilters[filter.Name]}
										on:select={(e) => handleFilterSelect(filter)}
									/>
								{/each}
								<Daterange
									label="Date Range"
									size="md"
									componentClass="fs90"
									labelClass="fs90"
									bind:startDate={$MiningInvoiceStore.selectedFilters.fromDt}
									bind:endDate={$MiningInvoiceStore.selectedFilters.toDt}
								/>
								<Button text="Search Invoices" size="md" kind="primary" className="w-full!" validate="mobileFilters" on:submit={() => miningInvoiceServices.getInvoices()} />
							{/if}
						</div>

						{#if isMounted}
							{#if $MiningInvoiceUIStore.loadingInvoices}
								<GridLoader />
							{:else if ($MiningInvoiceStore.invoices ?? []).length > 0}
								<div class="flex w-full! flex-col gap-2">
									{#each $MiningInvoiceStore.invoices ?? [] as invoice, i}
										<button
											class="invoiceCard bg-frame b-1 b-r flex w-full! flex-row items-start gap-3 p-3 text-left"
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
													<span class="fs90 t-6">{FormatString.Currency(miningInvoiceServices.invoiceTotalFiat(invoice))}</span>
													<button class="detailsBtn b-r flex items-center justify-center p-2.5" on:click|stopPropagation={() => miningInvoiceServices.showInvoiceDetails(invoice)}>
														<SvgIcon icon="eye" size={18} />
													</button>
												</div>
												<div class="flex w-full! items-center justify-between gap-2">
													<span class="fs80 text-neutral">{$MiningInvoiceStore.filters.find((f) => f.Name === 'Package')?.Tags.find((t) => t.id === String(invoice.nftID))?.tag ?? '--'}</span>
													<span class="fs80 text-neutral">{FormatString.Date(invoice.createDate)}</span>
												</div>
											</div>
										</button>
									{/each}
								</div>
							{:else}
								<div class="flex w-full! flex-col items-center justify-center gap-2 p-6">
									<span class="fs90 text-neutral">{$MiningInvoiceUIStore.invoicesKey === 0 ? 'Apply filters to search for invoices' : 'No invoices found'}</span>
								</div>
							{/if}
						{:else}
							<GridLoader />
						{/if}
					</div>
				</Slide>

				<Slide index={1} slideWidthPercent={100 / numSlides} className="relative" let:active>
					<div class="z3 relative flex h-full! flex-col items-start gap-5 p-4">
						<div class="bg-frame ss b-r flex w-full! flex-col p-3">
							<span class="t-6 lh-sm fs100 mb-3 flex w-full! items-center justify-start gap-2">
								<SvgIcon icon="outline/invoice" size={14} />
								Invoice Summary
							</span>
							<div class="flex flex-col gap-1">
								<div class="flex items-center justify-between">
									<span class="fs85 text-neutral">Selected Items</span>
									<span class="fs90 t-6">{($MiningInvoiceStore.invoices ?? []).filter((i) => i._checked).length}</span>
								</div>
								<div class="flex items-center justify-between">
									<span class="fs85 text-neutral">Total Amount</span>
									<span class="fs100 t-6">{FormatString.Currency($MiningInvoiceStore.invoiceAmount ?? 0)}</span>
								</div>
							</div>
						</div>

						<div class="flex w-full! flex-col gap-4">
							<div class="flex flex-col gap-1">
								<div class="mb-1 flex flex-row items-center justify-between gap-1">
									<Label text="Client *" className="m0 p0" />
									<Button text="Manage" size={26} kind="default round" icon="outline/users" iconSize={11} className="fs75 px-2" onClick={() => goto('/addressbook')} />
								</div>
								{#if $MiningInvoiceUIStore.loadingRecipients}
									<ContentLoader width="100%" height={45} />
								{:else}
									<Dropdown
										placeholder="Select recipient"
										portalToBody
										search
										items={$MiningInvoiceStore.recipients ?? []}
										itemsConstructor="text:company, value:id"
										required
										dropdownMinWidth={300}
										bind:selectedValue={$MiningInvoiceStore.invoiceRecipientID}
									/>
								{/if}
							</div>

							<div class="flex flex-col gap-2">
								<Input label="Invoice Date" required size="sm" type="date" placeholder="Invoice Date..." componentClass="fs90" bind:value={$MiningInvoiceStore.invoiceDate} />
								<Input
									label="Due Date"
									required
									size="sm"
									type="date"
									placeholder="Due Date..."
									componentClass="fs90"
									bind:value={$MiningInvoiceStore.dueDate}
									onInput={miningInvoiceServices.presetInvoiceExpirationDate}
								/>
								<Input label="Expiration Date" required size="sm" type="date" placeholder="Expiration Date..." componentClass="fs90" bind:value={$MiningInvoiceStore.expirationDate} />
							</div>

							<Dropdown label="Receiving Wallet" portalToBody search accounts={$accounts} placeholder="Select wallet" required bind:selectedValue={$MiningInvoiceStore.receivingWalletID} />
						</div>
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
		<div
			id="summaryWrap"
			bind:this={summaryWrapEl}
			class="mW100 full-content-height sticky-container flex flex-col items-start self-stretch pb-3"
			style={_UIMobile ? 'width:100%;' : `width:380px; min-width:380px; max-width:380px; `}
			style:top="calc(var(--app-header-height) - 1px)"
		>
			<div id="paymentsSummaryWrap" class="overflow-y-a scrollbar-thin flex w-full! flex-1 flex-col gap-6 py-4 pe-4">
				<span class="t-6 lh-sm fs110 mb-0 flex w-full! items-center justify-start gap-2 p-0">
					<SvgIcon icon="outline/invoice" size={16} />
					Invoice Details
				</span>

				<div class="flex flex-col gap-6">
					<div class="flex flex-col gap-1">
						<div class="mb-1 flex flex-row items-center justify-between gap-1">
							<Label text="Client *" className="m0 p0" />
							<Button text="Manage Clients" size={28} kind="default round" icon="outline/users" iconSize={12} className="fs80 px-3" onClick={() => goto('/addressbook')} />
						</div>
						{#if $MiningInvoiceUIStore.loadingRecipients}
							<ContentLoader width="100%" height={45} />
						{:else}
							<Dropdown
								placeholder="Select a recipient of the invoice"
								portalToBody
								search
								items={$MiningInvoiceStore.recipients}
								itemsConstructor="text:company, value:id"
								required
								dropdownMinWidth={400}
								bind:selectedValue={$MiningInvoiceStore.invoiceRecipientID}
							/>
						{/if}
					</div>

					<div class="fs90 flex flex-row gap-1">
						<Input label="Invoice Date" required size="xs" type="date" placeholder="Invoice Date..." componentClass="fs90" bind:value={$MiningInvoiceStore.invoiceDate} />
						<Input
							label="Due Date"
							required
							size="xs"
							type="date"
							placeholder="Due Date..."
							componentClass="fs90"
							bind:value={$MiningInvoiceStore.dueDate}
							onInput={miningInvoiceServices.presetInvoiceExpirationDate}
						/>
						<Input label="Expiration Date" required size="xs" type="date" placeholder="Expiration Date..." componentClass="fs90" bind:value={$MiningInvoiceStore.expirationDate} />
					</div>
					<Input label="Invoice Amount" format="currency" bind:valueUnmasked={$MiningInvoiceStore.invoiceAmount} required readonly />

					<hr class="my-1 w-full!" />

					<Dropdown label="Receiving Wallet" portalToBody search accounts={$accounts} placeholder="Select a receiving wallet" required bind:selectedValue={$MiningInvoiceStore.receivingWalletID} />
				</div>
			</div>

			<div id="transactionMainAction" class="z3 bg-blur-nobg br-100 bottom-0 mt-auto flex w-full! items-center justify-center gap-2 pe-4" class:sticky-container={!mainActionDisabled}>
				<!-- <Button text="Cancel" size="xl" kind="default round" className="fs90 minW25" onClick={() => goto('/earn')} /> -->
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
					on:submit={() => miningInvoiceServices.createInvoice()}
				/>
			</div>
		</div>
	{:else}
		<!-- ====== MOBILE ACTION BUTTON ====== -->
		<div id="summaryWrap" class="sticky-container bg-blur-nobg bottom-0 flex w-full! flex-col items-start px-3 py-2">
			<div class="dots-indicator AlignCenter">
				<span class="dot" class:active={mobileStep === 0}></span>
				<span class="dot" class:active={mobileStep === 1}></span>
			</div>
			<Button
				disabled={mainActionDisabled}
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

{#if $MiningInvoiceUIStore.showInvoiceDetails}
	<Modal bind:open={$MiningInvoiceUIStore.showInvoiceDetails} kind="crystal" message width={900}>
		<div class="flex flex-col gap-6">
			<div class="flex flex-col gap-1">
				<span class="fs90 t-6 lh-sm"> {$MiningInvoiceUIStore.invoiceDetails.memo}</span>
				<span class="fs90 t-6 lh-sm"
					>{$MiningInvoiceStore.filters.find((filter) => filter.Name === 'Package')?.Tags.find((tag) => tag.id === String($MiningInvoiceUIStore.invoiceDetails.nftID))?.tag ?? '--'}</span
				>
			</div>
			<Grid
				items={$MiningInvoiceUIStore.invoiceDetails.items.every((item) => item.items.length > 0)
					? $MiningInvoiceUIStore.invoiceDetails.items.flatMap((item) => item.items)
					: ($MiningInvoiceUIStore.invoiceDetails.items?.[0]?.items ?? [])}
				headerItems={miningInvoiceUIData.invoiceTableDetailsHeaders}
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

{#if $InvoiceCreatedModalStore.open}
	<Modal bind:open={$InvoiceCreatedModalStore.open} kind="message" message actionKind="default round" width={450}>
		<div class="flex flex-col gap-6">
			<span class="t-6 lh-sm fs130 flex flex-col items-center justify-center gap-6">
				<SvgIcon icon="nopack/animated-success" size={50} className="svg-success" />
				Invoice Created</span
			>
			<table class="styled w-full!">
				<tr>
					<td>Invoice {$InvoiceCreatedModalStore.invoice.id}</td>
					<td class="flex justify-end">
						<div class="flex items-center justify-end gap-2">
							<Link text="View Invoice" href={`/invoice?id=${$InvoiceCreatedModalStore.invoice.id}&url=${$InvoiceCreatedModalStore.invoice.publicURL}`} target="_blank" />
							<Clipboard clipboard={`${window.location.origin}/invoice?id=${$InvoiceCreatedModalStore.invoice.id}&url=${$InvoiceCreatedModalStore.invoice.publicURL}`} size={16} iconSize={10} />
						</div>
					</td>
				</tr>
				<tr>
					<td>Invoice Date</td>
					<td class="fs90 text-right">{FormatString.Date($InvoiceCreatedModalStore.invoice.invoiceDate)}</td>
				</tr>
				<tr>
					<td>Recipient</td>
					<td class="fs90 text-right">{$InvoiceCreatedModalStore?.invoice?.recipient?.name ?? '--'}</td>
				</tr>
				<tr>
					<td>Amount</td>
					<td class="fs90 text-right">{FormatString.Currency($InvoiceCreatedModalStore.invoice.totalValue)}</td>
				</tr>
				<tr>
					<td>Receiving Wallet</td>
					<td class="fs80 text-right">{$accounts.find((account) => account.id === $InvoiceCreatedModalStore.invoice.toAccountID)?.displayName ?? '--'}</td>
				</tr>
				<tr>
					<td>Receipt</td>
					<td class="fs90 text-right"
						><span
							class="bbLink c-p"
							on:click={() => miningInvoiceServices.downloadReceipt($InvoiceCreatedModalStore?.invoice)}
							on:keyup={(e) => e.key === 'Enter' && miningInvoiceServices.downloadReceipt($InvoiceCreatedModalStore?.invoice)}
							role="button"
							tabindex="0"
						>
							Download Receipt
						</span>
					</td>
				</tr>
			</table>
		</div>
	</Modal>
{/if}

<style>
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

		:global(.invoiceUISlideWrapper) {
			background: linear-gradient(320deg, rgba(9, 137, 249, 0.15) -100%, rgba(255, 255, 255, 0) 60%, var(--bg-frame) 100%);
		}

		.invoiceCard {
			transition:
				border-color 0.2s ease,
				background-color 0.2s ease;
		}

		.invoiceCard.selected {
			border-color: var(--bba-primary);
		}

		.detailsBtn {
			border: 1px solid var(--border-color);
			background: var(--bg-white);
			color: var(--text-color);
		}
	}
</style>
