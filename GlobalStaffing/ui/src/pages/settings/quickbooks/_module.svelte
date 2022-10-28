<script lang="ts">
	import { Tabs } from '../../../services/elements';
	import { goto, activeRoute } from '@roxi/routify';

	let activeComponent = $activeRoute.fragments.pop().node.name;
	let activePath;

	const handleTabNav = () => {
		$goto(activePath);
	};
</script>

<div class="bg-white shadow-ticket msn">
	<h4 class="p-4">Accounting Information</h4>

	<Tabs
		sub
		full={false}
		tabs={[
			{ name: 'Billing', path: './billing', title: 'Billing' },
			{ name: 'QuickBooks', path: './quickbooks', title: 'QuickBooks', icon: 'payees' },
		]}
		bind:activePath
		bind:activeComponent
		on:select={handleTabNav}
	/>

	<div class="px-2 px-md-4 pb-4">
		<slot options={{ noScroll: true }} />
	</div>

	<!-- {#if $SettingsInterface.states.saveSuccess}
			<ModalHandler title="Success" type="success" bind:open={$SettingsInterface.states.saveSuccess} />
		{/if} -->
</div>
