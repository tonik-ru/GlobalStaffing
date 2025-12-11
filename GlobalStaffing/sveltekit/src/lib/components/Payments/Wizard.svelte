<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Modal, ToggleButton, Button, ModalHandler, AuthCheck, StepsBar } from '$lib/services/elements';
	import { Payments, PaymentsInterface, SpritzApp, eSpritzUI } from './services';
	import { fly, fade } from 'svelte/transition';
	import Transfer from './Transfer.svelte';
	import Pay from './Pay.svelte';
	import Withdraw from './Withdraw.svelte';
	import { device } from '$lib/services/utilities/general';
	import { deleteParams, getAllParams } from '$lib/services/utilities/urls';
	import { permissions } from '$lib/services/utilities/permissions';
	import { truncate } from '$lib/services/utilities/format';
	import { Transactions } from '../Dashboard/services';
	import { route } from '$lib/services/utilities/stores';
	import { page } from '$app/stores';
	import { goto, afterNavigate } from '$app/navigation';
	import { gotoAdvanced, reservedURLParameters } from '$lib/services/utilities/urls';
	import EditApp from '$lib/components/Accounts/EditApp.svelte';
	import { AppSettingsInterface } from '$lib/components/Accounts/services';
	import { AnnouncementsInterface } from '$lib/components/Header/services';
	import { WizardLoading, WizardNavigatingInProgress } from './services';
	import PaymentWizardLoader from '$lib/components/loaders/components/PaymentWizardLoader.svelte';

	export let open = false,
		startingType = 0;
	export let openParams: Record<string, any> | undefined = undefined;

	const payments = new Payments(),
		transactions = new Transactions();

	let isMounted = false;
	let startingSourceID: number = 0;
	let startingDestinationID: number = 0;
	$: feeDeductionModeText = $PaymentsInterface.ui.wizardStepsBar.transfer[$PaymentsInterface.transactionInput.direction - 1]?.text || '';

	onMount(async () => {
		$PaymentsInterface.ui.wizardType = startingType;
		if (
			$route.params[reservedURLParameters.payment_wizard_source_key] ||
			$route.params[reservedURLParameters.payment_wizard_destination_key] ||
			(openParams && (openParams[reservedURLParameters.payment_wizard_destination_key] || openParams[reservedURLParameters.payment_wizard_source_key]))
		) {
			startingSourceID = Number($route.params[reservedURLParameters.payment_wizard_source_key]) || (openParams && openParams[reservedURLParameters.payment_wizard_source_key]) || 0;
			startingDestinationID = Number($route.params[reservedURLParameters.payment_wizard_destination_key]) || (openParams && openParams[reservedURLParameters.payment_wizard_destination_key]) || 0;
			let newParams = $route.params;
			delete newParams[reservedURLParameters.payment_wizard_source_key];
			delete newParams[reservedURLParameters.payment_wizard_destination_key];
			gotoAdvanced($page.url.pathname, newParams, { replaceState: true, replaceParams: true, noScroll: true });
		}

		if (!$PaymentsInterface.objects.fromAccounts.length) {
			await payments.wizardAccounts();
		}

		isMounted = true;
	});

	onDestroy(async () => {
		if (payments && !$PaymentsInterface.ui.isInvoice) {
			await payments.resetWizard($PaymentsInterface.ui.wizardType, false, false);
		}
		setTimeout(() => {
			// timeout because sometimes link is pressed in wizard which $goto other page with possible other param and this $goto was overwritting that redirect
			let params = deleteParams(
				{
					[reservedURLParameters.payment_wizard_key]: [
						reservedURLParameters.payment_wizard_value.pay,
						reservedURLParameters.payment_wizard_value.transfer,
						reservedURLParameters.payment_wizard_value.withdraw
					]
				},
				true
			);
			gotoAdvanced($page.url.pathname, { ...params }, { replaceState: true, noScroll: true });
		}, 50);
	});

	// $beforeUrlChange(async () => {
	// 	let pass = true;
	// 	if (isMounted && $PaymentsInterface?.ui?.wizardStep > 1) {
	// 		pass = false;
	// 		await payments.navigate(false);
	// 	}
	// 	return pass;
	// });
	afterNavigate(async () => {
		if (
			open &&
			$route.params[reservedURLParameters.payment_wizard_key] != reservedURLParameters.payment_wizard_value.pay &&
			$route.params[reservedURLParameters.payment_wizard_key] != reservedURLParameters.payment_wizard_value.transfer &&
			$route.params[reservedURLParameters.payment_wizard_key] != reservedURLParameters.payment_wizard_value.withdraw
		) {
			open = false;
		} else if (
			!open &&
			($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.pay ||
				$route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.transfer ||
				$route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.withdraw)
		) {
			open = true;
			if ($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.pay) {
				$PaymentsInterface.ui.wizardType = 1;
			} else if ($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.withdraw) {
				$PaymentsInterface.ui.wizardType = 2;
			} else {
				$PaymentsInterface.ui.wizardType = 0;
			}
			startingType = $PaymentsInterface.ui.wizardType;

			await payments.resetWizard(startingType);
			await payments.handleType(startingType, true);
		}
	});

	const handleTypeLoad = (type: number) => {
		if (
			($route.params[reservedURLParameters.payment_wizard_key] != reservedURLParameters.payment_wizard_value.pay &&
				$route.params[reservedURLParameters.payment_wizard_key] != reservedURLParameters.payment_wizard_value.transfer) ||
			($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.pay && type != 1) ||
			($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.transfer && type != 0) ||
			($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.withdraw && type != 2)
		) {
			let typePass: string;
			if (type === 1) {
				typePass = reservedURLParameters.payment_wizard_value.pay;
			} else if (type === 2) {
				typePass = reservedURLParameters.payment_wizard_value.withdraw;
			} else {
				typePass = reservedURLParameters.payment_wizard_value.transfer;
			}
			gotoAdvanced(
				$page.url.pathname,
				{ [reservedURLParameters.payment_wizard_key]: typePass },
				{ replaceState: $route.modalComponent.fullscreenModals > 0 ? true : false, replaceParams: true, noScroll: true, preserveParams: ['url'] }
			);
			//...$route.params,
		}
	};
	$: dashboardUrl = $page.url && $page.url.href.substring(0, $page.url.href.indexOf('?')) == '/';

	$: findMatchApproval = () => {
		let approvalAvailable = false;
		const combineApprovals = [...$AnnouncementsInterface.approvals.data, ...$AnnouncementsInterface.mpcSignatures.data];
		if (combineApprovals.length && combineApprovals.find((i) => i.transactionID == $PaymentsInterface.objects.transactionConfirmationData.transactionID)) {
			approvalAvailable = true;
		}
		console.log('%csrclibcomponentsPaymentsWizard.svelte:147 approvalAvailable', 'color: #007acc;', approvalAvailable);
		return approvalAvailable;
	};
