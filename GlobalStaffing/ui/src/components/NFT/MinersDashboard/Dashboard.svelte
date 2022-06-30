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
						<span class="db"><span class="text-muted">Power Type: </span><b>{$DashboardInterface.getNFTLocations.selectedLocation.powerType}</b></span>
					</div>
				</div>
			</div>
		{/if}

		{#if $DashboardInterface.getNFTLocationHeatmap.response}
			{#each $DashboardInterface.getNFTLocationHeatmap.response as pod}
				<h5>Pod {pod.name}</h5>

				{#each pod.data as isle, i}
					<span class="db t-6 fs110 mb-2">Isle {i + 1}</span>
					<DataGrid
						componentClass="tlf"
						allowHorizontalScroll={isle.binPerShelfCount > 26}
						dynamicHeaders={[
							{ text: '' },
							{ text: '1' },
							{ text: '2' },
							{ text: '3' },
							{ text: '4' },
							{ text: '5' },
							{ text: '6' },
							{ text: '7' },
							{ text: '8' },
							{ text: '9' },
							{ text: '11' },
							{ text: '12' },
							{ text: '13' },
							{ text: '14' },
							{ text: '15' },
							{ text: '16' },
							{ text: '17' },
							{ text: '18' },
							{ text: '19' },
							{ text: '20' },
							{ text: '21' },
							{ text: '22' },
							{ text: '23' },
							{ text: '24' },
							{ text: '25' },
							{ text: '26' },
							{ text: '27' },
						]}
						thClass="text-center p0">
						{#each Array(isle.shelfCount > 8 ? isle.shelfCount : 8) as shelf, si}
							<div class="g-r p0" style="width:calc(100% / 28)">
								<div class="g-c p0 text-center align-vm" style="height:40px;" data-tip="Shelf {si + 1}">
									{si + 1}
								</div>
								{#if isle.data && isle.data[si + 1]}
									{#each Array(isle.binPerShelfCount > 26 ? isle.binPerShelfCount : 26) as bin, bi}
										{#if isle.data[si + 1] && isle.data[si + 1][bi + 1]}
											<div
												data-tip={isle.data[si + 1][bi + 1].value ? isle.data[si + 1][bi + 1].value : undefined}
												class="g-c fs80 bl-1 p-1 text-center align-vm overflow-h {!isle.data[si + 1][bi + 1].value && !isle.data[si + 1][bi + 1].empty
													? 'bg-danger-light'
													: isle.data[si + 1][bi + 1].empty
													? ''
													: 'bg-success-light'}"
												style="width:calc(100% / 28)">
												{#if !isle.data[si + 1][bi + 1].empty}
													{isle.data[si + 1][bi + 1].value}
												{/if}
											</div>
										{:else}
											<div class="g-c text-center align-vm bl-1 p-1" style="width:calc(100% / 28)" />
										{/if}
										<!-- {#if 1 != 1}
											<div
                                                class="g-c bl-1 p-1 text-center align-vm overflow-h {!shelf.data[bi].value && !shelf.data[bi].empty
                                                    ? 'bg-danger-light'
                                                    : shelf.data[bi].empty
                                                    ? ''
                                                    : 'bg-success-light'}"
                                                style="width:calc(100% / 28)">
                                                {#if !shelf.data[bi].empty}
                                                    {shelf.data[bi].value}
                                                {/if}
                                            </div>
										{:else}
											<div class="g-c text-center align-vm bl-1 p-1" style="width:calc(100% / 28)" />
										{/if} -->
									{/each}
								{:else}
									{#each Array(26) as bin, bi}
										<div class="g-c text-center align-vm bl-1 p-1" style="width:calc(100% / 28)" />
									{/each}
								{/if}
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
</style>
