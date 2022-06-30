<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { Tabs } from '../../../services/elements';
	import PageTitle from '../../PageTitle.svelte';
	import { menus } from '../../../services/utilities/stores';
	import Workers from './Workers.svelte';
	import Credits from './Credits.svelte';
	import Dashboard from './Dashboard.svelte';
	import { URLParams } from '../../../services/utilities/general';

	let tab;
	let _URLParams = new URLParams();

	onMount(async () => {
		let param = _URLParams.getParam('t');
		if (param) {
			if (param.toLowerCase() == 'workers') {
				tab = 'Workers';
			} else if (param.toLowerCase() == 'credits') {
				tab = 'Credits';
			} else {
				tab = 'Dashboard';
			}
		} else {
			tab = 'Dashboard';
		}
	});

	const setParam = async () => {
		_URLParams.deleteAll();
		_URLParams.set('t', tab);
		_URLParams.push();
	};
</script>

<PageTitle title="Wattum Dashboard">
	<svelte:fragment slot="button" />
	<svelte:fragment slot="tabs">
		<Tabs
			full={false}
			bind:activeComponent={tab}
			preselect
			tabs={[
				{ title: 'Dashboard', name: 'Dashboard' },
				{ title: 'Workers', name: 'Workers' },
				{ title: 'Credits', name: 'Credits', disabled: !$menus['Transaction'] },
			]}
			on:select={setParam} />
	</svelte:fragment>
</PageTitle>

{#if tab == 'Dashboard'}
	<Dashboard />
{:else if tab == 'Workers'}
	<Workers />
{:else if tab == 'Credits'}
	<Credits />
{/if}
