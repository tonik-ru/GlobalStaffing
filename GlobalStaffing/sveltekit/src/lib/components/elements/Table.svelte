<!--
    BBA Table
    Developer: 
    Example of use:

      <Table search id="accountsTable" search mobileColumnsIndex="0,1">
        <thead>
          <tr>
            <th>Name</th>          
            <th>Address</th>
            <th>Phone</th>
            <th class="action"></th>
          </tr>
        </thead>
    
        <tbody>
          {#each sample_data as item}
            <tr class="gridRow">
              <td>{item.name}</td>
              <td>{item.address}</td>
              <td>{item.phone}</td>
              <td class="action"></td>

            </tr>
          {/each}
        </tbody>
      </Table>
-->
<script lang="ts">
	import { onMount } from 'svelte';

	import { SvgIcon } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { sortTable, filterTable } from '$lib/services/utilities/tablehandler';
	import Dropdown from './Dropdown.svelte';

	export let tiny: boolean = false,
		search: boolean = false,
		id: string = '',
		className: string = '',
		THs: any = [],
		tabletColumnsIndex = undefined,
		mobileColumnsIndex: any = undefined,
		clickable: boolean = false,
		onClickWeb: any = undefined,
		clearStoreWeb: any = undefined,
		sortableColumnsIndex: any = undefined,
		filterColumns: any = undefined;

	//mobileColumnsIndex is those column index show on mobile view

	if (tabletColumnsIndex && ($device.tablet || ($device.mobile && !mobileColumnsIndex))) {
		mobileColumnsIndex = tabletColumnsIndex;
	}

	if (mobileColumnsIndex && mobileColumnsIndex.indexOf(',') > -1) {
		mobileColumnsIndex = mobileColumnsIndex.split(',');
	}
	if (sortableColumnsIndex && sortableColumnsIndex.indexOf(',') > -1) {
		sortableColumnsIndex = sortableColumnsIndex.split(',');
	}
	if (filterColumns && filterColumns.indexOf(',') > -1) {
		filterColumns = filterColumns.split(',');
	}

	let mobileColumnsClass = '',
		ref: any,
		searchString = '',
		isSearching = false,
		recSearchTmr: NodeJS.Timeout,
		searchIsolate: any;

	if (mobileColumnsIndex && (($device.tablet && tabletColumnsIndex) || $device.mobile)) {
		for (let col of mobileColumnsIndex) {
			mobileColumnsClass += ' mc-' + col;
		}
	}

	onMount(() => {
		if (ref) {
			if (sortableColumnsIndex && sortableColumnsIndex.length) {
				new sortTable(ref, sortableColumnsIndex);
			}
			if (filterColumns && filterColumns.length) {
				new filterTable(ref, filterColumns);
			}
		}
	});

	const searchTable = () => {
		clearTimeout(recSearchTmr);
		recSearchTmr = setTimeout(function () {
			isSearching = true;

			var filter, table, tr, td, i, txtValue;
			filter = searchString.toUpperCase();
			table = document.getElementById(id);
			tr = table?.querySelector('tbody')?.getElementsByTagName('tr');

			if (tr) {
				// Loop through all table rows, and hide those who don't match the search query
				for (i = 0; i < tr.length; i++) {
					if (filter === '') {
						tr[i]['style'].display = '';
						continue;
					}
					if (searchIsolate && searchIsolate !== -100) {
						td = [tr[i].querySelectorAll('td')[searchIsolate]];
					} else {
						td = tr[i].querySelectorAll('td');
					}
					var found = false;
					tdsearch: for (let a = 0; a < td.length; a++) {
						if (td[a]) {
							txtValue = td[a].textContent || td[a].innerText;
							if (txtValue.toUpperCase().indexOf(filter) > -1) {
								found = true;
								break tdsearch;
							} else {
								found = false;
							}
						}
					}
					if (found) {
						tr[i].style.display = '';
					} else {
						tr[i].style.display = 'none';
					}
				}
				setTimeout(function () {
					isSearching = false;
				}, 200);
			}
		}, 250);
	};

	const handleTableClick = (event: any) => {
		if (!mobileColumnsIndex) return;
		let target = event.target;
		let tHeads = ref.querySelectorAll('thead th');
		let colCount = tHeads.length;

		if (target) {
			let parentTR = target.closest('tr');
			let mTable = target.closest('table');
			let tData = parentTR.querySelectorAll('td');

			// removing .toggled from untracked element
			mTable.querySelectorAll('tbody tr').forEach((element: any) => {
				if (element.classList.contains('toggled')) {
					element.classList.remove('toggled');
				}
			});

			if (parentTR.classList.contains('gridRowToggled')) {
				parentTR.classList.remove('gridRowToggled');
				mTable.classList.remove('tbl_row_focused');
				ref.querySelector('.tempTR').remove();
			} else {
				if (parentTR.classList.contains('tempTR')) return;

				if (ref.querySelector('.tempTR')) {
					ref.querySelector('.tempTR').remove();

					if (ref.querySelector('tr.gridRowToggled')) {
						ref.querySelector('tr.gridRowToggled').classList.remove('gridRowToggled');
					}
				}
				mTable.classList.add('tbl_row_focused');
				parentTR.classList.add('gridRowToggled');
				parentTR.classList.add('toggled'); // for change icon

				let _table = "<table  class='collapsedFieldData'>";
				tData.forEach((element: any, i: number) => {
					if (mobileColumnsIndex && !mobileColumnsIndex.includes(i.toString())) {
						if (!tHeads[i].classList.contains('action')) {
							_table += "<tr class='grid_extra_line'>";
							_table += '<td><b>' + tHeads[i].textContent + ': </b></td>';
							_table += '<td><span>' + element.textContent + '</span></td>';
							_table += '</tr>';
						}
					}
				});
				_table += '</table>';
				parentTR.insertAdjacentHTML('afterEnd', "<tr class='tempTR'><td colspan='" + colCount + "'>" + _table + '</td></tr>');
			}
		}
	};

	const handleTableClickWeb = (event: any) => {
		if (!clickable || typeof onClickWeb != 'function') return; // not processing if clickable is false
		let target = event.target;
		if (target) {
			let mTable = target.closest('table');
			let parentTR = target.closest('tr');
			if (!parentTR.classList.contains('clickable')) return;

			if (!parentTR.classList.contains('toggled')) {
				// so its dont call api on closing the toggle
				event.fullTR = parentTR;
				onClickWeb(event);
			} else {
				clearStoreWeb();
			}
			// removing .toggled from untracked element
			mTable.querySelectorAll('tbody tr').forEach((element: any) => {
				if (element.classList.contains('toggled')) {
					element.classList.remove('toggled');
				}
			});

			if (parentTR.classList.contains('gridRowToggled')) {
				parentTR.classList.remove('gridRowToggled');
				mTable.classList.remove('tbl_row_focused');
			} else {
				if (parentTR.classList.contains('tempWeb')) return;

				if (ref.querySelector('.tempWeb')) {
					if (ref.querySelector('tr.gridRowToggled')) {
						ref.querySelector('tr.gridRowToggled').classList.remove('gridRowToggled');
					}
				}
				mTable.classList.add('tbl_row_focused');
				parentTR.classList.add('gridRowToggled');
				parentTR.classList.add('toggled'); // for change icon
			}
		}
	};

	const clearSearch = () => {
		searchString = '';
		searchTable();
	};
</script>

<div class="grid_regular borderRadius shadow-normal">
	{#if search && id}
		<div class="dgSearch d-flex flex-row gap-1 p-3">
			<Dropdown className="wfc minW20" forceDefault={[{ text: 'Any', value: -100 }]} bind:selectedValue={searchIsolate} items={THs} on:select={searchTable} />
			<div class="flex-1 p-r z2 d-flex">
				<span class="p-a z3 top-50 translate-middle-y ms-3" style="height:23px">
					{#if isSearching}
						<SvgIcon icon="/nopack/animated-fixed-loader" fill="grey" className="svg-16" />
					{:else}
						<SvgIcon icon="search-find" fill="grey" className="svg-16" />
					{/if}
				</span>
				<input type="text" id="recSearchA" class="recSearch form-control pl40 pr40" bind:value={searchString} on:input={searchTable} placeholder="Search..." autocomplete="off" />

				{#if searchString != ''}
					<span class="p-a z3 top-50 translate-middle-y" style="right: 15px; cursor: pointer;" on:click={clearSearch}>
						<span class="bg-default p5 br-100 d-flex jc-c ai-c" style="width:24px; height:24px;">
							<SvgIcon icon="close" className="svg-10 p0 m0" />
						</span>
					</span>
				{/if}
			</div>
			<slot name="additionalToolbar" />
		</div>
	{/if}
	<table
		{id}
		bind:this={ref}
		on:click={($device.tablet || $device.mobile) && mobileColumnsClass ? handleTableClick : handleTableClickWeb}
		class:mobileTable={($device.tablet || $device.mobile) && mobileColumnsIndex && mobileColumnsClass}
		class="cell-valignMiddle {tiny ? 'noAction tiny' : ''} {className} {mobileColumnsClass}"
	>
		<slot />
	</table>
</div>

<style>
	:global(span.sort-icon > img) {
		width: 15px;
		height: 15px;
		margin: 4px 5px;
		cursor: pointer;
		position: absolute;
	}
	:global(span.dots > img) {
		width: 15px;
		height: 15px;
		margin: 0px 5px;
	}

	:global(span.close > img) {
		height: 10px;
		top: 5px;
		right: 3px;
	}

	:global(tr.gridRowToggled, .tempWeb) {
		background: var(--bg-white);
	}
	:global(.tbl_row_focused > tbody > tr) {
		opacity: 0.5;
		transition: opacity 0.2s ease;
		-webkit-transition: opacity 0.2s ease;
	}
	:global(.tbl_row_focused tr.gridRowToggled, .tbl_row_focused tr.tempWeb, .tbl_row_focused tr.tempTR) {
		opacity: 1;
	}
	:global(.tbl_row_focused tr.tempWeb) {
		position: relative;
		z-index: 5;
	}

	:global(table.mobileTable > tbody > tr:not(.tempTR) > td:nth-child(1):before) {
		content: '';
		display: inline-block;
		background: url('/assets/content/icons/icons/arrow-down.svg') no-repeat;
		background-position: 0px 3px;
		width: 13px;
		height: 14px;
		margin-right: 7px;
	}
	:global(table.mobileTable > tbody > tr.toggled:not(.tempTR) > td:nth-child(1):before) {
		content: '';
		display: inline-block;
		background: url('/assets/content/icons/icons/arrow-up.svg') no-repeat;
		background-position: 0px 3px;
		width: 13px;
		height: 14px;
		margin-right: 7px;
		/* transform: rotateX(180deg); */
	}

	:global(.grid_regular table.collapsedFieldData) {
		table-layout: fixed;
	}
	:global(.grid_regular table.collapsedFieldData td) {
		padding: 7px 10px !important;
		border: none !important;
		vertical-align: top;
	}
	:global(.grid_regular table.collapsedFieldData td:first-child) {
		padding-left: 0 !important;
	}
	:global(.grid_regular table.collapsedFieldData td:last-child) {
		padding-right: 0 !important;
	}

	:global(table.mobileTable > thead th:not(.action), table.mobileTable > tbody > tr > td:not(.action)) {
		display: none;
	}
	:global(table.mobileTable.mc-0 > thead > tr > th:nth-child(1), table.mobileTable.mc-0 > tbody > tr > td:nth-child(1)) {
		display: table-cell;
	}
	:global(table.mobileTable.mc-1 > thead > tr > th:nth-child(2), table.mobileTable.mc-1 > tbody > tr > td:nth-child(2)) {
		display: table-cell;
	}
	:global(table.mobileTable.mc-2 > thead > tr > th:nth-child(3), table.mobileTable.mc-2 > tbody > tr > td:nth-child(3)) {
		display: table-cell;
	}
	:global(table.mobileTable.mc-3 > thead > tr > th:nth-child(4), table.mobileTable.mc-3 > tbody > tr > td:nth-child(4)) {
		display: table-cell;
	}
	:global(table.mobileTable.mc-4 > thead > tr > th:nth-child(5), table.mobileTable.mc-4 > tbody > tr > td:nth-child(5)) {
		display: table-cell;
	}
	:global(table.mobileTable.mc-5 > thead > tr > th:nth-child(6), table.mobileTable.mc-5 > tbody > tr > td:nth-child(6)) {
		display: table-cell;
	}
	:global(table.mobileTable.mc-6 > thead > tr > th:nth-child(7), table.mobileTable.mc-6 > tbody > tr > td:nth-child(7)) {
		display: table-cell;
	}
	:global(table.mobileTable.mc-7 > thead > tr > th:nth-child(8), table.mobileTable.mc-7 > tbody > tr > td:nth-child(8)) {
		display: table-cell;
	}
	:global(table.mobileTable.mc-8 > thead > tr > th:nth-child(9), table.mobileTable.mc-8 > tbody > tr > td:nth-child(9)) {
		display: table-cell;
	}
	:global(table.mobileTable.mc-9 > thead > tr > th:nth-child(10), table.mobileTable.mc-9 > tbody > tr > td:nth-child(10)) {
		display: table-cell;
	}
	:global(table.mobileTable.mc-10 > thead > tr > th:nth-child(11), table.mobileTable.mc-10 > tbody > tr > td:nth-child(11)) {
		display: table-cell;
	}
	:global(table.mobileTable.mc-11 > thead > tr > th:nth-child(12), table.mobileTable.mc-11 > tbody > tr > td:nth-child(12)) {
		display: table-cell;
	}

	:global(table > tbody > tr.clickable > td:last-child::after) {
		content: '';
		display: inline-block;
		background: url('/assets/content/icons/icons/arrow-down.svg') no-repeat;
		background-position: 0px 3px;
		width: 13px;
		height: 14px;
		margin-left: 10px;
	}
	:global(table > tbody > tr.toggled.clickable > td:last-child::after) {
		content: '';
		display: inline-block;
		background: url('/assets/content/icons/icons/arrow-up.svg') no-repeat;
		background-position: 0px 3px;
		width: 13px;
		height: 14px;
		margin-left: 10px;
	}

	:global(tr.clickable) {
		cursor: pointer;
	}
</style>
