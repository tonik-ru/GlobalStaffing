<script lang="ts">
	import { eLargeAmountDirective } from '$services/misc/types';
	import { onDestroy, onMount } from 'svelte';
	import { FormatString } from '$services/utilities/format';
	import { device, isProduction } from '$lib/services/utilities/general';
	import { Transactions } from '../Dashboard/services';
	import { AppSettingsInterface } from '$lib/components/Accounts/services';
	import { navigationInterface } from '$components/Header/services';
	import { Payments, PaymentsInterface, eWizardType, PaymentsIntefraceClear, SourceDestinationProcess, initWizardType, eDestinationsWizard } from './services';
	import Storage from '$services/utilities/storage';
	import { goto } from '$app/navigation';
	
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


	const payments = new Payments(),
		transactions = new Transactions();
	const storage = new Storage();

	let isMounted = false;
	let startingSourceID: number = 0;
	let startingDestinationID: number = 0;
	
	let summaryWrapHeight = 0;
	let wrapEl;
	let destroyStore = true;

	$: mobileStep = 1;
	$: mainActionDisabled = ($PaymentsInterface.estimate?.estimateID && $PaymentsInterface.estimate.fromAmount > 0) || !$device.desktop ? false : true;
	$: mainActionText = $device.desktop ? $PaymentsInterface.ui.wizardType === eWizardType.Transfer ? 'Transfer' : 'Pay' : mobileStep === 1 ? 'Continue' :  $PaymentsInterface.ui.wizardType === eWizardType.Transfer ? 'Transfer' : 'Pay';
	
	// Swipe state variables
	let sliderEl;
	let wrapperEl;
	let swipeStartX = 0;
	let swipeCurrentX = 0;
	let isDragging = false;
	let isSwiping = false;
	let currentSwipePercent = 0;
	let canSwipeBack = false;
	let touchStartTime = 0;
	let isAnimating = false;
	let animationTimeoutId: number | null = null;
	
	// Direction locking variables
	let gestureDirection: 'horizontal' | 'vertical' | 'undetermined' = 'undetermined';
	let swipeStartY = 0;
	let swipeCurrentY = 0;
	let directionLockThreshold = 10; // pixels to determine direction

	onMount(async () => {
		await initWizardType();
		isMounted = true;
		currentSwipePercent = mobileStep === 1 ? 0 : 50;
		setTimeout(() => {
			if (wrapEl && $device.desktop) {
				summaryWrapHeight = wrapEl.offsetHeight;
			}
		}, 0);
	});

	onDestroy(async () => {
		if (animationTimeoutId !== null) clearTimeout(animationTimeoutId);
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
			goto('/payments/status');
		}
	}

	$: if (isMounted && $PaymentsInterface.ui.wizardType !== undefined && $device.desktop) {
		setTimeout(() => {
			if (wrapEl) {
				summaryWrapHeight = wrapEl.offsetHeight;
			}
		}, 100);
	}
	$: destinationInformationTitle = $PaymentsInterface.ui.settings.destinations.mode == eDestinationsWizard.New ? 'New Destination' : 'Recipient Destinations';
	$: _UIMobile = ($device.width < 1350 && $navigationInterface.navigationFull) || ($device.width < 1180 && !$navigationInterface.navigationFull) ? true : false;
	
	const handleSubmit = () => {
		if (!$device.desktop && mobileStep === 1) {
			animateToStep(2);
		} else {
			$PaymentsInterface.createTransaction(false);
		}
	}

	// Mobile back button click handler
	function handleBackClick() {
		if (mobileStep === 2) {
			animateToStep(1);
		}
	}

	// Swipe animation function
	function animateToStep(step: number) {
		if (isAnimating) return;
		isAnimating = true;
		
		mobileStep = step;
		const targetPercent = step === 1 ? 0 : 50;
		
		if (wrapperEl) {
			wrapperEl.style.transition = `transform 300ms cubic-bezier(0.33, 1, 0.68, 1)`;
			wrapperEl.style.transform = `translateX(-${targetPercent}%)`;
			currentSwipePercent = targetPercent;
			
			if (animationTimeoutId !== null) clearTimeout(animationTimeoutId);
			animationTimeoutId = window.setTimeout(() => {
				isAnimating = false;
				wrapperEl.style.transition = '';
			}, 300);
		}
	}

	// Touch event handlers
	function handleTouchStart(e: TouchEvent) {
		if (isAnimating) return;
		
		swipeStartX = e.touches[0].clientX;
		swipeStartY = e.touches[0].clientY; // Track Y position too
		swipeCurrentX = swipeStartX;
		swipeCurrentY = swipeStartY;
		isDragging = true;
		touchStartTime = Date.now();
		gestureDirection = 'undetermined'; // Reset direction at start of gesture
		
		if (wrapperEl) {
			wrapperEl.style.transition = '';
			wrapperEl.style.willChange = 'transform';
		}
	}

	function handleTouchMove(e: TouchEvent) {
		if (!isDragging) return;
		
		const touch = e.touches[0];
		swipeCurrentX = touch.clientX;
		swipeCurrentY = touch.clientY;
		
		const deltaX = swipeCurrentX - swipeStartX;
		const deltaY = swipeCurrentY - swipeStartY;
		const absDeltaX = Math.abs(deltaX);
		const absDeltaY = Math.abs(deltaY);
		
		// Determine gesture direction if not already locked
		if (gestureDirection === 'undetermined') {
			// Only determine direction once we have enough movement to be intentional
			if (absDeltaX > directionLockThreshold || absDeltaY > directionLockThreshold) {
				gestureDirection = absDeltaX > absDeltaY ? 'horizontal' : 'vertical';
				
				// If vertical, exit early to let native scroll take over
				if (gestureDirection === 'vertical') {
					return;
				}
			} else {
				// Not enough movement to determine direction yet
				return;
			}
		} else if (gestureDirection === 'vertical') {
			// Already determined this is a vertical gesture - let browser handle it
			return;
		}
		
		// Continue with horizontal swipe handling
		const screenWidth = window.innerWidth;
		
		// Apply dead zone of 50px
		if (absDeltaX < 50) {
			// Inside dead zone, don't move content
			if (wrapperEl) {
				wrapperEl.style.transform = `translateX(-${currentSwipePercent}%)`;
			}
			return;
		}
		
		// Calculate movement accounting for dead zone
		const effectiveDeltaX = deltaX > 0 ? deltaX - 50 : deltaX + 50;
		const movePercent = (effectiveDeltaX / screenWidth) * 50;
		
		// Apply resistance at boundaries
		let newPercent = currentSwipePercent - movePercent;
		
		// Boundary resistance
		if (newPercent < 0) {
			newPercent = -Math.pow(-newPercent, 0.8);
		} else if (newPercent > 50) {
			newPercent = 50 + Math.pow((newPercent - 50), 0.8);
		}
		
		// Apply the transform
		if (wrapperEl) {
			wrapperEl.style.transform = `translateX(-${newPercent}%)`;
		}
		
		// Prevent default only for horizontal swipes
		if (gestureDirection === 'horizontal') {
			e.preventDefault();
			isSwiping = true;
		}
	}

	function handleTouchEnd(e: TouchEvent) {
		if (!isDragging) return;
		isDragging = false;
		
		// If we were in vertical mode or never determined direction, exit
		if (gestureDirection === 'vertical' || gestureDirection === 'undetermined' || !isSwiping) {
			if (wrapperEl) {
				wrapperEl.style.transform = `translateX(-${currentSwipePercent}%)`;
			}
			gestureDirection = 'undetermined';
			isSwiping = false;
			return;
		}
		
		isSwiping = false;
		gestureDirection = 'undetermined';
		
		// Calculate velocity
		const touchEndTime = Date.now();
		const touchDuration = touchEndTime - touchStartTime;
		const deltaX = swipeCurrentX - swipeStartX;
		const velocity = Math.abs(deltaX) / touchDuration;
		
		// Choose transition duration based on velocity
		let transitionDuration = 300;
		if (velocity > 1.5) {
			transitionDuration = 250;
		} else if (velocity < 0.5) {
			transitionDuration = 350;
		}
		
		// Determine where to snap based on position and velocity
		let targetStep = mobileStep;
		const threshold = 20; // percentage threshold to trigger step change
		
		if (currentSwipePercent === 0) {
			// Currently at step 1
			if (deltaX < -threshold || (deltaX < 0 && velocity > 0.5)) {
				targetStep = 2;
			}
		} else {
			// Currently at step 2
			if (deltaX > threshold || (deltaX > 0 && velocity > 0.5)) {
				targetStep = 1;
			}
		}
		
		animateToStep(targetStep);
	}

	function handleTouchCancel() {
		if (!isDragging) return;
		isDragging = false;
		isSwiping = false;
		gestureDirection = 'undetermined';
		
		// Snap back to current position
		if (wrapperEl) {
			wrapperEl.style.transition = `transform 300ms cubic-bezier(0.33, 1, 0.68, 1)`;
			wrapperEl.style.transform = `translateX(-${currentSwipePercent}%)`;
			
			if (animationTimeoutId !== null) clearTimeout(animationTimeoutId);
			animationTimeoutId = window.setTimeout(() => {
				wrapperEl.style.transition = '';
			}, 300);
		}
	}

