<script lang="ts">
	import _ from '../../../services/utilities/languages';
	import { Input, Dropdown, Button, Phone, ModalHandler } from '../../../services/elements';
	import { Settings, SettingsInterface } from '../services';
	import { device } from '../../../services/utilities/general';

	import { getCountries, getStates } from '../../../services/misc/getCountriesStates';
	import { Regex } from '../../../services/utilities/regex';
	import { onMount } from 'svelte';

	const coreSettings = new Settings();

	let countries: any = [],
		states: any;

	onMount(async () => {
		countries = await getCountries();
	});

	const getState = async (country: string) => {
		if (country) {
			states = await getStates(country);
		}
	};
</script>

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
				itemsConstructor="text:name,value:code" />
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
			<Dropdown required search label="State *" items={states} bind:selectedValue={$SettingsInterface.data.customer.state} placeholder="Choose a state" itemsConstructor="text:Value,value:ID" />
		</div>

		<div class="mb-3">
			<Input required type="text" pattern={Regex.Zip()} label="Zip *" bind:value={$SettingsInterface.data.customer.zip} />
		</div>

		<Button validate="billing" text="Save" className="px-5 mt-3" on:submit={() => coreSettings.saveCustomer(true)} />
	{/if}
</div>

{#if $SettingsInterface.states.saveSuccess}
	<ModalHandler title="Success" type="success" bind:open={$SettingsInterface.states.saveSuccess} />
{/if}
