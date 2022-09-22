<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Dropdown, Dropzone, Input, ToggleSwitch, Tags, Step, Label, Button, ModalHandler, Context, DataGrid, VirtualList, Boundary } from '../../services/elements';
	import PageTitle from '../PageTitle.svelte';
	import { Reports, ReportsInterface } from './services';
	import { ActivityLoader } from '../../services/loaders';
	import { device } from '../../services/utilities/general';
	import { FormatString } from '../../services/utilities/format';
	import _ from '../../services/utilities/languages';
	import { fileTypes } from '../../services/misc/types';

	const core = new Reports();

	let isMounted = false,
		vlBind = [];
	onMount(async () => {
		await core.init();
		isMounted = true;
	});

	const handleVLRefresh = (index) => {
		vlBind[1].refreshVirtualList();
	};

	onDestroy(() => {
		core.clearStore();
	});
</script>

<PageTitle title="Reports">
	<!-- <svelte:fragment slot="button">
		<Button text="Edit Tags" size="lg" className="btn-glow btn-w2" onClick={() => (editTags = !editTags)} />
	</svelte:fragment> -->
</PageTitle>

<!-- <Boundary onError={console.error}> -->
<div class="container">
	{#if isMounted}
		<div class:col-4={$device.desktop}>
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
					<div class="g-2" class:row={$device.desktop}>
						{#each $ReportsInterface.reports.buildUI.creterias as criteria}
							<div class="reports_cols col-md-3 col-12 d-flex flex-1">
								{#if criteria.dataType == 1}
									{#if criteria.name == 'Transaction ID'}
										<Input
											placeholder={_.GetLabel('pTranID')}
											label={criteria.name}
											required={criteria.required}
											bind:value={criteria.value}
											onInput={(e) => {
												e.target.value = e.target.value !== '' ? e.target.value.replace(/\D/g, '') : e.target.value;
											}} />
									{:else}
										<Input label={criteria.name} required={criteria.required} bind:value={criteria.value} />
									{/if}
								{:else if criteria.dataType == 2}
									m
								{:else if criteria.dataType == 3}
									<Input label={criteria.name} type="date" required={criteria.required} bind:value={criteria.value} />
								{:else if criteria.dataType == 4}
									<Dropdown
										search
										label={criteria.name}
										required={criteria.required}
										items={criteria.dataValues.slice(1)}
										placeholder="Select {criteria.name}"
										itemsConstructor="text:Value,value:ID"
										bind:selectedValue={criteria.value}
										forceDefault={[{ ID: criteria.dataValues[0].ID, Value: criteria.dataValues[0].Value }]} />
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
					<Button text="Generate" size="lg" className={$device.desktop ? '' : 'flex-1'} validate="bbReport" on:submit={() => core.generate()} />
				</div>
			</div>
		{/if}

		{#if $ReportsInterface.ui.loading}
			<ActivityLoader />
		{:else if $ReportsInterface.generatedReports}
			<div class=" d-flex justify-content-between align-items-center gap-1 mt-5 bg-white ss p-3">
				<div>
					<h5 class="mb-0 lh-1">Generated Report</h5>
					<span class="t-6 lh-1 fs90">{$ReportsInterface.reports.types[$ReportsInterface.reports.buildType]['name']}</span>
				</div>

				<div class="d-flex align-items-end gap-1">
					<Dropdown
						className="wfc"
						bind:selectedValue={$ReportsInterface.reports.downloadType}
						items={[
							{ text: 'CSV', value: fileTypes.CSV },
							{ text: 'PDF', value: fileTypes.PDF },
							{ text: 'Tab', value: fileTypes.TAB },
							{ text: 'Excel', value: fileTypes.EXCEL },
						]} />
					<Button text="Download" size="lg" kind="default" validate="bbReport" on:submit={() => core.download()} />
				</div>
			</div>

			{#if $ReportsInterface.generatedReports && $ReportsInterface.generatedReports.Items}
				<DataGrid fixColWidths allowHorizontalScroll dynamicHeaders={$ReportsInterface.generatedReports.Columns} headerConstructor="text:Name,type:DataType">
					<VirtualList
						itemClass="g-r-vr"
						activeItemClass="g-r-temp"
						className="g-r"
						topElementClass="g-r"
						bottomElementClass="g-r"
						items={$ReportsInterface.generatedReports.Items}
						extraLoadOffset={700}
						bind:this={vlBind[1]}
						let:item
						let:index>
						{#if item && item.Values}
							<div class="g-r-vr g-r" on:click={() => (!$device.desktop ? handleVLRefresh(1) : '')}>
								{#each item.Values as column}
									<div class="g-c {item.Type == '2' ? 't-6 fs110' : ''} {column.Value == '' ? 'emptyVal' : ''}">
										{#if column.DataType}
											{#if column.Value && column.DataType == 'System.DateTime'}
												{FormatString.Date(column.Value)}
											{:else if column.Value}
												{column.Value}
											{/if}
										{:else if column.Value}
											{column.Value}
										{/if}
									</div>
								{/each}
							</div>
						{/if}
					</VirtualList>
				</DataGrid>
			{/if}
		{:else if $ReportsInterface.generatedReports === ''}
			<h4 class="w100 db p-4 text-center">No Results</h4>
		{/if}
	{:else}
		<ActivityLoader />
	{/if}
</div>

<!-- </Boundary> -->
<style>
</style>
