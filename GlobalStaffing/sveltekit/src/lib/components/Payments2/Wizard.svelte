<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { WizardLoading, WizardNavigatingInProgress, Payments, PaymentsInterface, SpritzApp, eSpritzUI, eWizardType } from './services';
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

	const payments = new Payments(),
		transactions = new Transactions();

	let isMounted = false;
	let startingSourceID: number = 0;
	let startingDestinationID: number = 0;
	
	onMount(async () => {
		$PaymentsInterface.ui.wizardType = eWizardType.Transfer;
		if (!$PaymentsInterface.objects.fromAccounts.length) {
			await payments.wizardAccounts();
		}
		isMounted = true;
	});

	$: _UIMobile = ($device.width < 1350 && $navigationInterface.navigationFull) || ($device.width < 1180 && !$navigationInterface.navigationFull) ? true : true;

	onDestroy(async () => {
		// if (payments && !$PaymentsInterface.ui.isInvoice) {
		// 	await payments.resetWizard($PaymentsInterface.ui.wizardType, false, false);
		// }
		// setTimeout(() => {
		// 	// timeout because sometimes link is pressed in wizard which $goto other page with possible other param and this $goto was overwritting that redirect
		// 	let params = deleteParams(
		// 		{
		// 			[reservedURLParameters.payment_wizard_key]: [
		// 				reservedURLParameters.payment_wizard_value.pay,
		// 				reservedURLParameters.payment_wizard_value.transfer,
		// 				reservedURLParameters.payment_wizard_value.withdraw
		// 			]
		// 		},
		// 		true
		// 	);
		// 	gotoAdvanced($page.url.pathname, { ...params }, { replaceState: true, noScroll: true });
		// }, 50);
	});

	// afterNavigate(async () => {
	// 	if (
	// 		open &&
	// 		$route.params[reservedURLParameters.payment_wizard_key] != reservedURLParameters.payment_wizard_value.pay &&
	// 		$route.params[reservedURLParameters.payment_wizard_key] != reservedURLParameters.payment_wizard_value.transfer &&
	// 		$route.params[reservedURLParameters.payment_wizard_key] != reservedURLParameters.payment_wizard_value.withdraw
	// 	) {
	// 		open = false;
	// 	} else if (
	// 		!open &&
	// 		($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.pay ||
	// 			$route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.transfer ||
	// 			$route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.withdraw)
	// 	) {
	// 		open = true;
	// 		if ($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.pay) {
	// 			$PaymentsInterface.ui.wizardType = 1;
	// 		} else if ($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.withdraw) {
	// 			$PaymentsInterface.ui.wizardType = 2;
	// 		} else {
	// 			$PaymentsInterface.ui.wizardType = 0;
	// 		}
	// 		startingType = $PaymentsInterface.ui.wizardType;

	// 		await payments.resetWizard(startingType);
	// 		await payments.handleType(startingType, true);
	// 	}
	// });

	// const handleTypeLoad = (type: number) => {
	// 	if (
	// 		($route.params[reservedURLParameters.payment_wizard_key] != reservedURLParameters.payment_wizard_value.pay &&
	// 			$route.params[reservedURLParameters.payment_wizard_key] != reservedURLParameters.payment_wizard_value.transfer) ||
	// 		($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.pay && type != 1) ||
	// 		($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.transfer && type != 0) ||
	// 		($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.withdraw && type != 2)
	// 	) {
	// 		let typePass: string;
	// 		if (type === 1) {
	// 			typePass = reservedURLParameters.payment_wizard_value.pay;
	// 		} else if (type === 2) {
	// 			typePass = reservedURLParameters.payment_wizard_value.withdraw;
	// 		} else {
	// 			typePass = reservedURLParameters.payment_wizard_value.transfer;
	// 		}
	// 		gotoAdvanced(
	// 			$page.url.pathname,
	// 			{ [reservedURLParameters.payment_wizard_key]: typePass },
	// 			{ replaceState: $route.modalComponent.fullscreenModals > 0 ? true : false, replaceParams: true, noScroll: true, preserveParams: ['url'] }
	// 		);
	// 		//...$route.params,
	// 	}
	// };

	
