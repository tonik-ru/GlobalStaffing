<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, Tabs, Input, Dropdown, ModalHandler, Phone } from '../../services/elements';
	import { Settings, SettingsInterface } from './services';
	import { onMount } from 'svelte';
	import { device } from '../../services/utilities/general';
	import { getAccounts } from '../Dashboard/services';
	import { getCountries, getStates } from '../../services/misc/getCountriesStates';
	import { Regex } from '../../services/utilities/regex';
	import { accountsIncludingSub } from '../../services/utilities/stores';

	const coreSettings = new Settings();

	export let activeComponent = 'Billing';

	let tabs = ['Billing', 'QuickBooks'],
		addCategoryModal = false,
		categoryName = '',
		countries: any,
		states: any;

	let isMounted = false;
	onMount(async () => {
		await coreSettings.getLookupData();
		if (!$accountsIncludingSub.length) {
			$accountsIncludingSub = await getAccounts({ cache: true });
		}
		countries = await getCountries();

		if (!tabs.includes(activeComponent)) {
			activeComponent = 'Billing';
		}
		isMounted = true;
	});

	const getState = async (country: string) => {
		if (country) {
			states = await getStates(country);
		}
	};
</script>

{#if isMounted}
	<div class="bg-white shadow-ticket msn">
		<h4 class="p-4">Accounting Information</h4>

		<Tabs
			sub
			full={false}
			tabs={[
				{ name: 'Billing', title: 'Billing' },
				{ name: 'QuickBooks', title: 'QuickBooks', icon: 'payees' },
			]}
			on:select
			bind:activeComponent
		/>

		<div class="px-2 px-md-4 pb-4">
			{#if activeComponent == 'Billing'}
				<div id="billing" class="bg-white" class:col-8={!$device.mobile}>
					<h5 class="my-4">{_.GetLabel('Billing Information')}</h5>
					<p>Invoice bill to block (Name / Address):</p>

					{#if $SettingsInterface.data.customer}
						<div class="mb-3">
							<Input type="text" label="Company *" required bind:value={$SettingsInterface.data.customer.company} />
						</div>
						<div class="mb-3">
							<Phone hideCountryCode bind:phoneNumber={$SettingsInterface.data.customer.phone} label={_.GetLabel('Phone') + '*'} required />
						</div>
						<div class="mb-3">
							<Dropdown
								required
								search
								label="Country *"
								bind:selectedValue={$SettingsInterface.data.customer.country}
								placeholder={_.GetLabel('Choose a country')}
								items={countries}
								on:select={() => getState($SettingsInterface.data.customer.country)}
								itemsConstructor="text:name,value:code"
							/>
						</div>

						<div class="mb-3">
							<Input type="text" label="Address 1" bind:value={$SettingsInterface.data.customer.address1} />
						</div>
						<div class="mb-3">
							<Input type="text" label="Address 2" bind:value={$SettingsInterface.data.customer.address2} />
						</div>
						<div class="mb-3">
							<Input required type="text" label="City *" bind:value={$SettingsInterface.data.customer.city} />
						</div>
						<div class="mb-3">
							<Dropdown
								required
								search
								label="State *"
								items={states}
								bind:selectedValue={$SettingsInterface.data.customer.state}
								placeholder="Choose a state"
								itemsConstructor="text:Value,value:ID"
							/>
						</div>

						<div class="mb-3">
							<Input required type="text" pattern={Regex.Zip()} label="Zip *" bind:value={$SettingsInterface.data.customer.zip} />
						</div>

						<Button validate="billing" text="Save" className="px-5 mt-3" on:submit={() => coreSettings.saveCustomer(true)} />
					{/if}
				</div>
			{/if}

			{#if activeComponent == 'QuickBooks'}
				<div class="bg-white">
					<h5 class="my-4">Quickbooks Information</h5>
					<p>Accounting Company ID:</p>

					{#if $SettingsInterface.data.customer}
						<div class="d-flex gap-2 ai-stretch ddAccountingCompany">
							<Input
								className="flex-1 "
								nativeAutocomplete={false}
								required
								bind:value={$SettingsInterface.data.customer.accountingCompanyPrivate}
								disabled={$SettingsInterface.data.initialCustomerData.accountingCompanyPrivate != ''}
							/>
							{#if $SettingsInterface.data.lookup}
								<Dropdown
									forceDefault={[{ Value: 'None', ID: 0 }]}
									items={$SettingsInterface.data.lookup.proxyZones}
									itemsConstructor="text:Value,value:ID"
									className="flex-2"
									bind:selectedValue={$SettingsInterface.data.customer.accountingProxyPrivateID}
									on:select={() => coreSettings.saveCustomerSilent()}
								/>
								<!--on:select={() => coreSettings.getLookupData()}-->
								<!-- TODO saveCustomer before getLookupData for editing once token is already there-->
							{/if}
							<Button
								kind="primary"
								text={$SettingsInterface.data.initialCustomerData.accountingCompanyPrivate ? 'Refresh Token' : 'Get Token'}
								validate="ddAccountingCompany"
								className="btn-w1"
								on:submit={() => coreSettings.qbGetToken()}
							/>
						</div>
						<div class="d-flex jc-between gap-2 mt-5 mb-5 ddAccountingCompany">
							{#if $SettingsInterface.data.initialCustomerData.accountingCompanyPrivate != ''}
								<Button kind="default" text="New Income Category" onClick={() => (addCategoryModal = true)} className={$device.mobile ? 'p5' : ''} />
							{/if}
							{#if $SettingsInterface.data.initialCustomerData.accountingCompanyPrivate}
								<div class="d-flex gap-1">
									<Button kind="default" text="Reset Quickbooks Cache" onClick={() => coreSettings.resetQBCache()} />
									<Button kind="danger" text="Remove" onClick={() => coreSettings.remvoveQB()} />
								</div>
							{/if}
						</div>

						{#if $accountsIncludingSub.length > 0}
							<Dropdown
								required
								placeholder="Select Receiving Account"
								items={$accountsIncludingSub}
								label={_.GetLabel('RecAcc')}
								itemsConstructor="text:displayNameShort,value:id"
								bind:selectedValue={$SettingsInterface.data.customer.accountingInvoiceToAccountID}
								on:select={() => coreSettings.saveAccountingID()}
							/>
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
{/if}

<style>
	@media (max-width: 567px) {
		.ddAccountingCompany {
			flex-direction: column;
		}
		.ddAccountingCompany > div {
			flex-direction: column !important;
		}
		.ddAccountingCompany > *,
		.ddAccountingCompany > div {
			width: 100%;
		}
	}
</style>
