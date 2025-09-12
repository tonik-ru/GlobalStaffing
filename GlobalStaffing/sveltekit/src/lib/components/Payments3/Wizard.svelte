<script lang="ts">
	import { eLargeAmountDirective } from '$services/misc/types';
	import { onDestroy, onMount } from 'svelte';
	import { FormatString } from '$services/utilities/format';
	import { device, isProduction } from '$lib/services/utilities/general';
	import { Transactions } from '../Dashboard/services';
	import { AppSettingsInterface } from '$lib/components/Accounts/services';
	import { navigationInterface } from '$components/Header/services';
	import { Payments, eWizardType, PaymentsIntefraceClear, initWizardType, eDestinationsWizard, PaymentsUIMicroStore, PaymentsStore } from './services';
	import Storage from '$services/utilities/storage';
	import { goto } from '$app/navigation';
	import { route } from '$services/utilities/stores';
	import { getParam } from '$lib/services/utilities/urls';

	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import AuthCheck from '$lib/components/modals/AuthCheck.svelte';
	import EditApp from '$lib/components/Accounts/EditApp.svelte';
	import Transfer from './Transfer.svelte';
	import Pay from './Pay.svelte';
	import Amount from './Amount.svelte';
	import Summary from './Summary.svelte';
	import Modal from '$lib/components/elements/Modal.svelte';
	import Label from '$lib/components/elements/Label.svelte';
	import TicketsGroup from '$lib/components/elements/TicketsGroup.svelte';
	import Ticket from '$lib/components/elements/Ticket.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import SideModal from '$elements/SideModal.svelte';
	import RecipientInformation from './RecipientInformation.svelte';
	import RecipientDestinations from './RecipientDestinations.svelte';
	import SlideWrapper from '$elements/MobileSlidePages/SlideWrapper.svelte';
	import Slide from '$elements/MobileSlidePages/Slide.svelte';
	import Invoices from '$lib/components/Payments3/Invoices.svelte';
	import ContentLoader from '$lib/components/loaders/ContentLoader.svelte';
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';
	import { fade } from 'svelte/transition';
	const PaymentsService = new Payments(),
		transactions = new Transactions(),
		storage = new Storage();

	let isMounted = false;
	let startingSourceID: number = 0;
	let startingDestinationID: number = 0;

	let summaryWrapHeight = 0;
	let wrapEl;
	let destroyStore = true;

	let mobileStep = 0;
	$: numSlides = $PaymentsStore.ui.wizardType === eWizardType.Invoices ? 1 : 3;
	$: mainActionDisabled = true; // true
	$: if (
		($PaymentsStore.estimate?.estimateID && $PaymentsStore.estimate.fromAmount > 0 && $PaymentsStore.ui.settings.allowCreateTransaction === true) ||
		(!$device.desktop && $PaymentsStore.ui.wizardType !== eWizardType.Invoices)
	) {
		mainActionDisabled = false;
	} else if ($PaymentsStore.ui.wizardType === eWizardType.Invoices && $PaymentsStore.transaction.invoicePublicURL && $PaymentsStore.transaction.fromAccountID) {
		mainActionDisabled = false;
		if ($PaymentsStore.invoices.selectedInvoice && $PaymentsStore.invoices.selectedInvoice.totalValue > $PaymentsStore.transaction._fromAccount?.balanceFiat) {
			mainActionDisabled = true;
		}
	} else {
		mainActionDisabled = true; // true
	}
	$: mainActionText = $device.desktop
		? $PaymentsStore.ui.wizardType === eWizardType.Transfer
			? 'Transfer'
			: 'Pay'
		: mobileStep === 0 || mobileStep === 1
			? 'Continue'
			: $PaymentsStore.ui.wizardType === eWizardType.Transfer
				? 'Transfer'
				: 'Pay';

	$: if ($PaymentsStore.ui.wizardType === eWizardType.Invoices) {
		mainActionText = 'Pay';
	}

	$: if (mobileStep === 1) {
		$route.data.title = 'Amount';
		$route.data.mobileUI.headerBackButton = () => {
			mobileStep = 0;
		};
	} else if (mobileStep === 2) {
		$route.data.title = 'Summary';
		$route.data.mobileUI.headerBackButton = () => {
			mobileStep = 1;
		};
	} else {
		$route.data.title = undefined;
		$route.data.mobileUI.headerBackButton = undefined;
	}

	onMount(async () => {
		let type: eWizardType | undefined = undefined;
		const typeParam = getParam('type');
		if (typeParam) {
			if (typeParam === 'invoice') {
				type = eWizardType.Invoices;
			} else if (typeParam === 'transfer') {
				type = eWizardType.Transfer;
			} else if (typeParam === 'pay') {
				type = eWizardType.Pay;
			}
		}
		await initWizardType({ fresh: true, type: type });

		isMounted = true;
		setTimeout(() => {
			if (wrapEl && $device.desktop) {
				summaryWrapHeight = wrapEl.offsetHeight;
			}
		}, 0);
	});

	onDestroy(async () => {
		if (destroyStore) {
			await PaymentsIntefraceClear();
		}
	});

	const handleAuthSubmit = async () => {
		const success = await PaymentsService.createTransaction(true);
		console.log('$PaymentsStore before redirect', $PaymentsStore);
		if (success) {
			destroyStore = false;
			if (!isProduction) {
				storage.set('$PaymentsStore', JSON.stringify($PaymentsStore));
			}
			mobileStep = 0;
			goto('/payments/status');
		}
	};

	$: destinationInformationTitle = $PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.New ? 'New Destination' : 'Recipient Destinations';
	$: _UIMobile = ($device.width <= 992 && $navigationInterface.navigationFull) || ($device.width <= 992 && !$navigationInterface.navigationFull) ? true : false;

	const handleSubmit = () => {
		if (!$device.desktop && mobileStep <= 0 && $PaymentsStore.ui.wizardType !== eWizardType.Invoices) {
			mobileStep = 1;
		} else if (!$device.desktop && mobileStep === 1 && $PaymentsStore.ui.wizardType !== eWizardType.Invoices) {
			mobileStep = 2;
		} else {
			PaymentsService.createTransaction(false);
		}
	};
