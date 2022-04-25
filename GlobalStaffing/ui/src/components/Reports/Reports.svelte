<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Dropdown, Dropzone, Input, ToggleSwitch, Tags, Step, Label, Button, ModalHandler, Context, DataGrid } from '../../services/elements';
	import PageTitle from '../PageTitle.svelte';
	import { Reports, ReportsInterface } from './services';
	import { ActivityLoader } from '../../services/loaders';
	import { device } from '../../services/utilities/general';

	const core = new Reports();

	let isMounted = false;
	onMount(async () => {
		await core.init();
		isMounted = true;
	});

	onDestroy(() => {});
</script>

<PageTitle title="Reports">
	<!-- <svelte:fragment slot="button">
		<Button text="Edit Tags" size="lg" className="btn-glow btn-w2" onClick={() => (editTags = !editTags)} />
	</svelte:fragment> -->
</PageTitle>

<div class="container">
	{#if isMounted}
		<div class="col-4">
			<Dropdown
				placeholder="Select Report"
				items={$ReportsInterface.reports.types}
				itemsConstructor="text:name,value:id"
				bind:selectedIndex={$ReportsInterface.reports.buildType}
				on:select={() => core.buildUI()} />
		</div>

		{#if $ReportsInterface.reports.buildUI}
			<div id="bbReport" class="d-flex {$device.desktop ? 'flex-row gap-1' : 'flex-column gap-2'}  bg-white ss p-3 b-r mt-3">
				<div class="flex-1">
					<div class="row g-2">
						{#each $ReportsInterface.reports.buildUI.creterias as criteria}
							<div class="reports_cols col-md-3 col-12 d-flex">
								{#if criteria.dataType == 1}
									<Input label={criteria.name} required={criteria.required} bind:value={criteria.value} />
								{:else if criteria.dataType == 2}
									m
								{:else if criteria.dataType == 3}
									<Input label={criteria.name} type="date" required={criteria.required} bind:value={criteria.value} />
								{:else if criteria.dataType == 4}
									<Dropdown
										search
										label={criteria.name}
										required={criteria.required}
										items={criteria.dataValues}
										placeholder="Select {criteria.name}"
										itemsConstructor="text:Value,value:ID"
										bind:selectedValue={criteria.value} />
								{:else if criteria.dataType == 5}
									m
								{:else if criteria.dataType == 6}
									<div class="d-flex flex-column">
										<Label text={criteria.name} />
										<div class="my-auto">
											<ToggleSwitch bind:value={criteria.value} />
										</div>
									</div>
								{/if}
							</div>
						{/each}
					</div>
				</div>
				<div class=" d-flex align-items-end justify-content-end gap-1" style="min-width:210px">
					<Dropdown
						className="wfc"
						bind:selectedValue={$ReportsInterface.reports.generateType}
						items={[
							{ text: 'CSV', value: 3 },
							{ text: 'PDF', value: 2 },
							{ text: 'Tab', value: 4 },
							{ text: 'Raw Data', value: 1 },
							{ text: 'Excel', value: 5 },
						]} />
					<Button text="Generate" size="lg" className={$device.desktop ? '' : 'flex-1'} validate="bbReport" on:submit={() => core.generate()} />
				</div>
			</div>
		{/if}
	{:else}
		<ActivityLoader />
	{/if}
</div>

<style>
	:global(.reports_cols > *) {
		flex: 1;
	}
</style>
