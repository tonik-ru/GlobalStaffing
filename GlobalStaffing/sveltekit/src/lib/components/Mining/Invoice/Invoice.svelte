<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { cancelFetch } from '$lib/services/utilities/fetch';
	import { MiningInvoiceServices, MiningInvoiceUIData, MiningInvoiceStore, MiningInvoiceUIStore, InvoiceCreatedModalStore } from './services';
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
	import GridLoader from '$components/loaders/components/GridLoader.svelte';
	import Link from '$components/elements/Link.svelte';
	import Clipboard from '$components/elements/Clipboard.svelte';
	const miningInvoiceUIData = new MiningInvoiceUIData();
	const miningInvoiceServices = new MiningInvoiceServices();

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

	onMount(async () => {
		await miningInvoiceServices.init();
		isMounted = true;
	});
	onDestroy(async () => {});

	const handleCheckUpdate = async () => {
		await miningInvoiceServices.handleInvoiceAmount();
	};

	const handleFilterSelect = async (filter: iAccountNFTAssetTagCategory) => {
		if (filter.Name === 'Client') {
			await miningInvoiceServices.clientSelection();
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
					<div class="bg-frame b-r ss b-1 flex w-full! flex-row items-end justify-between gap-1 p-3">
						<div id="payWrapContainerS1Filters" class="flex w-full! flex-row flex-wrap items-end justify-start gap-2">
							{#if $MiningInvoiceUIStore.loadingFilters}
								<ContentLoader width={140} height={30} />
								<ContentLoader width={140} height={30} />
								<ContentLoader width={140} height={30} />
							{:else}
								{#each $MiningInvoiceStore.filters as filter}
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
								<!-- search={$InvestmentsUIStore.liquidityPools.offersVersionKey} -->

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
					className="w-full! opacity-100! mb-2"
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
