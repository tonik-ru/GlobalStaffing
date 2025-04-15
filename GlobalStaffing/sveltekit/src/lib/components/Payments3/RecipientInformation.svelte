<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { onMount } from 'svelte';
	import { getCountries, getStates } from '$lib/services/misc/getCountriesStates';
	import { accountLocale } from '$lib/services/utilities/stores';
	import BankInformation from './BankInformation.svelte';
	import { PaymentsInterface, NewRecipient, Payments } from './services';

	import ToggleButton from '$elements/ToggleButton.svelte';
	import ToggleSwitch from '../elements/ToggleSwitch.svelte';
	import Input from '$elements/Input.svelte';
	import Label from '$elements/Label.svelte';
	import Phone from '$elements/Phone.svelte';
	import Dropdown from '$elements/Dropdown.svelte';
	import Button from '$elements/Button.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import Modal from '$components/elements/Modal.svelte';

	const payments = new Payments();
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

	const handleRecipientTag = async () => {
		if (recipientTag) {
			$NewRecipient.tag = 'spritz';
		} else {
			$NewRecipient.tag = '';
		}
	};

	const handleRecipientDetails = async (type: 'details' | 'wire' | 'accounting') => {
		if (!type) return;
		if (type === 'details') {
			$PaymentsInterface.ui.settings.recipient.details = !$PaymentsInterface.ui.settings.recipient.details;
		} else if (type === 'wire') {
			$PaymentsInterface.ui.settings.recipient.banking = !$PaymentsInterface.ui.settings.recipient.banking;
		} else {
			$PaymentsInterface.ui.settings.recipient.accounting = !$PaymentsInterface.ui.settings.recipient.accounting;
		}
	};

	$: confirmRemoveRecipient = false;
</script>

