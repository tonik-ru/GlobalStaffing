<script lang="ts">
	import { eDestinationTypes, eProfileSegments, eBankAccountType } from '$lib/services/misc/types';
	import { permissions } from '$lib/services/utilities/permissions';
	import { Regex } from '$lib/services/utilities/regex';
	import { onMount } from 'svelte';
	import RecipientInformation from '../RecipientInformation.svelte';
	import { PaymentsInterface, NewProfile, Payments, eSpritzUI } from '../services';
	import { device } from '$lib/services/utilities/general';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import SideModal from '$elements/SideModal.svelte';
	import SpritzAppDestination from './SpritzAppDestination.svelte';
	import Link from '$components/elements/Link.svelte';
	import Label from '$components/elements/Label.svelte';
	import Dropdown from '$components/elements/Dropdown.svelte';
	import Input from '$components/elements/Input.svelte';
	import Button from '$components/elements/Button.svelte';
	import Image from '$components/elements/Image.svelte';
	import ToggleSwitch from '$components/elements/ToggleSwitch.svelte';
	import Note from '$components/elements/Note.svelte';
	import { Dates } from '$services/utilities/dates';

	let payments = new Payments();
	export let NewRecipient: iAddress = {} as iAddress;

	$: spritzStepModalTitle = "New Spritz Account";
	$: spritzSelectedApp = $PaymentsInterface?.spritz?.spritzApps?.find(app => app.id === $PaymentsInterface.spritz.id) ?? null;
</script>



