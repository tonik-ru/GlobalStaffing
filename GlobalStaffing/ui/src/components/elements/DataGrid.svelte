<script lang="ts">
	import { onMount } from 'svelte';
	import { Table, Device, SvgIcon, Dropdown } from './../../services/elements';
	import { device } from './../../services/utilities/general';

	let randomN = Math.floor(Math.random() * 10000);
	export let id: string = 'dg-' + randomN;
	export let search: boolean | Array<number> = false; // [0,1,2] will only allow to search TD indexes from this array
	export let className: string = '';
	export let componentClass: string = '';
	export let kind = ''; // minimal
	export let flex = false;
	export let compact = false;

	let ref;
	let THs = [];
	onMount(() => {
		collectTHs();
	});

	const collectTHs = () => {
		if (!ref) return;
		let el_THs = ref.querySelector('.grid-header').querySelectorAll('.grid-column');

		for (let i = 0; i < el_THs.length; i++) {
			if (search && typeof search == 'object' && search.length > 0) {
				if (!search.includes(i)) continue;
			}

			let tc = el_THs[i].textContent;
			if (!tc) continue;
			THs.push({ text: tc, value: i });
		}
		THs = THs;
		console.log(THs);
	};

	let searchString = '';
	let isSearching = false;
	let recSearchTmr;
	let searchIsolate;
	function searchTable() {
		clearTimeout(recSearchTmr);
		recSearchTmr = setTimeout(function () {
			isSearching = true;

			var filter, table, tr, td, i, txtValue;
			filter = searchString.toUpperCase();
			table = document.getElementById(id);
			tr = table.querySelectorAll('.grid-row');

			// Loop through all table rows, and hide those who don't match the search query
			for (i = 0; i < tr.length; i++) {
				if (filter === '') {
					tr[i]['style'].display = '';
					continue;
				}
				if (searchIsolate && searchIsolate !== -100) {
					td = [tr[i].querySelectorAll('.grid-column')[searchIsolate]];
				} else {
					td = tr[i].querySelectorAll('.grid-column');
				}
				var found = false;
				tdsearch: for (let a = 0; a < td.length; a++) {
					if (td[a]) {
						txtValue = td[a].textContent || td[a].innerText;
						if (txtValue.toUpperCase().indexOf(filter) > -1) {
							//tr[i].style.display = "";
							found = true;
							break tdsearch;
						} else {
							found = false;
						}
					}
				}
				if (found) {
					tr[i]['style'].display = '';
				} else {
					tr[i]['style'].display = 'none';
				}
			}
			setTimeout(function () {
				isSearching = false;
			}, 200);
		}, 250);
	}

	const clearSearch = () => {
		searchString = '';
		searchTable();
	};
</script>

