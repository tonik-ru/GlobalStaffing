<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { onMount } from 'svelte';
	import { Input, Dropdown, Phone, Button, Label, SvgIcon } from '$lib/services/elements';
	import { getCountries, getStates } from '$lib/services/misc/getCountriesStates';
	import { accountLocale } from '$lib/services/utilities/stores';
	import BankInformation from './BankInformation.svelte';
	import { PaymentsInterface } from './services';
	import ToggleSwitch from '../elements/ToggleSwitch.svelte';

	export let payments: any;
	export let NewRecipient: iAddress;
	export let profileEditStep = false;

	let countries: any, states: any;
	let recipientTag: boolean = false;
	let allowTypeChange: boolean = true;

	onMount(async () => {
		countries = await getCountries();

		if (NewRecipient) {
			if (NewRecipient.tag === 'spritz') {
				recipientTag = true;
			} else {
				recipientTag = false;
			}

			if (checkForRecipientDetails()) {
				recipientTag = false;
				allowTypeChange = false;
			} else {
				allowTypeChange = true;
			}

			if (!NewRecipient.country) {
				NewRecipient.country = $accountLocale?.countryCode ?? '';
			}
		}

		if (NewRecipient.country) {
			await requestStates(NewRecipient.country);
		}
	});

	const requestStates = async (country: string) => {
		states = await getStates(country);
	};

	const handleRecipientTag = async () => {
		if (recipientTag) {
			NewRecipient.tag = 'spritz';
		} else {
			NewRecipient.tag = '';
		}
	};

	const handleRecipientDetails = async (type: 'details' | 'wire' | 'accounting') => {
		if (!type) return;
		if (type === 'details') {
			$PaymentsInterface.ui.newRecipientDetails = !$PaymentsInterface.ui.newRecipientDetails;
		} else if (type === 'wire') {
			$PaymentsInterface.ui.newRecipientBank = !$PaymentsInterface.ui.newRecipientBank;
		} else {
			$PaymentsInterface.ui.newRecipientAccounting = !$PaymentsInterface.ui.newRecipientAccounting;
		}

		if (checkForRecipientDetails()) {
			recipientTag = false;
			allowTypeChange = false;
		} else {
			allowTypeChange = true;
		}
	};

	const checkForRecipientDetails = () => {
		let r = false;
		if ($PaymentsInterface.ui.newRecipientDetails || $PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientAccounting) {
			r = true;
		}
		return r;
	};
</script>

