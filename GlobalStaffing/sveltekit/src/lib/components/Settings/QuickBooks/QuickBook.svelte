<script lang="ts">
	import { onMount } from 'svelte';
	import _ from '$lib/services/utilities/languages';
	import { Input, Dropdown, Button, ModalHandler } from '$lib/services/elements';
	import { Settings, SettingsInterface } from '../services';
	import { accountsIncludingSub } from '$lib/services/utilities/stores';
	import { device } from '$lib/services/utilities/general';

	const coreSettings = new Settings();

	let isMounted = false;
	onMount(async () => {
		await coreSettings.getSettingsData();
		isMounted = true;
	});

	let addCategoryModal = false,
		categoryName = '';
</script>

{#if isMounted}
	<div class="bg-white p-4 shadow-ticket">
		<h4 class="pb30">QuickBooks</h4>
		<div>
			<div class="pb20">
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
		</div>
	</div>
{/if}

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
