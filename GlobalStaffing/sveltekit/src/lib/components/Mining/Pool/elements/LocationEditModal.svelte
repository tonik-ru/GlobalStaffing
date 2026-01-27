<script lang="ts">
	import { onMount } from 'svelte';
	import { getCountries, getStates } from '$lib/services/misc/getCountriesStates';
	import { PoolAllPackagesManageStore, PoolAllPackagesManageService } from '../services';
	import SideModal from '$components/elements/SideModal.svelte';
	import Input from '$components/elements/Input.svelte';
	import Dropdown from '$components/elements/Dropdown.svelte';

	export let idPrefix = 'loc';

	const poolAllPackagesManageService = new PoolAllPackagesManageService();

	let locationCountries: any;
	let locationStates: any;

	const loadCountriesAndStates = async () => {
		if (!locationCountries) {
			locationCountries = await getCountries();
		}
		if ($PoolAllPackagesManageStore.editLocationCountry) {
			locationStates = await getStates($PoolAllPackagesManageStore.editLocationCountry);
		}
	};

	const handleCountrySelect = async () => {
		if (!$PoolAllPackagesManageStore.editLocationCountry) return;
		locationStates = await getStates($PoolAllPackagesManageStore.editLocationCountry);
	};

	const handleClose = () => {
		locationStates = undefined;
	};

	onMount(loadCountriesAndStates);
</script>

{#if $PoolAllPackagesManageStore.editLocationModalOpen}
	<SideModal
		bind:open={$PoolAllPackagesManageStore.editLocationModalOpen}
		title="Edit Location"
		actionText={$PoolAllPackagesManageStore.savingLocation ? 'Saving...' : 'Save'}
		width={450}
		on:submit={() => poolAllPackagesManageService.saveLocation()}
		on:close={handleClose}
	>
		<div class="flex flex-col gap-4">
			<Input
				label="Location Name"
				bind:value={$PoolAllPackagesManageStore.editLocationName}
				placeholder="Enter location name"
			/>

			<Input
				label="Company"
				bind:value={$PoolAllPackagesManageStore.editLocationCompany}
				placeholder="Enter company name"
			/>

			<Input
				label="Contact Name"
				bind:value={$PoolAllPackagesManageStore.editLocationContactName}
				placeholder="Enter contact name"
			/>

			<Input
				label="Phone"
				bind:value={$PoolAllPackagesManageStore.editLocationPhone}
				placeholder="Enter phone number"
			/>

			{#if locationCountries}
				<Dropdown
					id="{idPrefix}_country"
					allowInitialRun
					search
					flags
					addressAutocomplete={{
						addressInputID: `${idPrefix}_address1`,
						postcodeInputID: `${idPrefix}_zip`,
						stateSelectID: `${idPrefix}_state`,
						cityInputID: `${idPrefix}_city`
					}}
					label="Country"
					bind:selectedValue={$PoolAllPackagesManageStore.editLocationCountry}
					placeholder="Choose a country"
					items={locationCountries}
					on:select={handleCountrySelect}
					itemsConstructor="text:name,value:code"
				/>
			{/if}

			<Input
				id="{idPrefix}_address1"
				label="Address 1"
				bind:value={$PoolAllPackagesManageStore.editLocationAddress1}
				placeholder="Enter address"
			/>

			<Input
				label="Address 2"
				bind:value={$PoolAllPackagesManageStore.editLocationAddress2}
				placeholder="Enter address line 2"
			/>

			<Input
				id="{idPrefix}_city"
				label="City"
				bind:value={$PoolAllPackagesManageStore.editLocationCity}
				placeholder="Enter city"
			/>

			{#if locationStates}
				<Dropdown
					id="{idPrefix}_state"
					search
					allowProgrammaticUpdate
					label="State"
					items={locationStates}
					bind:selectedValue={$PoolAllPackagesManageStore.editLocationState}
					placeholder="Choose a state"
					itemsConstructor="text:Value,value:ID"
				/>
			{:else}
				<Input
					label="State"
					bind:value={$PoolAllPackagesManageStore.editLocationState}
					placeholder="Enter state"
				/>
			{/if}

			<Input
				id="{idPrefix}_zip"
				label="Zip"
				bind:value={$PoolAllPackagesManageStore.editLocationZip}
				placeholder="Enter zip code"
			/>
		</div>
	</SideModal>
{/if}
