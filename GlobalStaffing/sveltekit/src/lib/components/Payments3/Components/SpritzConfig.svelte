<script lang="ts">
	import { eDestinationTypes, eProfileSegments, eBankAccountType } from '$lib/services/misc/types';
	import { permissions } from '$lib/services/utilities/permissions';
	import { Regex } from '$lib/services/utilities/regex';
	import { onMount, onDestroy } from 'svelte';
	import RecipientInformation from '../RecipientInformation.svelte';
	import { PaymentsStore, NewProfile, Payments, eDestinationsWizard } from '../services';
	import { eSpritzUI } from '../spritz';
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
	import { RecurringModals } from '$components/modals/recurringModals';
	import { spring } from 'svelte/motion';
	const PaymentsService = new Payments();

	$: spritzStepModalTitle = 'New Spritz Account';
	$: spritzSelectedApp = $PaymentsStore?.spritz?.spritzApps?.find((app) => app.id === $PaymentsStore.spritz.id) ?? null;

	const handleVisibilityChange = () => {
		if (document.visibilityState === 'visible' && spritzSelectedApp?.providerSpritzData?.kycComplete === false) {
			PaymentsService.refreshSpritzUser({ appID: spritzSelectedApp.id, purgeCache: true });
		}
	};
	onMount(() => {
		if (typeof document !== 'undefined' && typeof document.addEventListener === 'function') {
			document.addEventListener('visibilitychange', handleVisibilityChange, false);
		}
	});
	onDestroy(() => {
		if (typeof document !== 'undefined' && typeof document.removeEventListener === 'function') {
			document.removeEventListener('visibilitychange', handleVisibilityChange);
		}
	});

	const handleAppRemoval = async (app: any) => {
		const recurringModal = new RecurringModals();
		await recurringModal.warning({
			title: 'Remove Spritz Account',
			text: 'Are you sure you want to remove this Spritz account?',
			OnSubmitRun: () => PaymentsService.spritzRemoveApp(app)
		});
		// PaymentsService.spritzRemoveApp(app);
	};

	const handleManualEntry = () => {
		$PaymentsStore.spritz.ui.step = eSpritzUI.EnterBankingInformation;
	};
</script>