</script>

{#if isMounted}
	<div id="payWrapSlot" class="d-flex flex-column flex-md-row gap-0 gap-md-4 w100 ai-s" >
		<div 
            id="payWrapContainer" 
            bind:this={wrapEl} 
            class="d-flex flex-column {_UIMobile ? "p-0" : "p-4 bg-frame-alt"} b-r ss w100"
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
							forceInitialRun
							spread
							equalButtonSize
							size="lg"
							items={$PaymentsInterface.ui.wizardStepsBar.initial}
							bind:selectedValue={$PaymentsInterface.ui.wizardType}
							on:select={initWizardType}
						/>
					</div>
					
					<div class="d-flex flex-column gap-4 mb-3 w100">
						{#if $PaymentsInterface.ui.wizardType === eWizardType.Transfer}
							<Transfer />
						{:else if $PaymentsInterface.ui.wizardType === eWizardType.Pay}
							<Pay />
						{/if}
					</div>
					
					<Amount />
				</div>
			{:else}
                <!-- ====== MOBILE VIEW (SWIPE) ====== -->
                <div 
                    id="mobileStepWrapper"
					class="d-flex flex-row w100"
					style="width:200%; min-width:200%; max-width:200%; transform: translateX(-{currentSwipePercent}%);"
                    bind:this={wrapperEl}
                    on:touchstart={handleTouchStart}
                    on:touchmove={handleTouchMove}
                    on:touchend={handleTouchEnd}
                    on:touchcancel={handleTouchCancel}
                >
					<div id="payWrapContainerS1" class="d-flex flex-column gap-4 ai-s" style="width: 50%; flex: 0 0 50%; padding: 1rem; height: 100%; overflow-y: auto;">
						<div class="mw100 w100 mb-2">
							<ToggleButton
								nav
								className="w100"
								iconPosition="left"
								iconSize={18}
								forceInitialRun
								spread
								equalButtonSize
								size="lg"
								items={$PaymentsInterface.ui.wizardStepsBar.initial}
								bind:selectedValue={$PaymentsInterface.ui.wizardType}
								on:select={initWizardType}
							/>
						</div>
						
						<div class="d-flex flex-column gap-4 mb-3 w100">
							{#if $PaymentsInterface.ui.wizardType === eWizardType.Transfer}
								<Transfer />
							{:else if $PaymentsInterface.ui.wizardType === eWizardType.Pay}
								<Pay />
							{/if}
						</div>
						<br />
						<br />
						<br />
						<br />
						<br />
						<br />
						<br />
						<br />
						<br /><br />
						<br />
						<br />
						<br />
						<br />
						<br />
						<br />
						<br />
						<br /><br />
						<br />
						<br />
						<br />
						<br />
						<br />
						<br />
						<br />
						<br /><br />
						<br />
						<br />
						<br />
						<br />
						<br />
						<br />
						<br />
						<br />
					</div>

					<!-- Mobile Step 2 -->
					<div id="payWrapContainerS2" class="d-flex flex-column gap-4 ai-s" style="width: 50%; flex: 0 0 50%; padding: 1rem; height: 100%; overflow-y: auto;">
						<div class="d-flex flex-column ai-c jc-c p-r mb-3 w100">
							<span class="p-a l-l px-2 py-3 cursor-pointer" on:click={handleBackClick}>
								<SvgIcon icon="arrow-left" size={16} className="bba-primary" />
							</span>
							<span class="m-0 p-0 fs110 t-6">Transaction Estimate</span>
						</div>
						<Amount />
						<Summary device="mobile" />
					</div>
				</div>
			{/if}

		</div>

		{#if $device.desktop}
            <!-- ====== DESKTOP SUMMARY & ACTION ====== -->
			<div 
				id="summaryWrap" 
				class="d-flex flex-column gap-4 ai-s mW100" 
				style="{_UIMobile ? "width:100%;" : `width:380px; min-width:380px; max-width:380px; min-height: ${summaryWrapHeight}px;`}"
			>
				<Summary device="desktop" />
				<div id="transactionMainAction" class="d-flex ai-c jc-c w100 mt-auto">
						<Button 
                            disabled={$PaymentsInterface.estimate?.estimateID && $PaymentsInterface.estimate.fromAmount > 0 ? false : true} 
                            text="{$PaymentsInterface.ui.wizardType === eWizardType.Transfer ? 'Transfer' : 'Pay'}" 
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
					<span class="dot" class:active={mobileStep === 1}></span>
					<span class="dot" class:active={mobileStep === 2}></span>
				</div>
				<!-- Main Action Button -->
				<Button 
                    disabled={mainActionDisabled} 
                    text={mainActionText} 
                    validate="payWrapContainerS1" 
                    kind="primary round" 
                    size="xl" 
                    className="w100 opacity-1" 
                    icon={mobileStep === 1 ? "arrow-right" : undefined} 
                    iconAlign="right" 
                    iconSize={6} 
                    iconClass="ms-4" 
                    on:submit={handleSubmit} 
                />
			</div>
		{/if}
	</div>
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
		actionButtonClass="{!$PaymentsInterface.ui.settings.recipient.editMode ? "btn-primary wire" : ""}"
		actionSecondary={!$PaymentsInterface.ui.settings.recipient.editMode}
		actionSecondaryText="Save & Continue"
		actionSecondaryKind="primary"
		on:submit={() => payments.recipientSave()}
		on:submitSecondary={() => payments.recipientSave({newDestination: true})}
		>
		<div slot="titleAdditional" class="d-flex ms-auto me-2">
			{#if $PaymentsInterface.ui.settings.recipient.editMode}
				<Button kind="default" icon="outline/wallet" iconAlign="right" iconSize={12} text="Destinations" size="sm" className="fs80 t-6" onClick={() => {
					$PaymentsInterface.ui.settings.recipient.modalOpen = false;
					payments.recipientDestinationsView($PaymentsInterface.recipient.id);
				}} />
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
				<Button kind="default" icon="addressbook" iconAlign="right" iconSize={12} text="Recipient Info" size="sm" className="fs80 t-6" onClick={() => {
					$PaymentsInterface.ui.settings.destinations.modalOpen = false;
					payments.recipientEdit($PaymentsInterface.recipient.id);
				}} />
			</div>
			<RecipientDestinations />
			<div slot="actionButton">
				{#if $PaymentsInterface.ui.settings.destinations.mode == eDestinationsWizard.New}
					<Button kind="default" icon="arrow-left" iconAlign="left" iconSize={12} text="Back" size="lg" className="" onClick={() => payments.recipientDestinationsView($PaymentsInterface.recipient.id)} />
				{:else if $PaymentsInterface.ui.settings.destinations.mode == eDestinationsWizard.Edit}
					<Button kind="default" icon="arrow-left" iconAlign="left" iconSize={12} text="Back" size="lg" className="" onClick={() => payments.recipientDestinationsView($PaymentsInterface.recipient.id)} />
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
	@media (max-width: 991px) {
		#payWrapSlot {
			height: 100%;
            display: flex;
            flex-direction: column;
		}
        #payWrapContainer {
            flex-grow: 1;
            position: relative;
            display: flex;
            flex-direction: column;
        }
        #mobileStepWrapper {
            width: 100%;
            height: 100%;
            flex-grow: 1;
            position: relative;
        }

        #payWrapContainerS1, #payWrapContainerS2 {
            width: 50%;
            height: 100%;
            position: relative;
            overflow-y: auto;
            -webkit-overflow-scrolling: touch;
            overscroll-behavior-y: contain;
        }

		/* Sticky footer for action button */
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
	}
</style>
