<!--
    BBA TableExtend
    Developer: Kawsar Ahmed
    Example of use:

    <TableExtend 
        tiny 
        id="usersTable" 
        mobileColumnsIndex="0,1,2" 
        {rowsFields} // array of fields to be displayed in the table
        {tableHeaders} // Array of table headers
        tableData={$SettingsInterface.data.users.users} // Table data to be displayed 
    />

    
-->
<script lang="ts">
	import { onMount } from 'svelte';

	import { SvgIcon } from '../../services/elements';
	import { device } from '../../services/utilities/general';

	export let tiny: boolean = false;
	export let search: boolean = false;
	export let id: string = '';
	export let className: string = '';
	export let mobileColumnsIndex = undefined;
	export let clickable: boolean = false;
	export let onClickWeb: any = undefined;
	export let clearStoreWeb: any = undefined;
	export let sortableColumnsIndex = undefined;
	export let tableHeaders = undefined;
	export let tableData = undefined;
	export let headerClass = undefined;
	export let rowsFields = [];
	//mobileColumnsIndex is those column index show on mobile view

	if (mobileColumnsIndex && mobileColumnsIndex.indexOf(',') > -1) {
		mobileColumnsIndex = mobileColumnsIndex.split(',');
	}
	if (sortableColumnsIndex && sortableColumnsIndex.indexOf(',') > -1) {
		sortableColumnsIndex = sortableColumnsIndex.split(',');
	}

	let mobileColumnsClass = '';

	let ref;
	let searchString = '';
	let isSearching = false;
	let recSearchTmr;

	if (mobileColumnsIndex) {
		for (let col of mobileColumnsIndex) {
			mobileColumnsClass += ' mc-' + col;
		}
	}

	let THs;
	const sort = (event) => {
		if (ref && event.target && (event.target.classList.contains('sort-asc') || event.target.classList.contains('sort-desc'))) {
			console.log('click happend');
			changeSortIcon(event);
		}
	};

	onMount(() => {
		if (ref) {
			//   ref.querySelectorAll("thead > th").classList.add("dn")
			THs = ref.querySelectorAll('thead > tr> th');
			if (sortableColumnsIndex && sortableColumnsIndex.length) {
				document.addEventListener('click', sort);
				addSortIcons();
			}
		}
	});

	const addSortIcons = () => {
		if (THs) {
			for (let i = 0; i < THs.length; i++) {
				if (sortableColumnsIndex.includes(i.toString())) {
					THs[i].insertAdjacentHTML('beforeend', `<span class='sort-icon'><img class='sort-asc' src='/ui/public/content/icons/sort-amount-asc.svg' alt='sort' /></span>`);
				}
			}
		}
	};

	const changeSortIcon = (event) => {
		if (event && event.target) {
			let th = event.target.closest('th');
			if (th.querySelector('img').classList.contains('sort-asc')) {
				th.querySelector('img').setAttribute('src', '/ui/public/content/icons/sort-amount-desc.svg');
				th.querySelector('img').classList.remove('sort-asc');
				th.querySelector('img').classList.add('sort-desc');
				// sort that column ascending
				sortTable(th.cellIndex + 1);
			} else {
				th.querySelector('img').setAttribute('src', '/ui/public/content/icons/sort-amount-asc.svg');
				th.querySelector('img').classList.add('sort-asc');
				th.querySelector('img').classList.remove('sort-desc');
				// sort that column descending
				sortTable(th.cellIndex + 1, true);
			}
			return;
		}
	};

	function compareValues(a, b) {
		return a < b ? -1 : a > b ? 1 : 0;
	}

	function compareValuesDesc(a, b) {
		return a > b ? -1 : a < b ? 1 : 0;
	}

	function sortTable(column, desc = false) {
		// get all the rows in this table:
		let rows = Array.from(ref.querySelectorAll(`tr.gridRow`));
		// but ignore the heading row:
		// rows = rows.slice(1);

		// set up the queryselector for getting the indicated
		// column from a row, so we can compare using its value:
		let qs = `td:nth-child(${column})`;
		// and then just... sort the rows:
		rows.sort((r1, r2) => {
			// get each row's relevant column
			let t1 = r1.querySelector(qs);
			let t2 = r2.querySelector(qs);
			// and then effect sorting by comparing their content:
			if (desc) {
				return compareValuesDesc(t1.textContent, t2.textContent);
			}
			return compareValues(t1.textContent, t2.textContent);
		});

		rows.forEach((row) => ref.appendChild(row));
	}

	const searchTable = () => {
		clearTimeout(recSearchTmr);
		recSearchTmr = setTimeout(function () {
			isSearching = true;

			var filter, table, tr, td, i, txtValue;
			filter = searchString.toUpperCase();
			table = document.getElementById(id);
			tr = table.querySelector('tbody').getElementsByTagName('tr');

			// Loop through all table rows, and hide those who don't match the search query
			for (i = 0; i < tr.length; i++) {
				td = tr[i].querySelectorAll('td');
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
		}, 250);
	};

	const handleTableClick = (event) => {
		if (!mobileColumnsIndex) return;
		let target = event.target;
		let tHeads = ref.querySelectorAll('thead th');
		let colCount = tHeads.length;

		if (target) {
			let parentTR = target.closest('tr');
			let mTable = target.closest('table');
			let tData = parentTR.querySelectorAll('td');

			// removing .toggled from untracked element
			mTable.querySelectorAll('tbody tr').forEach((element) => {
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
				tData.forEach((element, i) => {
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

	const handleTableClickWeb = (event) => {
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
			mTable.querySelectorAll('tbody tr').forEach((element) => {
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
</script>

<div class="grid_regular borderRadius shadow-normal">
	{#if search && id}
		<!-- id is mendatory for search feature -->
		<div class="recSearchWrp mt-4">
			<span>
				{#if isSearching}
					<SvgIcon icon="animated-fixed-loader" fill="grey" className="svg-16" />
				{:else}
					<SvgIcon icon="search-find" fill="grey" className="svg-16" />
				{/if}
			</span>
			<input type="text" id="recSearchA" class="recSearch form-control" bind:value={searchString} on:keyup={searchTable} on:paste={searchTable} placeholder="Search..." autocomplete="off" />
		</div>
	{/if}
	<table
		{id}
		bind:this={ref}
		on:click={$device.mobile ? handleTableClick : handleTableClickWeb}
		class:mobileTable={$device.mobile && mobileColumnsIndex}
		class="cell-valignMiddle {tiny ? 'noAction tiny' : ''} {className} {mobileColumnsClass}">
		<thead>
			<tr>
				{#if tableHeaders}
					{#each tableHeaders as header}
						{#if header.toLowerCase() == 'action'}
							<th class="action" />
						{:else}
							<th class={headerClass}>{header}</th>
						{/if}
					{/each}
				{/if}
			</tr>
		</thead>

		<tbody>
			{#if tableData}
				{#each tableData as data}
					<tr class="gridRow">
						{#if typeof data == 'object' && rowsFields.length}
							{#each rowsFields as name}
								<td>{data[name]}</td>
							{/each}
						{/if}
					</tr>
				{/each}
			{/if}
		</tbody>
	</table>
</div>

<style>
	:global(span.sort-icon > img) {
		width: 15px;
		height: 15px;
		margin: 0px 5px;
		cursor: pointer;
	}
	:global(tr.gridRowToggled, .tempWeb) {
		background: white;
	}
	:global(.tbl_row_focused > tbody > tr) {
		opacity: 0.5;
		transition: opacity 0.2s ease;
		-webkit-transition: opacity 0.2s ease;
	}
	:global(.tbl_row_focused tr.gridRowToggled, .tbl_row_focused tr.tempWeb) {
		opacity: 1;
	}
	:global(.tbl_row_focused tr.tempWeb) {
		-webkit-animation: shadowbiganimate 0.4s forwards ease;
		animation: shadowbiganimate 0.4s forwards ease;
		position: relative;
		z-index: 5;
	}

	:global(table.mobileTable > tbody > tr:not(.tempTR) > td:nth-child(1):before) {
		content: '';
		display: inline-block;
		background: url('/ui/public/content/icons/arrow-down.svg') no-repeat;
		background-position: 0px 3px;
		width: 13px;
		height: 14px;
		margin-right: 7px;
	}
	:global(table.mobileTable > tbody > tr.toggled:not(.tempTR) > td:nth-child(1):before) {
		content: '';
		display: inline-block;
		background: url('/ui/public/content/icons/arrow-up.svg') no-repeat;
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
		background: url('/ui/public/content/icons/arrow-down.svg') no-repeat;
		background-position: 0px 3px;
		width: 13px;
		height: 14px;
		margin-left: 10px;
	}
	:global(table > tbody > tr.toggled.clickable > td:last-child::after) {
		content: '';
		display: inline-block;
		background: url('/ui/public/content/icons/arrow-up.svg') no-repeat;
		background-position: 0px 3px;
		width: 13px;
		height: 14px;
		margin-left: 10px;
	}

	:global(tr.clickable) {
		cursor: pointer;
	}
</style>
