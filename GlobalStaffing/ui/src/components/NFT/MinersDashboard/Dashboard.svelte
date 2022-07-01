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
	import { DashboardInterface, Dashboard, powerType } from './services';
	import { menus } from '../../../services/utilities/stores';
	import PageTitle from '../../PageTitle.svelte';
	import { delegate } from 'tippy.js';
	import { fly } from 'svelte/transition';
	import { device } from '../../../services/utilities/general';
	import Data from '../../../services/utilities/data';
	import { ActivityLoader } from '../../../services/loaders';
	import { FormatString } from '../../../services/utilities/format';
	import AuthCheck from '../../modals/AuthCheck.svelte';
	import { bind } from 'svelte/internal';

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

	const gridStatusColors = (min, max, value, lowerBetter = false) => {
		let percentage = Math.round(((value - min) * 100) / (max - min));
		if (isNaN(percentage)) {
			percentage = 0;
		} else if (percentage < 0) {
			percentage = -1;
		} else if (percentage > 100) {
			percentage = 100;
		}
		let obj = {
			0: '#ffa2a2',
			1: '#ffe1ad',
			2: '#ffeca9',
			3: '#fff6ac',
			4: '#f8fda8',
			5: '#edfeb8',
			6: '#c0fac2',
		};
		if (lowerBetter == true) {
			obj = {
				0: '#c0fac2',
				1: '#edfeb8',
				2: '#f8fda8',
				3: '#fff6ac',
				4: '#ffeca9',
				5: '#ffe1ad',
				6: '#ffa2a2',
			};
		}

		let returnColor = '';
		if (percentage < 0 || (lowerBetter && percentage <= 0)) {
			returnColor = obj[0];
		} else if (percentage >= 0 && percentage < 25) {
			returnColor = obj[1];
		} else if (percentage > 25 && percentage < 35) {
			returnColor = obj[2];
		} else if (percentage > 35 && percentage < 50) {
			returnColor = obj[3];
		} else if (percentage > 50 && percentage < 65) {
			returnColor = obj[4];
		} else if (percentage > 65 && percentage < 90) {
			returnColor = obj[5];
		} else if (percentage > 90) {
			returnColor = obj[6];
		}
		return returnColor;
	};
</script>

