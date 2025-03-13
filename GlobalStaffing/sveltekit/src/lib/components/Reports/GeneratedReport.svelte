<script lang="ts">
	import { SvgIcon, Dropdown, Dropzone, Input, ToggleSwitch, Tags, Step, Label, Button, Link, Row, Grid, RowGroup, VirtualList, Charts } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { FormatString } from '$lib/services/utilities/format';
	import { onMount } from 'svelte';
	import { writable } from 'svelte/store';
	import { ReportsInterface, type passBuild } from './services';
	import { eFileTypes } from '$lib/services/misc/types';

	export let core: any;
	export let passGenerateData: passBuild | undefined = undefined;
	export let parent: any = undefined;

	let vlBind: any = [];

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

	// PNL REPORT SPECIFICS
	$: reportPNL_expenses = $ReportsInterface.generatedReports.expenseRows ?? [];
	$: reportPNL_income = $ReportsInterface.generatedReports.incomeRows ?? [];
	$: reportPNL_net = $ReportsInterface.generatedReports.netRows ?? [];
	$: reportPNL_expenses_chart = reportPNL_expenses.length ? reportPNL_expenses.find((i) => i.chartLegendName) : undefined;
	$: reportPNL_income_chart = reportPNL_income.length ? reportPNL_income.find((i) => i.chartLegendName) : undefined;
	$: reportPNL_net_chart = reportPNL_net.length ? reportPNL_net.find((i) => i.chartLegendName) : undefined;

	$: console.log($ReportsInterface.generatedReports.Items);

	const handleVLRefresh = () => {
		vlBind[1].refreshVirtualList();
	};
</script>