<div class="flex flex-col">
	{#if $PaymentsStore.spritz.ui.step === eSpritzUI.SelectApp || $PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit || $PaymentsStore.spritz.ui.step === eSpritzUI.EnterBankingInformation}
		<Label text="Spritz Account" />
		<div class="mb-1 flex flex-row gap-1">
			<Dropdown
				required
				placeholder="Select Spritz Account"
				items={$PaymentsStore.spritz.spritzApps ?? []}
				bind:selectedValue={$PaymentsStore.spritz.id}
				itemsConstructor="text:name,value:id"
				size="lg"
				allowInitialRun
				disabled={$PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit}
				on:select={() => PaymentsService.spritzConstruct()}
			>
				<svelte:fragment slot="dropdownItem" let:item>
					{#if item && item.providerSpritzData}
						<div class="flex flex-row items-center gap-2">
							<!-- <div class="flex flex-col items-start">
								<SvgIcon icon="outline/plug" size={14} />
							</div> -->
							<div class="flex flex-col items-start">
								<span class="t-6 fs95 lh-md">{item.name}</span>
								<span class="t-6 fs80 lh-1">{item.providerSpritzData?.email}</span>
							</div>
							<div class="ms-auto flex flex-col items-end justify-center">
								<div class="flex flex-col items-center justify-end">
									{#if item.providerSpritzData.kycUrl && item.providerSpritzData.kycComplete !== true}
										<Button
											text="KYC Form"
											kind="default"
											icon="outline/file-upload"
											iconSize={8}
											size={19}
											className="p-1 fs80 lh-1 "
											onClick={() => window.open(item.providerSpritzData.kycUrl, '_blank')}
										/>
									{/if}
								</div>
								<div class="fs85 flex flex-row items-center gap-1">
									<SvgIcon
										icon={item.providerSpritzData.kycStatus && !item.providerSpritzData.kycComplete ? 'nopack/animated-fixed-loader' : 'dot'}
										size={item.providerSpritzData.kycStatus && !item.providerSpritzData.kycComplete ? 11 : 9}
										className={item.providerSpritzData.kycComplete ? 'svg-success' : 'svg-danger'}
									/>
									{#if item.providerSpritzData.kycComplete === true}
										<span class="fs85">KYC Verified</span>
									{:else if item.providerSpritzData.kycStatus == null}
										<span class="fs85 text-capitalize">KYC Not Provided</span>
									{:else}
										<span class="fs85 text-capitalize">KYC {item.providerSpritzData.kycStatus ?? 'Pending'}</span>
									{/if}
								</div>
							</div>
							<div class="flex flex-col items-center">
								<Button icon="trash-o" iconSize={12} size="xxs" kind="trannsparent h-danger" className="px-2" onClick={() => handleAppRemoval(item)} />
							</div>
						</div>
					{/if}
				</svelte:fragment>
			</Dropdown>
			{#if $PaymentsStore.ui.settings.destinations.mode !== eDestinationsWizard.Edit}
				<Button
					tip="Add Spritz Account"
					text=""
					kind={$PaymentsStore.spritz.spritzApps?.length ? 'default' : 'primary light'}
					style="width:45px; min-width: 45px;"
					className="px-0"
					icon="add-plus"
					iconSize={14}
					onClick={() => PaymentsService.spritzStepModalInit()}
				/>
			{/if}
		</div>

		{#if spritzSelectedApp}
			<div class="bg-lightgrey b-r mt-2 mb-3 flex flex-row p-3">
				<!-- <Label text="SelectedSpritz Account" /> -->
				<div class="flex flex-col gap-1">
					<span class="t-5 fs90 lh-md">{spritzSelectedApp.name}</span>
					<span class="t-4 fs80 lh-sm text-neutral">{spritzSelectedApp.providerSpritzData.email}</span>
					<span class="t-4 fs80 lh-sm text-neutral">ID {spritzSelectedApp.providerSpritzData.id}</span>
				</div>
				<div class="nowrap ms-auto flex flex-col items-end justify-start gap-1 text-right">
					{#if !spritzSelectedApp.archiveLastTransferDate.startsWith('000')}
						<span class="fs80 lh-sm text-default text-right"><span class="t-5 fs90 text-muted">Last Used</span> <br />{Dates.TimeAgo(spritzSelectedApp.archiveLastTransferDate)}</span>
					{/if}
					<div class="t-5 mt-1 flex flex-col items-end">
						<div class="mb-1 flex flex-col items-center gap-1">
							{#if spritzSelectedApp.providerSpritzData.kycUrl && spritzSelectedApp.providerSpritzData.kycComplete !== true}
								<Button
									text="Open KYC Form"
									kind="primary"
									icon="outline/file-upload"
									iconSize={9}
									size={21}
									className="p-1  fs80 lh-1 ms-1"
									onClick={() => window.open(spritzSelectedApp.providerSpritzData.kycUrl, '_blank')}
								/>
							{/if}
						</div>
						<div class="fs90 flex flex-row items-center gap-1">
							<SvgIcon
								icon={spritzSelectedApp.providerSpritzData.kycStatus && !spritzSelectedApp.providerSpritzData.kycComplete ? 'nopack/animated-fixed-loader' : 'dot'}
								size={spritzSelectedApp.providerSpritzData.kycStatus && !spritzSelectedApp.providerSpritzData.kycComplete ? 11 : 9}
								className={spritzSelectedApp.providerSpritzData.kycComplete ? 'svg-success' : 'svg-danger'}
							/>
							{#if spritzSelectedApp.providerSpritzData.kycComplete === true}
								<span class="fs85 ms-1">KYC Verified</span>
							{:else if spritzSelectedApp.providerSpritzData.kycStatus == null}
								<span class="fs85 text-capitalize ms-1">KYC Not Provided</span>
							{:else}
								<span class="fs85 text-capitalize ms-1">KYC {spritzSelectedApp.providerSpritzData.kycStatus ?? 'Pending'}</span>
							{/if}
							{#if spritzSelectedApp.providerSpritzData.kycComplete !== true}
								<Button
									tip="Refresh"
									kind="primary light"
									icon="refresh"
									iconSize={8}
									size={20}
									className="p-1 fs80 lh-1 ms-1"
									onClick={() => PaymentsService.refreshSpritzUser({ appID: spritzSelectedApp.id, purgeCache: true })}
								/>
							{/if}
						</div>
					</div>
				</div>
			</div>
		{/if}
	{/if}

	{#if $PaymentsStore.spritz.ui.step === eSpritzUI.SelectApp || ($PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit && $PaymentsStore.ui.settings.destinations.type === eDestinationTypes.SpritzBill)}
		{#if spritzSelectedApp}
			<div class="flex flex-col gap-6">
				{#if spritzSelectedApp?.providerSpritzData?.kycComplete === true}
					<div class="row g-4">
						<div class="col-12">
							<div class="flex items-center justify-between">
								<Label text="Select bill type *" />
							</div>
							<Dropdown
								placeholder="Bill type"
								forceDefault={[{ Value: 'None', ID: -1 }]}
								disabled={$PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit}
								required
								items={$PaymentsStore.spritz.spritzConstructor.billTypes}
								bind:selectedValue={$PaymentsStore.spritz.spritzConstructor.billTypeID}
								bind:selectedValue2={$PaymentsStore.spritz.spritzConstructor.billTypeName}
								itemsConstructor="text:Value,value:ID,value2:Value"
							/>

							{#if $PaymentsStore.ui.settings.destinations.mode !== eDestinationsWizard.Edit && $PaymentsStore.spritz.spritzConstructor.billTypeID < 0}
								<div class="w-full! flex flex-col">
									<hr />
									<Link text="Enter Banking Information Manually" icon="bank" className="fs85 t-6" iconSize={14} onClick={handleManualEntry} />
								</div>
							{/if}
						</div>

						{#if $PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit}
							<div class="col-12">
								<Label text="Selected provider" />
								<Input disabled bind:value={$PaymentsStore.spritz.spritzConstructor.institutionName} />
							</div>
						{/if}

						{#if $PaymentsStore.spritz.spritzConstructor.billTypeID > -1 && $PaymentsStore.ui.settings.destinations.mode !== eDestinationsWizard.Edit}
							<div class="col-12">
								<div class="mb-2 flex items-center justify-between">
									<Label text="Search for your bill provider *" className="m-0 p-0" />
								</div>
								<div class="flex gap-2">
									<Input required bind:value={$PaymentsStore.spritz.spritzConstructor.searchPhrase} on:enterKey={() => PaymentsService.spritzInstitutionsSearch()} placeholder="Search..." />
									<Button text="Search" className="btn-w2" kind="default" icon="search-find" onClick={() => PaymentsService.spritzInstitutionsSearch()} />
								</div>
							</div>
						{/if}

						{#if $PaymentsStore.ui.settings.destinations.mode !== eDestinationsWizard.Edit}
							<div class="w-full! col-12" style={$PaymentsStore.spritz.spritzConstructor.institutiontID ? '' : 'min-height: 300px;'}>
								{#if $PaymentsStore.spritz.spritzConstructor.institutions.length}
									<Dropdown
										required
										label="Select a provider *"
										placeholder="Select a provider"
										icon
										search
										items={$PaymentsStore.spritz.spritzConstructor.institutions}
										bind:selectedValue={$PaymentsStore.spritz.spritzConstructor.institutiontID}
										itemsConstructor="text:Value,value:ID,icon:Value2"
										on:select={() => PaymentsService.spritzInstitutionSelected()}
									/>
								{:else if !$PaymentsStore.spritz.spritzConstructor.institutions.length && $PaymentsStore.spritz.spritzConstructor.searchedPhrase}
									<span class="t-6 fs90 bg-lightgrey b-r w-full! db p-3"
										>We couldn't find a bill provider matching your search <span class="t-i">"{$PaymentsStore.spritz.spritzConstructor.searchedPhrase}"</span></span
									>
								{/if}
							</div>
						{/if}
					</div>

					{#if $PaymentsStore.spritz.spritzConstructor.institutiontID || $PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.Edit}
						<div class="row g-4">
							{#if $PaymentsStore.ui.settings.destinations.mode !== eDestinationsWizard.Edit}
								<div class="col-12">
									<Input
										label="Add your {$PaymentsStore.spritz.spritzConstructor.institutionSelected.Value} account *"
										required
										bind:value={$PaymentsStore.spritz.spritzConstructor.toAddress}
										onInput={() => PaymentsService.spritzDestinationName()}
										placeholder="Enter account number"
									/>
								</div>
							{/if}
							<div class="col-12">
								<Input required label="Destination name" bind:value={$PaymentsStore.spritz.spritzConstructor.destinationName} placeholder="Recipient's destination name..." />
							</div>
						</div>
					{/if}
				{:else}
					<div class="col-12">
						<Note kind="warning" iconSize={16} title="Please complete your KYC to continue." />
					</div>
				{/if}
			</div>
		{/if}
	{:else if $PaymentsStore.spritz.ui.step === eSpritzUI.SelectSpritzPayType}
		_
	{:else if $PaymentsStore.spritz.ui.step === eSpritzUI.EnterBankingInformation || ($PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit && $PaymentsStore.ui.settings.destinations.type === eDestinationTypes.SpritzBank)}
		<div class="row g-4">
			<div class="col-12">
				<Input
					label="Account number *"
					disabled={$PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit}
					required
					bind:value={$PaymentsStore.spritz.spritzConstructor.bankInformation.accountNumber}
				/>
			</div>

			<div class="col-12">
				<Input
					label="ACH routing number *"
					disabled={$PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit}
					type="number"
					inputmode="decimal"
					minLength={9}
					maxLength={9}
					required
					bind:value={$PaymentsStore.spritz.spritzConstructor.bankInformation.routingNumber}
				/>
			</div>

			<div class="col-12">
				<Dropdown
					required
					label="Account type *"
					disabled={$PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit}
					placeholder="Select a type"
					items={[
						{ text: 'Checking', value: eBankAccountType.Checking },
						{ text: 'Saving', value: eBankAccountType.Saving }
					]}
					bind:selectedValue={$PaymentsStore.spritz.spritzConstructor.bankInformation.subType}
					itemsConstructor="text:Value,value:ID,icon:Value2"
				/>
			</div>
			<div class="col-12">
				<Input
					label="Account holder name *"
					disabled={$PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit}
					required
					bind:value={$PaymentsStore.spritz.spritzConstructor.bankInformation.holder}
				/>
			</div>
		</div>
	{:else if $PaymentsStore.spritz.ui.step === eSpritzUI.LinkAccountEnterCode}
		<div class="row g-3">
			<div class="col-12">
				<Note kind="info" customIcon="envelope-o" className="t-6" text="OTP code has been sent to {$PaymentsStore.spritz.spritzConstructor.accountEmail ?? 'your email address.'}" />
			</div>
			<div class="col-12">
				<Input
					label="Verification code"
					disabled={$PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit}
					required
					bind:value={$PaymentsStore.spritz.spritzConstructor.linkExistingCode}
					placeholder="Enter your OTP code..."
				/>
			</div>
		</div>
	{/if}
</div>

{#if $PaymentsStore.spritz.ui.stepModal}
	<SideModal bind:open={$PaymentsStore.spritz.ui.stepModal} title={spritzStepModalTitle} action={true} footerClass="gap-2" keepOpen on:submit={() => PaymentsService.createSpritzUser()}>
		<div slot="titleAdditional" class="ms-auto me-2 flex">
			<!-- <Button kind="default" icon="addressbook" iconAlign="right" iconSize={12} text="Recipient Info" size="sm" className="fs80 t-6" onClick={() => {
				$PaymentsStore.ui.settings.destinations.modalOpen = false;
				payments.recipientEdit($PaymentsStore.recipient.id);
			}} /> -->
		</div>
		<div class="row g-4">
			<div class="col-12">
				<Input required label="Email Address *" pattern={Regex.Email()} bind:value={$PaymentsStore.spritz.spritzConstructor.accountEmail} on:enterKey={() => PaymentsService.createSpritzUser()} />
			</div>
			<div class="col-12">
				<ToggleSwitch label="Link Existing Account" bind:checked={$PaymentsStore.spritz.spritzConstructor.linkExisting} subText="For existing Spritz users to connect their accounts" />
			</div>
		</div>
		<div slot="actionButton">
			<Button kind="default" icon="arrow-left" iconAlign="left" iconSize={12} text="Back" size="lg" className="" onClick={() => ($PaymentsStore.spritz.ui.stepModal = false)} />
			<!-- {#if $PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.New}
				<Button kind="default" icon="arrow-left" iconAlign="left" iconSize={12} text="Back" size="lg" className="" onClick={() => payments.recipientDestinationsView($PaymentsStore.recipient.id)} />
			{:else if $PaymentsStore.ui.settings.destinations.mode == eDestinationsWizard.Edit}
				<Button kind="default" icon="arrow-left" iconAlign="left" iconSize={12} text="Back" size="lg" className="" onClick={() => payments.recipientDestinationsView($PaymentsStore.recipient.id)} />
			{/if} -->
		</div>
	</SideModal>
{/if}
