<script lang="ts">
	import { onMount } from 'svelte';
	import { getCountries, getStates } from '$lib/services/misc/getCountriesStates';
	import { Button, Input, Dropdown, Label, ModalHandler } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { Billing, SettingsInterface } from '../services';
	import AuthCheck from '$lib/components/modals/AuthCheck.svelte';

	const coreSettings = new Billing();

	let clipboard = true;
	let openModal = false;
	let countries: any;
	let country = '';
	let states: any;
	let billingInfoList = [
		{ text: 'None', value: '0' },
		{ text: 'Available->Primary', value: '1' },
		{ text: 'Available->Debit->Primary', value: '2' },
		{ text: 'Debit->Primary', value: '3' },
		{ text: 'Debit', value: '4' }
	];
	let years = [
		{ text: 'Year', value: 'null' },
		{ text: '2022', value: '2022' },
		{ text: '2023', value: '2023' },
		{ text: '2024', value: '2024' },
		{ text: '2025', value: '2025' },
		{ text: '2026', value: '2026' },
		{ text: '2027', value: '2027' },
		{ text: '2028', value: '2028' },
		{ text: '2029', value: '2029' },
		{ text: '2030', value: '2030' },
		{ text: '2031', value: '2031' },
		{ text: '2032', value: '2032' }
	];
	let months = [
		{ text: 'Month', value: null },
		{ text: '1', value: '1' },
		{ text: '2', value: '2' },
		{ text: '3', value: '3' },
		{ text: '4', value: '4' },
		{ text: '5', value: '5' },
		{ text: '6', value: '6' },
		{ text: '7', value: '7' },
		{ text: '8', value: '8' },
		{ text: '9', value: '9' },
		{ text: '10', value: '10' },
		{ text: '12', value: '11' },
		{ text: '12', value: '12' }
	];

	onMount(async () => {
		countries = await getCountries();
	});

	const requestStates = async (country: string) => {
		states = await getStates(country);
	};
</script>

<div class="bg-white">
	<h5 class="my-4">API Information</h5>

	<div class="col-8" class:col-12={$device.mobile}>
		{#key $SettingsInterface.gateway.key}
			<div class="mb-3 d-flex">
				<Input type="text" label="API Key:" disabled value={$SettingsInterface.gateway.key} className="col-10" />
				<div class="mt-4 px-1">
					<Button icon="clipboard" size="lg" iconSize="s" clipboard={$SettingsInterface.gateway.key} kind="default" className={clipboard ? 'opacity-1' : 'opacity-0'} />
				</div>
			</div>
			<div class="mb-3 d-flex">
				<Input type="text" label="Secret Key:" disabled value={$SettingsInterface.gateway.secret} className="col-10" />
				<div class="mt-4 px-1">
					<Button icon="clipboard" size="lg" iconSize="s" clipboard={$SettingsInterface.gateway.secret} kind="default" className={clipboard ? 'opacity-1' : 'opacity-0'} />
				</div>
			</div>
		{/key}
		<Button onClick={() => coreSettings.generateMerchantAPI()}>Generate New</Button>
	</div>

	<h5 class="my-4">Billing Information</h5>
	<div class="col-md-10">
		<Dropdown label="Refunds:" className="mb-3" items={billingInfoList} bind:selectedValue={$SettingsInterface.data.gateway.FeePaySteps} />

		<Dropdown label="Transaction Fees:" className="mb-3" items={billingInfoList} bind:selectedValue={$SettingsInterface.data.gateway.ChargeBackPaySteps} />

		<Dropdown label="Chargeback:" className="mb-4" items={billingInfoList} bind:selectedValue={$SettingsInterface.data.gateway.ChargeBackPaySteps} />

		<h5 class="my-4">Payment Method</h5>
		<Label text="Credit Card" />
		<Label text="Not Setup" className="mb-4" />
		<Button onClick={() => (openModal = true)}>Add New Card</Button>
	</div>
</div>

{#if openModal}
	<ModalHandler title="Add New Card" type="Modal" on:submit={() => console.log($SettingsInterface.data.gateway)} bind:open={openModal} actionText="Confirm">
		<div class="row mb-3">
			<div class="col-3 mt-2">
				<Label text="Credit Card:" className="align-middle" />
			</div>
			<div class="col">
				<Input type="text" bind:value={$SettingsInterface.data.gateway.ccID} placeholder="Card Number" />
			</div>
		</div>
		<div class="row mb-3">
			<div class="col-3 mt-2">
				<Label text="Expiration Date:" className="align-middle" />
			</div>
			<div class="col d-flex">
				<Dropdown items={months} />
				<Dropdown items={years} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-3 mt-2">
				<Label text="CVV:" className="align-middle" />
			</div>
			<div class="col">
				<Input type="text" bind:value={$SettingsInterface.data.gateway.ccLast4} placeholder="cvv" />
			</div>
		</div>
		<div class="d-flex jc-c">
			<hr class="flex-grow-1" />
			<h6 class="mt-2 mx-2">Cardholder Information</h6>
			<hr class="flex-grow-1" />
		</div>
		<div class="row mb-3">
			<div class="col-3 mt-2">
				<Label text="Country:" className="align-middle" />
			</div>
			<div class="col">
				<Dropdown
					search
					items={countries}
					flags
					placeholder="Choose Country"
					itemsConstructor="text:name,value:code"
					bind:selectedValue={$SettingsInterface.data.gateway.CountryCode}
					on:select={() => requestStates(country)}
				/>
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-3 mt-2">
				<Label text="First Name:" className="align-middle" />
			</div>
			<div class="col">
				<Input type="text" bind:value={$SettingsInterface.data.gateway.FirstName} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-3 mt-2">
				<Label text="Last Name:" className="align-middle" />
			</div>
			<div class="col">
				<Input type="text" bind:value={$SettingsInterface.data.gateway.LastName} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-3 mt-2">
				<Label text="Address 1:" className="align-middle" />
			</div>
			<div class="col">
				<Input type="text" bind:value={$SettingsInterface.data.gateway.Address1} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-3 mt-2">
				<Label text="Address 2:" className="align-middle" />
			</div>
			<div class="col">
				<Input type="text" bind:value={$SettingsInterface.data.gateway.Address2} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-3 mt-2">
				<Label text="City:" className="align-middle" />
			</div>
			<div class="col">
				<Input type="text" bind:value={$SettingsInterface.data.gateway.City} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-3 mt-2">
				<Label text="State:" className="align-middle" />
			</div>
			<div class="col">
				<Dropdown itemsConstructor="text:Value,value:ID" items={states} bind:selectedValue={$SettingsInterface.data.gateway.state} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-3 mt-2">
				<Label text="Postal Code:" className="align-middle" />
			</div>
			<div class="col">
				<Input type="text" bind:value={$SettingsInterface.data.gateway.PostalCode} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-3 mt-2">
				<Label text="Phone:" className="align-middle" />
			</div>
			<div class="col">
				<Input type="text" bind:value={$SettingsInterface.data.gateway.Phone} />
			</div>
		</div>
	</ModalHandler>
{/if}

{#if $SettingsInterface.gateway.authenticate}
	<AuthCheck bind:open={$SettingsInterface.gateway.authenticate} bind:data={$SettingsInterface.gateway.authentication} on:submit={() => coreSettings.generateMerchantAPI(true)} />
{/if}
