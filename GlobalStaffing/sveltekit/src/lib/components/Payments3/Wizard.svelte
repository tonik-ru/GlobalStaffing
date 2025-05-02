<script lang="ts">
	import { eLargeAmountDirective } from '$services/misc/types';
	import { onDestroy, onMount } from 'svelte';
	import { FormatString } from '$services/utilities/format';
	import { device, isProduction } from '$lib/services/utilities/general';
	import { Transactions } from '../Dashboard/services';
	import { AppSettingsInterface } from '$lib/components/Accounts/services';
	import { navigationInterface } from '$components/Header/services';
	import { Payments, PaymentsInterface, eWizardType, PaymentsIntefraceClear, SourceDestinationProcess, initWizardType, eDestinationsWizard, PaymentsUIMicro } from './services';
	import Storage from '$services/utilities/storage';
	import { goto } from '$app/navigation';
	import { page } from '$app/stores';
	import { route } from '$services/utilities/stores';
	import { getParam } from '$lib/services/utilities/urls';
	// import { viewportSize, scrollY } from '$services/misc/window-stores/viewport';
	import { scrollY } from '$lib/layouts/AppShell.svelte';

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
	import RainbowLoader from '$components/loaders/RainbowLoader.svelte';

	const payments = new Payments(),
		transactions = new Transactions();
	const storage = new Storage();

	let isMounted = false;
	let startingSourceID: number = 0;
	let startingDestinationID: number = 0;

	let summaryWrapHeight = 0;
	let wrapEl;
	let destroyStore = true;

	let mobileStep = 0;
	$: numSlides = $PaymentsInterface.ui.wizardType === eWizardType.Invoices ? 1 : 3;
	$: mainActionDisabled = true; // true
	$: if (
		($PaymentsInterface.estimate?.estimateID && $PaymentsInterface.estimate.fromAmount > 0 && $PaymentsInterface.ui.settings.allowCreateTransaction === true) ||
		(!$device.desktop && $PaymentsInterface.ui.wizardType !== eWizardType.Invoices)
	) {
		mainActionDisabled = false;
	} else if ($PaymentsInterface.ui.wizardType === eWizardType.Invoices && $PaymentsInterface.transaction.invoicePublicURL && $PaymentsInterface.transaction.fromAccountID) {
		mainActionDisabled = false;
		if ($PaymentsInterface.invoices.selectedInvoice && $PaymentsInterface.invoices.selectedInvoice.totalValue > $PaymentsInterface.transaction._fromAccount?.balanceFiat) {
			mainActionDisabled = true;
		}
	} else {
		mainActionDisabled = true; // true
	}
	$: mainActionText = $device.desktop
		? $PaymentsInterface.ui.wizardType === eWizardType.Transfer
			? 'Transfer'
			: 'Pay'
		: mobileStep === 0 || mobileStep === 1
			? 'Continue'
			: $PaymentsInterface.ui.wizardType === eWizardType.Transfer
				? 'Transfer'
				: 'Pay';

	$: if ($PaymentsInterface.ui.wizardType === eWizardType.Invoices) {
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
		const success = await payments.createTransaction(true);
		console.log('$PaymentsInterface before redirect', $PaymentsInterface);
		if (success) {
			destroyStore = false;
			if (!isProduction) {
				storage.set('$PaymentsInterface', JSON.stringify($PaymentsInterface));
			}
			mobileStep = 0;
			goto('/payments/status');
		}
	};

	$: destinationInformationTitle = $PaymentsInterface.ui.settings.destinations.mode == eDestinationsWizard.New ? 'New Destination' : 'Recipient Destinations';
	$: _UIMobile = ($device.width <= 992 && $navigationInterface.navigationFull) || ($device.width <= 992 && !$navigationInterface.navigationFull) ? true : false;

	const handleSubmit = () => {
		if (!$device.desktop && mobileStep <= 0 && $PaymentsInterface.ui.wizardType !== eWizardType.Invoices) {
			mobileStep = 1;
		} else if (!$device.desktop && mobileStep === 1 && $PaymentsInterface.ui.wizardType !== eWizardType.Invoices) {
			mobileStep = 2;
		} else {
			$PaymentsInterface.createTransaction(false);
		}
	};
</script>

