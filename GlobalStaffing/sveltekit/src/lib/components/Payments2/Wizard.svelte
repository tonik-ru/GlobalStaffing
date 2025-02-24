<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import AuthCheck from '$lib/components/modals/AuthCheck.svelte';
	import StepsBar from '$lib/components/elements/StepsBar.svelte';
	import { fly } from 'svelte/transition';
	import { WizardLoading, WizardNavigatingInProgress, Payments, PaymentsInterface, SpritzApp, eSpritzUI } from './services';
	import { device } from '$lib/services/utilities/general';
	import { Transactions } from '../Dashboard/services';
	import EditApp from '$lib/components/Accounts/EditApp.svelte';
	import { AppSettingsInterface } from '$lib/components/Accounts/services';
	import FlexParent from '$lib/components/elements/FlexShell/FlexParent.svelte';
	import FlexChild from '$lib/components/elements/FlexShell/FlexChild.svelte';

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
		$PaymentsInterface.ui.wizardType = 0;
		if (!$PaymentsInterface.objects.fromAccounts.length) {
			await payments.wizardAccounts();
		}
		isMounted = true;
	});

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

	<FlexParent mode="app-page">
		
		
		<FlexChild mode="content" className="jc-s ai-s d-flex w100" flex={1}>

			<div class="d-flex flex-row-reverse jc-between w100">
				<div id="wizardStepsMenu" class="d-flex">
					<StepsBar
						className="mt-5 dmb--2 mmb-3"
						completed={$PaymentsInterface.ui.transactionSuccess}
						steps={$PaymentsInterface.ui.wizardType === 0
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
				</div>
		
				<div class="d-flex flex-column w100 flex-1">

					<!-- <div class="mt-2 d-flex w100 flex-column">
						<div class="d-flex ai-c jc-c gap-1" in:fade={{ duration: 600 }}>
							<div class="d-flex ai-c jc-c gap-3">
								<SvgIcon icon="/nopack/bill-animated" size={80} />
								<div>
									<h5 class="p0 m0">{$PaymentsInterface.ui.wizardTitle}</h5>
									{#if $PaymentsInterface.ui.wizardSubtitle}
										<span class="t-6" data-tip={$PaymentsInterface.ui.wizardSubtitle}>{truncate($PaymentsInterface.ui.wizardSubtitle, 30)}</span>
									{/if}
								</div>
							</div>
						</div>
					</div> -->
			
					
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
									<div class="wiz_sbar w100 z2 d-flex flex-row ai-c jc-c mt-1 mt-lg-0">
										{#if $PaymentsInterface.ui.wizardStep == 1}
											<ToggleButton
												nav
												className="AlignCenter dminW50"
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
					{:else if $PaymentsInterface.ui.wizardType == 0}
						<Transfer {payments} {startingSourceID} {startingDestinationID} />
					{:else if $PaymentsInterface.ui.wizardType == 1}
						<Pay {payments} {startingSourceID} />
					{:else if $PaymentsInterface.ui.wizardType == 2}
						<Withdraw {payments} {startingSourceID} />
					{/if}
				</div>
			</div>

			

	<!-- </svelte:component> -->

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
	</FlexChild>
	<FlexChild mode="footer" className="bg-blur">
		<div class="d-flex flex-row ai-c jc-e">
			<!-- <Button text="Back" kind="transparent" size="lg" /> -->
			<Button text="Continue" kind="primary" size="lg" icon="arrow-right" iconAlign="right" iconSize={6} iconClass="ms-4" />
		</div>
	</FlexChild>
</FlexParent>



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
		#wizardStepsMenu {
			
			width:300px;
		}
	}
</style>
