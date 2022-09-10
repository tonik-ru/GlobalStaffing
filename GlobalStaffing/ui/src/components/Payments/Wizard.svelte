<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Modal, ToggleButton, Button, ModalHandler, AuthCheck, Boundary } from '../../services/elements';
	import { Payments, PaymentsInterface } from './services';
	import { fly } from 'svelte/transition';
	import Transfer from './Transfer.svelte';
	import Pay from './Pay.svelte';
	import { device } from '../../services/utilities/general';
	import { deleteParam, getAllParams, deleteParams } from '../../services/utilities/urls';
	import { menus } from '../../services/utilities/stores';
	import { permissions } from '../../services/utilities/permissions';
	import { truncate } from '../../services/utilities/format';
	import {goto, activeRoute, afterUrlChange, params, url} from '@roxi/routify'

	export let open = false;
	export let startingType = 0;

	const payments = new Payments();

	let isMounted = false;
	onMount(async () => {
		$PaymentsInterface.ui.wizardType = startingType;
		isMounted = true;
	});

	onDestroy(async () => {
		if (payments) {
			await payments.resetWizard();
		}
		setTimeout(()=> { // timeout because sometimes link is pressed in wizard which $goto other page with possible other param and this $goto was overwritting that redirect
			let params = deleteParams({w:["pay","transfer"]}, true)
			$goto($activeRoute.leaf.node.path, {...params});
		}, 100)
	});

	$afterUrlChange(async ()=> {
		if (open && $params.w != "pay" && $params.w != "transfer") {
			open = false;
		} else if ($params.w == "pay" || $params.w == "transfer") {
			open = true;
			if ($params.w == "pay") {
				$PaymentsInterface.ui.wizardType = 1;
			} else {
				$PaymentsInterface.ui.wizardType = 0;
			}
			startingType = $PaymentsInterface.ui.wizardType;
			await payments.resetWizard(startingType);
			await payments.handleType(startingType, true);
		}
	});

	const handleTypeLoad = type => {
		if (($params.w != "pay" && $params.w != "transfer") || ($params.w == "pay" && type != 1) || ($params.w == "transfer" && type != 0)) {
			$goto($activeRoute.leaf.node.path, {...$activeRoute.params, w: type == 1 ? 'pay' : 'transfer'});
		}
	}

</script>