{#if isMounted}
	<div id="payWrapSlot" class="w100 {_UIMobile ? 'h-100' : 'd-flex flex-column flex-md-row gap-4 ai-s '}" class:disabled={$PaymentsUIMicro.invoicePreparingLoading}>
		<div
			id="payWrapContainer"
			bind:this={wrapEl}
			class="d-flex flex-column {_UIMobile ? 'p-0 full-content-height' : 'p-4 bg-frame-alt'} b-r ss w100"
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
							disabled={$PaymentsInterface.estimate?._loading}
							items={$PaymentsInterface.ui.wizardStepsBar.initial}
							bind:selectedValue={$PaymentsInterface.ui.wizardType}
							on:select={() => initWizardType({ fresh: true })}
						/>
					</div>

					{#if $PaymentsInterface.ui.wizardTypeLoading}
						<div class="d-flex flex-column gap-2 w100">
							<ContentLoader height="20" />
							<ContentLoader height="50" width="100%" />
							<ContentLoader height="20" className="mt-2" />
							<ContentLoader height="50" width="100%" />
						</div>
					{:else}
						<div class="d-flex flex-column gap-4 mb-3 w100">
							{#if $PaymentsInterface.ui.wizardType === eWizardType.Transfer}
								<Transfer />
							{:else if $PaymentsInterface.ui.wizardType === eWizardType.Pay}
								<Pay />
							{:else if $PaymentsInterface.ui.wizardType === eWizardType.Invoices}
								<Invoices />
							{/if}
						</div>

						{#if $PaymentsInterface.ui.wizardType !== eWizardType.Invoices}
							<Amount />
						{/if}
					{/if}
				</div>
			{:else}
				<!-- ====== MOBILE VIEW (SLIDER) ====== -->
				<SlideWrapper bind:activeSlide={mobileStep} {numSlides} validate className="payUISlideWrapper">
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
									items={$PaymentsInterface.ui.wizardStepsBar.initial}
									bind:selectedValue={$PaymentsInterface.ui.wizardType}
									on:select={() => initWizardType({ fresh: true })}
								/>
							</div>

							{#if $PaymentsInterface.ui.wizardTypeLoading}
								<div class="d-flex flex-column gap-2 w100">
									<ContentLoader height="20" />
									<ContentLoader height="50" width="100%" />
									<ContentLoader height="20" className="mt-2" />
									<ContentLoader height="50" width="100%" />
								</div>
							{:else}
								<div class="d-flex flex-column gap-4 mb-3 w100">
									{#if $PaymentsInterface.ui.wizardType === eWizardType.Transfer}
										<Transfer />
									{:else if $PaymentsInterface.ui.wizardType === eWizardType.Pay}
										<Pay />
									{:else if $PaymentsInterface.ui.wizardType === eWizardType.Invoices}
										<Invoices />
									{/if}
								</div>
							{/if}
						</div>
					</Slide>

					<Slide index={1} slideWidthPercent={100 / numSlides}>
						<div class="d-flex flex-column gap-4 ai-s h100 p-3">
							{#if $PaymentsInterface.ui.wizardTypeLoading}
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
							{#if $PaymentsInterface.ui.wizardTypeLoading}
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
					{#if $PaymentsInterface.ui.wizardType !== eWizardType.Invoices}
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

{#if $PaymentsInterface.modals.transactionDirectiveConfirmation?.modalOpen}
	<Modal
		bind:open={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalOpen}
		kind={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalKind}
		title={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalTitle}
		text={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalText}
		validate
		keepOpen={false}
		differentiateCloseClick
		on:clickclose={() => ($PaymentsInterface.transaction.largeAmountDirective = eLargeAmountDirective.None)}
		on:submit={() => $PaymentsInterface.createTransaction(false)}
	>
		<div class="d-flex ai-c flex-column">
			<Label text={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalData?.label} />
			<TicketsGroup group="warningChoiceTrans" required bind:value={$PaymentsInterface.transaction.largeAmountDirective} className="d-flex flex-column gap-1">
				{#if $PaymentsInterface.modals.transactionDirectiveConfirmation.modalData?.choices.length}
					{#each $PaymentsInterface.modals.transactionDirectiveConfirmation.modalData.choices as choice, i}
						<Ticket
							group="warningChoiceTrans"
							value={choice.value}
							selectable
							required
							bind:groupSelectedValue={$PaymentsInterface.transaction.largeAmountDirective}
							on:select={() => console.log('select', i)}
							on:unselect={() => console.log('unselect', i)}
							className="d-flex ai-c jc-s gap-2"
						>
							<div class="d-flex gap-1 jc-s ai-s">
								<input type="radio" name="warningChoiceTrans" bind:group={$PaymentsInterface.transaction.largeAmountDirective} value={choice.value} class="mt-1" />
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

{#if $PaymentsInterface.ui.settings.recipient.modalOpen}
	<SideModal
		bind:open={$PaymentsInterface.ui.settings.recipient.modalOpen}
		title="Recipient Information"
		footerClass="gap-2 "
		actionButtonClass={!$PaymentsInterface.ui.settings.recipient.editMode ? 'btn-primary wire' : ''}
		actionSecondary={!$PaymentsInterface.ui.settings.recipient.editMode}
		actionSecondaryText="Save & Continue"
		actionSecondaryKind="primary"
		on:submit={() => payments.recipientSave()}
		on:submitSecondary={() => payments.recipientSave({ newDestination: true })}
	>
		<div slot="titleAdditional" class="d-flex ms-auto me-2">
			{#if $PaymentsInterface.ui.settings.recipient.editMode}
				<Button
					kind="default"
					icon="outline/wallet"
					iconAlign="right"
					iconSize={12}
					text="Destinations"
					size="sm"
					className="fs80 t-6"
					onClick={() => {
						$PaymentsInterface.ui.settings.recipient.modalOpen = false;
						payments.recipientDestinationsView($PaymentsInterface.recipient.id);
					}}
				/>
			{/if}
		</div>
		<RecipientInformation />
	</SideModal>
{/if}

{#if $PaymentsInterface.ui.settings.destinations.modalOpen}
	<SideModal
		bind:open={$PaymentsInterface.ui.settings.destinations.modalOpen}
		title={destinationInformationTitle}
		action={$PaymentsInterface.ui.settings.destinations.mode !== eDestinationsWizard.View}
		footerClass="gap-2"
		keepOpen
		on:submit={() => payments.recipientDestinationsSave()}
	>
		<div slot="titleAdditional" class="d-flex ms-auto me-2">
			<Button
				kind="default"
				icon="addressbook"
				iconAlign="right"
				iconSize={12}
				text="Recipient Info"
				size="sm"
				className="fs80 t-6"
				onClick={() => {
					$PaymentsInterface.ui.settings.destinations.modalOpen = false;
					payments.recipientEdit($PaymentsInterface.recipient.id);
				}}
			/>
		</div>
		<RecipientDestinations />
		<div slot="actionButton">
			{#if $PaymentsInterface.ui.settings.destinations.mode == eDestinationsWizard.New}
				<Button
					kind="default"
					icon="arrow-left"
					iconAlign="left"
					iconSize={12}
					text="Back"
					size="lg"
					className=""
					onClick={() => payments.recipientDestinationsView($PaymentsInterface.recipient.id)}
				/>
			{:else if $PaymentsInterface.ui.settings.destinations.mode == eDestinationsWizard.Edit}
				<Button
					kind="default"
					icon="arrow-left"
					iconAlign="left"
					iconSize={12}
					text="Back"
					size="lg"
					className=""
					onClick={() => payments.recipientDestinationsView($PaymentsInterface.recipient.id)}
				/>
			{/if}
		</div>
	</SideModal>
{/if}

{#if $PaymentsInterface.modals.defiDustingDirective.modalOpen}
	<Modal
		bind:open={$PaymentsInterface.modals.defiDustingDirective.modalOpen}
		kind={$PaymentsInterface.modals.defiDustingDirective.modalKind}
		title={$PaymentsInterface.modals.defiDustingDirective.modalTitle}
		text={$PaymentsInterface.modals.defiDustingDirective.modalText}
		differentiateCloseClick
		width={450}
		keepOpen={false}
		on:submit={() => $PaymentsInterface.modals.defiDustingDirective.modalOnSubmit}
	>
		<div class="d-flex ai-c flex-column">
			<Label text="Prefilled Amount" />
			<span class="fs120 t-6"
				>{FormatString.Currency($PaymentsInterface.modals.defiDustingDirective.modalData?.newFromAmountCoin, {
					forceCrypto: true,
					currency: $PaymentsInterface.transaction.fromCoin.coinCode
				})}</span
			>
			<span>~{FormatString.Currency($PaymentsInterface.modals.defiDustingDirective.modalData?.newFromAmountFiat)}</span>
		</div>
	</Modal>
{/if}

{#if $PaymentsInterface.ui.authOpen}
	<AuthCheck bind:open={$PaymentsInterface.ui.authOpen} bind:data={$PaymentsInterface.transaction.authentication} on:submit={handleAuthSubmit} />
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
