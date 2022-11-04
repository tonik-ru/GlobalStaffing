<script lang="ts">
	import { SvgIcon, Dropdown, Dropzone, Input, ToggleSwitch, Tags, Step, Label, Button, ModalHandler, Context, DataGrid, VirtualList, Boundary } from '../../services/elements';
	import { fileTypes } from '../../services/misc/types';
	import { device } from '../../services/utilities/general';
	import { FormatString } from '../../services/utilities/format';
	import { onMount } from 'svelte';
	import { writable } from 'svelte/store';
	import { ReportsInterface, type passBuild } from './services';

	export let core;
	export let passGenerateData: passBuild = undefined;
	export let parent = undefined;

	let vlBind = [];

	let isMounted = false;
	onMount(async () => {
		if (!core) {
			const r = await import('./services');
			core = new r.Reports();
			await core.init();
		}
		isMounted = true;

		if (passGenerateData) {
			await core.generate(passGenerateData);
		}
	});

	const handleVLRefresh = (index) => {
		vlBind[1].refreshVirtualList();
	};
</script>

<Boundary silent>
	{#if isMounted}
		{#if $ReportsInterface?.generatedReports?.Items && $ReportsInterface.generatedReports.Items.length}
			<div class=" d-flex jc-between ai-c gap-1 mt-5 bg-white ss p-3">
				{#if !passGenerateData}
					<div>
						<h5 class="mb-0 lh-1">Generated Report</h5>
						<span class="t-6 lh-1 fs90">{$ReportsInterface.reports.types[$ReportsInterface.reports.buildType]['name']}</span>
					</div>
				{/if}

				<div class="d-flex ai-e gap-1 ms-auto">
					<Dropdown
						className="wfc"
						bind:selectedValue={$ReportsInterface.reports.downloadType}
						items={[
							{ text: 'CSV', value: fileTypes.CSV },
							{ text: 'PDF', value: fileTypes.PDF },
							{ text: 'Tab', value: fileTypes.TAB },
							{ text: 'Excel', value: fileTypes.EXCEL },
						]}
					/>
					<Button text="Download" size="lg" kind="default" validate="bbReport" on:submit={() => core.download()} />
				</div>
			</div>

			{#if $ReportsInterface.generatedReports && $ReportsInterface.generatedReports.Items}
				<DataGrid fixColWidths allowHorizontalScroll dynamicHeaders={$ReportsInterface.generatedReports.Columns} headerConstructor="text:Name,type:DataType">
					<VirtualList
						parentElement={parent ? parent : window}
						itemClass="g-r-vr"
						activeItemClass="g-r-temp"
						className="g-r"
						topElementClass="g-r"
						bottomElementClass="g-r"
						items={$ReportsInterface.generatedReports.Items}
						extraLoadOffset={700}
						bind:this={vlBind[1]}
						let:item
						let:index
					>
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
		{:else if passGenerateData}
			<h4 class="w100 db p-4 text-center">No Results</h4>
		{/if}
	{/if}
</Boundary>