</script>

{#if isMounted}
	<div id="payWrapSlot" class="w100 {_UIMobile ? 'h-100' : 'd-flex flex-column flex-md-row gap-4 ai-s '}" class:disabled={$PaymentsUIMicroStore.invoicePreparingLoading}>
		<div
			id="payWrapContainer"
			bind:this={wrapEl}
			class="d-flex flex-column {_UIMobile ? 'p-0 full-content-height' : 'p-4 bg-frame'} b-r ss w100"
			style="max-width:100%"
			bind:clientHeight={summaryWrapHeight}
		>
			{#if $device.desktop}
				<!-- ====== DESKTOP VIEW ====== -->
				<div id="payWrapContainerS1" class="d-flex flex-column gap-4 w100 ai-s">
					<div class=" mw100 w100 mb-2">
						<ToggleButton
							nav
							className="w100"
							iconPosition="left"
							iconSize={$device.desktop ? 14 : 18}
							forceInitialRun={false}
							spread
							equalButtonSize
							size="lg"
							disabled={$PaymentsStore.estimate?._loading}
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

						{#if $PaymentsStore.ui.wizardType !== eWizardType.Invoices}
							<Amount />
						{/if}
					{/if}
				</div>
			{:else}
				<!-- ====== MOBILE VIEW (SLIDER) ====== -->
				<SlideWrapper bind:activeSlide={mobileStep} {numSlides} validate className="payUISlideWrapper" let:isSwiping>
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

					<Slide index={2} slideWidthPercent={100 / numSlides} className="p-r" let:active>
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
						{#if active && !isSwiping}
							<div transition:fade={{ duration: 500 }}>
								<span class="d-block">nbsp;</span>
								<CanvasBlobBackground blur={8} className="p-a z1" style="top:0; right:0; left:0; width:100%; height:400px;" opacity={0.2} height={400} width={'100%'} fadeOutBottom />
							</div>
						{/if}
						<!-- <RainbowLoader className="p-a z1" style="top:0; right:0; opacity:0.2;" height={400} width={'100%'} /> -->
					</Slide>
				</SlideWrapper>
			{/if}
		</div>

		{#if $device.desktop}
			<!-- ====== DESKTOP SUMMARY & ACTION ====== -->
			<div
				id="summaryWrap"
				class="d-flex flex-column gap-4 ai-s mW100 p-r align-self-stretch"
				style={_UIMobile ? 'width:100%;' : `width:380px; min-width:380px; max-width:380px; min-height: ${summaryWrapHeight}px;`}
			>
				<Summary device="desktop" className="summaryContent p-r " />
				<div id="transactionMainAction" class="d-flex ai-c jc-c w100 mt-auto bottom-0 z3 bg-blur-nobg br-100" class:sticky-container={!mainActionDisabled}>
					<Button
						disabled={mainActionDisabled}
						text={mainActionText}
						validate="payWrapSlot"
						kind="primary round"
						size="xl"
						className="w100"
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
			<div id="summaryWrap" class="d-flex flex-column ai-s w100 sticky-container bottom-0 bg-blur-nobg px-3 py-2">
				<!-- Dots Indicator -->
				<div class="dots-indicator AlignCenter">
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
				/>
			</div>
		{/if}
	</div>
	{#if $device.desktop}
		<span
			data-tip="Use legacy payment mode in case of issues with the new payment system. Legacy mode will be available until 2025-06-01"
			class="fs75 lh-sm text-muted mt-2 c-p bbLink d-inline-block wfc"
			on:click={() => goto('/transfer')}>Legacy Payment Mode</span
		>
	{/if}
{/if}

{#if $AppSettingsInterface.ui.open}
	<EditApp bind:open={$AppSettingsInterface.ui.open} />
{/if}

{#if $PaymentsStore.modals.transactionDirectiveConfirmation?.modalOpen}
	<Modal
		bind:open={$PaymentsStore.modals.transactionDirectiveConfirmation.modalOpen}
		kind={$PaymentsStore.modals.transactionDirectiveConfirmation.modalKind}
		title={$PaymentsStore.modals.transactionDirectiveConfirmation.modalTitle}
		text={$PaymentsStore.modals.transactionDirectiveConfirmation.modalText}
		validate
		keepOpen={false}
		differentiateCloseClick
		on:clickclose={() => ($PaymentsStore.transaction.largeAmountDirective = eLargeAmountDirective.None)}
		on:submit={() => PaymentsService.createTransaction(false)}
	>
		<div class="d-flex ai-c flex-column">
			<Label text={$PaymentsStore.modals.transactionDirectiveConfirmation.modalData?.label} />
			<TicketsGroup group="warningChoiceTrans" required bind:value={$PaymentsStore.transaction.largeAmountDirective} className="d-flex flex-column gap-1">
				{#if $PaymentsStore.modals.transactionDirectiveConfirmation.modalData?.choices.length}
					{#each $PaymentsStore.modals.transactionDirectiveConfirmation.modalData.choices as choice, i}
						<Ticket
							group="warningChoiceTrans"
							value={choice.value}
							selectable
							required
							bind:groupSelectedValue={$PaymentsStore.transaction.largeAmountDirective}
							on:select={() => console.log('select', i)}
							on:unselect={() => console.log('unselect', i)}
							className="d-flex ai-c jc-s gap-2"
						>
							<div class="d-flex gap-1 jc-s ai-s">
								<input type="radio" name="warningChoiceTrans" bind:group={$PaymentsStore.transaction.largeAmountDirective} value={choice.value} class="mt-1" />
								{choice.text}
								{#if choice.value === eLargeAmountDirective.Bulk}
									<SvgIcon icon="warning-black" data-tip="Transaction might not succeed. Proceed with caution and at your own discretion." className="text-warning" size={18} />
								{/if}
							</div>
						</Ticket>
					{/each}
				{/if}
			</TicketsGroup>
		</div>
	</Modal>
{/if}

{#if $PaymentsStore.ui.settings.recipient.modalOpen}
	<SideModal
		bind:open={$PaymentsStore.ui.settings.recipient.modalOpen}
		title="Recipient Information"
		footerClass="gap-2 "
		actionButtonClass={!$PaymentsStore.ui.settings.recipient.editMode ? 'btn-primary wire' : ''}
		actionSecondary={!$PaymentsStore.ui.settings.recipient.editMode}
		actionSecondaryText="Save & Continue"
		actionSecondaryKind="primary"
		on:submit={() => PaymentsService.recipientSave()}
		on:submitSecondary={() => PaymentsService.recipientSave({ newDestination: true })}
	>
		<div slot="titleAdditional" class="d-flex ms-auto me-2">
			{#if $PaymentsStore.ui.settings.recipient.editMode}
				<Button
					kind="default"
					icon="outline/wallet"
					iconAlign="right"
					iconSize={12}
					text="Destinations"
					size="xs"
					className="fs80 t-6"
					onClick={() => {
						$PaymentsStore.ui.settings.recipient.modalOpen = false;
						PaymentsService.recipientDestinationsView($PaymentsStore.recipient.id);
					}}
				/>
			{/if}
		</div>
		<RecipientInformation />
	</SideModal>
{/if}

{#if $PaymentsStore.ui.settings.destinations.modalOpen}
	<SideModal
		bind:open={$PaymentsStore.ui.settings.destinations.modalOpen}
		title={destinationInformationTitle}
		action={$PaymentsStore.ui.settings.destinations.mode !== eDestinationsWizard.View}
		footerClass="gap-2"
		keepOpen
		on:submit={() => PaymentsService.recipientDestinationsSave()}
		on:close={() => PaymentsService.recipientDestinationFormClear()}
	>
		<div slot="titleAdditional" class="d-flex ms-auto me-2">
			<Button
				kind="default"
				icon="addressbook"
				iconAlign="right"
				iconSize={12}
				text="Recipient Info"
				size="xs"
				className="fs80 t-6"
				onClick={() => {
					$PaymentsStore.ui.settings.destinations.modalOpen = false;
					PaymentsService.recipientEdit($PaymentsStore.recipient.id);
				}}
			/>
		</div>

		<RecipientDestinations />
		<div slot="actionButton">
			{#if $PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.New}
				<Button
					kind="default"
					icon="arrow-left"
					iconAlign="left"
					iconSize={12}
					text="Back"
					size="lg"
					className=""
					onClick={() => PaymentsService.recipientDestinationsView($PaymentsStore.recipient.id)}
				/>
			{:else if $PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit}
				<Button
					kind="default"
					icon="arrow-left"
					iconAlign="left"
					iconSize={12}
					text="Back"
					size="lg"
					className=""
					onClick={() => PaymentsService.recipientDestinationsView($PaymentsStore.recipient.id)}
				/>
			{/if}
		</div>
	</SideModal>
{/if}

{#if $PaymentsStore.modals.defiDustingDirective.modalOpen}
	<Modal
		bind:open={$PaymentsStore.modals.defiDustingDirective.modalOpen}
		kind={$PaymentsStore.modals.defiDustingDirective.modalKind}
		title={$PaymentsStore.modals.defiDustingDirective.modalTitle}
		text={$PaymentsStore.modals.defiDustingDirective.modalText}
		differentiateCloseClick
		width={450}
		keepOpen={false}
		on:submit={() => $PaymentsStore.modals.defiDustingDirective.modalOnSubmit}
	>
		<div class="d-flex ai-c flex-column">
			<Label text="Prefilled Amount" />
			<span class="fs120 t-6"
				>{FormatString.Currency($PaymentsStore.modals.defiDustingDirective.modalData?.newFromAmountCoin, {
					forceCrypto: true,
					currency: $PaymentsStore.transaction.fromCoin.coinCode
				})}</span
			>
			<span>≈{FormatString.Currency($PaymentsStore.modals.defiDustingDirective.modalData?.newFromAmountFiat)}</span>
		</div>
	</Modal>
{/if}

{#if $PaymentsStore.ui.authOpen}
	<AuthCheck bind:open={$PaymentsStore.ui.authOpen} bind:data={$PaymentsStore.transaction.authentication} on:submit={handleAuthSubmit} />
{/if}

<style>
	/*DESKTOP ONLY*/
	@media (min-width: 992px) {
		#payWrapSlot {
			min-height: 250px;
		}
	}

	/* MOBILE ONLY */
	@media (max-width: 992px) {
		#payWrapContainer {
			flex-grow: 1; /* Let this container grow to fill available space */
			position: relative;
			display: flex;
			flex-direction: column;
			/* Removed fixed height calculation */
			min-height: 0; /* Necessary for flex-grow in some contexts */
		}

		/* Sticky footer for action button - Reverted */
		#summaryWrap {
			flex-shrink: 0;
			position: sticky;
			bottom: 0;
			z-index: 3;
			width: 100%;
		}

		/* Dots Indicator Styles */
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

		/* Keep helper class */
		.full-content-height {
			height: 100%;
		}

		:global(.payUISlideWrapper) {
			background: #1c95ff;
			background: linear-gradient(320deg, rgba(9, 137, 249, 0.15) -100%, rgba(255, 255, 255, 0) 60%, var(--bg-frame) 100%);
		}
	}
</style>
