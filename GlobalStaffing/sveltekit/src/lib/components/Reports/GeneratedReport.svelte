<script lang="ts">
	import { SvgIcon, Dropdown, Dropzone, Input, ToggleSwitch, Tags, Step, Label, Button, Link, Row, Grid, RowGroup, VirtualList, Charts } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { FormatString } from '$lib/services/utilities/format';
	import { onMount } from 'svelte';
	import { writable } from 'svelte/store';
	import { ReportsInterface, type passBuild } from './services';
	import { eFileTypes } from '$lib/services/misc/types';
	import { RecurringModals } from '$components/modals/recurringModals';
	import Context from '$components/elements/Context.svelte';

	export let core: any;
	export let passGenerateData: passBuild | undefined = undefined;
	export let parent: any = undefined;

	let vlBind: any = [];
	let recurringModals = new RecurringModals();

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

	// Function to copy grid data as table for spreadsheet compatibility
	const copyGridAsTable = (mode: 'all' | 'excltotals' | 'onlytotals' = 'all') => {
		if (!$ReportsInterface.generatedReports) return;

		// Create a table element
		const table = document.createElement('table');
		const thead = document.createElement('thead');
		const tbody = document.createElement('tbody');
		table.appendChild(thead);
		table.appendChild(tbody);

		// Add header row
		const headerRow = document.createElement('tr');
		const headers = $ReportsInterface.generatedReports.Columns || $ReportsInterface.generatedReports.columns || [];
		headers.forEach((header) => {
			const th = document.createElement('th');
			th.textContent = header.Name || '';
			headerRow.appendChild(th);
		});
		thead.appendChild(headerRow);

		// Add data rows - handle different report types
		if ($ReportsInterface.reports.buildType === 1) {
			// PNL Report - combine income, expenses, and net rows
			const addRowsToTable = (rows) => {
				rows.forEach((row) => {
					// Add main row
					if (row.Values && row.Values.length) {
						if (mode === 'excltotals' && row.Type === 2) return;
						if (mode === 'onlytotals' && row.Type !== 2) return;
						const tr = document.createElement('tr');
						row.Values.forEach((cell) => {
							const td = document.createElement('td');
							if (cell.DataType === 'System.Decimal' && cell.Value) {
								// Only include non-zero values when the original UI does
								if (cell.Value != 0) {
									td.textContent = cell.Value;
								} else {
									td.textContent = '';
								}
							} else if (cell.DataType === 'System.DateTime' && cell.Value) {
								td.textContent = FormatString.Date(cell.Value) || '';
							} else if (cell.Value) {
								// Only include non-zero values when the original UI does
								if (cell.Value != 0) {
									td.textContent = cell.Value || '';
								} else {
									td.textContent = '';
								}
							} else {
								td.textContent = '';
							}
							tr.appendChild(td);
						});
						tbody.appendChild(tr);
					}

					// Add sub-rows if they exist
					if (row.Rows && row.Rows.length) {
						row.Rows.forEach((subRow) => {
							if (subRow.Values && subRow.Values.length) {
								if (mode === 'excltotals' && subRow.Type === 2) return;
								if (mode === 'onlytotals' && subRow.Type !== 2) return;
								const tr = document.createElement('tr');
								subRow.Values.forEach((cell) => {
									const td = document.createElement('td');
									if (cell.DataType === 'System.Decimal' && cell.Value) {
										// Only include non-zero values when the original UI does
										if (cell.Value != 0) {
											td.textContent = cell.Value;
										} else {
											td.textContent = '';
										}
									} else if (cell.DataType === 'System.DateTime' && cell.Value) {
										td.textContent = FormatString.Date(cell.Value) || '';
									} else if (cell.Value) {
										// Only include non-zero values when the original UI does
										if (cell.Value != 0) {
											td.textContent = cell.Value || '';
										} else {
											td.textContent = '';
										}
									} else {
										td.textContent = '';
									}
									tr.appendChild(td);
								});
								tbody.appendChild(tr);
							}
						});
					}
				});
			};

			// Add income rows
			addRowsToTable(reportPNL_income);
			// Add expense rows
			addRowsToTable(reportPNL_expenses);
			// Add net rows
			addRowsToTable(reportPNL_net);
		} else if ($ReportsInterface.generatedReports.Items) {
			// Standard report with Items array
			$ReportsInterface.generatedReports.Items.forEach((item) => {
				if (item && item.Values) {
					const tr = document.createElement('tr');
					item.Values.forEach((column) => {
						const td = document.createElement('td');
						if (column.DataType === 'System.DateTime' && column.Value) {
							td.textContent = FormatString.Date(column.Value) || '';
						} else if (column.DataType === 'System.Decimal' && column.Value) {
							td.textContent = column.Value;
						} else {
							td.textContent = column.Value || '';
						}
						tr.appendChild(td);
					});
					tbody.appendChild(tr);
				}
			});
		}

		// Hide the table but add it to the DOM
		table.style.position = 'absolute';
		table.style.left = '-9999px';
		document.body.appendChild(table);

		// Select and copy the table
		const range = document.createRange();
		range.selectNode(table);
		window.getSelection()?.removeAllRanges();
		window.getSelection()?.addRange(range);

		try {
			document.execCommand('copy');
			recurringModals.hellobar_success({ open: true, type: 'success', message: 'Table copied to clipboard' });
		} catch (err) {
			console.error('Unable to copy to clipboard', err);
		}

		// Clean up
		window.getSelection()?.removeAllRanges();
		document.body.removeChild(table);
	};