<div
	{id}
	bind:this={ref}
	class="bbDG {!$device.mobile ? 'grid_regular b-r' : 'dt w100'} {className} {kind ? 'kind-' + kind : ''} {compact ? 'compact' : ''}"
	class:shadow-normal={!$device.mobile && kind != 'minimal'}>
	{#if search && id}
		<!-- id is mendatory for search feature -->
		<div class="dgSearch d-flex flex-row gap-1">
			<Dropdown className="wfc minW20" forceDefault={[{ text: 'Any', value: -100 }]} bind:selectedValue={searchIsolate} items={THs} on:select={searchTable} />
			<div class="flex-1 p-r z2 d-flex">
				<span class="p-a z3 top-50 translate-middle-y ms-3" style="height:23px">
					{#if isSearching}
						<SvgIcon icon="animated-fixed-loader" fill="grey" className="svg-16" />
					{:else}
						<SvgIcon icon="search-find" fill="grey" className="svg-16" />
					{/if}
				</span>
				<input type="text" id="recSearchA" class="recSearch form-control pl40 pr40" bind:value={searchString} on:input={searchTable} placeholder="Search..." autocomplete="off" />

				{#if searchString != ''}
					<span class="p-a z3 top-50 translate-middle-y " style="right: 15px; cursor: pointer;" on:click={clearSearch}>
						<span class="bg-default p5 br-100 d-flex justify-content-center align-items-center" style="width:24px; height:24px;">
							<SvgIcon icon="close" className="svg-10 p0 m0" />
						</span>
					</span>
				{/if}
			</div>
			<slot name="additionalToolbar" />
		</div>
	{/if}
	<div class="dataGrid {componentClass}" class:flex>
		<slot />
	</div>
</div>

<style>
	@media (min-width: 768px) {
		.dataGrid {
			display: table;
			width: 100%;
		}
		:global(.grid-header) {
			width: 100%;
			display: table-row;
			vertical-align: middle;
			height: 50px;
			border-top: 1px solid #dfe2ef;
			border-bottom: 1px solid #dfe2ef;
			background: #f7f8fa;
			color: #6a7286;
			font-size: 14px;
			font-weight: bold;
		}
		:global(.grid-header .grid-column:first-child) {
			padding-left: 20px;
		}
		:global(.grid-header .flex-column:last-child) {
			padding-right: 20px;
		}
		:global(.grid-row) {
			width: 100%;
			display: table-row;
		}
		:global(.grid-row:hover) {
			box-shadow: 0 0 26px -8px rgb(16 61 138 / 13%);
		}
		:global(.grid-row:nth-child(2n + 1)) {
			background: #fcfcfc;
		}
		:global(.grid-row .grid-column:first-child) {
			padding-left: 20px;
		}
		:global(.grid-row .grid-column:last-child) {
			padding-right: 20px;
		}
		:global(.grid-row .grid-column.action) {
			padding-right: 5px;
		}
		:global(.grid-column) {
			display: table-cell;
			padding: 17px 9px;
		}
		:global(.grid-row .grid-column) {
			border-bottom: 1px solid var(--border-color-light);
			vertical-align: top;
		}
		:global(.grid-header .grid-column) {
			padding: 0 9px;
			height: auto;
			vertical-align: middle;
		}
		:global(.grid-header .action) {
			width: 5%;
			white-space: nowrap;
		}
		:global(.grid-row .action) {
			padding: 0 5px;
			vertical-align: middle;
		}

		/* flex */
		:global(.dataGrid.flex) {
			display: flex;
			width: 100%;
			flex-direction: column;
		}
		:global(.dataGrid.flex .grid-header) {
			display: flex;
			width: 100%;
			padding: 0 !important;
			margin-bottom: 8px;
		}
		:global(.dataGrid.flex .grid-row) {
			display: flex;
			width: 100%;
			flex-direction: row;
			padding: 0 !important;
		}
		:global(.dataGrid.flex .grid-column) {
			display: flex;
			width: auto;
			flex: 1;
			padding: 12px 10px !important;
		}
		:global(.dataGrid.flex .grid-column.action) {
			display: flex;
			width: 50px;
			max-width: 50px;
			flex: auto;
			padding: 0 !important;
			padding-right: 8px !important;
			align-items: center;
		}

		/* minimal */

		:global(.kind-minimal) {
			background: none;
			border: none;
		}
		:global(.kind-minimal .dataGrid) {
			border-collapse: separate;
			border-spacing: 0 5px;
		}
		:global(.kind-minimal .grid-header) {
			background: none;
			border: none;
			font-weight: 600;
			height: 30px;
			color: var(--text-muted-light);
			font-size: 11px;
		}
		:global(.kind-minimal .grid-row) {
			border: none;
			background: none !important;
			box-shadow: var(--shadow-ticket);
			padding-bottom: 10px;
			margin-bottom: 0.5em;
			border-radius: var(--border-radius);
		}
		:global(.kind-minimal .grid-row .grid-column) {
			border: none;
			background: var(--bg-white);
		}
		:global(.kind-minimal .grid-row .grid-column:first-of-type) {
			border-top-left-radius: var(--border-radius);
			border-bottom-left-radius: var(--border-radius);
		}
		:global(.kind-minimal .grid-row .grid-column:last-of-type) {
			border-top-right-radius: var(--border-radius);
			border-bottom-right-radius: var(--border-radius);
		}

		/* compact */
		:global(.bbDG.compact .grid-column) {
			padding: 2px 3px;
		}
		:global(.bbDG.compact .dataGrid > .grid-row:hover .grid-column) {
			background: var(--table-th-bg) !important;
		}
		:global(.bbDG.compact .grid-row .grid-column:first-of-type) {
			padding-left: 5px;
		}
		:global(.bbDG.compact .dataGrid) {
			border-collapse: separate;
			border-spacing: 0 1px;
		}
	}

	@media (max-width: 767px) {
		:global(.grid-row) {
			background: white;
			border-radius: var(--border-radius);
			padding: 20px;
			box-shadow: var(--shadow-m);
			position: relative;
			display: flex;
		}
		:global(.grid-row:not(:last-of-type)) {
			margin-bottom: 10px;
		}
		:global(.grid-column.title) {
			order: 1;
		}
		:global(.grid-row > div:not(.title)) {
			order: 2;
		}
		:global(.grid-column.action) {
			position: absolute;
			top: 10px;
			right: 10px;
		}
	}
</style>
