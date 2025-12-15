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
		// $MiningPaymentTransactionProgressUIStore.transactions = [
		// 	{
		// 		transaction: {
		// 			authentication: {
		// 				twoFA: false,
		// 				pin: false,
		// 				sms: false,
		// 				email: false,
		// 				question: false,
		// 				pass: false,
		// 				questionList: null,
		// 				agreementContent: null,
		// 				eventID: 105712,
		// 				success: true,
		// 				errors: [],
		// 				twoFAResult: true,
		// 				pinResult: true,
		// 				smsResult: true,
		// 				emailResult: true,
		// 				questionResult: true,
		// 				passResult: true,
		// 				attempts: 0
		// 			},
		// 			errors: [],
		// 			transactionID: 345409,
		// 			profile: null,
		// 			sourcewallet: '0x88f8709312EC1B7447bdb05cDA60D311bf838FEb',
		// 			blockchain: 'https://explorer.zephyrmining.com:4000//transactions',
		// 			neededApprovals: [
		// 				{
		// 					id: 5781,
		// 					transactionID: 345409,
		// 					customer: 'Skycore - Hwy 64 MDI',
		// 					triggerBy: 'Nick Soshkin',
		// 					amountFiat: 1776.1,
		// 					amountCoin: 0.02012421,
		// 					coinCode: 'WBTC',
		// 					type: 'Transfer',
		// 					detail: 'TransferIN to WBTC > Expense - MDI - Primary Gas Fee',
		// 					createDate: '2025-11-24T18:59:35',
		// 					confirmDate: '2025-11-24T18:59:34',
		// 					userNote: null,
		// 					customerID: 419,
		// 					accountID: 5781,
		// 					accountName: 'IN to WBTC',
		// 					coldWallet: true,
		// 					action: 2,
		// 					thirdParty: false,
		// 					recovery: null,
		// 					parentID: 0
		// 				}
		// 			]
		// 		},
		// 		details: {
		// 			transactions: [
		// 				{
		// 					scheduleID: 0,
		// 					profileID: 7096,
		// 					fromAddress: '0x88f8709312EC1B7447bdb05cDA60D311bf838FEb',
		// 					toAddress: '0xe8679e52E7F600c8B75790c3e82A186Efcb3B4d1',
		// 					fromAmountCoinPrice: 88256.88,
		// 					txID: '',
		// 					createByName: 'Nick',
		// 					typeName: 'Transfer',
		// 					notes: '',
		// 					externalPrivateInvoiceID: 163120487,
		// 					externalPrivateInvoiceDetails: true,
		// 					invoice: '',
		// 					po: '',
		// 					transactionSpeed: 0,
		// 					allowedSlippage: 0,
		// 					allowedFiatLoss: 0,
		// 					allowedRetries: 0,
		// 					maxAmountOverride: false,
		// 					profileType: 1,
		// 					estimateCoinAmount: 1776.1,
		// 					exchangeProviderType: 2,
		// 					exchangeTicketID: 0,
		// 					WithdrawInvoiceID: '',
		// 					exchangePauseReason: 0,
		// 					estimateFee: 2.45,
		// 					network: 'ETH',
		// 					reserveCount: 0,
		// 					reserveWallet: '',
		// 					reserveTx: '',
		// 					cancelBy: 0,
		// 					fromWalletBB: '',
		// 					toWalletBB: '0xe8679e52E7F600c8B75790c3e82A186Efcb3B4d1',
		// 					txIDBB: '',
		// 					confirmStatusBB: 0,
		// 					detailError: '',
		// 					withdrawBankName: '',
		// 					exchangeData: '',
		// 					timeToComplete: -17707157279,
		// 					withdrawExchangeID: 0,
		// 					agreement: '',
		// 					subTotal: 1776.1,
		// 					runningBalance: 300,
		// 					toGroupID: 5769,
		// 					fromGroupID: 5928,
		// 					feeStatus: 0,
		// 					gasStatus: 2,
		// 					Account: {
		// 						id: 5781,
		// 						name: 'IN to WBTC',
		// 						address: '0x88f8709312EC1B7447bdb05cDA60D311bf838FEb',
		// 						coins: [
		// 							{
		// 								coinCode: 'WBTC',
		// 								network: 'ETH',
		// 								bbCoinCode: 'BBWBTC',
		// 								balanceCoin: 0,
		// 								balanceFiat: 0,
		// 								investedFiat: 0,
		// 								investedEarnedFiat: 0,
		// 								investedUnpaidFiat: 0,
		// 								displayName: 'WBTC',
		// 								coinCodeDisplay: 'WBTC'
		// 							}
		// 						],
		// 						balanceFiat: 0,
		// 						type: 2,
		// 						nftStore: false,
		// 						subAccount: false,
		// 						parentAccountID: 0,
		// 						multiCoin: false
		// 					},
		// 					etaText: null,
		// 					allowCancel: true,
		// 					allowExpedite: false,
		// 					allowChangeSource: false,
		// 					allowSlippage: false,
		// 					inputNeeded: false,
		// 					inputResetNeeded: false,
		// 					blockchainURL: 'https://etherscan.io/tx/',
		// 					sourceBlockchainURL: 'https://etherscan.io/address/0x88f8709312EC1B7447bdb05cDA60D311bf838FEb',
		// 					destinationBlockchainURL: 'https://explorer.zephyrmining.com:4000/0xe8679e52E7F600c8B75790c3e82A186Efcb3B4d1/transactions',
		// 					txBlockchainURL: null,
		// 					approvals: null,
		// 					id: 345409,
		// 					type: 9,
		// 					createDate: '2025-11-24T18:59:35.43',
		// 					name: 'To',
		// 					fromAccountID: 5781,
		// 					fromAccountName: 'IN to WBTC',
		// 					toAccountName: 'Expense - MDI - Primary Gas Fee',
		// 					toAccountID: 5624,
		// 					description: 'Expense - MDI - Primary Gas Fee',
		// 					outgoing: false,
		// 					confirmStatus: -2,
		// 					confirmDate: '2025-11-24T18:59:34.99',
		// 					lastError: null,
		// 					fromAmountFiat: 1776.1,
		// 					toAmountFiat: 1776.1,
		// 					fromCoinCode: 'WBTC',
		// 					toCoinCode: 'USDC',
		// 					toAmount: 1776.1,
		// 					fromAmount: 0.02012421,
		// 					lastErrorSeverity: 0,
		// 					processState: 0,
		// 					processStateText: 'Waiting Signature',
		// 					displayName: 'To Expense - MDI - Primary Gas Fee',
		// 					displayAmountFiat: 1776.1,
		// 					cancelling: false,
		// 					completting: false
		// 				}
		// 			],
		// 			pendingRefund: 0
		// 		}
		// 	},
		// 	null
		// ];
		// console.log($MiningPaymentTransactionProgressUIStore.transactions);
		// $MiningPaymentTransactionProgressUIStore.open = true;
	});
	onDestroy(async () => {});

	const handleCheckUpdate = async () => {
		await miningPrepaymentServices.handleInvoiceAmount();
	};