</script>

{#if isMounted}
	{#if $ReportsInterface.generatedReports}
		<div class=" mt-4 flex items-center justify-between gap-1 pb-3">
			{#if !passGenerateData && $ReportsInterface.reports.types[$ReportsInterface.reports.buildType] && $ReportsInterface.reports.types[$ReportsInterface.reports.buildType]['name']}
				<div>
					<h6 class="lh-1 mb-0">{$ReportsInterface.reports.types[$ReportsInterface.reports.buildType]['name']} Report</h6>
				</div>
			{/if}

			<div class="ms-auto flex items-end gap-1">
				<!-- <Button text="Copy to Clipboard" size="xs" iconSize={10} kind="default" icon="clipboard" className="me-2" onClick={() => copyGridAsTable()} /> -->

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

				<Context
					size="xs"
					round={false}
					kind="default wire"
					items={[
						{ text: 'Copy to Clipboard', value: 'copy', onClick: () => copyGridAsTable('all') },
						$ReportsInterface?.reports?.buildType === 1 ? { text: 'Copy to Clipboard (Excl. Totals)', value: 'copy-no-totals', onClick: () => copyGridAsTable('excltotals') } : null,
						$ReportsInterface?.reports?.buildType === 1 ? { text: 'Copy to Clipboard (Only Totals)', value: 'copy-only-totals', onClick: () => copyGridAsTable('onlytotals') } : null
					]}
				/>
			</div>
		</div>
		{#if $ReportsInterface.generatedReports.Items}
			<Grid fixColWidths allowHorizontalScroll headerItems={$ReportsInterface.generatedReports.Columns} minTHWidth={150} componentClass="fs90" headerConstructor="text:Name,type:DataType">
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
					{#if item && item['Values']}
						<div
							class="g-r-vr g-r"
							on:click={() => (!$device.desktop ? handleVLRefresh() : '')}
							on:keyup={(e) => e.key === 'Enter' && (!$device.desktop ? handleVLRefresh() : '')}
							role="button"
							tabindex="0"
						>
							{#each item['Values'] as column}
								<div class="g-c {item['Type'] == '2' ? 't-6 fs110' : ''} {column.Value == '' ? 'emptyVal' : ''}">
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
											<div class="flex flex-wrap gap-1" style="max-width:250px; min-width:150px">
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
				headerItems={$ReportsInterface.generatedReports.columns}
				headerConfiguration={{ cellIndex: { 0: { width: $device.desktop ? 250 : 120, unit: 'px', searchFiltered: null } } }}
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
											<div class="g-c {index === 0 ? 't-6' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'l-r t-6 sticky text-right' : ''}">
												{#if column.DataType}
													{#if column.Value && column.DataType == 'System.DateTime'}
														{FormatString.Date(column.Value)}
													{:else if column.Value}
														{#if column.Value != 0}
															{#if column.DataType == 'System.Decimal'}
																{FormatString.Currency(Number(column.Value))}
															{:else}
																{column.Value}
															{/if}
														{/if}
													{/if}
												{:else if column.Value}
													{#if column.Value != 0}
														{column.Value}
													{/if}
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
												<div class="g-c {row.Type == '2' ? 't-6 ' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'l-r t-6 sticky text-right' : ''}">
													{#if column.DataType}
														{#if column.Value && column.DataType == 'System.DateTime'}
															{FormatString.Date(column.Value)}
														{:else if column.Value}
															{#if column.Value != 0}
																{#if column.DataType == 'System.Decimal'}
																	{FormatString.Currency(Number(column.Value))}
																{:else}
																	{column.Value}
																{/if}
															{/if}
														{/if}
													{:else if column.Value}
														{#if column.Value != 0}
															{column.Value}
														{/if}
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
													<div class="g-c {subRow.Type == '2' ? 't-6 ' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'l-r t-6 sticky text-right' : ''}">
														{#if column.DataType}
															{#if column.Value && column.DataType == 'System.DateTime'}
																{FormatString.Date(column.Value)}
															{:else if column.Value}
																{#if column.Value != 0}
																	{#if column.DataType == 'System.Decimal'}
																		{FormatString.Currency(Number(column.Value))}
																	{:else}
																		{column.Value}
																	{/if}
																{/if}
															{/if}
														{:else if column.Value}
															{#if column.Value != 0}
																{column.Value}
															{/if}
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
									<div class="g-c {index === 0 ? 't-6' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'l-r t-6 sticky text-right' : ''}">
										{#if column.DataType}
											{#if column.Value && column.DataType == 'System.DateTime'}
												{FormatString.Date(column.Value)}
											{:else if column.Value}
												{#if column.Value != 0}
													{#if column.DataType == 'System.Decimal'}
														{FormatString.Currency(Number(column.Value))}
													{:else}
														{column.Value}
													{/if}
												{/if}
											{/if}
										{:else if column.Value}
											{#if column.Value != 0}
												{column.Value}
											{/if}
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
							<div class="g-c t-6 {column.Value == '' ? 'emptyVal' : ''} {index + 1 === reportPNL_income[reportPNL_income.length - 1].Values.length ? 'l-r t-6 sticky text-right' : ''}">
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
											<div class="g-c {index === 0 ? 't-6' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'l-r t-6 sticky text-right' : ''}">
												{#if column.DataType}
													{#if column.Value && column.DataType == 'System.DateTime'}
														{FormatString.Date(column.Value)}
													{:else if column.Value}
														{#if column.Value != 0}
															{#if column.DataType == 'System.Decimal'}
																{FormatString.Currency(Number(column.Value))}
															{:else}
																{column.Value}
															{/if}
														{/if}
													{/if}
												{:else if column.Value}
													{#if column.Value != 0}
														{column.Value}
													{/if}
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
												<div class="g-c {row.Type == '2' ? 't-6 ' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'l-r t-6 sticky text-right' : ''}">
													{#if column.DataType}
														{#if column.Value && column.DataType == 'System.DateTime'}
															{FormatString.Date(column.Value)}
														{:else if column.Value}
															{#if column.Value != 0}
																{#if column.DataType == 'System.Decimal'}
																	{FormatString.Currency(Number(column.Value))}
																{:else}
																	{column.Value}
																{/if}
															{/if}
														{/if}
													{:else if column.Value}
														{#if column.Value != 0}
															{column.Value}
														{/if}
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
													<div class="g-c {subRow.Type == '2' ? 't-6 ' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'l-r t-6 sticky text-right' : ''}">
														{#if column.DataType}
															{#if column.Value && column.DataType == 'System.DateTime'}
																{FormatString.Date(column.Value)}
															{:else if column.Value}
																{#if column.Value != 0}
																	{#if column.DataType == 'System.Decimal'}
																		{FormatString.Currency(Number(column.Value))}
																	{:else}
																		{column.Value}
																	{/if}
																{/if}
															{/if}
														{:else if column.Value}
															{#if column.Value != 0}
																{column.Value}
															{/if}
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
									<div class="g-c {index === 0 ? 't-6 ' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'l-r t-6 sticky text-right' : ''}">
										{#if column.DataType}
											{#if column.Value && column.DataType == 'System.DateTime'}
												{FormatString.Date(column.Value)}
											{:else if column.Value}
												{#if column.Value != 0}
													{#if column.DataType == 'System.Decimal'}
														{FormatString.Currency(Number(column.Value))}
													{:else}
														{column.Value}
													{/if}
												{/if}
											{/if}
										{:else if column.Value}
											{#if column.Value != 0}
												{column.Value}
											{/if}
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
							<div class="g-c t-6 {column.Value == '' ? 'emptyVal' : ''} {index + 1 === reportPNL_expenses[reportPNL_expenses.length - 1].Values.length ? 'l-r t-6 sticky text-right' : ''}">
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
							<div class="g-c {row.Type == '2' ? 't-6' : ''} {column.Value == '' ? 'emptyVal' : ''} {index + 1 === row.Values.length ? 'l-r t-6 sticky text-right' : ''}">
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
					<div class="col-md-6 col-12">
						<span class="fs90 t-6 db mb-2">Income</span>
						<Charts
							id="generatedreport-01"
							height={$device.desktop ? 250 : 200}
							series={reportPNL_income_chart.Values.slice(1, -1).map((i) => Number(i.Value))}
							categories={reportPNL_income_chart.Values.slice(1, -1).map((i) => i.ColumnName)}
						/>
					</div>
				{/if}
				{#if reportPNL_expenses_chart}
					<div class="col-md-6 col-12">
						<span class="fs90 t-6 db mb-2">Expenses</span>
						<Charts
							id="generatedreport-02"
							height={$device.desktop ? 250 : 200}
							series={reportPNL_expenses_chart.Values.slice(1, -1).map((i) => Number(i.Value))}
							categories={reportPNL_expenses_chart.Values.slice(1, -1).map((i) => i.ColumnName)}
						/>
					</div>
				{/if}
				{#if reportPNL_net_chart}
					<div class="col-md-6 dmt-4 col-12">
						<span class="fs90 t-6 db mb-2">Profit</span>
						<Charts
							id="generatedreport-03"
							height={$device.desktop ? 250 : 200}
							series={reportPNL_net_chart.Values.slice(1, -1).map((i) => Number(i.Value))}
							categories={reportPNL_net_chart.Values.slice(1, -1).map((i) => i.ColumnName)}
						/>
					</div>
				{/if}
			</div>
		{/if}
	{:else if passGenerateData}
		<h4 class="db w-full! p-4 text-center">No Results</h4>
	{/if}
{/if}
