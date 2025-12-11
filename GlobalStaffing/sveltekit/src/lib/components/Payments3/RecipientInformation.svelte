<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { onMount } from 'svelte';
	import { getCountries, getStates } from '$lib/services/misc/getCountriesStates';
	import { accountLocale } from '$lib/services/utilities/stores';
	import { PaymentsStore, NewRecipient, Payments } from './services';

	import ToggleButton from '$elements/ToggleButton.svelte';
	import Input from '$elements/Input.svelte';
	import Label from '$elements/Label.svelte';
	import Phone from '$elements/Phone.svelte';
	import Dropdown from '$elements/Dropdown.svelte';
	import Button from '$elements/Button.svelte';
	import Modal from '$components/elements/Modal.svelte';

	const PaymentsService = new Payments();
	let countries: any, states: any;
	let recipientTag: boolean = false;
	let detailsView: 'details' | 'bank' | 'accounting' = 'details';

	onMount(async () => {
		if ($NewRecipient) {
			if ($NewRecipient.tag === 'spritz') {
				recipientTag = true;
			} else {
				recipientTag = false;
			}

			if (!$NewRecipient.country) {
				$NewRecipient.country = $accountLocale?.countryCode ?? '';
			}
		}

		countries = await getCountries();
		if ($NewRecipient.country) {
			await requestStates($NewRecipient.country);
		}
	});

	const requestStates = async (country: string) => {
		states = await getStates(country);
	};

	const handleRecipientDetails = async (type: 'details' | 'wire' | 'accounting') => {
		if (!type) return;
		if (type === 'details') {
			$PaymentsStore.ui.settings.recipient.details = !$PaymentsStore.ui.settings.recipient.details;
		} else if (type === 'wire') {
			$PaymentsStore.ui.settings.recipient.banking = !$PaymentsStore.ui.settings.recipient.banking;
		} else {
			$PaymentsStore.ui.settings.recipient.accounting = !$PaymentsStore.ui.settings.recipient.accounting;
		}
	};

	$: confirmRemoveRecipient = false;
</script>

