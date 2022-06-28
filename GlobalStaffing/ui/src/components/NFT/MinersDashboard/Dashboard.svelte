<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import {
		SvgIcon,
		Modal,
		Dropzone,
		Checkbox,
		CheckboxBasic,
		Input,
		ChartsMinimal,
		Charts,
		ToggleButton,
		Daterange,
		Dropdown,
		Label,
		Button,
		ImageGallery,
		VirtualList,
		DataGrid,
		Search,
		ColorSelector,
		TextArea,
		Link,
		ToggleSwitch,
		Tabs,
		PieMinimal,
	} from '../../../services/elements';
	import { DashboardInterface, Dashboard } from './services';
	import { menus } from '../../../services/utilities/stores';
	import PageTitle from '../../PageTitle.svelte';
	import { delegate } from 'tippy.js';
	import { fly } from 'svelte/transition';
	import { device } from '../../../services/utilities/general';
	import Data from '../../../services/utilities/data';
	import { ActivityLoader } from '../../../services/loaders';
	import { FormatString } from '../../../services/utilities/format';
	import AuthCheck from '../../modals/AuthCheck.svelte';

	let mounted = false;
	const core = new Dashboard();

	onMount(async () => {
		//temp move buttons until router. Use router layout when ready
		// let btns = document.getElementById('w_pt_btns');
		// let pageTitleSlot = document.getElementById('pt_btnSlot');
		// if (btns && pageTitleSlot) {
		// 	pageTitleSlot.appendChild(btns);
		// }

		await core.getNFTLocations();

		mounted = true;
		await core.getNFTLocationHeatmap();
	});
</script>

<!-- <div id="w_pt_btns">
	{#if $menus['Transfer Funds']}
		<Button text="Issue Credit" size="lg" className="btn-glow btn-w2" onClick={() => core.issueNewCredit()} />
	{/if}
</div> -->

<div class="container">
	{#if mounted}
		<div id="bbMinersStatsSearch" class="d-flex {$device.desktop ? 'flex-row gap-1' : 'flex-column gap-2'}  bg-white ss p-3 b-r mt-3">
			{#if $DashboardInterface.getNFTLocations.response}
				<div class="flex-1 row g-3">
					<div class="col-12 col-md-3">
						<Dropdown
							label="Type"
							items={[
								{ text: 'Hash-rate', value: 1 },
								{ text: 'Uptime', value: 2 },
								{ text: 'Interruptions', value: 3 },
								{ text: 'Tickets', value: 4 },
							]}
							bind:selectedValue={$DashboardInterface.getNFTLocationHeatmap.payLoad.reportID} />
					</div>

					<div class="col-12 col-md-3">
						<Dropdown
							label="Location"
							items={$DashboardInterface.getNFTLocations.response}
							itemsConstructor="text:name,value:id"
							bind:selectedValue={$DashboardInterface.getNFTLocationHeatmap.payLoad.locationID} />
					</div>

					<div class="col-12 col-md-3">
						<Daterange label="Date Range" bind:startDate={$DashboardInterface.getNFTLocationHeatmap.payLoad.fromDt} bind:endDate={$DashboardInterface.getNFTLocationHeatmap.payLoad.toDt} />
					</div>
				</div>
				<div class="d-flex align-items-end justify-content-end">
					<Button text="Show" size="lg" className={$device.desktop ? '' : 'flex-1'} validate="bbReport" on:submit={() => core.getStats()} />
				</div>
			{/if}
		</div>

		{#if $DashboardInterface.getNFTLocations.selectedLocation}
			<div class="d-flex flex-column gap-1 p-3 b-r bg-white ss ">
				<h6>Assets</h6>
				<PieMinimal
					total={$DashboardInterface.getNFTLocations.selectedLocation.totalUnits}
					categories={['Assets']}
					width={120}
					height={120}
					series={[
						{ name: 'Online', data: $DashboardInterface.getNFTLocations.selectedLocation.online },
						{ name: 'Offline', data: $DashboardInterface.getNFTLocations.selectedLocation.offline },
					]} />
				<div>
					<span class="db">Installed: {$DashboardInterface.getNFTLocations.selectedLocation.totalUnits}</span>
					<span class="db">Online: {$DashboardInterface.getNFTLocations.selectedLocation.online}</span>
					<span class="db">Offline: {$DashboardInterface.getNFTLocations.selectedLocation.offline}</span>
				</div>
			</div>
		{/if}
	{:else}
		<ActivityLoader />
	{/if}
</div>

<style>
</style>
