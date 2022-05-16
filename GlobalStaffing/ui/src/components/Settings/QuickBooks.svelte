<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, Tabs, Input, Dropdown, ModalHandler, Phone } from '../../services/elements';
	import { Settings, SettingsInterface } from './services';
	import { onMount } from 'svelte';
	import { device } from '../../services/utilities/general';
	import { getAccounts } from '../Dashboard/services';
	import { getCountries, getStates } from '../../services/misc/getCountriesStates';

	const coreSettings = new Settings();

	let activeComponent = 'Billing',
		addCategoryModal = false,
		categoryName = '',
		accounts = [],
		countries,
		states;

	onMount(async () => {
		await coreSettings.getLookupData();
		accounts = await getAccounts();
		countries = await getCountries();
	});

	const getState = async (country) => {
		if (country) {
			states = await getStates(country);
		}
	};
</script>

<div class="bg-white shadow-ticket">
	<h4 class="p30">Accounting Information</h4>

	<Tabs
		sub
		full={false}
		tabs={[
			{ name: 'Billing', title: 'Billing' },
			{ name: 'QuickBooks', title: 'QuickBooks', icon: 'payees' },
		]}
		bind:activeComponent />

	<div class="px-4 pb-4">
		{#if activeComponent == 'Billing'}
			<div id="billing" class="bg-white" class:col-8={!$device.mobile}>
				<h5 class="my-4">Billing Information</h5>
				<p>Invoice bill to block (Name / Address):</p>

				{#if $SettingsInterface.data.customer}
					<div class="mb-3">
						<Input type="text" label="Company" pattern="^[a-zA-Z0-9 ]+$" required bind:value={$SettingsInterface.data.customer.company} />
					</div>
					<div class="mb-3">
						<!-- <Input type="text" label="Phone" bind:value={$SettingsInterface.data.customer.phone} /> -->
						<Phone phoneNumber={$SettingsInterface.data.customer.phone} label={_.GetLabel('Phone')} required />
					</div>
					<!-- <div class="mb-3">
						<Input type="text" label="Country" bind:value={$SettingsInterface.data.customer.country} />
					</div> -->
					<div class="mb-3">
						<Dropdown
							allowInitialRun
							required
							search
							label="Country"
							bind:selectedValue={$SettingsInterface.data.customer.country}
							placeholder={_.GetLabel('Choose a country')}
							items={countries}
							on:select={() => getState($SettingsInterface.data.customer.country)}
							itemsConstructor="text:name,value:code" />
					</div>

					<div class="mb-3">
						<Input pattern="[A-Za-z ]*" type="text" label="Address 1" bind:value={$SettingsInterface.data.customer.address1} />
					</div>
					<div class="mb-3">
						<Input pattern="[A-Za-z ]*" type="text" label="Address 2" bind:value={$SettingsInterface.data.customer.address2} />
					</div>
					<div class="mb-3">
						<Input type="text" pattern="^[a-zA-Z ]+$" label="City" bind:value={$SettingsInterface.data.customer.city} />
					</div>
					<!-- <div class="mb-3">
						<Input type="text" label="State" bind:value={$SettingsInterface.data.customer.state} />
					</div> -->
					<div class="mb-3">
						<Dropdown
							required
							search
							label="State"
							items={states}
							bind:selectedValue={$SettingsInterface.data.customer.state}
							placeholder="Choose a state"
							itemsConstructor="text:Value,value:ID" />
					</div>

					<div class="mb-3">
						<Input type="text" pattern="^[A-Za-z0-9]+$" label="Zip" bind:value={$SettingsInterface.data.customer.zip} />
					</div>

					<Button validate="billing" text="Save" className="px-5 mt-3" onClick={() => coreSettings.saveCustomer(true)} />
				{/if}
			</div>
		{/if}

		{#if activeComponent == 'QuickBooks'}
			<div class="bg-white" class:col-10={!$device.mobile}>
				<h5 class="my-4">Quickbooks Information</h5>
				<p>Accounting Company ID:</p>

				{#if $SettingsInterface.data.customer}
					<div class="d-flex gap-2 align-items-stretch ddAccountingCompany">
						<Input
							className="flex-1 "
							nativeAutocomplete={false}
							required
							bind:value={$SettingsInterface.data.customer.accountingCompanyPrivate}
							disabled={$SettingsInterface.data.initialCustomerData.accountingCompanyPrivate != ''} />
						{#if $SettingsInterface.data.lookup}
							<Dropdown
								forceDefault={[{ Value: 'None', ID: 0 }]}
								items={$SettingsInterface.data.lookup.proxyZones}
								itemsConstructor="text:Value,value:ID"
								className="flex-2"
								bind:selectedValue={$SettingsInterface.data.customer.accountingProxyPrivateID}
								on:select={() => coreSettings.saveCustomerSilent()} />
							<!--on:select={() => coreSettings.getLookupData()}-->
							<!-- TODO saveCustomer before getLookupData for editing once token is already there-->
						{/if}
						<Button
							kind="primary"
							text={$SettingsInterface.data.initialCustomerData.accountingCompanyPrivate ? 'Refresh Token' : 'Get Token'}
							validate="ddAccountingCompany"
							className="btn-w1"
							on:submit={() => coreSettings.qbGetToken()} />
					</div>
					<div class="d-flex justify-content-between mt-3 mb-5">
						<div>
							{#if $SettingsInterface.data.initialCustomerData.accountingCompanyPrivate != ''}
								<Button kind="default" text="New Income Category" onClick={() => (addCategoryModal = true)} className={$device.mobile ? 'p5' : ''} />
							{/if}
						</div>
						{#if $SettingsInterface.data.initialCustomerData.accountingCompanyPrivate}
							<div class="d-flex flex-row gap-1">
								<Button kind="default" text="Reset Quickbooks Cache" onClick={() => coreSettings.resetQBCache()} />
								<Button kind="danger" text="Remove" onClick={() => coreSettings.remvoveQB()} />
							</div>
						{/if}
					</div>

					{#if accounts.length > 0}
						<Dropdown
							required
							placeholder="Select Receiving Account"
							items={accounts}
							label={_.GetLabel('RecAcc')}
							itemsConstructor="text:name,value:id"
							bind:selectedValue={$SettingsInterface.data.customer.accountingInvoiceToAccountID}
							on:select={() => coreSettings.saveAccountingID()} />
					{/if}

					<!-- <div class="d-flex mt-4">
						<Button
							text="Save"
							size="lg"
							onClick={() => coreSettings.saveAccountingID()}
							disabled={!$SettingsInterface.data.customer.accountingInvoiceToAccountID}
							className={$device.mobile ? '' : 'px-5'} />
					</div> -->
				{/if}
			</div>
		{/if}
	</div>

	{#if addCategoryModal}
		<ModalHandler title="New Income Category" type="Modal" on:submit={() => coreSettings.addQBCategory(categoryName)} bind:open={addCategoryModal}>
			<div class="px-4">
				<Input type="text" label="Category Name" bind:value={categoryName} />
			</div>
		</ModalHandler>
	{/if}

	{#if $SettingsInterface.states.resetQbCache}
		<ModalHandler title="Cache cleared" type="success" bind:open={$SettingsInterface.states.resetQbCache} />
	{/if}

	{#if $SettingsInterface.states.saveSuccess}
		<ModalHandler title="Success" type="success" bind:open={$SettingsInterface.states.saveSuccess} />
	{/if}
</div>