{#if $NewRecipient}
	<div class="flex !h-full flex-col gap-6">
		<span class="fs85 text-muted bg-lightgrey b-r p-3">
			<span class="t-6">Tip:</span>
			only the recipient's name or tag is required for wallet-to-wallet transfers; additional details required only for bank transfers, withdrawals, and accounting.
		</span>

		<Input label="Recipient's Name *" required bind:value={$NewRecipient.name} />

		{#if $PaymentsStore.ui.settings.recipient.details}
			<div class="mt-2 flex flex-col gap-2">
				<ToggleButton
					nav={true}
					size="sm"
					label="Recipient Details"
					bind:selectedValue={detailsView}
					items={[
						{ text: 'Details', value: 'details' },
						{ text: 'Accounting', value: 'accounting', disabled: !$PaymentsStore.ui.settings.recipient.accounting },
						{ text: 'Bank', value: 'bank', disabled: true }
					]}
				/>
				<div class="bg-lightgrey b-r flex flex-col gap-2 p-3">
					{#if $PaymentsStore.recipientDetails && detailsView === 'details'}
						<div class="col-12">
							<Input label="Company" bind:value={$NewRecipient.company} />
						</div>
						<div class="col-12">
							<Input
								label="Email Address{$PaymentsStore.recipientDetails.aggreementTrigger.length || $PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting
									? ' *'
									: ''}"
								type="email"
								required={$PaymentsStore.recipientDetails.aggreementTrigger.length || $PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting ? true : false}
								bind:value={$NewRecipient.emailAddress}
							/>
						</div>
						<div class="col-12">
							<Phone label="Phone number" defaultPhoneCountry={$NewRecipient.country} bind:fullNumber={$NewRecipient.phone} />
						</div>
						<div class="col-12">
							<Label text="Tax ID" subText="Required only for wire transfers or withdrawals" />
							<Input bind:value={$NewRecipient.ein} />
						</div>
						<div class="col-12">
							<Dropdown
								destroyCleanupValue="0"
								label="Category"
								forceDefault={[{ Value: 'None', ID: '' }]}
								items={$PaymentsStore.recipientDetails.addressCategories}
								itemsConstructor="text:Value,value:ID"
								bind:selectedValue={$NewRecipient.categoryID}
							/>
						</div>

						<div class="col-12">
							<Dropdown
								allowInitialRun
								id="kyc_country"
								label="Country{$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting ? ' *' : ''}"
								addressAutocomplete={{
									addressInputID: 'kyc_address1',
									postcodeInputID: 'kyc_zip',
									stateSelectID: 'kyc_state',
									cityInputID: 'kyc_city'
								}}
								items={countries}
								search
								flags
								placeholder="Choose Country{$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting ? ' *' : ''}"
								required={$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting}
								itemsConstructor="text:name,value:code"
								bind:selectedValue={$NewRecipient.country}
								on:select={() => requestStates($NewRecipient.country)}
							/>
						</div>
						<div class="col-12">
							<Input
								disabled={!$NewRecipient.country}
								id="kyc_address1"
								label="{_.GetLabel('Address')} {$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting ? ' *' : ''}"
								placeholder="{_.GetLabel('Address')} {$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting ? ' *' : ''}"
								required={$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting}
								size="lg"
								bind:value={$NewRecipient.address1}
							/>
						</div>

						<div class="col-12">
							<Input id="kyc_address2" label={_.GetLabel('Address 2')} disabled={!$NewRecipient.country} placeholder={_.GetLabel('Address 2')} size="lg" bind:value={$NewRecipient.address2} />
						</div>
						<div class="col-12">
							<Input
								id="kyc_city"
								size="lg"
								disabled={!$NewRecipient.country}
								label="{_.GetLabel('City')} {$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting ? ' *' : ''}"
								placeholder="{_.GetLabel('City')} {$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting ? ' *' : ''}"
								required={$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting}
								bind:value={$NewRecipient.city}
							/>
						</div>
						<!-- states && states[0] && states[0].Value != 'XX' -->

						<div class="row g-2">
							<div class={states && states[0] && states[0].Value == 'XX' ? 'col-12' : 'col-3'}>
								<Input
									id="kyc_zip"
									disabled={!$NewRecipient.country}
									label="{_.GetLabel('Zip')} {$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting ? ' *' : ''}"
									placeholder="{_.GetLabel('Zip')} {$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting ? ' *' : ''}"
									required={$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting}
									bind:value={$NewRecipient.zip}
								/>
							</div>
							<div class="col-9">
								<Dropdown
									id="kyc_state"
									label="{_.GetLabel('State')} {$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting ? ' *' : ''}"
									allowProgrammaticUpdate
									disabled={!$NewRecipient.country}
									preselectItem={states && states[0] && states[0].Value == 'XX' ? 0 : false}
									placeholder="{_.GetLabel('State')} {$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting ? ' *' : ''}"
									required={$PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting}
									search
									items={states}
									className={states && states[0] && states[0].Value == 'XX' ? 'dn-i' : ''}
									bind:selectedValue={$NewRecipient.state}
									itemsConstructor="text:Value,value:ID"
								/>
							</div>
						</div>
					{/if}

					{#if $NewRecipient.tag !== 'spritz' && $PaymentsStore.recipientDetails}
						{#if $PaymentsStore.ui.settings.recipient.banking || $PaymentsStore.ui.settings.recipient.accounting}
							<!-- <BankInformation bind:$NewRecipient bind:payments {profileEditStep} on:remove={() => handleRecipientDetails('wire')} /> -->
						{/if}

						{#if $PaymentsStore.ui.settings.recipient.accounting}
							<div class="mt-4 flex flex-row items-center justify-between gap-1">
								<span class="db fs100 t-6">Accounting Information</span>
								<Button text="Remove Accounting Information" kind="danger round" size="xs" icon="trash-o" onClick={() => handleRecipientDetails('accounting')} />
							</div>
							<div class="row g-3 mt-1">
								<div class="col-12">
									<Dropdown
										destroyCleanupValue="0"
										label="Agreement"
										disabled
										forceDefault={[{ Value: 'None', ID: '' }]}
										items={$PaymentsStore.recipientDetails.aggreementTrigger}
										itemsConstructor="text:Value,value:ID"
										bind:selectedValue={$NewRecipient.triggerID}
									/>
								</div>
								<div class="col-12">
									<Dropdown
										destroyCleanupValue=""
										label="QBO Category"
										forceDefault={[
											{ Value: 'None', ID: '' },
											{ Value: 'New', ID: '-1' }
										]}
										items={$PaymentsStore.recipientDetails.accountingCategory}
										itemsConstructor="text:Value,value:ID"
										bind:selectedValue={$NewRecipient.accountingCategory}
									/>
								</div>
								<div class="col-12">
									<Dropdown
										destroyCleanupValue=""
										label="QBO Vendor"
										forceDefault={[{ Value: 'None', ID: '' }]}
										items={$PaymentsStore.recipientDetails.accountingVendor}
										itemsConstructor="text:Value,value:ID"
										bind:selectedValue={$NewRecipient.accountingVendor}
									/>
								</div>
							</div>
						{/if}
					{/if}
				</div>
			</div>
		{/if}

		<Button
			kind="default round"
			text={!$PaymentsStore.ui.settings.recipient.details ? "Add Recipient's Details" : "Remove Recipient's Details"}
			sub={!$PaymentsStore.ui.settings.recipient.details ? 'Optional' : ''}
			size="md"
			className="!w-full ps-3 t-6 fs90"
			textAlign="left"
			icon={!$PaymentsStore.ui.settings.recipient.details ? 'add-plus' : 'minus'}
			iconAlign="right"
			onClick={() => handleRecipientDetails('details')}
		/>

		{#if $PaymentsStore.ui.settings.recipient.editMode}
			<div class="db mt-auto">
				<Button text="Remove Recipient" kind="transparent" size="xs" className="" iconClass="svg-danger" icon="trash-o" iconAlign="right" onClick={() => (confirmRemoveRecipient = true)} />
			</div>
		{/if}
	</div>
{/if}

{#if confirmRemoveRecipient}
	<Modal
		bind:open={confirmRemoveRecipient}
		kind="warning"
		keepOpen={false}
		title="Remove Recipient"
		text="Are you sure you want to remove this recipient?"
		on:submit={() => PaymentsService.recipientRemove($PaymentsStore.recipient.id)}
	></Modal>
{/if}
