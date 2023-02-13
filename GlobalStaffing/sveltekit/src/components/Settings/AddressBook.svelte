<script>
	import { Button, Tabs } from '../../services/elements';
	import Recipients from './AddressBook/Recipients.svelte';
	export let activeComponent = 'Recipients';
</script>

<div class="bg-white shadow-ticket msn">
	<h4 class="p-4">Address Book</h4>

	<Tabs
		sub
		full={false}
		tabs={[
			{ name: 'Recipients', title: 'Recipients', icon: 'shield' },
			{ name: 'Profiles', title: 'Profiles', icon: 'payees' },
		]}
		bind:activeComponent
	/>

	<div class="px-2 px-md-4 pb-4">
		{#if activeComponent == 'Recipients'}
			<Recipients />
		{/if}
	</div>
</div>