{#if $NewRecipient}
	<div class="d-flex flex-column gap-3 h-100">
		<span class="fs85 text-muted bg-lightgrey p-3 b-r">
			<span class="t-6">Tip:</span>
			only the recipient's name or tag is required for wallet-to-wallet transfers; additional details required only for bank transfers, withdrawals, and accounting.
		</span>

		<Input label="Recipient's Name *" required bind:value={$NewRecipient.name} />

		<!-- <div class="col-12">
			<Label text="Spritz Support" />
			<div class="d-flex flex-column pt-1 gap-2">
				<ToggleSwitch className="d-flex" labelGap={1} bind:checked={recipientTag} on:change={handleRecipientTag} disabled={$PaymentsInterface.ui.settings.recipient.editMode}>
					<SvgIcon icon="spritz" size={50} sizeH={20} class="ms-1" /> 
				</ToggleSwitch>
				<span class="fs85 t-4 mt-0 mb-2 db text-neutral">Special recipient type for Spritz.Finance support. Note that this type can only be selected when adding a new recipient and cannot be modified later.</span>
			</div>
		</div> -->

		{#if $PaymentsInterface.ui.settings.recipient.details}
			<div class="d-flex flex-column gap-2 mt-2">
				<ToggleButton
					nav={true}
					size="sm"
					label="Recipient Details"
					bind:selectedValue={detailsView}
					items={[
						{ text: 'Details', value: 'details' },
						{ text: 'Accounting', value: 'accounting', disabled: !$PaymentsInterface.ui.settings.recipient.accounting },
						{ text: 'Bank', value: 'bank', disabled: true }
					]}
				/>
				<div class="d-flex flex-column gap-2 bg-lightgrey p-3 b-r">
					{#if $NewRecipient.tag !== 'spritz' && $PaymentsInterface.recipientDetails && detailsView === 'details'}
						<div class="col-12">
							<Input label="Company" bind:value={$NewRecipient.company} />
						</div>
						<div class="col-12">
							<Input
								label="Email Address{$PaymentsInterface.recipientDetails.aggreementTrigger.length ||
								$PaymentsInterface.ui.settings.recipient.banking ||
								$PaymentsInterface.ui.settings.recipient.accounting
									? ' *'
									: ''}"
								type="email"
								required={$PaymentsInterface.recipientDetails.aggreementTrigger.length || $PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting
									? true
									: false}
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
								items={$PaymentsInterface.recipientDetails.addressCategories}
								itemsConstructor="text:Value,value:ID"
								bind:selectedValue={$NewRecipient.categoryID}
							/>
						</div>

						<div class="col-12">
							<Dropdown
								allowInitialRun
								id="kyc_country"
								label="Country{$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting ? ' *' : ''}"
								addressAutocomplete={{
									addressInputID: 'kyc_address1',
									postcodeInputID: 'kyc_zip',
									stateSelectID: 'kyc_state',
									cityInputID: 'kyc_city'
								}}
								items={countries}
								search
								flags
								placeholder="Choose Country{$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting ? ' *' : ''}"
								required={$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting}
								itemsConstructor="text:name,value:code"
								bind:selectedValue={$NewRecipient.country}
								on:select={() => requestStates($NewRecipient.country)}
							/>
						</div>
						<div class="col-12">
							<Input
								disabled={!$NewRecipient.country}
								id="kyc_address1"
								label="{_.GetLabel('Address')} {$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting ? ' *' : ''}"
								placeholder="{_.GetLabel('Address')} {$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting ? ' *' : ''}"
								required={$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting}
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
								label="{_.GetLabel('City')} {$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting ? ' *' : ''}"
								placeholder="{_.GetLabel('City')} {$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting ? ' *' : ''}"
								required={$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting}
								bind:value={$NewRecipient.city}
							/>
						</div>
						<!-- states && states[0] && states[0].Value != 'XX' -->

						<div class="row g-2">
							<div class={states && states[0] && states[0].Value == 'XX' ? 'col-12' : 'col-3'}>
								<Input
									id="kyc_zip"
									disabled={!$NewRecipient.country}
									label="{_.GetLabel('Zip')} {$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting ? ' *' : ''}"
									placeholder="{_.GetLabel('Zip')} {$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting ? ' *' : ''}"
									required={$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting}
									bind:value={$NewRecipient.zip}
								/>
							</div>
							<div class="col-9">
								<Dropdown
									id="kyc_state"
									label="{_.GetLabel('State')} {$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting ? ' *' : ''}"
									allowProgrammaticUpdate
									disabled={!$NewRecipient.country}
									preselectItem={states && states[0] && states[0].Value == 'XX' ? 0 : false}
									placeholder="{_.GetLabel('State')} {$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting ? ' *' : ''}"
									required={$PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting}
									search
									items={states}
									className={states && states[0] && states[0].Value == 'XX' ? 'dn-i' : ''}
									bind:selectedValue={$NewRecipient.state}
									itemsConstructor="text:Value,value:ID"
								/>
							</div>
						</div>
					{/if}

					{#if $NewRecipient.tag !== 'spritz' && $PaymentsInterface.recipientDetails}
						{#if $PaymentsInterface.ui.settings.recipient.banking || $PaymentsInterface.ui.settings.recipient.accounting}
							<!-- <BankInformation bind:$NewRecipient bind:payments {profileEditStep} on:remove={() => handleRecipientDetails('wire')} /> -->
						{/if}

						{#if $PaymentsInterface.ui.settings.recipient.accounting}
							<div class="d-flex flex-row jc-between ai-c gap-1 mt-4">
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
										items={$PaymentsInterface.recipientDetails.aggreementTrigger}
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
										items={$PaymentsInterface.recipientDetails.accountingCategory}
										itemsConstructor="text:Value,value:ID"
										bind:selectedValue={$NewRecipient.accountingCategory}
									/>
								</div>
								<div class="col-12">
									<Dropdown
										destroyCleanupValue=""
										label="QBO Vendor"
										forceDefault={[{ Value: 'None', ID: '' }]}
										items={$PaymentsInterface.recipientDetails.accountingVendor}
										itemsConstructor="text:Value,value:ID"
										bind:selectedValue={$NewRecipient.accountingVendor}
									/>
								</div>
							</div>
						{/if}

						<div class="row g-1 mt-3">
							<!-- <div class="col-12 mt-3">
									<Button
										kind="default round"
										text={!$PaymentsInterface.ui.settings.recipient.details ? "Add Recipient's Details" : "Remove Recipient's Details"}
										sub={!$PaymentsInterface.ui.settings.recipient.details ? 'Optional' : ''}
										size="md"
										className="w55 mw100 px-4 py-2"
										textAlign="left"
										icon={!$PaymentsInterface.ui.settings.recipient.details ? 'add-plus' : 'minus'}
										iconAlign="right"
										onClick={() => handleRecipientDetails('details')}
									/>
								</div>			 -->
							<!-- {#if !$PaymentsInterface.ui.newRecipientBank && !profileEditStep}
								<div class="col-12">
									<Button
										kind="default round"
										text="Add Wire Information"
										sub="Optional (required for wire transfers only)"
										size="md"
										className="w55 mw100 px-4 py-2"
										textAlign="left"
										icon="add-plus"
										iconAlign="right"
										onClick={() => handleRecipientDetails('wire')}
									/>
								</div>
							{/if} -->

							<!-- {#if $PaymentsInterface.ui.settings.recipient.allowAccounting}
								<div class="col-12">
									<Button
										kind="default round"
										text="Add Accounting Information"
										sub="Optional"
										size="md"
										className="w55 mw100 px-4 py-2"
										textAlign="left"
										icon="add-plus"
										iconAlign="right"
										onClick={() => handleRecipientDetails('accounting')}
									/>
								</div>
							{/if} -->
						</div>
					{/if}
				</div>
			</div>
		{/if}

		<Button
			kind="default round"
			text={!$PaymentsInterface.ui.settings.recipient.details ? "Add Recipient's Details" : "Remove Recipient's Details"}
			sub={!$PaymentsInterface.ui.settings.recipient.details ? 'Optional' : ''}
			size="md"
			className="w100 ps-3 t-6 fs90"
			textAlign="left"
			icon={!$PaymentsInterface.ui.settings.recipient.details ? 'add-plus' : 'minus'}
			iconAlign="right"
			onClick={() => handleRecipientDetails('details')}
		/>

		{#if $PaymentsInterface.ui.settings.recipient.editMode}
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
		on:submit={() => payments.recipientRemove($PaymentsInterface.recipient.id)}
	></Modal>
{/if}