</script>

{#if !$device.desktop && isProduction}
	<div class="fs150 t-6 !w-full !h-full flex items-center justify-center text-center">Staking is currently only available on desktop.</div>
{/if}

{#if $device.desktop || !isProduction}
	<div id="payWrapSlot" class="!w-full {_UIMobile ? '!h-full' : 'flex flex-col items-start gap-0 md:flex-row '}">
		<div
			id="payWrapContainer"
			bind:this={wrapEl}
			class="flex flex-col {_UIMobile ? 'full-content-height p-0' : 'p-4 pe-0'}  "
			style="max-width:100%; width: calc(100% - {summaryWrapElWidth}px)"
			bind:clientHeight={summaryWrapHeight}
		>
			{#if $device.desktop}
				<!-- ====== DESKTOP VIEW ====== -->
				<div id="payWrapContainerS1" class="!w-full flex flex-col items-start gap-6 pe-5">
					{#if isMounted}
						<div class="!w-full bg-frame b-r ss b-1 flex flex-row items-end justify-between gap-1 p-3">
							<div id="payWrapContainerS1Filters" class="!w-full flex flex-row flex-wrap items-end justify-start gap-1">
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
								tableClassName="!w-full mb0"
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
								<div slot="customCell" class="!w-full" let:item let:header let:hoverIndex let:index>
									{#if header.id === 'memo'}
										<div class="!w-full flex items-center justify-between">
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
				<div id="paymentsSummaryWrap" class="!w-full overflow-y-a scrollbar-thin flex flex-1 flex-col gap-6 py-4 pe-4">
					<div class="bg-frame ss b-r flex flex-col">
						<span class="t-6 lh-sm fs110 !w-full bb-1 b-light mb-0 flex items-center justify-between gap-1 p-0 p-4 pb-3">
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

				<div id="transactionMainAction" class="!w-full z3 bg-blur-nobg br-100 bottom-0 mt-auto flex items-center justify-center gap-2 pe-4" class:sticky-container={!mainActionDisabled}>
					<Button
						disabled={mainActionDisabled}
						text="Confirm"
						validate="payWrapSlot"
						kind="primary round"
						size="xl"
						className="!w-full"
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
			<div id="summaryWrap" class="!w-full sticky-container bg-blur-nobg bottom-0 flex flex-col items-start px-3 py-2">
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
					className="!w-full opacity-100! mb-2"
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
				<div slot="customCell" class="!w-full" let:item let:header>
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
					<div class="!w-full maxW100 bg-frame ss b-r b-1 b-light mb-3 flex flex-grow-0 flex-row items-end justify-between gap-2 p-2">
						<div class="!w-full flex flex-1 flex-grow-0 flex-row items-end gap-1">
							<div class="fs90 t-6 lh-sm wa flex flex-grow-0">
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
							<div class="fs90 t-6 lh-sm !w-full flex flex-grow-0">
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
							<div class="fs90 t-6 lh-sm !w-full flex flex-grow-0">
								<Dropdown
									label="Source Wallet"
									placeholder="Source Wallet"
									className=" "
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
							<div class="fs90 t-6 lh-sm !w-full flex flex-grow-0">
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
						</div>
						<div class="nowrap ms-auto flex flex-row gap-1">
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
							searchClass="!w-full dw100"
						>
							<div slot="customCell" class="!w-full fs85" let:item let:header>
								{#if header?.id === 'typeID'}
									<span class="fs90 t-5">{miningPrepaymentUIData.typeOptions.find((option) => option.value === item.typeID)?.text ?? '--'}</span>
								{:else if header?.id === 'locationID'}
									<span class="fs90 t-5">{$MiningPrepaymentStore.filters.find((filter) => filter.Name === 'Facility')?.Tags.find((tag) => tag.id === String(item.locationID))?.tag ?? '--'}</span>
								{:else if header?.id === 'sourceAccountID'}
									<span class="fs90 t-5" data-tip={$accountsIncludingSub.find((account) => account.id === item.sourceAccountID)?.displayName ?? undefined}
										>{$accountsIncludingSub.find((account) => account.id === item.sourceAccountID)?.displayNameShort ?? `Missing Wallet ID ${item.sourceAccountID}`}</span
									>
									<div class="hidden overflow-hidden">
										{$accountsIncludingSub.find((account) => account.id === item.sourceAccountID)?.name ?? ''}
										{$accountsIncludingSub.find((account) => account.id === item.sourceAccountID)?.address ?? ''}
									</div>
								{:else if header?.id === 'destinationAccountID'}
									<span class="fs90 t-5" data-tip={$accountsIncludingSub.find((account) => account.id === item.destinationAccountID)?.displayName ?? undefined}
										>{$accountsIncludingSub.find((account) => account.id === item.destinationAccountID)?.displayNameShort ?? `Missing Wallet ID ${item.destinationAccountID}`}</span
									>
									<div class="hidden overflow-hidden">
										{$accountsIncludingSub.find((account) => account.id === item.destinationAccountID)?.name ?? ''}
										{$accountsIncludingSub.find((account) => account.id === item.destinationAccountID)?.address ?? ''}
									</div>
								{/if}
							</div>
							<div slot="actions" class="!w-full fs85 p0 m0" style="height: 40px;" let:item>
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
						<div class="flex flex-row justify-between items-end gap-2 !w-full maxW100 flex-grow-0">
							<div class="flex-1 flex flex-row gap-2 !w-full items-end">
								<div class="fs90 t-6 lh-sm w25 flex-grow-0 flex">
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
								<div class="fs90 t-6 lh-sm w25 flex-grow-0 flex">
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
								<div class="fs90 t-6 lh-sm w25 flex-grow-0 flex">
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
								<div class="fs90 t-6 lh-sm w25 flex-grow-0 flex">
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
			<CanvasBlobBackground blur={4} className="absolute top-0 left-0 !w-full !h-full b-r z1" width="100%" height="100%" opacity={0.3} />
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
							class="!w-full maxW100 bg-blur ss b-r c-p h-default relative flex flex-grow-0 flex-row items-center justify-between gap-2 p-3"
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
