<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Dropdown, Dropzone, Input, ToggleSwitch, Tags, Step, Label, Button, ModalHandler, Context, Grid, Daterange, MutliSelect } from '$lib/services/elements';
	import PageTitle from '../PageTitle.svelte';
	import { Reports, ReportsInterface } from './services';
	import { ActivityLoader } from '$lib/services/loaders';
	import { device } from '$lib/services/utilities/general';
	import _ from '$lib/services/utilities/languages';
	import { Regex } from '$lib/services/utilities/regex';
	import GeneratedReport from './GeneratedReport.svelte';

	const core = new Reports();

	let isMounted = false;

	onMount(async () => {
		await core.init();
		isMounted = true;
	});

	onDestroy(() => {
		core.clearStore();
	});

	$: dataRangeCriteria = $ReportsInterface?.reports?.buildUI?.creterias ? $ReportsInterface.reports.buildUI.creterias.filter((i) => i.group === 'range') : [];
</script>

{#if isMounted}
	<div class:col-4={$device.desktop}>
		<Dropdown
			placeholder="Select Report"
			items={$ReportsInterface.reports.types}
			itemsConstructor="text:name,value:id"
			bind:selectedIndex={$ReportsInterface.reports.buildType}
			on:select={() => core.buildUI()}
		/>
	</div>

	{#if $ReportsInterface.reports.buildUI}
		<div id="bbReport" class="d-flex {$device.desktop ? 'flex-row gap-1' : 'flex-column gap-2'}  bg-white ss p-3 b-r mt-3">
			<div class="flex-1">
				<div class="g-2" class:row={$device.desktop}>
					{#each $ReportsInterface.reports.buildUI.creterias as criteria}
						{#if criteria.dataType == 1}
							<div class="reports_cols col-md-3 col-12 d-flex flex-1">
								{#if criteria.name == 'Transaction ID'}
									<Input placeholder={_.GetLabel('pTranID')} label={criteria.name} required={criteria.required} bind:value={criteria.value} preventPattern={Regex.digitsOnly()} />
								{:else}
									<Input label={criteria.name} required={criteria.required} bind:value={criteria.value} />
								{/if}
							</div>
						{:else if criteria.dataType == 2}
							m
						{:else if criteria.dataType == 3 && criteria.group !== 'range'}
							<div class="reports_cols col-md-3 col-12 d-flex flex-1">
								<Input label={criteria.name} type="date" required={criteria.required} bind:value={criteria.value} />
							</div>
						{:else if criteria.dataType == 3 && criteria.group === 'range'}
							{#if dataRangeCriteria.length && dataRangeCriteria.findIndex((i) => i.name === criteria.name) === 0}
								<div class="reports_cols col-md-3 col-12 d-flex flex-1">
									<Daterange label="Date Range" bind:startDate={dataRangeCriteria[0].value} bind:endDate={dataRangeCriteria[1].value} />
								</div>
							{/if}
						{:else if criteria.dataType == 4}
							<div class="reports_cols col-md-3 col-12 d-flex flex-1">
								<Dropdown
									search
									label={criteria.name}
									required={criteria.required}
									items={criteria.dataValues}
									placeholder="Select {criteria.name}"
									itemsConstructor="text:Value,value:ID"
									bind:selectedValue={criteria.value}
								/>
								<!-- forceDefault={[{ ID: criteria.dataValues[0].ID, Value: criteria.dataValues[0].Value }]} -->
							</div>
						{:else if criteria.dataType == 5}
							<div class="reports_cols col-md-3 col-12 d-flex flex-1">
								<MutliSelect
									search
									label={criteria.name}
									required={criteria.required}
									items={criteria.dataValues}
									placeholder="Select {criteria.name}"
									itemsConstructor="text:Value,value:ID"
									config={{ itemTextKey: 'Value', itemValueKey: 'ID' }}
									bind:selectedArrayJoined={criteria.value}
								/>
								<!-- forceDefault={[{ ID: criteria.dataValues[0].ID, Value: criteria.dataValues[0].Value }]} -->
							</div>
						{:else if criteria.dataType == 6}
							<div class="reports_cols col-md-3 col-12 d-flex flex-1">
								<div class="d-flex flex-column">
									<Label text={criteria.name} />
									<div class="my-auto">
										<ToggleSwitch bind:value={criteria.value} />
									</div>
								</div>
							</div>
						{/if}
					{/each}
				</div>
			</div>
			<div class=" d-flex ai-e jc-e gap-1" style="min-width:150px">
				<Button text="Generate" size="lg" className={$device.desktop ? 'btn-w2' : 'flex-1'} validate="bbReport" on:submit={() => core.generate()} />
			</div>
		</div>
	{/if}

	{#if $ReportsInterface.ui.loading}
		<ActivityLoader />
	{:else if $ReportsInterface.generatedReports}
		<GeneratedReport {core} />
	{:else if $ReportsInterface.generatedReports === ''}
		<h4 class="w100 db p-4 text-center">No Results</h4>
	{/if}
{:else}
	<ActivityLoader />
{/if}
