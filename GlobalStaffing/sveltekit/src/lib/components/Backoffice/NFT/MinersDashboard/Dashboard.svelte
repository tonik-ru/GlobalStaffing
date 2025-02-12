<script lang="ts">
	import { onMount } from 'svelte';
	import Daterange from '$lib/components/elements/Daterange.svelte';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import Grid from '$lib/components/elements/DataGrid/Grid.svelte';
	import { DashboardInterface, Dashboard, powerType } from './services';
	import { device } from '$lib/services/utilities/general';
	import { ActivityLoader } from '$lib/services/loaders';

	let mounted = false;
	const core = new Dashboard();

	let obj = {
		1: '#ffa2a2',
		2: '#ffc0ad',
		3: '#ffd4ad',
		4: '#ffd4ad',
		5: '#ffeca9',
		6: '#fff6ac',
		7: '#f8fda8',
		8: '#edfeb8',
		9: '#ddfac0',
		10: '#c0fac2'
	};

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

	const gridStatusColors = (level: keyof typeof obj) => {
		return obj[level];
	};
</script>

{#if mounted}
	<div id="bbMinersStatsSearch" class="d-flex {$device.desktop ? 'flex-row gap-1' : 'flex-column gap-2'}  bg-lightgrey p-3 b-r mt-3 mb-4">
		{#if $DashboardInterface.getNFTLocations.response}
			<div class="flex-1 row g-3">
				<div class="col-12 col-lg-3">
					<Dropdown
						label="Type"
						items={[
							{ text: 'Hash-rate', value: 1 },
							{ text: 'Uptime', value: 2 },
							{ text: 'Interruptions', value: 3 },
							{ text: 'Tickets', value: 4 },
							{ text: 'Online', value: 5 }
						]}
						bind:selectedValue={$DashboardInterface.getNFTLocationHeatmap.payLoad.reportID}
					/>
				</div>

				<div class="col-12 col-lg-3">
					<Dropdown
						label="Location"
						items={$DashboardInterface.getNFTLocations.response}
						itemsConstructor="text:name,value:id"
						bind:selectedValue={$DashboardInterface.getNFTLocationHeatmap.payLoad.locationID}
					/>
				</div>

				<div class="col-12 col-lg-3">
					<Daterange
						label="Date Range"
						preset="last 30 days"
						bind:startDate={$DashboardInterface.getNFTLocationHeatmap.payLoad.fromDt}
						bind:endDate={$DashboardInterface.getNFTLocationHeatmap.payLoad.toDt}
					/>
				</div>
			</div>
			<div class="d-flex ai-e jc-e">
				<Button text="Show" size="lg" className="{$device.desktop ? '' : 'flex-1'} btn-w1" validate="bbReport" on:submit={() => core.getStats()} />
			</div>
		{/if}
	</div>

	{#if $DashboardInterface.getNFTLocations.selectedLocation}
		<div class="row g-3 mb-4">
			<div class="col-lg-3 col-12">
				<div class="d-flex flex-column gap-1 p-3 b-r bg-lightgrey">
					<h6>Assets</h6>
					<!-- <PieMinimal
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
							]}
						/> -->
					<!-- yangqs -->
					<div class="d-flex gap-2 flex-column">
						<span class="db">
							<span class="text-muted">Installed:</span>
							<b>{$DashboardInterface.getNFTLocations.selectedLocation.totalUnits}</b>
						</span>
						<span class="db">
							<span class="text-muted">Online:</span>
							<b class="text-success">{$DashboardInterface.getNFTLocations.selectedLocation.online}</b>
						</span>
						<span class="db">
							<span class="text-muted">Offline:</span>
							<b class="text-danger">{$DashboardInterface.getNFTLocations.selectedLocation.offline}</b>
						</span>
					</div>
				</div>
			</div>

			<div class="col-12 col-lg-3 d-flex {!$device.desktop ? 'flex-row' : 'flex-column'} flex-stretch gap-3">
				<div class="d-flex flex-column gap-1 p-3 b-r bg-lightgrey ai-c jc-c flex-1">
					<span class="text-center t-6" style="font-size:35px;">{$DashboardInterface.getNFTLocations.selectedLocation.repair}</span>
					<span class="fs110 text-muted text-center">In Repair</span>
				</div>
				<div class="d-flex flex-column gap-1 p-3 b-r bg-lightgrey ai-c jc-c flex-1">
					<span class="text-center t-6" style="font-size:35px;">{$DashboardInterface.getNFTLocations.selectedLocation.hostingSpaces}</span>
					<span class="fs110 text-muted text-center">Hosting Spaces</span>
				</div>
			</div>

			<div class="col-12 col-lg-6 d-flex flex-column">
				<div class="d-flex flex-column gap-1 p-3 b-r bg-lightgrey flex-1">
					<h6>Location Information</h6>
					<span class="db">
						<span class="text-muted">Name:</span>
						<b>{$DashboardInterface.getNFTLocations.selectedLocation.name}</b>
					</span>
					<span class="db">
						<span class="text-muted">Country/State:</span>
						<b>
							{$DashboardInterface.getNFTLocations.selectedLocation.country}
							{$DashboardInterface.getNFTLocations.selectedLocation.state ? ' / ' + $DashboardInterface.getNFTLocations.selectedLocation.state : ''}
						</b>
					</span>
					<span class="db">
						<span class="text-muted">Average Cost:</span>
						<b>{$DashboardInterface.getNFTLocations.selectedLocation.avgCost}</b>
					</span>
					<span class="db">
						<span class="text-muted">Power Type:</span>
						<b>{powerType($DashboardInterface.getNFTLocations.selectedLocation.powerType)}</b>
					</span>
					{#if $DashboardInterface.getNFTLocations.selectedLocation.basePriceMarketPairID}
						<span class="db">
							<span class="text-muted">Base Price:</span>
							<b>~$DashboardInterface.getNFTLocations.selectedLocation.basePriceMarketPairID</b>
						</span>
					{/if}
				</div>
			</div>
		</div>
	{/if}
	{#if $DashboardInterface.getNFTLocationHeatmap.response}
		{#each $DashboardInterface.getNFTLocationHeatmap.response as pod}
			<h5>Pod {pod.name}</h5>

			{#each pod.data as isle, i}
				<span class="db t-6 fs110 mb-2">Aisle {isle.name}</span>
				<Grid
					mobileFlex={false}
					className="w_dsb_podtbl"
					componentClass="tlf"
					allowHorizontalScroll
					dynamicHeaders={Array(isle.binPerShelfCount > 21 ? isle.binPerShelfCount + 1 : 22)
						.fill(isle.binPerShelfCount > 21 ? isle.binPerShelfCount + 1 : 22)
						.map((i, index) => (i = { text: index == 0 ? '' : String(isle.allBinNames[index - 1] ? isle.allBinNames[index - 1] : '') }))}
					thClass="text-center p0"
				>
					{#each Array(isle.shelfCount) as shelf, si}
						<div class="g-r p0">
							<div class="g-c p0 text-center align-vm" style="height:40px; background: var(--table-th-bg);color: var(--table-th-text-color);" data-tip="Shelf {si + 1}">
								{isle.allShelfNames[si]}
							</div>
							{#each Array(isle.binPerShelfCount > 21 ? isle.binPerShelfCount : 21) as bin, bi}
								{#if isle.data[isle.allShelfNames[si]][isle.allBinNames[bi]]}
									<div
										data-tip="Address {isle.data[isle.allShelfNames[si]][isle.allBinNames[bi]].address}"
										class="g-c fs80 bl-1 p-1 text-center align-vm overflow-h"
										style={isle.data[isle.allShelfNames[si]][isle.allBinNames[bi]].empty ? '' : `background-color:${gridStatusColors(isle.data[isle.allShelfNames[si]][isle.allBinNames[bi]].level)}`}
									>
										{#if !isle.data[isle.allShelfNames[si]][isle.allBinNames[bi]].empty}
											{isle.data[isle.allShelfNames[si]][isle.allBinNames[bi]].value}
										{/if}
									</div>
								{:else}
									<div class="g-c text-center align-vm bl-1 p-1" />
								{/if}
							{/each}

							<!-- {#each Array(isle.binPerShelfCount > 21 ? isle.binPerShelfCount + 1 : 22) as bin, bi}
										{#if bi + 1 >= isle.binStart}
											<div class="g-c text-center align-vm bl-1 p-1" style="width:calc(100% / 28)" />
										{/if}
									{/each} -->
						</div>
					{/each}
				</Grid>
			{/each}

			<!-- {#each podGroup.data as pod, i}
					<div class="d-flex flex-column gap-1 bg-white b-r ss p-3">
						{#each pod.data as shelf, si}
							<div class="d-flex flex-1">
								<div class="d-flex me-4 text-muted-light ai-c">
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

<style>
	:global(.w_dsb_podtbl .g-h > .g-c) {
		width: 50px;
	}

	@media (max-width: 767px), only screen and (max-width: 991px) and (orientation: landscape) {
		:global(.w_dsb_podtbl .g-h > .g-c) {
			width: 40px;
		}
	}
</style>
