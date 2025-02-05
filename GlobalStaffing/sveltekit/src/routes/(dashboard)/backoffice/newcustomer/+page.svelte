<script lang="ts">
	import type { PageData } from './$types';
	import { Input, Button, Dropdown, Phone } from '$lib/services/elements';
	import { Backoffice, BackofficeSuperUser } from '$lib/components/Backoffice/services';
	import { getCountries, getStates } from '$lib/services/misc/getCountriesStates';
	import { onMount } from 'svelte';
	import Checkbox from '$lib/components/elements/Checkbox.svelte';

	export let data: PageData;

	let countries: any, states: any;

	const backoffice = new Backoffice();

	let isMounted = false;
	onMount(async () => {
		countries = await getCountries();
		$BackofficeSuperUser.newCustomer.country = 'US';
		await requestStates($BackofficeSuperUser.newCustomer.country);
		isMounted = true;
	});

	const requestStates = async (country: string) => {
		states = await getStates(country);
	};
</script>

<!-- <Transactions /> -->
{#if isMounted && $BackofficeSuperUser.newCustomer}
	<div class="row g-3 mb-4 maxW50 mmaxW100" id="newCustomer">
		<div class="col-12">
			<Input label="Name" required bind:value={$BackofficeSuperUser.newCustomer.Name} />
		</div>

		<div class="col-12">
			<Input label="Company" bind:value={$BackofficeSuperUser.newCustomer.company} />
		</div>

		<div class="col-12">
			<Dropdown
				allowInitialRun
				id="kyc_country"
				label="Country"
				addressAutocomplete={{
					addressInputID: 'kyc_address1',
					postcodeInputID: 'kyc_zip',
					stateSelectID: 'kyc_state',
					cityInputID: 'kyc_city'
				}}
				items={countries}
				search
				flags
				placeholder="Choose Country"
				itemsConstructor="text:name,value:code"
				bind:selectedValue={$BackofficeSuperUser.newCustomer.country}
				on:select={() => requestStates($BackofficeSuperUser.newCustomer.country)}
			/>
		</div>

		<div class="col-12">
			<Input id="kyc_address1" label="Address" bind:value={$BackofficeSuperUser.newCustomer.address1} />
		</div>

		<div class="col-12">
			<Input label="Address 2" bind:value={$BackofficeSuperUser.newCustomer.address2} />
		</div>

		<div class="col-12">
			<Input id="kyc_city" label="City" bind:value={$BackofficeSuperUser.newCustomer.city} />
		</div>

		<div class="col-12 d-flex gap-1">
			<div class="col-3">
				<Input id="kyc_zip" label="Zip" bind:value={$BackofficeSuperUser.newCustomer.zip} />
			</div>

			<div class="col-9">
				<Dropdown
					id="kyc_state"
					label="State"
					allowProgrammaticUpdate
					preselectItem={states && states[0] && states[0].Value == 'XX' ? 0 : false}
					search
					items={states}
					className={states && states[0] && states[0].Value == 'XX' ? 'dn-i' : ''}
					bind:selectedValue={$BackofficeSuperUser.newCustomer.state}
					itemsConstructor="text:Value,value:ID"
				/>
			</div>
		</div>

		<div class="col-12">
			<!-- <Input label="Phone" bind:value={$BackofficeSuperUser.newCustomer.phone} /> -->
			<Phone label="Phone number" defaultPhoneCountry={$BackofficeSuperUser.newCustomer.country} bind:fullNumber={$BackofficeSuperUser.newCustomer.phone} />
		</div>

		<div class="col-12 mb-3">
			<Checkbox text="Mining Facility" bind:checked={$BackofficeSuperUser.newCustomer.mining} />
		</div>

		<div class="col-12">
			<Input label="Service Fee" type="number" bind:value={$BackofficeSuperUser.newCustomer.ServiceFee} />
		</div>
		<div class="col-12">
			<Input label="Tax Fee" type="number" bind:value={$BackofficeSuperUser.newCustomer.TaxFee} />
		</div>
		<div class="col-12">
			<Input label="Exchange Fee" type="number" bind:value={$BackofficeSuperUser.newCustomer.ExchangeFee} />
		</div>
		<div class="col-12">
			<Input label="Tag" bind:value={$BackofficeSuperUser.newCustomer.Tag} />
		</div>
		<div class="col-12">
			<Button text="Create New Customer" validate="newCustomer" onClick={() => backoffice.newCustomerCreate()} />
		</div>
	</div>
{/if}