</script>

{#if isMounted && (($PaymentsInterface.ui.wizardType == 1 && $permissions.payment) || ($PaymentsInterface.ui.wizardType == 0 && $permissions.payment) || ($PaymentsInterface.ui.wizardType == 2 && $permissions.payment))}
	<svelte:component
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
		footClass={$device.desktop ? 'relative' : ''}
		componentClass="relative {$WizardLoading ? 'ni' : ''}"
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
	>
		<svelte:fragment slot="aboveContent">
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
			{#if $PaymentsInterface.ui.transactionSuccess}
				{#key $AnnouncementsInterface.approvals.states.key}
					{#if findMatchApproval()}
						<div in:fly|global={{ y: 50, duration: 400, delay: 500 }} class="approvalNotice !w-full {$device.desktop ? '' : 'px-3'}">
							<div
								class="!w-full tn_msg b-r c-p mt-4 flex flex-row items-center justify-center"
								on:click={() => {
									$AnnouncementsInterface.approvals.states.transactionID = $PaymentsInterface.objects.transactionConfirmationData.transactionID;
									$AnnouncementsInterface.approvals.states.modalOpen = true;
								}}
								role="button"
								tabindex="0"
								on:keyup={(e) => {
									if (e.key === 'Enter') {
										$AnnouncementsInterface.approvals.states.transactionID = $PaymentsInterface.objects.transactionConfirmationData.transactionID;
										$AnnouncementsInterface.approvals.states.modalOpen = true;
									}
								}}
							>
								<span class="t-6 flex gap-2"
									>Approve Pending Transactions
									<!-- <span class="flex bg-warning bg-warning-text p-2 br-100 fs80 lh-1 items-center justify-center" style="width:20px; height:20px;">{$AnnouncementsInterface.approvals.data.length + $AnnouncementsInterface.mpcSignatures.data.length}</span> -->
								</span>
							</div>
						</div>
					{/if}
				{/key}
			{/if}
		</svelte:fragment>
		<!-- on:open={() => payments.init()} -->
		<div slot="subtitle" class="!w-full mt-2 flex flex-col">
			<div class="flex items-center justify-center gap-1" in:fade={{ duration: 600 }}>
				<div class="flex items-center justify-center gap-6">
					<SvgIcon icon="/nopack/bill-animated" size={80} />
					<div>
						<h5 class="p0 m0">{$PaymentsInterface.ui.wizardTitle}</h5>
						{#if $PaymentsInterface.ui.wizardSubtitle}
							<span class="t-6" data-tip={$PaymentsInterface.ui.wizardSubtitle}>{truncate($PaymentsInterface.ui.wizardSubtitle, 30)}</span>
						{/if}
					</div>
				</div>
			</div>
		</div>

		<svelte:fragment slot="footSlot">
			{#if $device.desktop && $PaymentsInterface.ui.wizardStep > 1 && !$PaymentsInterface.ui.transactionSuccess}
				<div transition:fly={{ duration: 200, x: -30, delay: 150 }} class="absolute" style="left:0;">
					<Button icon="arrow-left" kind="transparent" size="lg" text="Back" className="btn-w1 round" onClick={() => payments.navigate(false)} />
				</div>
			{/if}
		</svelte:fragment>

		{#if !$PaymentsInterface.ui.transactionSuccess}
			<div class="mb-4 flex flex-row items-center justify-between">
				{#if $device.desktop && $PaymentsInterface.ui.showDoneButton && $PaymentsInterface.ui.doneButtonFunction}
					<div transition:fly={{ duration: 200, x: -30 }} class="wiz_back z3 absolute me-3" style="right:0">
						<Button kind="link" size="sm" text="Done" onClick={$PaymentsInterface.ui.doneButtonFunction} />
					</div>
				{/if}

				{#if !$WizardNavigatingInProgress}
					<!-- WIZARD STEPS BAR-->
					{#if !$PaymentsInterface.ui.isInvoice || ($PaymentsInterface.ui.isInvoice && $PaymentsInterface.ui.wizardStep !== 1)}
						<div class="wiz_sbar !w-full z2 lg:mt-0 mt-1 flex flex-row items-center justify-center">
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
									<div class="mw100 flex flex-col items-center justify-center gap-1">
										<ToggleButton
											nav
											className="AlignCenter"
											iconPosition="left"
											iconSize={18}
											disabled={!$PaymentsInterface.ui.enableModifyDirection || $WizardLoading}
											items={$PaymentsInterface.ui.wizardStepsBar.transfer}
											bind:selectedValue={$PaymentsInterface.transactionInput.direction}
											on:select={() => payments.changeDirection(true)}
										/>
										<span class="fs90 t-6 lh-sm mt-2">Fee Deduction Mode: {feeDeductionModeText}</span>
										<span class="fs80 t-4 lh-1">{$PaymentsInterface.transactionInput.direction === 1 ? 'Amount Entered - Fee = Amount Received' : 'Amount Entered = Amount Received'}</span>
									</div>
								{:else}
									<h6 class="!w-full m0 p0 lh-1 text-center">
										{#if $PaymentsInterface.ui.wizardStep == 2 && $PaymentsInterface.ui.newRecipient}
											Recipient's Information
										{:else if $PaymentsInterface.ui.isSpritz}
											{#if $SpritzApp.ui.step === eSpritzUI.SelectSpritzPayType}
												<ToggleButton
													nav
													className="AlignCenter"
													iconPosition="left"
													iconSize={18}
													forceInitialRun
													items={[
														{
															text: 'New Bill',
															value: true,
															icon: 'add-plus',
															title: 'New Bill'
														},
														{
															text: 'Existing Bill',
															value: false,
															icon: 'search-find',
															title: 'Existing Bill'
														}
													]}
													bind:selectedValue={$SpritzApp.ui.newBillAccount}
													on:select={() => (!$SpritzApp.ui.newBillAccount ? payments.getSpritzBillAccounts($SpritzApp.id) : undefined)}
												/>
											{:else if $SpritzApp.ui.step === eSpritzUI.SelectProfile}
												Select Spritz Destination
											{:else if $SpritzApp.ui.step === eSpritzUI.EditProfile}
												Edit Spritz Destination
											{:else if $SpritzApp.ui.step === eSpritzUI.SelectApp}
												Select Spritz Account
											{:else if $SpritzApp.ui.step === eSpritzUI.CreateApp}
												{#if $SpritzApp.spritzConstructor.linkExisting}
													Link Existing Spritz Account
												{:else}
													Create a New Spritz Account
												{/if}
											{:else if $SpritzApp.ui.step === eSpritzUI.SpritzEnterAccount}
												Enter Account Number
											{:else if $SpritzApp.ui.step === eSpritzUI.EnterBankingInformation}
												Enter Banking Information
											{:else if $SpritzApp.ui.step === eSpritzUI.LinkAccountEnterCode}
												Verification
											{/if}
										{:else if $PaymentsInterface.ui.newProfile && !$PaymentsInterface.ui.editProfile}
											{#if $PaymentsInterface.ui.ignoreRecipient}
												Select Destination
											{:else}
												New Destination
											{/if}
										{:else if $PaymentsInterface.ui.editProfile}
											Edit Destination
										{:else if $PaymentsInterface.ui.editRecipient}
											Edit Recipient
										{:else if $PaymentsInterface.ui.enterDynamicWalletAddress}
											Enter Wallet Address
										{:else}
											Select Payment Destination
										{/if}
									</h6>
								{/if}
							{:else}
								<div class="flex flex-col items-center justify-center gap-1">
									<h6 class="!w-full m0 p0 lh-1 text-center">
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
			<Transfer {payments} on:load={() => handleTypeLoad(0)} {startingSourceID} {startingDestinationID} />
		{:else if $PaymentsInterface.ui.wizardType == 1}
			<Pay {payments} on:load={() => handleTypeLoad(1)} {startingSourceID} />
		{:else if $PaymentsInterface.ui.wizardType == 2}
			<Withdraw {payments} on:load={() => handleTypeLoad(2)} {startingSourceID} />
		{/if}
	</svelte:component>

	{#if $PaymentsInterface.objects.modal.open}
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
	{/if}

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
</style>