{#if $PaymentsInterface.recipient.data}
	{#if !$PaymentsInterface.ui.editRecipientBank}
		{#if profileEditStep}
			<div class="col-12">
				<h6 class="p0 mt-3 mb-0">Recipient's information</h6>
			</div>
		{/if}

		{#if !$PaymentsInterface.ui.editRecipientBank}
			<span class="fs90 text-muted">
				<span class="t-6">Tip:</span>
				when sending money from one wallet to another, you only need the recipient's name or tag. All other details are only needed if you're sending money to a bank account or taking money out.
			</span>
		{/if}

		<div class="col-12">
			<Input
				label="Recipient's Name{$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
				required={$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep}
				bind:value={NewRecipient.name}
			/>
		</div>

		{#if $PaymentsInterface.ui.newRecipient || $PaymentsInterface.ui.editRecipient}
			{#if allowTypeChange}
				<div class="col-12">
					<Label text="Recipient Type" />
				</div>
				<div class="col-12 mt-1">
					<div class="ac-c flex items-center">
						<ToggleSwitch className="flex" labelGap={1} bind:checked={recipientTag} on:change={handleRecipientTag} disabled={$PaymentsInterface.ui.editRecipient}>
							<SvgIcon icon="spritz" size={50} sizeH={20} class="ms-1" /> <span class="fs90 t-4">Recipient</span>
						</ToggleSwitch>
					</div>
					<span class="fs90 t-4 db mt-2"><span class="t-6">Note: </span>Type can only be selected when adding a new recipient and cannot be modified later.</span>
				</div>
			{/if}
		{/if}

		<!-- <div class="col-12">
			<Label text="Recipient Details" />
		</div> -->

		{#if NewRecipient.tag !== 'spritz'}
			{#if $PaymentsInterface.ui.newRecipientDetails || $PaymentsInterface.ui.newRecipientBank}
				<div class="col-12">
					<Input label="Company" bind:value={NewRecipient.company} />
				</div>
				<div class="col-12">
					<Input
						label="Email Address{$PaymentsInterface.recipient.data.aggreementTrigger.length || $PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep
							? ' *'
							: ''}"
						type="email"
						required={$PaymentsInterface.recipient.data.aggreementTrigger.length || $PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep
							? true
							: false}
						bind:value={NewRecipient.emailAddress}
					/>
				</div>
				<div class="col-12">
					<Phone label="Phone number" defaultPhoneCountry={NewRecipient.country} bind:fullNumber={NewRecipient.phone} />
				</div>
				<div class="col-12">
					<Label text="Tax ID" subText="Required only for wire transfers or withdrawals" />
					<Input bind:value={NewRecipient.ein} />
				</div>
				<div class="col-12">
					<Dropdown
						destroyCleanupValue="0"
						label="Category"
						forceDefault={[{ Value: 'None', ID: '' }]}
						items={$PaymentsInterface.recipient.data.addressCategories}
						itemsConstructor="text:Value,value:ID"
						bind:selectedValue={NewRecipient.categoryID}
					/>
				</div>

				<div class="col-12">
					<Dropdown
						allowInitialRun
						id="kyc_country"
						label="Country{$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						addressAutocomplete={{
							addressInputID: 'kyc_address1',
							postcodeInputID: 'kyc_zip',
							stateSelectID: 'kyc_state',
							cityInputID: 'kyc_city'
						}}
						items={countries}
						search
						flags
						placeholder="Choose Country{$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						required={$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep}
						itemsConstructor="text:name,value:code"
						bind:selectedValue={NewRecipient.country}
						on:select={() => requestStates(NewRecipient.country)}
					/>
				</div>
				<div class="col-12">
					<Input
						disabled={!NewRecipient.country}
						id="kyc_address1"
						label="{_.GetLabel('Address')} {$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						placeholder="{_.GetLabel('Address')} {$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						required={$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep}
						size="lg"
						bind:value={NewRecipient.address1}
					/>
				</div>

				<div class="col-12">
					<Input id="kyc_address2" label={_.GetLabel('Address 2')} disabled={!NewRecipient.country} placeholder={_.GetLabel('Address 2')} size="lg" bind:value={NewRecipient.address2} />
				</div>
				<div class="col-12">
					<Input
						id="kyc_city"
						size="lg"
						disabled={!NewRecipient.country}
						label="{_.GetLabel('City')} {$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						placeholder="{_.GetLabel('City')} {$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						required={$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep}
						bind:value={NewRecipient.city}
					/>
				</div>
				<!-- states && states[0] && states[0].Value != 'XX' -->

				<div class={states && states[0] && states[0].Value == 'XX' ? 'col-12' : 'col-3'}>
					<Input
						id="kyc_zip"
						disabled={!NewRecipient.country}
						label="{_.GetLabel('Zip')} {$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						placeholder="{_.GetLabel('Zip')} {$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						required={$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep}
						bind:value={NewRecipient.zip}
					/>
				</div>
				<div class="col-9">
					<Dropdown
						id="kyc_state"
						label="{_.GetLabel('State')} {$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						allowProgrammaticUpdate
						disabled={!NewRecipient.country}
						preselectItem={states && states[0] && states[0].Value == 'XX' ? 0 : false}
						placeholder="{_.GetLabel('State')} {$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						required={$PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.newRecipientDetails || profileEditStep}
						search
						items={states}
						className={states && states[0] && states[0].Value == 'XX' ? 'dn-i' : ''}
						bind:selectedValue={NewRecipient.state}
						itemsConstructor="text:Value,value:ID"
					/>
				</div>
			{/if}
		{/if}
	{/if}

	{#if NewRecipient.tag !== 'spritz'}
		{#if profileEditStep || $PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.editRecipientBank}
			<BankInformation bind:NewRecipient bind:payments {profileEditStep} on:remove={() => handleRecipientDetails('wire')} />
		{/if}

		{#if !$PaymentsInterface.ui.editRecipientBank}
			{#if $PaymentsInterface.ui.newRecipientAccounting && $PaymentsInterface.ui.allowAccounting}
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
							items={$PaymentsInterface.recipient.data.aggreementTrigger}
							itemsConstructor="text:Value,value:ID"
							bind:selectedValue={NewRecipient.triggerID}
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
							items={$PaymentsInterface.recipient.data.accountingCategory}
							itemsConstructor="text:Value,value:ID"
							bind:selectedValue={NewRecipient.accountingCategory}
						/>
					</div>
					<div class="col-12">
						<Dropdown
							destroyCleanupValue=""
							label="QBO Vendor"
							forceDefault={[{ Value: 'None', ID: '' }]}
							items={$PaymentsInterface.recipient.data.accountingVendor}
							itemsConstructor="text:Value,value:ID"
							bind:selectedValue={NewRecipient.accountingVendor}
						/>
					</div>
				</div>
			{/if}

			<div class="row g-1 mt-3">
				{#if !$PaymentsInterface.ui.editRecipientBank && !$PaymentsInterface.ui.newRecipientBank && !$PaymentsInterface.ui.editFromDestination && !$PaymentsInterface.ui.profileSetRecipientUpdate}
					<div class="col-12 mt-3">
						<Button
							kind="default round"
							text={!$PaymentsInterface.ui.newRecipientDetails ? "Add Recipient's Details" : "Remove Recipient's Details"}
							sub={!$PaymentsInterface.ui.newRecipientDetails ? 'Optional' : ''}
							size="md"
							className="w55 mw100 px-4 py-2"
							textAlign="left"
							icon={!$PaymentsInterface.ui.newRecipientDetails ? 'add-plus' : 'minus'}
							iconAlign="right"
							onClick={() => handleRecipientDetails('details')}
						/>
					</div>
				{/if}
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
				{#if !$PaymentsInterface.ui.newRecipientAccounting && $PaymentsInterface.ui.allowAccounting}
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
				{/if}
			</div>
		{/if}
	{/if}
{/if}
