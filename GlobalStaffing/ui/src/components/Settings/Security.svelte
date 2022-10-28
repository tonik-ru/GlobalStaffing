<script>
	import { Button, Tabs } from '../../services/elements';
	import Access from './Security/Access.svelte';
	import Activity from './Security/Activity.svelte';
	import Devices from './Security/Devices.svelte';
	import Verification from './Security/Verification.svelte';
	import History from './Security/History.svelte';
	import Approval from './Security/Approvals.svelte';
	import { accountInformation } from '../../services/utilities/stores';
	import { onMount } from 'svelte';
	import { RecurringModals } from '../modals/recurringModals';

	const recurringModals = new RecurringModals();

	export let activeComponent = 'Access';

	let tabs = ['Access', 'Verification', 'Devices', 'Activity', 'Approval'];

	onMount(async () => {
		if (!$accountInformation.isMasterUser && activeComponent == 'Approval') {
			await recurringModals.noPermissions('Approval');
			activeComponent = 'Access';
		}
		if (!tabs.includes(activeComponent)) {
			activeComponent = 'Access';
		}
	});
</script>

<div class="bg-white shadow-ticket msn">
	<h4 class="p-4">Security</h4>

	<Tabs
		sub
		tabs={[
			{ name: 'Access', title: 'Access', icon: 'shield' },
			{ name: 'Verification', title: 'Verification', icon: 'payees' },
			// { name: 'History', title: 'History', icon: 'commenting-o' },
			{ name: 'Devices', title: 'Devices', icon: 'invest' },
			{ name: 'Activity', title: 'Activity', icon: 'table' },
			{
				name: 'Approval',
				title: 'Approval',
				icon: 'table',
				visibility: $accountInformation.isMasterUser,
			},
		]}
		on:select
		bind:activeComponent
	/>

	<div class="px-2 px-md-4 pb-4">
		{#if activeComponent == 'Access'}
			<Access />
		{/if}

		{#if activeComponent == 'Verification'}
			<Verification />
		{/if}

		{#if activeComponent == 'History'}
			<History />
		{/if}

		{#if activeComponent == 'Devices'}
			<Devices />
		{/if}

		{#if activeComponent == 'Activity'}
			<Activity />
		{/if}

		{#if activeComponent == 'Approval'}
			<Approval />
		{/if}
	</div>
</div>
