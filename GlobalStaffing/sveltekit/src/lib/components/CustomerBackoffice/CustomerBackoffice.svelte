<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { CustomerAccountsServices, CustomerAccountsStore, CustomerAccountsData } from './services';
	import Input from '$lib/components/elements/Input.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import GridVirtualUnframed from '$components/elements/DataGrid/GridVirtualUnframed.svelte';
	import { eActiveStatus } from '$services/misc/types';
	import SideModal from '$components/elements/SideModal.svelte';
	import ToggleButton from '$components/elements/ToggleButton.svelte';
	import CheckboxBasic from '$components/elements/CheckboxBasic.svelte';
	import Checkbox from '$components/elements/Checkbox.svelte';
	import ToggleSwitch from '$components/elements/ToggleSwitch.svelte';
	import Dropdown from '$components/elements/Dropdown.svelte';

	const services = new CustomerAccountsServices();
	const data = new CustomerAccountsData();
	onMount(async () => {
		const data = await services.loadCustomerAccounts();
		console.log(data);
	});

	onDestroy(() => {
		services.clearCustomerDetails();
	});

	const handleDetails = (item: Customers.CustomerViewCompliance) => {
		services.openCustomer(item);
	};
</script>

<div class="bg-frame ss b-r b-1 b-light mb-3 flex flex-row items-end justify-between gap-6 p-3">
	<div class="w-full! flex items-end justify-start gap-2">
		<Input label="Name" size="sm" className="w25" bind:value={$CustomerAccountsStore.filters.name} />
		<Input label="Tag" size="sm" className="w25" bind:value={$CustomerAccountsStore.filters.tag} />
	</div>

	<Button text="Search" size="sm btn-w2" onClick={() => services.loadCustomerAccounts()} />
</div>

<GridVirtualUnframed
	itemRowClassName="fs85"
	items={$CustomerAccountsStore.customers}
	showActionsColumn={false}
	headerItems={data.customersGridHeaders}
	itemHeight={30}
	noDataMessage="No customers found"
	rowClick={(item) => handleDetails(item)}
>
	<div slot="customCell" let:item let:header>
		{#if header?.customCellID === 'activeStatus'}
			<span class:text-danger={item.activeStatus === eActiveStatus.Locked} class:text-warning={item.activeStatus === eActiveStatus.ViewOnly}>
				{eActiveStatus[item.activeStatus] || 'Unknown'}
			</span>
		{/if}
	</div>
</GridVirtualUnframed>

{#if $CustomerAccountsStore.openCustomer}
	<SideModal bind:open={$CustomerAccountsStore.openCustomer} title="Customer Details" on:close={() => services.clearCustomerDetails()} on:submit={() => services.saveCustomers()}>
		{#if $CustomerAccountsStore.customer}
			<div class="flex flex-col gap-2">
				<Input label="Name" size="sm" bind:value={$CustomerAccountsStore.customer.name} />
				<Input label="Fee Replenish Min" format="currency" size="sm" bind:valueUnmasked={$CustomerAccountsStore.customer.feeReplenishMin} />
				<Input label="Fee Exchange Spread" size="sm" bind:valueUnmasked={$CustomerAccountsStore.customer.feeExchangeSpread} format="%" />
				<!-- <Input label="Active Status" size="sm" bind:value={$CustomerAccountsStore.customer.activeStatus} /> -->
				<ToggleButton
					label="Active Status"
					size="sm"
					className="mb-1"
					items={[
						{ text: 'Active', value: eActiveStatus.Active },
						{ text: 'Locked', value: eActiveStatus.Locked },
						{ text: 'View Only', value: eActiveStatus.ViewOnly }
					]}
					bind:selectedValue={$CustomerAccountsStore.customer.activeStatus}
				/>
				<!-- <Input label="Allow System Exchange" size="sm" bind:value={$CustomerAccountsStore.customer.allowSystemExchange} /> -->
				<ToggleSwitch label="Allow System Exchange" size="sm" bind:checked={$CustomerAccountsStore.customer.allowSystemExchange} />
				<ToggleSwitch label="Allow Gas Replenish" size="sm" bind:checked={$CustomerAccountsStore.customer.allowGasReplenish} />
				<ToggleSwitch label="Allow Hot Wallet" size="sm" bind:checked={$CustomerAccountsStore.customer.allowHotWallet} />
				<ToggleSwitch label="Allow Reserve" size="sm" bind:checked={$CustomerAccountsStore.customer.allowReserve} />
				<Input label="Tag" size="sm" bind:value={$CustomerAccountsStore.customer.tag} />
				<Dropdown
					label="Tier"
					size="sm"
					bind:selectedValue={$CustomerAccountsStore.customer.tierID}
					items={[
						{ text: 'Tier 1 - Single:100 / Daily:100 / Annual:500', value: 1 },
						{ text: 'Tier 2 - Single:1.000 / Daily:1.000 / Annual:10.000', value: 2 },
						{ text: 'Tier 3 - Single:10.000 / Daily:10.000 / Annual:500.000', value: 3 },
						{ text: 'Tier 4 - Daily:100.000 / Annual:5.000.000', value: 4 },
						{ text: 'Tier 5 - Annual:10.000.000', value: 5 }
					]}
				/>
				<Input label="Theme Name" disabled size="sm" bind:value={$CustomerAccountsStore.customer.themeName} />
				<Input label="Reserve Name" disabled size="sm" bind:value={$CustomerAccountsStore.customer.reserveName} />
				<Input label="Master Username" disabled size="sm" bind:value={$CustomerAccountsStore.customer.masterUsername} />
			</div>
		{/if}
	</SideModal>
{/if}
