<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Input, Dropdown, Button, Phone, ModalHandler } from '$lib/services/elements';
	import { Settings, SettingsInterface } from '../services';
	import { getCountries, getStates } from '$lib/services/misc/getCountriesStates';
	import { Regex } from '$lib/services/utilities/regex';
	import { onMount } from 'svelte';

	const coreSettings = new Settings();

	let countries: any = [],
		states: any;

	let isMounted = false;
	onMount(async () => {
		await coreSettings.getSettingsData();
		countries = await getCountries();
		let selectedCountry = $SettingsInterface.data.customer.country ?? '';
		if (selectedCountry) {
			states = await getStates(selectedCountry);
		}
		isMounted = true;
	});

	// const getState = async (country: string) => {
	// 	if (country) {
	// 		states = await getStates(country);
	// 	}
	// };
</script>

<!-- <p>Invoice bill to block (Name / Address):</p> -->

{#if isMounted}
	<div class="bg-white p-4 shadow-ticket">
		<h4 class="pb30">Billing Information</h4>
		<div>
			<div class="pb20">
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
						on:select={() => getStates($SettingsInterface.data.customer.country)}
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
					{$SettingsInterface.data.customer.state}
					<Dropdown required search label="State *" items={states} bind:selectedValue={$SettingsInterface.data.customer.state} placeholder="Choose a state" itemsConstructor="text:Value,value:ID" />
				</div>

				<div class="mb-3">
					<Input required type="text" pattern={Regex.Zip()} label="Zip *" bind:value={$SettingsInterface.data.customer.zip} />
				</div>

				<Button validate="billing" text="Save" className="px-5 mt-3" on:submit={() => coreSettings.saveCustomer(true)} />
			</div>
		</div>
	</div>
{/if}

{#if $SettingsInterface.states.saveSuccess}
	<ModalHandler title="Success" type="success" bind:open={$SettingsInterface.states.saveSuccess} />
{/if}
