<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { WizardLoading, WizardNavigatingInProgress, Payments, PaymentsInterface, eWizardType, PaymentsIntefraceClear, SourceDestinationProcess } from './services';
	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import AuthCheck from '$lib/components/modals/AuthCheck.svelte';
	import StepsBar from '$lib/components/elements/StepsBar.svelte';
	import { fly } from 'svelte/transition';
	import { device } from '$lib/services/utilities/general';
	import { Transactions } from '../Dashboard/services';
	import EditApp from '$lib/components/Accounts/EditApp.svelte';
	import { AppSettingsInterface } from '$lib/components/Accounts/services';
	import FlexParent from '$lib/components/elements/FlexShell/FlexParent.svelte';
	import FlexChild from '$lib/components/elements/FlexShell/FlexChild.svelte';
	import { navigationInterface } from '$components/Header/services';

	import PaymentWizardLoader from '$lib/components/loaders/components/PaymentWizardLoader.svelte';
	import Transfer from './Transfer.svelte';
	import Pay from './Pay.svelte';
	import Withdraw from './Withdraw.svelte';
	import Amount from './Amount.svelte';
	import Summary from './Summary.svelte';

	const payments = new Payments(),
		transactions = new Transactions();

	let isMounted = false;
	let startingSourceID: number = 0;
	let startingDestinationID: number = 0;
	
	onMount(async () => {
		await payments.accountsInit();
		await SourceDestinationProcess();
		isMounted = true;
	});

	onDestroy(async () => {
		await PaymentsIntefraceClear();
	});

	$: _UIMobile = ($device.width < 1350 && $navigationInterface.navigationFull) || ($device.width < 1180 && !$navigationInterface.navigationFull) ? true : true;

	onDestroy(async () => {

	});


	
</script>

{#if isMounted}
	<div class="d-flex flex-column flex-md-row gap-3 w100">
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

		<div id="summaryWrap" class="d-flex flex-column gap-4 ai-s  mw100 mmaxW100" style="width:100%; min-width:380px; max-width:380px;">
			<Summary />
			<!-- {#if $PaymentsInterface.ui.wizardStep !== eWizardStep.Source}
				<Button text="Back" kind="default round wire" size="lg" className="px-3" icon="arrow-left" iconAlign="left" iconSize={6} iconClass="me-2" onClick={() => payments.navigate(false)} />
			{/if} -->
			<Button text="Confirm {$PaymentsInterface.ui.wizardType === eWizardType.Transfer ? 'Transfer' : 'Payment'}" validate="payWrap" kind="primary round" size="xl" className="w100 mt-auto" icon="arrow-right" iconAlign="right" iconSize={6} iconClass="ms-4" />
		</div>
	</div>
{/if}

{#if $AppSettingsInterface.ui.open}
	<EditApp bind:open={$AppSettingsInterface.ui.open} />
{/if}


<style>
	.wiz_sbar {
		min-height: 48px;
	}

	.approvalNotice {
		top: -20px;
	}

	/*DESKTOP ONLY*/
	@media (min-width: 992px) {
		#payWrap {
			width:100%;
			max-width:680px;
			min-width:550px;
		}
		#payWrapSlot {
			min-height: 250px;
		}
		#wizardStepsMenuInner {
			max-width:450px;
		}
		#wizardStepsMenuD {
			top:20px;
			right:20px;
			width:200px;
		}
	}
</style>