<!-- <div id="w_pt_btns">
	{#if $menus['Transfer Funds']}
		<Button text="Issue Credit" size="lg" className="btn-glow btn-w2" onClick={() => core.issueNewCredit()} />
	{/if}
</div> -->

<div class="container mb-5">
	{#if mounted}
		<div id="bbMinersStatsSearch" class="d-flex {$device.desktop ? 'flex-row gap-1' : 'flex-column gap-2'}  bg-white ss p-3 b-r mt-3 mb-4">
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
								{ text: 'Online', value: 5 },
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
						<Daterange
							label="Date Range"
							preset="last 30 days"
							bind:startDate={$DashboardInterface.getNFTLocationHeatmap.payLoad.fromDt}
							bind:endDate={$DashboardInterface.getNFTLocationHeatmap.payLoad.toDt} />
					</div>
				</div>
				<div class="d-flex align-items-end justify-content-end">
					<Button text="Show" size="lg" className={$device.desktop ? '' : 'flex-1'} validate="bbReport" on:submit={() => core.getStats()} />
				</div>
			{/if}
		</div>

		{#if $DashboardInterface.getNFTLocations.selectedLocation}
			<div class="row g-3 mb-4">
				<div class="col-3">
					<div class="d-flex flex-column gap-1 p-3 b-r bg-white ss">
						<h6>Assets</h6>
						<PieMinimal
							colorASuccess
							colorBDanger
							className="AlignCenter mb-2"
							total={$DashboardInterface.getNFTLocations.selectedLocation.totalUnits}
							categories={['Assets']}
							width={135}
							height={135}
							series={[
								{ name: 'Online', data: $DashboardInterface.getNFTLocations.selectedLocation.online },
								{ name: 'Offline', data: $DashboardInterface.getNFTLocations.selectedLocation.offline },
							]} />
						<div>
							<span class="db"><span class="text-muted">Installed: </span><b>{$DashboardInterface.getNFTLocations.selectedLocation.totalUnits}</b></span>
							<span class="db"><span class="text-muted">Online: </span><b class="text-success">{$DashboardInterface.getNFTLocations.selectedLocation.online}</b></span>
							<span class="db"><span class="text-muted">Offline: </span><b class="text-danger">{$DashboardInterface.getNFTLocations.selectedLocation.offline}</b></span>
						</div>
					</div>
				</div>

				<div class="col-3 d-flex flex-column flex-stretch gap-3">
					<div class="d-flex flex-column gap-1 p-3 b-r bg-white ss align-items-center justify-content-center flex-1">
						<span class="text-center t-6" style="font-size:35px;">{$DashboardInterface.getNFTLocations.selectedLocation.repair}</span>
						<span class="fs110 text-muted text-center">In Repair</span>
					</div>
					<div class="d-flex flex-column gap-1 p-3 b-r bg-white ss align-items-center justify-content-center flex-1">
						<span class="text-center t-6" style="font-size:35px;">{$DashboardInterface.getNFTLocations.selectedLocation.hostingSpaces}</span>
						<span class="fs110 text-muted text-center">Hosting Spaces</span>
					</div>
				</div>

				<div class="col-6 d-flex flex-column">
					<div class="d-flex flex-column gap-1 p-3 b-r bg-white ss  flex-1">
						<h6>Location Information</h6>
						<span class="db"><span class="text-muted">Name: </span><b>{$DashboardInterface.getNFTLocations.selectedLocation.name}</b></span>
						<span class="db"
							><span class="text-muted">Country/State: </span><b
								>{$DashboardInterface.getNFTLocations.selectedLocation.country}
								{$DashboardInterface.getNFTLocations.selectedLocation.state ? ' / ' + $DashboardInterface.getNFTLocations.selectedLocation.state : ''}</b
							></span>
						<span class="db"><span class="text-muted">Average Cost: </span><b>{$DashboardInterface.getNFTLocations.selectedLocation.avgCost}</b></span>
						<span class="db"><span class="text-muted">Power Type: </span><b>{powerType($DashboardInterface.getNFTLocations.selectedLocation.powerType)}</b></span>
					</div>
				</div>
			</div>
		{/if}
		{#if $DashboardInterface.getNFTLocationHeatmap.response}
			{#each $DashboardInterface.getNFTLocationHeatmap.response as pod}
				<h5>Pod {pod.name}</h5>

				{#each pod.data as isle, i}
					<span class="db t-6 fs110 mb-2">Aisle {isle.name}</span>
					<DataGrid
						className="w_dsb_podtbl"
						componentClass="tlf"
						allowHorizontalScroll
						dynamicHeaders={Array(isle.binPerShelfCount > 21 ? isle.binPerShelfCount + 1 : 22)
							.fill(isle.binPerShelfCount > 21 ? isle.binPerShelfCount + 1 : 22)
							.map((i, index) => (i = { text: index == 0 ? '' : String(isle.allBinNames[index - 1] ? isle.allBinNames[index - 1] : '') }))}
						thClass="text-center p0">
						{#each Array(isle.shelfCount) as shelf, si}
							<div class="g-r p0" style="width:calc(100% / 28)">
								<div class="g-c  p0 text-center align-vm" style="height:40px; background: var(--table-th-bg);color: var(--table-th-text-color);" data-tip="Shelf {si + 1}">
									{isle.allShelfNames[si]}
								</div>
								{#each Array(isle.binPerShelfCount > 21 ? isle.binPerShelfCount : 21) as bin, bi}
									{#if isle.data[isle.allShelfNames[si]][isle.allBinNames[bi]]}
										<div
											data-tip={isle.data[isle.allShelfNames[si]][isle.allBinNames[bi]].value ? isle.data[isle.allShelfNames[si]][isle.allBinNames[bi]].value : undefined}
											class="g-c fs80 bl-1 p-1 text-center align-vm overflow-h"
											style={isle.data[isle.allShelfNames[si]][isle.allBinNames[bi]].empty
												? ''
												: `background-color:${gridStatusColors(
														isle.binMinValue,
														isle.binMaxValue,
														isle.data[isle.allShelfNames[si]][isle.allBinNames[bi]].value,
														isle.lowerBetter
												  )}`}>
											{#if !isle.data[isle.allShelfNames[si]][isle.allBinNames[bi]].empty}
												{isle.data[isle.allShelfNames[si]][isle.allBinNames[bi]].value}
											{/if}
										</div>
									{:else}
										<div class="g-c text-center align-vm bl-1 p-1" style="width:calc(100% / 28)" />
									{/if}
								{/each}

								<!-- {#each Array(isle.binPerShelfCount > 21 ? isle.binPerShelfCount + 1 : 22) as bin, bi}
										{#if bi + 1 >= isle.binStart}
											<div class="g-c text-center align-vm bl-1 p-1" style="width:calc(100% / 28)" />
										{/if}
									{/each} -->
							</div>
						{/each}
					</DataGrid>
				{/each}

				<!-- {#each podGroup.data as pod, i}
					<div class="d-flex flex-column gap-1 bg-white b-r ss p-3">
						{#each pod.data as shelf, si}
							<div class="d-flex flex-1">
								<div class="d-flex me-4 text-muted-light align-items-center">
									{si + 1}
								</div>
								{#each shelf.data as bin, bi}
									<div class="d-flex flex-column flex-1">
										{#if si == 0}
											<div class="p-a">
												{bi + 1}
											</div>
										{/if}
										<div class="d-flex flex-1">
											{bin.name}
										</div>
									</div>
								{/each}
							</div>
						{/each}
					</div>
				{/each} -->
			{/each}

			{#if Array.isArray($DashboardInterface.getNFTLocationHeatmap.response) && !$DashboardInterface.getNFTLocationHeatmap.response.length}
				<h5 class="AlignCenter my-5">No Data</h5>
			{/if}
		{:else}
			<h5 class="AlignCenter my-5">No Data</h5>
		{/if}
	{:else}
		<ActivityLoader />
	{/if}
</div>

<style>
	:global(.w_dsb_podtbl .g-h > .g-c) {
		width: 50px;
	}
</style>
