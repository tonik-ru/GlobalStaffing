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
	});
</script>

<!-- <div id="w_pt_btns">
	{#if $menus['Transfer Funds']}
		<Button text="Issue Credit" size="lg" className="btn-glow btn-w2" onClick={() => core.issueNewCredit()} />
	{/if}
</div> -->

<div class="container">
	{#if mounted}
		<h6 class="mb-3">Locations</h6>
		{#if $DashboardInterface.getNFTLocations.response}
			<div class="row">
				<div class="col-3">
					<Dropdown
						items={$DashboardInterface.getNFTLocations.response}
						allowInitialRun
						itemsConstructor="text:name,value:id"
						bind:selectedValue={$DashboardInterface.getNFTLocationHeatmap.payLoad.locationID}
						on:select={() => core.getNFTLocationHeatmap()} />
				</div>
				<div class="col-3">
					<Daterange bind:startDate={$DashboardInterface.getNFTLocationHeatmap.payLoad.fromDt} bind:endDate={$DashboardInterface.getNFTLocationHeatmap.payLoad.toDt} />
				</div>
			</div>
		{/if}
	{:else}
		<ActivityLoader />
	{/if}
</div>

<style>
</style>