{#if isMounted && (($PaymentsInterface.ui.wizardType == 1 && $permissions.pay) || ($PaymentsInterface.ui.wizardType == 0 && $permissions.transfer))}
	<!-- <Boundary silent onError={console.error}> -->
		<svelte:component
			this={Modal}
			bind:open
			title=""
			width="600"
			kind="crystal"
			actionText={$PaymentsInterface.ui.wizardActionText}
			closeButtonText={$PaymentsInterface.ui.wizardCloseText}
			hideCloseButton={!$PaymentsInterface.ui.transactionSuccess && $device.desktop}
			centerAlign={false}
			validate="wiz_transfer"
			forceCloseOtherModals
			hideSubTitle={!$device.desktop}
			allowFootSlot
			mobileBarTitle={$PaymentsInterface.ui.wizardTitle}
			mobileSubBarTitle={$PaymentsInterface.ui.wizardSubtitle}
			mobileBarBack={$PaymentsInterface.ui.wizardStep > 1}
			mobileNavBarTitleSwap={$PaymentsInterface.ui.wizardStep > 1}
			on:back={() => payments.navigate(false)}
			footClass="p-r"
			on:submit={() => payments.navigate()}
			on:open={() => payments.init()}
			on:close={() => payments.onCloseWizard()}>
			<div slot="subtitle" class="mt-2 d-flex w100 flex-column">
				<div class="d-flex i-vc justify-content-center gap-1">
					<div class="d-flex i-vc justify-content-center gap-3">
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
					<div transition:fly|local={{ duration: 200, x: -30, delay: 150 }} class="p-a" style="left:0;">
						<Button icon="arrow-left" kind="transparent" size="lg" text="Back" className="btn-w1 round" onClick={() => payments.navigate(false)} />
					</div>
				{/if}
			</svelte:fragment>

			{#if !$PaymentsInterface.ui.transactionSuccess}
				<div class="d-flex flex-row align-items-center justify-content-between mb-4">
					<!-- {#if $PaymentsInterface.ui.wizardStep > 1 && !$PaymentsInterface.ui.transactionSuccess}
						
						{#if !$device.desktop}
							<div transition:fly|local={{ duration: 200, x: -30 }} class="wiz_back p-a z3">
								<Button icon="arrow-left" kind="link" size="sm" text={$device.desktop ? 'Back' : ''} onClick={() => payments.navigate(false)} />
							</div>
						{/if}
					{/if} -->

					{#if $device.desktop && $PaymentsInterface.ui.showDoneButton && $PaymentsInterface.ui.doneButtonFunction}
						<div transition:fly|local={{ duration: 200, x: -30 }} class="wiz_back p-a z3 me-3" style="right:0">
							<Button kind="link" size="sm" text="Done" onClick={$PaymentsInterface.ui.doneButtonFunction} />
						</div>
					{/if}

					<!-- WIZARD STEPS BAR-->
					<div class="wiz_sbar w100 z2 d-flex flex-row align-items-center justify-content-center">
						{#if $PaymentsInterface.ui.wizardStep == 1}
							<ToggleButton
								nav
								className="AlignCenter"
								iconPosition="left"
								iconSize={18}
								forceInitialRun
								items={$PaymentsInterface.ui.wizardStepsBar.initial}
								bind:selectedValue={$PaymentsInterface.ui.wizardType}
								on:select={() => payments.handleType($PaymentsInterface.ui.wizardType, true)} />
						{:else if $PaymentsInterface.ui.wizardStep == 2 || ($PaymentsInterface.ui.wizardStep == 3 && $PaymentsInterface.ui.wizardType == 1)}
							{#if $PaymentsInterface.ui.wizardType == 0 || ($PaymentsInterface.ui.wizardStep == 3 && $PaymentsInterface.ui.wizardType == 1)}
								<ToggleButton
									nav
									className="AlignCenter"
									iconPosition="left"
									iconSize={18}
									items={$PaymentsInterface.ui.wizardStepsBar.transfer}
									bind:selectedValue={$PaymentsInterface.transactionInput.direction}
									on:select={() => payments.changeDirection()} />
							{:else}
								<h6 class="w100 text-center m0 p0 lh-1">
									{#if $PaymentsInterface.ui.wizardStep == 2 && $PaymentsInterface.ui.newRecipient}
										Recipient's Information
									{:else if $PaymentsInterface.ui.newProfile && !$PaymentsInterface.ui.editProfile}
										New Destination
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
							<div class="d-flex flex-column gap-1 align-items-center justify-content-center">
								<h6 class="w100 text-center m0 p0 lh-1">
									{#if $PaymentsInterface.ui.wizardType == 0}
										Transfer Estimates
									{:else}
										Payment Overview
									{/if}
								</h6>
							</div>
						{/if}
					</div>
					<!-- {#if !isProduction}
						<span class="db p-f" style="top:50%; left:10px;">
							type:{$PaymentsInterface.ui.wizardType} step:{$PaymentsInterface.ui.wizardStep}
						</span>
					{/if} -->
				</div>
			{/if}

			{#if $PaymentsInterface.ui.wizardType == 0}
				<Transfer {PaymentsInterface} {payments} on:load={()=>handleTypeLoad(0)} />
			{:else if $PaymentsInterface.ui.wizardType == 1}
				<Pay {PaymentsInterface} {payments} on:load={()=>handleTypeLoad(1)} />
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
				}}
				on:clickclose={() => (open = false)} />
		{/if}

		{#if $PaymentsInterface.objects.authOpen}
			<AuthCheck bind:open={$PaymentsInterface.objects.authOpen} bind:data={$PaymentsInterface.transactionInput.authentication} on:submit={() => payments.createTransaction(true)} />
		{/if}
	<!-- </Boundary> -->
{/if}

<style>
	.wiz_sbar {
		min-height: 48px;
	}
</style>
