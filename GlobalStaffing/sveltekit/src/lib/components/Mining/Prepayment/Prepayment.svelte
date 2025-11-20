<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { eNFTInvoiceCostType } from '$lib/services/misc/types';
	import { cancelFetch } from '$lib/services/utilities/fetch';
	import { MiningPrepaymentStore, MiningPrepaymentUIStore, MiningPrepaymentUIData, MiningPrepaymentServices } from './services';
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
	import { MiningInvoiceUIStore } from '../Invoice/services';
	import { Payments, PaymentsStore } from '$components/Payments3/services';

	import Daterange from '$components/elements/Daterange.svelte';
	import GridLoader from '$components/loaders/components/GridLoader.svelte';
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
	onMount(async () => {
		await miningPrepaymentServices.init();
		isMounted = true;
	});
	onDestroy(async () => {});

	const handleCheckUpdate = async () => {
		await miningPrepaymentServices.handleInvoiceAmount();
	};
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
				<div id="payWrapContainerS1" class="d-flex flex-column gap-3 w100 ai-s pe-5">
					{#if isMounted}
						<div class="d-flex flex-row gap-1 ai-e jc-between w100 bg-frame p-3 b-r ss b-1">
							<div id="payWrapContainerS1Filters" class="d-flex flex-row flex-wrap gap-1 ai-e jc-s w100">
								<Dropdown
									label="Type *"
									required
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
											required={filter.Name === 'Facility' && $MiningPrepaymentStore.selectedFilters.typeID === eNFTInvoiceCostType.Hosting}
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

							<div class="d-flex flex-row gap-15 ai-c">
								<Button text="Rules" size="xs" kind="default" icon="pencil-square-o" iconSize={12} className="fs90 px-2" onClick={() => miningPrepaymentServices.showPaymentRules()} />
								<Button text="Search" size="xs" kind="primary" className="fs90 px-3" validate="payWrapContainerS1Filters" on:submit={() => miningPrepaymentServices.getInvoices()} />
							</div>
						</div>

						{#if $MiningInvoiceUIStore.loadingInvoices}
							<GridLoader />
						{:else}
							<GridVirtualUnframed
								tableClassName="w100 mb0"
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
								<div slot="customCell" class="w100" let:item let:header let:hoverIndex let:index>
									{#if header.id === 'memo'}
										<div class="d-flex jc-between ai-c w100">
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
										<span class="fs90">{FormatString.Currency(item?.items?.[0]?.totalFiat ?? 0)}</span>
									{:else if header.id === 'clientID'}
										<span class="fs90">{$MiningPrepaymentStore.filters.find((filter) => filter.Name === 'Client')?.Tags.find((tag) => tag.id === String(item.clientID))?.tag ?? '--'}</span>
									{:else if header.id === 'locationID'}
										<span class="d-flex ai-c jc-s gap-1 fs90">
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
							Prepayment
							<SvgIcon icon="outline/blocks" size={16} />
						</span>
						<div class="d-flex flex-column gap-1 p-4 pt-4 fs95 t-4">
							<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
								{#if $MiningPrepaymentStore.invoiceAmount > 0}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">1</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select items from the list</span>
							</span>
							<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
								{#if $MiningPrepaymentStore.invoices?.filter((invoice) => invoice['_checked'] === true).length > 0 && $MiningPrepaymentStore.invoices
										?.filter((invoice) => invoice['_checked'] === true)
										.every((invoice) => invoice.ruleID > 0)}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">2</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Mapped to payment rules</span>
							</span>
							<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
								{#if $MiningPrepaymentStore.invoiceAmount > 0}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">3</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Total amount automatically calculated</span>
							</span>
						</div>
					</div>
					<div class="d-flex flex-column gap-3">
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

				<div id="transactionMainAction" class="d-flex ai-c jc-c w100 mt-auto bottom-0 z3 bg-blur-nobg br-100 gap-2 pe-4" class:sticky-container={!mainActionDisabled}>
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
						on:submit={() => miningPrepaymentServices.createTransaction()}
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

{#if $MiningPrepaymentUIStore.showInvoiceDetails}
	<Modal bind:open={$MiningPrepaymentUIStore.showInvoiceDetails} kind="crystal" message width={900}>
		<div class="d-flex flex-column gap-3">
			<div class="d-flex flex-column gap-1">
				<span class="fs90 t-6 lh-sm"> {$MiningPrepaymentUIStore.invoiceDetails.memo}</span>
				<span class="fs90 t-6 lh-sm"
					>{$MiningPrepaymentStore.filters.find((filter) => filter.Name === 'Package')?.Tags.find((tag) => tag.id === String($MiningPrepaymentUIStore.invoiceDetails.nftID))?.tag ?? '--'}</span
				>
			</div>
			<Grid items={$MiningPrepaymentUIStore.invoiceDetails.items?.[0]?.items ?? []} headerItems={miningPrepaymentUIData.invoiceTableDetailsHeaders} cellClass="fs90" height={400}></Grid>
		</div>
	</Modal>
{/if}

{#if $MiningPrepaymentUIStore.showPaymentRules}
	<Modal bind:open={$MiningPrepaymentUIStore.showPaymentRules} kind="crystal" message width={800} on:close={() => miningPrepaymentServices.clearPaymentRules()} contentClass="p-0">
		<div class="d-flex flex-column gap-3">
			<div class="d-flex flex-row jc-between ai-c gap-1 bb-1 b-light p-3">
				<span class="fs110 t-6 lh-1">Payment Rules</span>
				<Button text="Add Rule" size="xs" kind="primary" icon="add-plus" iconSize={12} className="fs90 " onClick={() => miningPrepaymentServices.addPaymentRule()} />
			</div>

			<div class="d-flex flex-column gap-1 p-3 pt-0">
				{#if $MiningPrepaymentStore.paymentNewRule && $MiningPrepaymentStore.paymentNewRule.id !== undefined}
					{#if $MiningPrepaymentStore.paymentNewRule.id > 1}
						<span class="fs90 t-6 lh-sm">
							Editing Rule ID: {$MiningPrepaymentStore.paymentNewRule.id}
						</span>
					{/if}
					<div class="d-flex flex-row jc-between ai-e gap-2 w100 maxW100 flex-grow-0 bg-frame ss b-r p-2 b-1 b-light mb-3">
						<div class="flex-1 d-flex flex-row gap-1 w100 ai-e flex-grow-0">
							<div class="fs90 t-6 lh-sm wa flex-grow-0 d-flex">
								<Dropdown
									label="Type"
									required
									size="xs"
									width={90}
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
							<div class="fs90 t-6 lh-sm w100 flex-grow-0 d-flex">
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
							<div class="fs90 t-6 lh-sm w100 flex-grow-0 d-flex">
								<Dropdown
									label="Source Wallet"
									placeholder="Source Wallet"
									className=" "
									size="xs"
									search
									accounts={$PaymentsStore.accounts.fromList}
									minimal
									required
									dropdownMinWidth={400}
									bind:selectedValue={$MiningPrepaymentStore.paymentNewRule.sourceAccountID}
									on:select={() => paymentsService.accountsInit(1)}
								/>
							</div>
							<div class="fs90 t-6 lh-sm w100 flex-grow-0 d-flex">
								<Dropdown
									label="Destination Wallet"
									className=""
									size="xs"
									search
									accounts={$PaymentsStore.accounts.toList}
									minimal
									placeholder="Destination Wallet"
									dropdownMinWidth={400}
									required
									bind:selectedValue={$MiningPrepaymentStore.paymentNewRule.destinationAccountID}
									on:select={() => paymentsService.accountsInit(2)}
								/>
							</div>
						</div>
						<div class="ms-auto nowrap d-flex flex-row gap-1">
							<Button text="Save" size="xs" kind="primary light" className="fs90" onClick={() => miningPrepaymentServices.savePaymentRules()} />
							<Button icon="close" size="xs" iconSize={10} kind="default" className="fs90 text-default" onClick={() => miningPrepaymentServices.cancelNewPaymentRule()} />
						</div>
					</div>
				{/if}

				{#key $MiningPrepaymentUIStore.rulesKey}
					{#if $MiningPrepaymentStore.paymentRules.length > 0}
						<Grid
							headerItems={miningPrepaymentUIData.paymentRulesTableHeaders}
							sortable
							items={$MiningPrepaymentStore.paymentRules}
							actionCellClass="p0 m0"
							itemHeight={40}
							search
							searchSize="xs"
							className="mb-0"
							searchClass="w100 dw100"
						>
							<div slot="customCell" class="w100 fs85" let:item let:header>
								{#if header?.id === 'typeID'}
									<span class="fs90 t-5">{miningPrepaymentUIData.typeOptions.find((option) => option.value === item.typeID)?.text ?? '--'}</span>
								{:else if header?.id === 'locationID'}
									<span class="fs90 t-5">{$MiningPrepaymentStore.filters.find((filter) => filter.Name === 'Facility')?.Tags.find((tag) => tag.id === String(item.locationID))?.tag ?? '--'}</span>
								{:else if header?.id === 'sourceAccountID'}
									<span class="fs90 t-5" data-tip={$PaymentsStore.accounts.fromList.find((account) => account.id === item.sourceAccountID)?.displayName ?? '--'}
										>{$PaymentsStore.accounts.fromList.find((account) => account.id === item.sourceAccountID)?.displayNameShort ?? '--'}</span
									>
									<div class="d-none overflow-hidden">
										{$PaymentsStore.accounts.fromList.find((account) => account.id === item.sourceAccountID)?.name ?? ''}
										{$PaymentsStore.accounts.fromList.find((account) => account.id === item.sourceAccountID)?.address ?? ''}
									</div>
								{:else if header?.id === 'destinationAccountID'}
									<span class="fs90 t-5" data-tip={$PaymentsStore.accounts.toList.find((account) => account.id === item.destinationAccountID)?.displayName ?? '--'}
										>{$PaymentsStore.accounts.toList.find((account) => account.id === item.destinationAccountID)?.displayNameShort ?? '--'}</span
									>
									<div class="d-none overflow-hidden">
										{$PaymentsStore.accounts.toList.find((account) => account.id === item.destinationAccountID)?.name ?? ''}
										{$PaymentsStore.accounts.toList.find((account) => account.id === item.destinationAccountID)?.address ?? ''}
									</div>
								{/if}
							</div>
							<div slot="actions" class="w100 fs85 p0 m0" style="height: 40px;" let:item>
								<Button
									icon="pencil-square-o"
									iconSize={12}
									size={22}
									kind="transparent"
									className="fs90 p-2 wa "
									style="height: 40px; max-height:40px !important;"
									onClick={() => miningPrepaymentServices.editPaymentRule(item.id)}
								/>
								<Button
									icon="trash-o"
									iconSize={12}
									size={22}
									kind="transparent"
									className="fs90 p-2 wa "
									style="height: 40px; max-height:40px !important;"
									onClick={() => miningPrepaymentServices.deletePaymentRule(item.id)}
								/>
							</div>
						</Grid>
						<!-- {#each $MiningPrepaymentStore.paymentRules as rule}
						<div class="d-flex flex-row jc-between ai-e gap-2 w100 maxW100 flex-grow-0">
							<div class="flex-1 d-flex flex-row gap-2 w100 ai-e">
								<div class="fs90 t-6 lh-sm w25 flex-grow-0 d-flex">
									<Dropdown
										label="Type"
										required
										size="xs"
										className="t-5 flex-grow-0"
										elementClass="fs90"
										items={miningPrepaymentUIData.typeOptions}
										dropdownMinWidth={250}
										search
										itemsConstructor="text:Value, value:ID"
										bind:selectedValue={rule.typeID}
									/>
								</div>
								<div class="fs90 t-6 lh-sm w25 flex-grow-0 d-flex">
									<Dropdown
										label="Location"
										placeholder="Select a location"
										className="flex-grow-0"
										size="xs"
										search
										dropdownMinWidth={400}
										items={$MiningPrepaymentStore.filters.find((filter) => filter.Name === 'Facility')?.Tags ?? []}
										itemsConstructor="text:tag, value:id"
										bind:selectedValue={rule.locationID}
									/>
								</div>
								<div class="fs90 t-6 lh-sm w25 flex-grow-0 d-flex">
									<Dropdown
										label="Source Wallet"
										placeholder="Source Wallet"
										className="flex-grow-0"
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
								<div class="fs90 t-6 lh-sm w25 flex-grow-0 d-flex">
									<Dropdown
										label="Destination Wallet"
										className="flex-grow-0"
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
						<span class="fs90 t-6 lh-sm bg-frame ss b-r p-3 b-1 b-light text-center">No payment rules found</span>
					{/if}
				{/key}
			</div>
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
