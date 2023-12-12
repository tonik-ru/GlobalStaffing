<script lang="ts">
	import type { PageData } from './$types';
	import { Input, Button } from '$lib/services/elements';
	import { Backoffice, BackofficeSuperUser } from '$lib/components/Backoffice/services';
	import { onMount } from 'svelte';

	export let data: PageData;

	const backoffice = new Backoffice();

	let isMounted = false;
	onMount(async () => {
		isMounted = true;
	});
</script>

<!-- <Transactions /> -->
{#if isMounted && $BackofficeSuperUser.newCustomer}
	<div class="row g-3 mb-4 maxW50 mmaxW100" id="newCustomer">
		<div class="col-12">
			<Input label="Name" required bind:value={$BackofficeSuperUser.newCustomer.Name} />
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