</script>

{#if isMounted}
	<!-- <svelte:component
		this={Modal}
		bind:open
		title=""
		width={650}
		kind="crystal"
		actionText={$PaymentsInterface.ui.wizardActionText}
		closeButtonText={$PaymentsInterface.ui.wizardCloseText}
		hideCloseButton={!$PaymentsInterface.ui.transactionSuccess || ($PaymentsInterface.ui.transactionSuccess && $PaymentsInterface.ui.isInvoice)}
		centerAlign={false}
		validate="wiz_transfer"
		forceCloseOtherModals
		hideSubTitle={!$device.desktop}
		allowFootSlot
		mobileBarTitle={$PaymentsInterface.ui.wizardTitle}
		mobileSubBarTitle={$PaymentsInterface.ui.wizardSubtitle}
		mobileBarBack={$PaymentsInterface.ui.wizardStep > 1 && !$PaymentsInterface.ui.transactionSuccess}
		isWizard
		contentClass={!$device.desktop ? 'bg-none shadow_n' : ''}
		footClass={$device.desktop ? 'p-r' : ''}
		componentClass="p-r {$WizardLoading ? 'ni' : ''}"
		disabledAction={$WizardLoading}
		on:back={async () => {
			if ($PaymentsInterface.ui.wizardStep === 1) {
				console.log($PaymentsInterface.ui.wizardStep);
				await payments.onCloseWizard();
				open = false;
			} else {
				await payments.navigate(false);
			}
		}}
		on:submit={() => payments.navigate()}
		on:close={() => payments.onCloseWizard()}
	> -->


	<div id="wizardStepsMenu" class="d-flex w100 jc-c ai-c p-r">
		<div id="wizardStepsMenuInner" class="d-flex flex-column ai-c jc-c w100">

			{#if _UIMobile}
				<StepsBar
					className="mt-5 dmb--2 mmb-3"
					completed={$PaymentsInterface.ui.transactionSuccess}
					steps={$PaymentsInterface.ui.wizardType === eWizardType.Transfer
						? [
								{ step: 1, name: 'Destination' },
								{ step: 2, name: 'Amount' },
								{ step: 3, name: 'Confirm' }
							]
						: [
								{ step: 1, name: 'Recipient' },
								{ step: 2, name: 'Destination' },
								{ step: 3, name: 'Amount' },
								{ step: 4, name: 'Confirm' }
							]}
					bind:activeStep={$PaymentsInterface.ui.wizardGlobalStepsBar}
				/>
			{:else}
				<div id="wizardStepsMenuD" class="d-flex flex-column gap-1 ai-s jc-s bg-lightgrey p-4 b-r p-a">
					<h6 class="w100 m0 p0 lh-1 fs90">
						Payment Steps
					</h6>
				</div>
			{/if}
		</div>
	</div>

	<div id="payWrap" class="d-flex flex-column align-self-center mw100  mb-4 {_UIMobile ? 'mt-4' : 'mt-4'}">
		
			{#if $device.desktop && $PaymentsInterface.ui.wizardStep > 1 && !$PaymentsInterface.ui.transactionSuccess}
				<div transition:fly={{ duration: 200, x: -30, delay: 150 }} class="p-a" style="left:0;">
					<Button icon="arrow-left" kind="transparent" size="lg" text="Back" className="btn-w1 round" onClick={() => payments.navigate(false)} />
				</div>
			{/if}


		{#if !$PaymentsInterface.ui.transactionSuccess}
			<div class="d-flex flex-row ai-c jc-between mb-4">
				{#if $device.desktop && $PaymentsInterface.ui.showDoneButton && $PaymentsInterface.ui.doneButtonFunction}
					<div transition:fly={{ duration: 200, x: -30 }} class="wiz_back p-a z3 me-3" style="right:0">
						<Button kind="link" size="sm" text="Done" onClick={$PaymentsInterface.ui.doneButtonFunction} />
					</div>
				{/if}

				{#if !$WizardNavigatingInProgress}
					<!-- WIZARD STEPS BAR-->
					{#if !$PaymentsInterface.ui.isInvoice || ($PaymentsInterface.ui.isInvoice && $PaymentsInterface.ui.wizardStep !== 1)}
						<div class="wiz_sbar w100 z2 d-flex flex-row ai-s jc-s mt-1 mt-lg-0 mb-3">
							{#if $PaymentsInterface.ui.wizardStep == 1}
								<ToggleButton
									nav
									className="AlignCenter dminW60"
									iconPosition="left"
									iconSize={18}
									forceInitialRun
									equalButtonSize
									spread
									disabled={$WizardLoading}
									items={$PaymentsInterface.ui.wizardStepsBar.initial}
									bind:selectedValue={$PaymentsInterface.ui.wizardType}
									on:select={() => payments.handleType($PaymentsInterface.ui.wizardType, true)}
								/>
							{:else if $PaymentsInterface.ui.wizardStep == 2 || ($PaymentsInterface.ui.wizardStep == 3 && ($PaymentsInterface.ui.wizardType == 1 || $PaymentsInterface.ui.wizardType == 2))}
								{#if $PaymentsInterface.ui.wizardType == 0 || ($PaymentsInterface.ui.wizardStep == 3 && ($PaymentsInterface.ui.wizardType == 1 || $PaymentsInterface.ui.wizardType == 2))}
									
								{:else}
									
								{/if}
							{:else}
								<div class="d-flex flex-column gap-1 ai-c jc-c">
									<h6 class="w100 text-center m0 p0 lh-1">
										{$PaymentsInterface.ui.wizardType == 0 ? 'Transfer Estimates' : 'Payment Overview'}
									</h6>
								</div>
							{/if}
						</div>
					{/if}
				{/if}
			</div>
		{/if}

		{#if $WizardNavigatingInProgress}
			<PaymentWizardLoader />
		{:else if $PaymentsInterface.ui.wizardType == eWizardType.Transfer}
			<Transfer {payments} {startingSourceID} {startingDestinationID} />
		{:else if $PaymentsInterface.ui.wizardType == eWizardType.Pay}
			<Pay {payments} {startingSourceID} />
		{:else if $PaymentsInterface.ui.wizardType == eWizardType.Withdraw}
			<Withdraw {payments} {startingSourceID} />
		{/if}
		<div class="d-flex flex-row ai-c jc-e mt-4 gap-2">
			{#if $PaymentsInterface.ui.wizardStep > 1}
				<Button text="Back" kind="default" size="lg" icon="arrow-left" iconAlign="left" iconSize={6} iconClass="me-4" onClick={() => payments.navigate2(false)} />
			{/if}
			<Button text="Continue" kind="primary" size="lg" icon="arrow-right" iconAlign="right" iconSize={6} iconClass="ms-4" onClick={() => payments.navigate2()} />
		</div>
	</div>
	

			

	
	<!-- {#if $PaymentsInterface.objects.modal.open}
		<ModalHandler
			bind:open={$PaymentsInterface.objects.modal.open}
			type={$PaymentsInterface.objects.modal.type ? $PaymentsInterface.objects.modal.type : 'success'}
			title={$PaymentsInterface.objects.modal.title}
			text={$PaymentsInterface.objects.modal.text}
			singleAction={false}
			actionText="Create Another"
			differentiateCloseClick
			on:submit={() => {
				payments.resetWizard();
				payments.init();
				dashboardUrl ? transactions.dashboardRecentTransactions({ clearCache: true }) : '';
			}}
			on:clickclose={() => {
				(open = false), dashboardUrl ? transactions.dashboardRecentTransactions({ clearCache: true }) : '';
			}}
		/>
	{/if} -->


	{#if $PaymentsInterface.objects.authOpen && !$PaymentsInterface.ui.transactionSuccess}
		<AuthCheck bind:open={$PaymentsInterface.objects.authOpen} bind:data={$PaymentsInterface.transactionInput.authentication} on:submit={async () => await payments.createTransaction(true)} />
	{/if}

	{#if $AppSettingsInterface.ui.open}
		<EditApp bind:open={$AppSettingsInterface.ui.open} />
	{/if}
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
