<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { eLargeAmountDirective } from '$services/misc/types';
	import { WizardLoading, WizardNavigatingInProgress, Payments, PaymentsInterface, eWizardType, PaymentsIntefraceClear, SourceDestinationProcess } from './services';
	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import AuthCheck from '$lib/components/modals/AuthCheck.svelte';
	import StepsBar from '$lib/components/elements/StepsBar.svelte';
	import { fly } from 'svelte/transition';
	import { device, isProduction } from '$lib/services/utilities/general';
	import { Transactions } from '../Dashboard/services';
	import EditApp from '$lib/components/Accounts/EditApp.svelte';
	import { AppSettingsInterface } from '$lib/components/Accounts/services';
	import FlexParent from '$lib/components/elements/FlexShell/FlexParent.svelte';
	import FlexChild from '$lib/components/elements/FlexShell/FlexChild.svelte';
	import { navigationInterface } from '$components/Header/services';
	import { FormatString } from '$services/utilities/format';

	import PaymentWizardLoader from '$lib/components/loaders/components/PaymentWizardLoader.svelte';
	import Transfer from './Transfer.svelte';
	import Pay from './Pay.svelte';
	import Withdraw from './Withdraw.svelte';
	import Amount from './Amount.svelte';
	import Summary from './Summary.svelte';
	import Modal from '$lib/components/elements/Modal.svelte';
	import Label from '$lib/components/elements/Label.svelte';
	import TicketsGroup from '$lib/components/elements/TicketsGroup.svelte';
	import Ticket from '$lib/components/elements/Ticket.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import { goto } from '$app/navigation';
	import Storage from '$services/utilities/storage';


	const payments = new Payments(),
		transactions = new Transactions();
	const storage = new Storage();

	let isMounted = false;
	let startingSourceID: number = 0;
	let startingDestinationID: number = 0;
	
	let summaryWrapHeight = 0;
	let summaryWrapEl;
	let destroyStore = true;
	
	// Set the min-height after component mounts
	onMount(async () => {
		await payments.accountsInit();
		await SourceDestinationProcess();
		isMounted = true;
		
		// Set initial height after a small delay to ensure content is rendered
		setTimeout(() => {
			if (summaryWrapEl) {
				summaryWrapHeight = summaryWrapEl.offsetHeight;
			}
		}, 100);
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
			goto('/payments/status');
		}
	}

	$: if (isMounted && $PaymentsInterface.ui.wizardType !== undefined) {
		setTimeout(() => {
			if (summaryWrapEl) {
				summaryWrapHeight = summaryWrapEl.offsetHeight;
			}
		}, 100);
	}
	$: _UIMobile = ($device.width < 1350 && $navigationInterface.navigationFull) || ($device.width < 1180 && !$navigationInterface.navigationFull) ? true : true;
	
</script>

{#if isMounted}
	<div class="d-flex flex-column flex-md-row gap-4 w100">
		<div id="payWrapSlot" class="d-flex flex-column gap-4 w100  bg-frame p-4 b-r ss">
			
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
				/>
				<!-- on:select={() => payments.handleType($PaymentsInterface.ui.wizardType, true)} -->
			</div>
			
			<div class="d-flex flex-column gap-4 mb-3">
				<Transfer />
			</div>
			
			<Amount />

		</div>

		<div 
			id="summaryWrap" 
			class="d-flex flex-column gap-4 ai-s mw100 mmaxW100" 
			bind:this={summaryWrapEl}
			style={summaryWrapHeight ? `width:100%; min-width:380px; max-width:380px; min-height: ${summaryWrapHeight}px;` : 'width:100%; min-width:380px; max-width:380px;'}
		>
			<Summary />
			<!-- {#if $PaymentsInterface.ui.wizardStep !== eWizardStep.Source}
				<Button text="Back" kind="default round wire" size="lg" className="px-3" icon="arrow-left" iconAlign="left" iconSize={6} iconClass="me-2" onClick={() => payments.navigate(false)} />
			{/if} -->
			<Button disabled={$PaymentsInterface.estimate?.estimateID ? false : true} text="{$PaymentsInterface.ui.wizardType === eWizardType.Transfer ? 'Transfer' : 'Pay'}" validate="payWrapSlot" kind="primary round" size="xl" className="w100 mt-auto" icon="arrow-right" iconAlign="right" iconSize={6} iconClass="ms-4" on:submit={()=>$PaymentsInterface.createTransaction(false)} />
		</div>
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

{#if $PaymentsInterface.modals.defiDustingDirective}
	<Modal
		bind:open={$PaymentsInterface.modals.defiDustingDirective.modalOpen}
		kind={$PaymentsInterface.modals.defiDustingDirective.modalKind}
		title={$PaymentsInterface.modals.defiDustingDirective.modalTitle}
		text={$PaymentsInterface.modals.defiDustingDirective.modalText}
		differentiateCloseClick
		width={450}
		keepOpen={false}
		on:submit={$PaymentsInterface.modals.defiDustingDirective.modalOnSubmit}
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
</style>
