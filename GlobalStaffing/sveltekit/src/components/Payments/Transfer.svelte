<script lang="ts">
	import { onMount, createEventDispatcher } from 'svelte';
	import { SvgIcon, Toggle, ToggleSwitch, ToggleButton, Input, Dropdown, SectionReveal, Steps, Step, Tip, Button, ModalHandler, Label } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';
	import AmountScreen from './AmountScreen.svelte';
	import Estimates from './Estimates.svelte';
	import { gotoAdvanced } from '../../services/utilities/urls';

	export let PaymentsInterface: any = [];
	export let payments: any = [];

	export let startingSourceID: string | undefined = undefined;
	export let startingDestinationID: string | undefined = undefined;

	const dispatch = createEventDispatcher();

	let isMounted = false;

	onMount(() => {
		if (startingSourceID) {
			$PaymentsInterface.transactionInput.fromAccountID = startingSourceID;
			startingSourceID = undefined;
		}
		if (startingDestinationID) {
			$PaymentsInterface.transactionInput.toAccountID = startingDestinationID;
			startingDestinationID = undefined;
		}
		dispatch('load');
		isMounted = true;
	});
</script>

{#if isMounted}
	<div id="wiz_transfer" class="row g-4 g-md-3">
		{#if !$PaymentsInterface.ui.transactionSuccess}
			{#if $PaymentsInterface.ui.wizardStep == 1}
				<div class="col-12">
					<Dropdown
						allowInitialRun
						size="xl"
						search
						required
						placeholder="Select Source"
						accounts={$PaymentsInterface.objects.fromAccounts}
						label="Source"
						bind:selectedValue={$PaymentsInterface.transactionInput.fromAccountID}
						on:select={() => payments.wizardAccounts(1)}
					/>
				</div>
				<div class="col-12">
					<!-- ADD DEBIT CARD HERE AS WELL // TYPE 6-->
					<Dropdown
						size="xl"
						search
						required
						placeholder="Select Destination"
						accounts={$PaymentsInterface.objects.toAccounts}
						label="Destination"
						bind:selectedValue={$PaymentsInterface.transactionInput.toAccountID}
						on:select={() => payments.wizardAccounts(2)}
					/>
				</div>
			{:else if $PaymentsInterface.ui.wizardStep == 2}
				<AmountScreen {PaymentsInterface} {payments} />
			{:else if $PaymentsInterface.ui.wizardStep == 3 && $PaymentsInterface.objects.transactionSettings.transferEstimate && $PaymentsInterface.objects.transactionSettings.fromAccount && $PaymentsInterface.objects.transactionSettings.toAccount}
				<Estimates {PaymentsInterface} {payments} />
			{/if}
		{:else}
			<div class="col-12 d-flex flex-column">
				<SvgIcon icon="/nopack/animated-success" size={90} className="AlignCenter" />
				<h4 class="mt-3 mb-4 AlignCenter">Payment Successful</h4>

				{#if $PaymentsInterface.objects.transactionConfirmationData}
					{#if $PaymentsInterface.objects.transactionConfirmationData.toAccount}
						<div class="AlignCenter mb-4">
							<Label text="Destination Wallet" className="AlignCenter mb-0" />
							<span class="fs110 t-6 db w100 text-center">{$PaymentsInterface.objects.transactionConfirmationData.toAccount.displayNameDashboard}</span>
							{#if $PaymentsInterface.objects.transactionConfirmationData.toAccount.address}
								<span class="fs85 t-6 db w100 text-center">{$PaymentsInterface.objects.transactionConfirmationData.toAccount.address}</span>
							{/if}
						</div>
					{/if}

					{#if $PaymentsInterface.objects.transactionConfirmationData.transferEstimate}
						<div class="mb-5 AlignCenter">
							<Label text="Total Amount" className="AlignCenter mb-0" />
							<h5 class="t-6 db w100 text-center mb-1">{FormatString.Currency($PaymentsInterface.objects.transactionConfirmationData.transferEstimate.toAmountFiat)}</h5>
							<span class="db w100 lh-1 text-center">Fees: ~{FormatString.Currency($PaymentsInterface.objects.transactionConfirmationData.transferEstimate.fromFees)}</span>
						</div>
					{/if}

					<div class="d-flex flex-column gap-2 wfc AlignCenter maxW40">
						<Button
							text="Account Activity"
							kind="default"
							className="round btn-w2"
							size="sm"
							onClick={() => gotoAdvanced(`/activity`, { id: $PaymentsInterface.objects.transactionConfirmationData.sourcewallet })}
						/>
						{#if $PaymentsInterface.objects.transactionConfirmationData.blockchain}
							<Button
								text="Blockhain Activity"
								kind="default"
								className="round btn-w2"
								size="sm"
								onClick={() => window.open($PaymentsInterface.objects.transactionConfirmationData.blockchain, '_blank')}
							/>
						{/if}
					</div>
				{/if}
			</div>
		{/if}
	</div>
{/if}
