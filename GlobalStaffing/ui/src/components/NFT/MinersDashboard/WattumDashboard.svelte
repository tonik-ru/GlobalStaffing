<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { Tabs } from '../../../services/elements';
	import PageTitle from '../../PageTitle.svelte';
	import MinersDashboard from './MinersDashboard.svelte';
	import { menus } from '../../../services/utilities/stores';
	import Credits from './Credits.svelte';

	let tab;
</script>

<PageTitle title="Wattum Dashboard">
	<svelte:fragment slot="button" />
	<svelte:fragment slot="tabs">
		<Tabs
			full={false}
			bind:activeComponent={tab}
			preselect
			tabs={[
				{ title: 'Workers', name: 'Workers' },
				{ title: 'Credits', name: 'Credits', disabled: !$menus['Transaction'] },
			]} />
	</svelte:fragment>
</PageTitle>

{#if tab == 'Workers'}
	<MinersDashboard />
{:else if tab == 'Credits'}
	<Credits />
{/if}