{#if $PaymentsInterface.spritz.ui.step === eSpritzUI.SelectApp}
	
	<div class="d-flex flex-column">
		<Label text="Spritz Account" />
		<div class="d-flex flex-row gap-1">
			<Dropdown
				required
				placeholder="Select Spritz Account"
				items={$PaymentsInterface.spritz.spritzApps ?? []}
				bind:selectedValue={$PaymentsInterface.spritz.id}
				itemsConstructor="text:name,value:id"
				size="lg"
				allowInitialRun
				on:select={()=> $PaymentsInterface.spritzConstruct()}
			>
				<svelte:fragment slot="dropdownItem" let:item>
					{#if item && item.providerSpritzData}
						<div class="d-flex flex-row gap-2 ai-c">
							<div class="d-flex flex-column ai-s">
								<SvgIcon icon="outline/plug" size={14} />
							</div>
							<div class="d-flex flex-column ai-s">
								<span class="t-6 fs95 lh-md">{item.name}</span>
								<span class="t-6 fs80 lh-1">{item.providerSpritzData?.email}</span>
							</div>
							<div class="d-flex flex-column ai-e jc-c ms-auto">
								<div class="d-flex flex-column ai-c jc-e ">
									{#if item.providerSpritzData.kycUrl && item.providerSpritzData.kycComplete !== true}
										<Button text="KYC Form" kind="default" icon="outline/file-upload" iconSize={8} size={19} className="p-1 fs80 lh-1 " onClick={() => window.open(item.providerSpritzData.kycUrl, '_blank')} />
									{/if}
								</div>
								<div class="d-flex flex-row ai-c gap-1 fs85">
									<SvgIcon
										icon={item.providerSpritzData.kycStatus && !item.providerSpritzData.kycComplete ? 'nopack/animated-fixed-loader' : 'dot'}
									size={item.providerSpritzData.kycStatus && !item.providerSpritzData.kycComplete ? 11 : 9}
									className={item.providerSpritzData.kycComplete ? 'svg-success' : 'svg-danger'}
									/>
									{#if item.providerSpritzData.kycComplete === true}
										<span class="fs85 ">KYC Verified</span>
									{:else}
									{#if item.providerSpritzData.kycStatus == null}
										<span class="fs85  text-capitalize">KYC Not Provided</span>
									{:else}
											<span class="fs85  text-capitalize">KYC {item.providerSpritzData.kycStatus ?? 'Pending'}</span>
										{/if}
									{/if}
								</div>
								<!-- <SvgIcon
									icon={item.providerSpritzData.kycStatus && !item.providerSpritzData.kycComplete ? 'nopack/animated-fixed-loader' : 'dot'}
									size={item.providerSpritzData.kycStatus && !item.providerSpritzData.kycComplete ? 11 : 9}
									className={item.providerSpritzData.kycComplete ? 'svg-success' : 'svg-danger'}
								/>
								<span class="t-6 fs80 lh-1">{item.providerSpritzData.kycStatus && !item.providerSpritzData.kycComplete ? 'KYC Pending' : 'KYC Verified'}</span> -->
							</div>
						</div>
					{/if}
				</svelte:fragment>
			</Dropdown>
			<Button tip="Add Spritz Account" text="" kind="default" style="width:45px; min-width: 45px;" className="px-0" icon="add-plus" iconSize={14} size="lg" onClick={() => payments.spritzStepModalInit()} />
		</div>

		{#if spritzSelectedApp}
			<div class="d-flex flex-column gap-4">
				<div class="d-flex flex-row bg-lightgrey p-3 b-r mt-2">
					<!-- <Label text="SelectedSpritz Account" /> -->
					<div class="d-flex flex-column gap-1">
						<span class="t-5 fs90 lh-md">{spritzSelectedApp.name}</span>
						<span class="t-4 fs80 lh-sm text-neutral">{spritzSelectedApp.providerSpritzData.email}</span>
						<span class="t-4 fs80 lh-sm text-neutral">ID {spritzSelectedApp.providerSpritzData.id}</span>
					</div>
					<div class="d-flex flex-column gap-1 ms-auto ai-e nowrap text-end jc-s">
						{#if !spritzSelectedApp.archiveLastTransferDate.startsWith("000")}
							<span class="fs80 lh-sm text-default text-end"><span class="t-5 fs90 text-muted">Last Used</span> <br>{Dates.TimeAgo(spritzSelectedApp.archiveLastTransferDate)}</span>
						{/if}
						<div class="d-flex flex-column ai-e mt-1 t-5">
							<div class="d-flex flex-column ai-c gap-1 mb-1">
								{#if spritzSelectedApp.providerSpritzData.kycUrl && spritzSelectedApp.providerSpritzData.kycComplete !== true}
									<Button text="Open KYC Form" kind="primary" icon="outline/file-upload" iconSize={9} size={21} className="p-1  fs80 lh-1 ms-1" onClick={() => window.open(spritzSelectedApp.providerSpritzData.kycUrl, '_blank')} />
								{/if}
							</div>
							<div class="d-flex flex-row ai-c gap-1 fs90">
								<SvgIcon
									icon={spritzSelectedApp.providerSpritzData.kycStatus && !spritzSelectedApp.providerSpritzData.kycComplete ? 'nopack/animated-fixed-loader' : 'dot'}
								size={spritzSelectedApp.providerSpritzData.kycStatus && !spritzSelectedApp.providerSpritzData.kycComplete ? 11 : 9}
								className={spritzSelectedApp.providerSpritzData.kycComplete ? 'svg-success' : 'svg-danger'}
								/>
								{#if spritzSelectedApp.providerSpritzData.kycComplete === true}
									<span class="fs85 ms-1">KYC Verified</span>
								{:else}
								{#if spritzSelectedApp.providerSpritzData.kycStatus == null}
									<span class="fs85 ms-1 text-capitalize">KYC Not Provided</span>
								{:else}
										<span class="fs85 ms-1 text-capitalize">KYC {spritzSelectedApp.providerSpritzData.kycStatus ?? 'Pending'}</span>
									{/if}
								{/if}
								{#if spritzSelectedApp.providerSpritzData.kycComplete !== true}
									<Button tip="Refresh" kind="primary light" icon="refresh" iconSize={8} size={20} className="p-1 fs80 lh-1 ms-1" onClick={() => payments.refreshSpritzUser(spritzSelectedApp.id)} />
								{/if}
							</div>
							
							<!-- {#if spritzSelectedApp.lastKYCCheckDate[spritzSelectedApp.id]}
								<span class="fs70 text-muted t-i lh-1 ms-2">KYC updated {Dates.TimeAgo(spritzSelectedApp.lastKYCCheckDate[spritzSelectedApp.id])}</span>
							{/if} -->
						</div>
					</div>
				</div>

				<!-- {#if !$PaymentsInterface.spritz.ui.newBillAccount}
					{#if $PaymentsInterface.spritz.spritzConstructor.billAccounts.length}
						No Existing Bill Accounts Found
					{:else}
						No Existing Bill Accounts Found
					{/if}
				{:else}
					
				{/if} -->
				<div class="row g-4">
					<div class="col-12">
						<div class="d-flex ai-c jc-between">
							<Label text="Select bill type *" />
							<!-- {#if $device.desktop}
								<Link text="Enter Banking Information" icon="bank" className="fs85 t-6" iconSize={14} onClick={() => payments.spritzBankMode()} />
							{/if} -->
						</div>
						<Dropdown
							placeholder="Bill type"
							items={$PaymentsInterface.spritz.spritzConstructor.billTypes}
							bind:selectedValue={$PaymentsInterface.spritz.spritzConstructor.billTypeID}
							bind:selectedValue2={$PaymentsInterface.spritz.spritzConstructor.billTypeName}
							itemsConstructor="text:Value,value:ID,value2:Value"
						/>
					</div>
					<!-- <div class="col-12">
						<Label text="Or enter banking information manually" />
					</div> -->
					{#if $PaymentsInterface.spritz.spritzConstructor.billTypeName}
						<div class="col-12">
							<Label text="Search for your bill provider *" />
							<div class="d-flex gap-2">
								<Input required bind:value={$PaymentsInterface.spritz.spritzConstructor.searchPhrase} on:enterKey={() => payments.spritzInstitutionsSearch()} placeholder="Search..." />
								<Button text="Search" className="btn-w2" kind="default" icon="search-find" onClick={() => payments.spritzInstitutionsSearch()} />
							</div>
						</div>
					{/if}

					<div class="col-12 w100">
						{#if $PaymentsInterface.spritz.spritzConstructor.institutions.length}
								<Dropdown
									required
									label="Select a provider *"
									placeholder="Select a provider"
									icon
									search
									items={$PaymentsInterface.spritz.spritzConstructor.institutions}
									bind:selectedValue={$PaymentsInterface.spritz.spritzConstructor.institutiontID}
									itemsConstructor="text:Value,value:ID,icon:Value2"
								/>
						{:else if !$PaymentsInterface.spritz.spritzConstructor.institutions.length && $PaymentsInterface.spritz.spritzConstructor.searchedPhrase}
							<span class="t-6 fs90 bg-lightgrey p-3 b-r w100 db"
								>We couldn’t find a bill provider matching your search <span class="t-i">"{$PaymentsInterface.spritz.spritzConstructor.searchedPhrase}"</span></span
							>
						{/if}
					</div>

					<div class="col-12">
						<div class="d-flex bt-1 flex-column">
							<Label text="Or enter a custom banking information" className="mt-3" />
							<Link text="Enter Banking Information" icon="bank" className="fs90 t-6" iconSize={16} onClick={() => payments.spritzBankMode()} />
						</div>
					</div>
				</div>
			</div>
		{/if}
	</div>
{:else if $PaymentsInterface.spritz.ui.step === eSpritzUI.SelectApp || $PaymentsInterface.spritz.ui.step === eSpritzUI.SelectProfile}
	<!-- <SpritzAppDestination bind:spritzData={$PaymentsInterface.spritz.spritzApps} {payments} /> -->
{:else if $PaymentsInterface.spritz.ui.step === eSpritzUI.SpritzEnterAccount || $PaymentsInterface.spritz.ui.step === eSpritzUI.EditProfile}
	{#if $PaymentsInterface.spritz.ui.step === eSpritzUI.SpritzEnterAccount}
		<div class="d-flex ai-c jc-c mb-4">
			<div class="d-flex flex-column gap-2 ai-c jc-c">
				<Image maxWidth={30} maxHeight={30} src={$PaymentsInterface.spritz.spritzConstructor.institutionSelected.Value2} />
				<span class="t-6 fs90 lh-1">{$PaymentsInterface.spritz.spritzConstructor.institutionSelected.Value}</span>
			</div>
		</div>
	{/if}
	<div class="row g-4">
		{#if $PaymentsInterface.spritz.ui.step === eSpritzUI.SpritzEnterAccount}
			<div class="col-12">
				<Input
					label="Add your {$PaymentsInterface.spritz.spritzConstructor.institutionSelected.Value} account *"
					required
					bind:value={$PaymentsInterface.spritz.spritzConstructor.toAddress}
					onInput={() => payments.spritzDestinationName()}
					on:enterKey={() => payments.navigate(true)}
					placeholder="Enter account number"
				/>
			</div>
		{/if}
		<div class="col-12">
			<Input required label="Destination name" bind:value={$PaymentsInterface.spritz.spritzConstructor.destinationName} on:enterKey={() => payments.navigate(true)} placeholder="Recipient's destination name..." />
		</div>
	</div>
{:else if $PaymentsInterface.spritz.ui.step === eSpritzUI.SelectSpritzPayType}
	
{:else if $PaymentsInterface.spritz.ui.step === eSpritzUI.EnterBankingInformation}
	<div class="row g-4">
		<div class="col-12">
			<Input label="Account number" bind:value={$PaymentsInterface.spritz.spritzConstructor.bankInformation.accountNumber} />
		</div>

		<div class="col-12">
			<Input label="ACH routing number" bind:value={$PaymentsInterface.spritz.spritzConstructor.bankInformation.routingNumber} />
		</div>

		<div class="col-12">
			<Dropdown
				required
				label="Account type *"
				placeholder="Select a type"
				items={[
					{ text: 'Checking', value: eBankAccountType.Checking },
					{ text: 'Saving', value: eBankAccountType.Saving }
				]}
				bind:selectedValue={$PaymentsInterface.spritz.spritzConstructor.bankInformation.subType}
				itemsConstructor="text:Value,value:ID,icon:Value2"
			/>
		</div>
		<div class="col-12">
			<Input label="Account holder name" bind:value={$PaymentsInterface.spritz.spritzConstructor.bankInformation.holder} />
		</div>
	</div>
{:else if $PaymentsInterface.spritz.ui.step === eSpritzUI.LinkAccountEnterCode}
	<div class="row g-3">
		<div class="col-12">
			<Note kind="info" customIcon="envelope-o" className="t-6" text="OTP code has been sent to {$PaymentsInterface.spritz.spritzConstructor.accountEmail ?? 'your email address.'}" />
		</div>
		<div class="col-12">
			<Input label="Verification code" required bind:value={$PaymentsInterface.spritz.spritzConstructor.linkExistingCode} placeholder="Enter your OTP code..." />
		</div>
	</div>
{/if}

{#if $PaymentsInterface.spritz.ui.stepModal}
	<SideModal
		bind:open={$PaymentsInterface.spritz.ui.stepModal}
		title={spritzStepModalTitle}
		action={true}
		footerClass="gap-2"
		keepOpen
		on:submit={() => payments.createSpritzUser()}
		>
		<div slot="titleAdditional" class="d-flex ms-auto me-2">
			<!-- <Button kind="default" icon="addressbook" iconAlign="right" iconSize={12} text="Recipient Info" size="sm" className="fs80 t-6" onClick={() => {
				$PaymentsInterface.ui.settings.destinations.modalOpen = false;
				payments.recipientEdit($PaymentsInterface.recipient.id);
			}} /> -->
		</div>
		<div class="row g-4">
			<div class="col-12">
				<Input required label="Email Address *" pattern={Regex.Email()} bind:value={$PaymentsInterface.spritz.spritzConstructor.accountEmail} on:enterKey={() => payments.createSpritzUser()} />
			</div>
			<div class="col-12">
				<ToggleSwitch label="Link Existing Account" bind:checked={$PaymentsInterface.spritz.spritzConstructor.linkExisting} subText="For existing Spritz users to connect their accounts" />
			</div>
		</div>
		<div slot="actionButton">
			<Button kind="default" icon="arrow-left" iconAlign="left" iconSize={12} text="Back" size="lg" className="" onClick={() => $PaymentsInterface.spritz.ui.stepModal = false} />
			<!-- {#if $PaymentsInterface.ui.settings.destinations.mode == eDestinationsWizard.New}
				<Button kind="default" icon="arrow-left" iconAlign="left" iconSize={12} text="Back" size="lg" className="" onClick={() => payments.recipientDestinationsView($PaymentsInterface.recipient.id)} />
			{:else if $PaymentsInterface.ui.settings.destinations.mode == eDestinationsWizard.Edit}
				<Button kind="default" icon="arrow-left" iconAlign="left" iconSize={12} text="Back" size="lg" className="" onClick={() => payments.recipientDestinationsView($PaymentsInterface.recipient.id)} />
			{/if} -->
		</div>
	</SideModal>
{/if}