{#if isMounted}
	{#if $ReportsInterface.generatedReports}
		<div class=" d-flex jc-between ai-c gap-1 mt-4 pb-3">
			{#if !passGenerateData && $ReportsInterface.reports.types[$ReportsInterface.reports.buildType] && $ReportsInterface.reports.types[$ReportsInterface.reports.buildType]['name']}
				<div>
					<h6 class="mb-0 lh-1">{$ReportsInterface.reports.types[$ReportsInterface.reports.buildType]['name']} Report</h6>
				</div>
			{/if}

			<div class="d-flex ai-e gap-1 ms-auto">
				<Dropdown
					className="wfc"
					bind:selectedValue={$ReportsInterface.reports.downloadType}
					size="xs"
					items={[
						{ text: 'CSV', value: eFileTypes.CSV },
						{ text: 'PDF', value: eFileTypes.PDF },
						{ text: 'Tab', value: eFileTypes.TAB },
						{ text: 'Excel', value: eFileTypes.EXCEL }
					]}
				/>
				<Button text="Download" size="xs" kind="default" validate="bbReport" on:submit={() => core.download()} />
			</div>
		</div>
		{#if $ReportsInterface.generatedReports.Items}
			<Grid fixColWidths allowHorizontalScroll dynamicHeaders={$ReportsInterface.generatedReports.Columns} minTHWidth={150} componentClass="fs90" headerConstructor="text:Name,type:DataType">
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
						<div class="g-r-vr g-r" on:click={() => (!$device.desktop ? handleVLRefresh() : '')} on:keyup={() => (!$device.desktop ? handleVLRefresh() : '')} role="button" tabindex="0">
							{#each item.Values as column}
								<div class="g-c {item.Type == '2' ? 't-6 fs110' : ''} {column.Value == '' ? 'emptyVal' : ''}">
									{#if column.DataType}
										{#if column.Value && column.DataType == 'System.DateTime'}
											{FormatString.Date(column.Value)}
										{:else if column.Value}
											{#if column.Value.startsWith('http')}
												<Link href={column.Value} text="Link" target="_blank" />
											{:else}
												{column.Value}
											{/if}
										{:else if column.Values?.length}
											<div class="d-flex gap-1 flex-wrap" style="max-width:250px; min-width:150px">
												{#each column.Values as item}
													{#if item.Value}
														{#if item.Value.startsWith('http')}
															<Link href={item.Value} text={item.ID ?? 'Link'} target="_blank" />
														{:else}
															{item.Value}
														{/if}
													{/if}
												{/each}
											</div>
										{/if}
									{:else if column.Value}
										{column.Value}
									{/if}
								</div>
							{/each}
						</div>
					{/if}
				</VirtualList>
			</Grid>
		{:else if !Array.isArray($ReportsInterface.generatedReports) && $ReportsInterface.reports.buildType === 1}
			<!-- P&L-->
			<Grid
				fixColWidths
				allowHorizontalScroll
				dynamicHeaders={$ReportsInterface.generatedReports.columns}
				headerConfiguration={{ cellIndex: { 0: { width: $device.desktop ? 250 : 120, unit: 'px' } } }}
				pinColumnIndex={[0]}
				pinnedLeftValues={[0]}
				minTHWidth={100}
				pinLast
				semiCompact
				headerConstructor="text:Name,type:DataType"
				componentClass=""
				className="fs90"
			>
				<!-- INCOME -->
				<RowGroup name=" Income" pin toggle cellCount={$ReportsInterface.generatedReports.columns.length} height={35}>
					{#each reportPNL_income as row, index}
						{#if row.Rows && row.Rows.length}
							{#if row.Category === '' && row.Type === 3}
								{#each row.Rows as innerRow, index}
									<Row
										className="g-r-vr"
										pinCellIndexes={[0]}
										pinLastCell
										borderless={index < row.Rows.length - 1}
										indentLevel={2}
										onClick={() => {
											!$device.desktop ? handleVLRefresh() : '';
										}}
									>
										{#each innerRow.Values as column, index}
											<div class="g-c bg-white {index === 0 ? 't-6' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'p-s l-r text-end t-6' : ''}">
												{#if column.DataType}
													{#if column.Value && column.DataType == 'System.DateTime'}
														{FormatString.Date(column.Value)}
													{:else if column.Value}
													{#if column.DataType == 'System.Decimal'}
														{FormatString.Currency(Number(column.Value))}
													{:else}
														{column.Value}
													{/if}
														<!-- {#if column.Value != 0}
														{/if} -->
													{/if}
												{:else if column.Value}
												{column.Value}
													<!-- {#if column.Value != 0}
													{/if} -->
												{/if}
											</div>
										{/each}
									</Row>
								{/each}
							{:else}
								<RowGroup name={row.Category} pin toggle indentLevel={1} hideCellsOnToggle borderless height={35}>
									<!-- CELLS ON GROUP TOGGLE LEVEL (AS TOTAL)-->
									<svelte:fragment slot="cells">
										{#each row.Values as column, index}
											{#if index > 0}
												<div class="g-c bg-white {row.Type == '2' ? 't-6 ' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'p-s l-r text-end t-6' : ''}">
													{#if column.DataType}
														{#if column.Value && column.DataType == 'System.DateTime'}
															{FormatString.Date(column.Value)}
														{:else if column.Value}
															<!-- {#if column.Value != 0} -->
																{#if column.DataType == 'System.Decimal'}
																	{FormatString.Currency(Number(column.Value))}
																{:else}
																	{column.Value}
																{/if}
															<!-- {/if} -->
														{/if}
													{:else if column.Value}
														<!-- {#if column.Value != 0} -->
															{column.Value}
														<!-- {/if} -->
													{/if}
												</div>
											{/if}
										{/each}
									</svelte:fragment>
									{#if row.Rows && row.Rows.length}
										{#each row.Rows as subRow, index}
											<Row
												className="g-r-vr"
												pinCellIndexes={[0]}
												pinLastCell
												borderless
												indentLevel={3}
												onClick={() => {
													!$device.desktop ? handleVLRefresh() : '';
												}}
											>
												{#each subRow.Values as column, index}
													<div class="g-c bg-white {subRow.Type == '2' ? 't-6 ' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'p-s l-r text-end t-6' : ''}">
														{#if column.DataType}
															{#if column.Value && column.DataType == 'System.DateTime'}
																{FormatString.Date(column.Value)}
															{:else if column.Value}
																<!-- {#if column.Value != 0} -->
																	{#if column.DataType == 'System.Decimal'}
																		{FormatString.Currency(Number(column.Value))}
																	{:else}
																		{column.Value}
																	{/if}
																<!-- {/if} -->
															{/if}
														{:else if column.Value}
															<!-- {#if column.Value != 0} -->
																{column.Value}
															<!-- {/if} -->
														{/if}
													</div>
												{/each}
											</Row>
										{/each}
									{/if}
								</RowGroup>
							{/if}
						{:else if row.Type === 0 && row.Values.length}
							<Row
								className="g-r-vr"
								pinCellIndexes={[0]}
								pinLastCell
								borderless
								indentLevel={2}
								onClick={() => {
									!$device.desktop ? handleVLRefresh() : '';
								}}
							>
								{#each row.Values as column, index}
									<div class="g-c bg-white {index === 0 ? 't-6' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'p-s l-r text-end t-6' : ''}">
										{#if column.DataType}
											{#if column.Value && column.DataType == 'System.DateTime'}
												{FormatString.Date(column.Value)}
											{:else if column.Value}
												<!-- {#if column.Value != 0} -->
													{#if column.DataType == 'System.Decimal'}
														{FormatString.Currency(Number(column.Value))}
													{:else}
														{column.Value}
													{/if}
												<!-- {/if} -->
											{/if}
										{:else if column.Value}
											<!-- {#if column.Value != 0} -->
												{column.Value}
											<!-- {/if} -->
										{/if}
									</div>
								{/each}
							</Row>
						{/if}
					{/each}
				</RowGroup>
				<!--INCOME TOTAL-->
				{#if reportPNL_income[reportPNL_income.length - 1]}
					<Row
						className="g-r-vr"
						pinCellIndexes={[0]}
						pinLastCell
						onClick={() => {
							!$device.desktop ? handleVLRefresh() : '';
						}}
					>
						{#each reportPNL_income[reportPNL_income.length - 1].Values as column, index}
							<div class="g-c bg-white t-6 {column.Value == '' ? 'emptyVal' : ''} {index + 1 === reportPNL_income[reportPNL_income.length - 1].Values.length ? 'p-s l-r text-end t-6' : ''}">
								{#if column.DataType}
									{#if column.Value && column.DataType == 'System.DateTime'}
										{FormatString.Date(column.Value)}
									{:else if column.Value}
										{#if column.DataType == 'System.Decimal'}
											{FormatString.Currency(Number(column.Value))}
										{:else}
											{column.Value}
										{/if}
									{/if}
								{:else if column.Value}
									{column.Value}
								{/if}
							</div>
						{/each}
					</Row>
				{/if}

				<RowGroup name="Expense" pin toggle cellCount={$ReportsInterface.generatedReports.columns.length} height={35}>
					{#each reportPNL_expenses as row, index}
						{#if row.Rows && row.Rows.length}
							{#if row.Category === '' && row.Type === 3}
								{#each row.Rows as innerRow, index}
									<Row
										className="g-r-vr"
										pinCellIndexes={[0]}
										pinLastCell
										borderless
										indentLevel={2}
										onClick={() => {
											!$device.desktop ? handleVLRefresh() : '';
										}}
									>
										{#each innerRow.Values as column, index}
											<div class="g-c bg-white {index === 0 ? 't-6' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'p-s l-r text-end t-6' : ''}">
												{#if column.DataType}
													{#if column.Value && column.DataType == 'System.DateTime'}
														{FormatString.Date(column.Value)}
													{:else if column.Value}
														<!-- {#if column.Value != 0} -->
															{#if column.DataType == 'System.Decimal'}
																{FormatString.Currency(Number(column.Value))}
															{:else}
																{column.Value}
															{/if}
														<!-- {/if} -->
													{/if}
												{:else if column.Value}
													<!-- {#if column.Value != 0} -->
														{column.Value}
													<!-- {/if} -->
												{/if}
											</div>
										{/each}
									</Row>
								{/each}
							{:else}
								<RowGroup name={row.Category} pin toggle indentLevel={1} hideCellsOnToggle height={35} borderless>
									<!-- CELLS ON GROUP TOGGLE LEVEL (AS TOTAL)-->
									<svelte:fragment slot="cells">
										{#each row.Values as column, index}
											{#if index > 0}
												<div class="g-c bg-white {row.Type == '2' ? 't-6 ' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'p-s l-r text-end t-6' : ''}">
													{#if column.DataType}
														{#if column.Value && column.DataType == 'System.DateTime'}
															{FormatString.Date(column.Value)}
														{:else if column.Value}
															<!-- {#if column.Value != 0} -->
																{#if column.DataType == 'System.Decimal'}
																	{FormatString.Currency(Number(column.Value))}
																{:else}
																	{column.Value}
																{/if}
															<!-- {/if} -->
														{/if}
													{:else if column.Value}
														<!-- {#if column.Value != 0} -->
															{column.Value}
														<!-- {/if} -->
													{/if}
												</div>
											{/if}
										{/each}
									</svelte:fragment>
									{#if row.Rows && row.Rows.length}
										{#each row.Rows as subRow, index}
											<Row
												className="g-r-vr"
												pinCellIndexes={[0]}
												pinLastCell
												borderless={index < row.Rows.length - 1}
												indentLevel={3}
												onClick={() => {
													!$device.desktop ? handleVLRefresh() : '';
												}}
											>
												{#each subRow.Values as column, index}
													<div class="g-c bg-white {subRow.Type == '2' ? 't-6 ' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'p-s l-r text-end t-6' : ''}">
														{#if column.DataType}
															{#if column.Value && column.DataType == 'System.DateTime'}
																{FormatString.Date(column.Value)}
															{:else if column.Value}
																<!-- {#if column.Value != 0} -->
																	{#if column.DataType == 'System.Decimal'}
																		{FormatString.Currency(Number(column.Value))}
																	{:else}
																		{column.Value}
																	{/if}
																<!-- {/if} -->
															{/if}
														{:else if column.Value}
															<!-- {#if column.Value != 0} -->
																{column.Value}
															<!-- {/if} -->
														{/if}
													</div>
												{/each}
											</Row>
										{/each}
									{/if}
								</RowGroup>
							{/if}
						{:else if row.Type === 0 && row.Values.length}
							<Row
								className="g-r-vr"
								pinCellIndexes={[0]}
								pinLastCell
								borderless
								indentLevel={2}
								onClick={() => {
									!$device.desktop ? handleVLRefresh() : '';
								}}
							>
								{#each row.Values as column, index}
									<div class="g-c bg-white {index === 0 ? 't-6 ' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'p-s l-r text-end t-6' : ''}">
										{#if column.DataType}
											{#if column.Value && column.DataType == 'System.DateTime'}
												{FormatString.Date(column.Value)}
											{:else if column.Value}
												<!-- {#if column.Value != 0} -->
													{#if column.DataType == 'System.Decimal'}
														{FormatString.Currency(Number(column.Value))}
													{:else}
														{column.Value}
													{/if}
												<!-- {/if} -->
											{/if}
										{:else if column.Value}
											<!-- {#if column.Value != 0} -->
												{column.Value}
											<!-- {/if} -->
										{/if}
									</div>
								{/each}
							</Row>
						{/if}
					{/each}
				</RowGroup>
				<!--EXPENSES TOTAL-->
				{#if reportPNL_expenses[reportPNL_expenses.length - 1]}
					<Row
						className="g-r-vr"
						pinCellIndexes={[0]}
						pinLastCell
						onClick={() => {
							!$device.desktop ? handleVLRefresh() : '';
						}}
					>
						{#each reportPNL_expenses[reportPNL_expenses.length - 1].Values as column, index}
							<div class="g-c bg-white t-6 {column.Value == '' ? 'emptyVal' : ''} {index + 1 === reportPNL_expenses[reportPNL_expenses.length - 1].Values.length ? 'p-s l-r text-end t-6' : ''}">
								{#if column.DataType}
									{#if column.Value && column.DataType == 'System.DateTime'}
										{FormatString.Date(column.Value)}
									{:else if column.Value}
										{#if column.DataType == 'System.Decimal'}
											{FormatString.Currency(Number(column.Value))}
										{:else}
											{column.Value}
										{/if}
									{/if}
								{:else if column.Value}
									{column.Value}
								{/if}
							</div>
						{/each}
					</Row>
				{/if}

				<!-- NET -->
				{#each $ReportsInterface.generatedReports.netRows as row}
					<Row
						groupName="Expenses"
						className="g-r-vr"
						pinCellIndexes={[0]}
						pinLastCell
						onClick={() => {
							!$device.desktop ? handleVLRefresh() : '';
						}}
					>
						{#each row.Values as column, index}
							<div class="g-c bg-white {row.Type == '2' ? 't-6' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'p-s l-r text-end t-6' : ''}">
								{#if column.DataType}
									{#if column.Value && column.DataType == 'System.DateTime'}
										{FormatString.Date(column.Value)}
									{:else if column.Value}
										{#if column.DataType == 'System.Decimal'}
											{FormatString.Currency(Number(column.Value))}
										{:else}
											{column.Value}
										{/if}
									{/if}
								{:else if column.Value}
									{column.Value}
								{/if}
							</div>
						{/each}
					</Row>
				{/each}
				<!-- <RowGroup name="Net" pin>
				</RowGroup> -->
				<!-- {/if}
				</VirtualList> -->
			</Grid>

			<div class="row mt-4">
				{#if reportPNL_income_chart}
					<div class="col-12 col-md-6">
						<span class="fs90 t-6 mb-2 db">Income</span>
						<Charts
							height={$device.desktop ? 80 : 120}
							series={reportPNL_income_chart.Values.slice(1, -1).map((i) => Number(i.Value))}
							categories={reportPNL_income_chart.Values.slice(1, -1).map((i) => i.ColumnName)}
						/>
					</div>
				{/if}
				{#if reportPNL_expenses_chart}
					<div class="col-12 col-md-6">
						<span class="fs90 t-6 mb-2 db">Expenses</span>
						<Charts
							height={$device.desktop ? 80 : 120}
							series={reportPNL_expenses_chart.Values.slice(1, -1).map((i) => Number(i.Value))}
							categories={reportPNL_expenses_chart.Values.slice(1, -1).map((i) => i.ColumnName)}
						/>
					</div>
				{/if}
				{#if reportPNL_net_chart}
					<div class="col-12 col-md-6 dmt-4">
						<span class="fs90 t-6 mb-2 db">Profit</span>
						<Charts
							height={$device.desktop ? 80 : 120}
							series={reportPNL_net_chart.Values.slice(1, -1).map((i) => Number(i.Value))}
							categories={reportPNL_net_chart.Values.slice(1, -1).map((i) => i.ColumnName)}
						/>
					</div>
				{/if}
			</div>
		{/if}
	{:else if passGenerateData}
		<h4 class="w100 db p-4 text-center">No Results</h4>
	{/if}
{/if}
