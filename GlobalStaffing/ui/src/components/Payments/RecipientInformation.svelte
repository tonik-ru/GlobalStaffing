<script type="ts">
	import _ from '../../services/utilities/languages';
	import { onMount } from 'svelte';
	import {
		SvgIcon,
		Toggle,
		TextArea,
		ToggleButton,
		Input,
		Dropdown,
		SectionReveal,
		Label,
		Phone,
		Tip,
		Button,
		ModalHandler,
		Ticket,
		TicketsGroup,
		RegexMatch,
		Boundary,
	} from '../../services/elements';
	import { isSafe } from '../../services/utilities/general';
	import { getCountries, getStates } from '../../services/misc/getCountriesStates';
	import BankInformation from './BankInformation.svelte';
	export let PaymentsInterface;
	export let payments;
	export let NewRecipient;
	export let NewProfile = undefined;

	export let profileEditStep = false;

	let countries, states;

	onMount(async () => {
		countries = await getCountries();
	});

	const requestStates = async (country) => {
		states = await getStates(country);
	};
</script>

<Boundary silent>
	{#if PaymentsInterface.recipient.data}
		{#if !PaymentsInterface.ui.editRecipientBank}
			{#if profileEditStep}
				<div class="col-12">
					<h6 class="mb-0 mt-3 p0">Recipient's information</h6>
				</div>
			{/if}

			{#if !PaymentsInterface.ui.editRecipientBank}
				<span class="fs90 text-muted"
					><span class="t-6">Tip:</span> wallet to wallet payments require only recipient's name/tag, other information is optional and only required when transferring to bank accounts/withdrawals.</span>
			{/if}

			<div class="col-12">
				<Input
					label="Recipient's Name{PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
					required={PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep}
					bind:value={NewRecipient.name} />
			</div>

			{#if PaymentsInterface.ui.newRecipientDetails || PaymentsInterface.ui.newRecipientBank}
				<div class="col-12">
					<Input label="Company" bind:value={NewRecipient.company} />
				</div>
				<div class="col-12">
					<Input
						label="Email Address{PaymentsInterface.recipient.data.aggreementTrigger.length ||
						PaymentsInterface.ui.newRecipientBank ||
						PaymentsInterface.ui.newRecipientDetails ||
						profileEditStep
							? ' *'
							: ''}"
						type="email"
						required={PaymentsInterface.recipient.data.aggreementTrigger.length || PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep
							? true
							: false}
						bind:value={NewRecipient.emailAddress} />
				</div>
				<div class="col-12">
					<Phone
						label="Phone number{PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						required={PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep}
						bind:fullNumber={NewRecipient.phone} />
				</div>
				<div class="col-12">
					<Input label="Tax-ID" type="email" bind:value={NewRecipient.ein} />
				</div>

				<div class="col-12">
					<Dropdown
						allowInitialRun
						id="kyc_country"
						label="Country{PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						addressAutocomplete={{
							addressInputID: 'kyc_address1',
							postcodeInputID: 'kyc_zip',
							stateSelectID: 'kyc_state',
							cityInputID: 'kyc_city',
						}}
						items={countries}
						search
						flags
						placeholder="Choose Country{PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						required={PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep}
						itemsConstructor="text:name,value:code"
						bind:selectedValue={NewRecipient.country}
						on:select={() => requestStates(NewRecipient.country)} />
				</div>
				<div class="col-12">
					<Input
						id="kyc_address1"
						label="{_.GetLabel('Address')} {PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						placeholder="{_.GetLabel('Address')} {PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						required={PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep}
						size="lg"
						bind:value={NewRecipient.address1} />
				</div>

				<div class="col-12">
					<Input id="kyc_address2" label={_.GetLabel('Address 2')} placeholder={_.GetLabel('Address 2')} size="lg" bind:value={NewRecipient.address2} />
				</div>
				<div class="col-12">
					<Input
						id="kyc_city"
						size="lg"
						label="{_.GetLabel('City')} {PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						placeholder="{_.GetLabel('City')} {PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						required={PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep}
						bind:value={NewRecipient.city} />
				</div>
				<!-- states && states[0] && states[0].Value != 'XX' -->

				<div class={states && states[0] && states[0].Value == 'XX' ? 'col-12' : 'col-3'}>
					<Input
						id="kyc_zip"
						label="{_.GetLabel('Zip')} {PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						placeholder="{_.GetLabel('Zip')} {PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						required={PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep}
						bind:value={NewRecipient.zip} />
				</div>
				<div class="col-9">
					<Dropdown
						id="kyc_state"
						label="{_.GetLabel('State')} {PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						allowProgrammaticUpdate
						preselectItem={states && states[0] && states[0].Value == 'XX' ? 0 : false}
						placeholder="{_.GetLabel('State')} {PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep ? ' *' : ''}"
						required={PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.newRecipientDetails || profileEditStep}
						search
						items={states}
						className={states && states[0] && states[0].Value == 'XX' ? 'dn-i' : ''}
						bind:selectedValue={NewRecipient.state}
						itemsConstructor="text:Value,value:ID" />
				</div>
			{/if}

			{#if profileEditStep || PaymentsInterface.ui.newRecipientBank || PaymentsInterface.ui.editRecipientBank}
				<BankInformation bind:PaymentsInterface bind:NewRecipient bind:payments {profileEditStep} />
			{/if}

			{#if !PaymentsInterface.ui.editRecipientBank}
				{#if PaymentsInterface.ui.newRecipientAccounting && PaymentsInterface.ui.allowAccounting}
					<div class="d-flex flex-row justify-content-between align-items-center gap-1 mt-4">
						<span class="db fs100 t-6">Accounting Information</span>
						<Button text="Remove Accounting Information" kind="danger round" size="xs" icon="trash-o" onClick={() => (PaymentsInterface.ui.newRecipientAccounting = false)} />
					</div>
					<div class="row g-3 mt-1">
						<div class="col-12">
							<Dropdown
								destroyCleanupValue="0"
								label="Category"
								forceDefault={[{ Value: 'None', ID: '' }]}
								items={PaymentsInterface.recipient.data.addressCategories}
								itemsConstructor="text:Value,value:ID"
								bind:selectedValue={NewRecipient.categoryID} />
						</div>
						<div class="col-12">
							<Dropdown
								destroyCleanupValue="0"
								label="Agreement"
								disabled
								forceDefault={[{ Value: 'None', ID: '' }]}
								items={PaymentsInterface.recipient.data.aggreementTrigger}
								itemsConstructor="text:Value,value:ID"
								bind:selectedValue={NewRecipient.triggerID} />
						</div>
						<div class="col-12">
							<Dropdown
								destroyCleanupValue=""
								label="QBO Category"
								forceDefault={[
									{ Value: 'None', ID: '' },
									{ Value: 'New', ID: '-1' },
								]}
								items={PaymentsInterface.recipient.data.accountingCategory}
								itemsConstructor="text:Value,value:ID"
								bind:selectedValue={NewRecipient.accountingCategory} />
						</div>
						<div class="col-12">
							<Dropdown
								destroyCleanupValue=""
								label="QBO Vendor"
								forceDefault={[{ Value: 'None', ID: '' }]}
								items={PaymentsInterface.recipient.data.accountingVendor}
								itemsConstructor="text:Value,value:ID"
								bind:selectedValue={NewRecipient.accountingVendor} />
						</div>
					</div>
				{/if}

				<div class="row g-1 mt-3">
					{#if !PaymentsInterface.ui.editRecipientBank && !PaymentsInterface.ui.newRecipientBank && !PaymentsInterface.ui.editFromDestination && !PaymentsInterface.ui.profileSetRecipientUpdate}
						<div class="col-12 mt-3">
							<Button
								kind="default round"
								text={!PaymentsInterface.ui.newRecipientDetails ? "Add Recipient's Details" : "Remove Recipient's Details"}
								sub={!PaymentsInterface.ui.newRecipientDetails ? 'Optional' : ''}
								size="md"
								className="w55 mw100 px-4 py-2"
								textAlign="left"
								icon={!PaymentsInterface.ui.newRecipientDetails ? 'add-plus' : 'minus'}
								iconAlign="right"
								onClick={() => (PaymentsInterface.ui.newRecipientDetails = !PaymentsInterface.ui.newRecipientDetails)} />
						</div>
					{/if}
					{#if !PaymentsInterface.ui.newRecipientBank && !profileEditStep}
						<div class="col-12">
							<Button
								kind="default round"
								text="Add Bank Information"
								sub="Optional"
								size="md"
								className="w55 mw100 px-4 py-2"
								textAlign="left"
								icon="add-plus"
								iconAlign="right"
								onClick={() => (PaymentsInterface.ui.newRecipientBank = !PaymentsInterface.ui.newRecipientBank)} />
						</div>
					{/if}
					{#if !PaymentsInterface.ui.newRecipientAccounting && PaymentsInterface.ui.allowAccounting}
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
								onClick={() => (PaymentsInterface.ui.newRecipientAccounting = !PaymentsInterface.ui.newRecipientAccounting)} />
						</div>
					{/if}
				</div>
			{/if}
		{/if}
	{/if}
</Boundary>
