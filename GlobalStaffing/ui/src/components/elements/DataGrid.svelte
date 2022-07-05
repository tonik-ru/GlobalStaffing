<script lang="ts">
	import { onMount, createEventDispatcher, onDestroy } from 'svelte';
	import { SvgIcon, Dropdown, CheckboxBasic } from './../../services/elements';
	import { device } from './../../services/utilities/general';
	import { sortTable, filterTable } from '../../services/utilities/tablehandler';

	let randomN = Math.floor(Math.random() * 10000);
	export let id: string = 'dg-' + randomN,
		search: boolean | Array<number> = false, // [0,1,2] will only allow to search TD indexes from this array
		className: string = '',
		componentClass: string = '',
		thClass: string = '',
		kind = '', // minimal
		flex = false,
		col = false,
		compact = false,
		selectable = false,
		sortable = false,
		sortingID = undefined,
		sortDecending = false,
		headerCheckboxChecked = false,
		noApiSorting: boolean = false,
		sortableColumnsIndex = undefined,
		allowHorizontalScroll = false,
		stickyHeader = true,
		// dynamic tables
		dynamicData = [],
		dynamicHeaders: Array<header> = [],
		headerConstructor = '',
		columnConstructor = '',
		mobileColumnsIndex = undefined,
		filterColumns = undefined,
		clickable: boolean = false,
		onClickWeb: any = undefined,
		clearStoreWeb: any = undefined;

	let headerTextKey = 'text';
	let headerTypeKey = 'type';
	let headerClassKey = 'class';
	let columnTextKey = 'text';
	let columnTypeKey = 'type';

	interface header {
		text: string;
		col?: number;
		component?: any;
		class?: string;
		id?: string | number;
	}
	interface column {
		key: string;
		component?: any;
		class?: string;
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

	// export let dynamicHeaders: Array<header> = [];
	// export let dynamicColumns: Array<column> = []; // must match desired key names from data object to create columns of the grid

	const dispatch = createEventDispatcher();

	let ref,
		gridRows,
		THs = [],
		searchString = '',
		isSearching = false,
		recSearchTmr,
		searchIsolate,
		prevSortingID = undefined,
		floatScroll = true,
		scrollDivWidth,
		gridRowsTop,
		mobileColumnsClass = '';

	if (sortableColumnsIndex && sortableColumnsIndex.indexOf(',') > -1) {
		sortableColumnsIndex = sortableColumnsIndex.split(',');
	}
	if (mobileColumnsIndex) {
		for (let col of mobileColumnsIndex) {
			mobileColumnsClass += ' mc-' + col;
		}
	}

	let pageHeaderH = 0;
	onMount(async () => {
		await runConstructors();
		if (selectable && !dynamicData) {
			setTimeout(() => {
				slotSelectable();
			}, 2000); // temp change to async
		}
		collectTHs();

		if (noApiSorting && sortableColumnsIndex && sortableColumnsIndex.length) {
			let THs = ref.querySelectorAll('div.g-h > div.g-c');

			document.addEventListener('click', sort);
			addSortIcons(THs, sortableColumnsIndex);
		}

		if (allowHorizontalScroll) {
			ref.addEventListener('wheel', wheelScroll);
			resetWindow();
			windowScroll();
		}

		if (filterColumns && filterColumns.length) {
			new filterTable(ref, filterColumns);
		}
	});

	onDestroy(() => {
		ref.removeEventListener('wheel', wheelScroll);
	});

	const runConstructors = async () => {
		if (headerConstructor != '') {
			let icArr = headerConstructor.split(',');
			for (let c of icArr) {
				let cRepl = c.split(':')[1];
				c = c.split(':')[0];
				switch (c) {
					case 'text':
						headerTextKey = cRepl;
						if (dynamicHeaders.length > 0 && dynamicHeaders[0][headerTextKey] == undefined) {
							headerTextKey = 'text';
						}
						break;
					case 'class':
						headerClassKey = cRepl;
						if (dynamicHeaders.length > 0 && dynamicHeaders[0][headerClassKey] == undefined) {
							headerClassKey = 'class';
						}
						break;
					case 'type':
						headerTypeKey = cRepl;
						if (dynamicHeaders.length > 0 && dynamicHeaders[0][headerTypeKey] == undefined) {
							headerTypeKey = 'type';
						}
						break;
				}
			}
		}

		if (columnConstructor && dynamicData.length) {
			let icArr = columnConstructor.split(',');
			for (let c of icArr) {
				let cRepl = c.split(':')[1];
				c = c.split(':')[0];
				switch (c) {
					case 'text':
						columnTextKey = cRepl;
						if (dynamicData.length > 0 && dynamicData[0][columnTextKey] == undefined && dynamicData[0][0] != undefined && dynamicData[0][0][columnTextKey] == undefined) {
							columnTextKey = 'text';
						}
						break;
					case 'type':
						columnTypeKey = cRepl;
						if (dynamicData.length > 0 && dynamicData[0][columnTypeKey] == undefined && dynamicData[0][0] != undefined && dynamicData[0][0][columnTypeKey] == undefined) {
							columnTypeKey = 'type';
						}
						break;
				}
			}
		}
	};

	const sort = (event) => {
		if (ref && event.target && (event.target.classList.contains('sort-asc') || event.target.classList.contains('sort-desc'))) {
			changeSort(event);
		}
	};

	const addSortIcons = (THs, sortableColumnsIndex) => {
		if (THs.length) {
			for (let i = 0; i < THs.length; i++) {
				if (sortableColumnsIndex.includes(i.toString())) {
					THs[i].insertAdjacentHTML('beforeend', `<span class='sort-icon'><img class='sort-asc' src='/ui/public/content/icons/sort-amount-asc.svg' alt='sort' /></span>`);
				}
			}
		}
	};

	const changeSort = (event) => {
		if (event && event.target) {
			let th = event.target.closest('div.g-c'),
				_THs = Array.prototype.slice.call(ref.querySelectorAll('div.g-h > div.g-c'));
			/* converting to Array for getting the div index from th reference */

			if (!th || !_THs.length) return;
			let thImg = th.querySelector('img');
			if (!thImg) return;

			if (thImg.classList.contains('sort-asc')) {
				thImg.setAttribute('src', '/ui/public/content/icons/sort-amount-desc.svg');
				thImg.classList.remove('sort-asc');
				thImg.classList.add('sort-desc');
				// sort that column ascending
				sortRows(_THs.indexOf(th), true);
			} else {
				thImg.setAttribute('src', '/ui/public/content/icons/sort-amount-asc.svg');
				thImg.classList.add('sort-asc');
				thImg.classList.remove('sort-desc');
				// sort that column descending
				sortRows(_THs.indexOf(th));
			}
			return;
		}
	};

	const compareValues = (a, b) => {
		return a < b ? -1 : a > b ? 1 : 0;
	};

	const compareValuesDesc = (a, b) => {
		return a > b ? -1 : a < b ? 1 : 0;
	};

	const sortRows = (column, desc = false) => {
		// get all the rows in this grid:
		let rows = Array.from(ref.querySelectorAll('div.g-r')),
			qs = `div:nth-child(${column + 1})`; //nth child start from 1, nothing on 0 index

		rows.sort((r1: any, r2: any) => {
			let t1 = r1.querySelector(qs),
				t2 = r2.querySelector(qs);

			if (!t1 || !t2) return;
			if (desc) {
				return compareValuesDesc(t1.firstChild.textContent, t2.firstChild.textContent);
			}
			return compareValues(t1.firstChild.textContent, t2.firstChild.textContent);
		});

		rows.forEach((row) => gridRows.appendChild(row));
	};

	const collectTHs = () => {
		if (!ref) return;
		let el_Head = ref.querySelector('.g-h');
		if (!el_Head) return;
		let el_THs = el_Head.querySelectorAll('.g-c');

		for (let i = 0; i < el_THs.length; i++) {
			if (search && typeof search == 'object' && search.length > 0) {
				if (!search.includes(i)) continue;
			}

			let tc = el_THs[i].textContent;
			if (!tc) continue;
			THs.push({ text: tc, value: i });
		}
		THs = THs;
	};

	function searchTable() {
		clearTimeout(recSearchTmr);
		recSearchTmr = setTimeout(function () {
			isSearching = true;

			var filter, table, tr, td, i, txtValue;
			filter = searchString.toUpperCase();
			table = document.getElementById(id);
			tr = table.querySelectorAll('.g-r');

			// Loop through all table rows, and hide those who don't match the search query
			for (i = 0; i < tr.length; i++) {
				if (filter === '') {
					tr[i]['style'].display = '';
					continue;
				}
				if (searchIsolate && searchIsolate !== -100) {
					td = [tr[i].querySelectorAll('.g-c')[searchIsolate]];
				} else {
					td = tr[i].querySelectorAll('.g-c');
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

	const slotSelectable = () => {
		if (!ref) return;
		let el_Head = ref.querySelector('.g-h');
		let el_Rows = ref.querySelectorAll('.g-r');
		let checkbox = "<input type='checkbox' />";
		el_Head.insertAdjacentHTML('afterbegin', '<div class="g-c hc_ignore align-vm w1">' + checkbox + '</div>');
		for (let row of el_Rows) {
			row.insertAdjacentHTML('afterbegin', '<div class="g-c hc_ignore align-vm w1">' + checkbox + '</div>');
		}
	};

	/* header checkbox */
	const headerCheckboxHandle = (checked) => {
		if (checked) {
			dispatch('check');
		} else {
			dispatch('uncheck');
		}
	};

	const handleSorting = (id) => {
		sortingID = id;
		if (prevSortingID != sortingID) {
			sortDecending = false;
		} else {
			sortDecending = !sortDecending;
		}
		prevSortingID = sortingID;
		dispatch('sorted');
	};

	let rwTmr,
		cScrTmr,
		refScoller,
		refInner,
		stuckHdr = false,
		cloneHdr: any,
		refGridHeader,
		refGridHeaderH = 0;

	$: scrollParentWidth = ref && ref.offsetWidth;

	const resetWindow = () => {
		clearTimeout(rwTmr);
		rwTmr = setTimeout(() => {
			if (ref) {
				// let bbHeader = document.getElementById('bbHeader');
				let bbHeader = document.querySelector('header'), // so it will use height without notice of the header
					rowsBottom = ref.getBoundingClientRect().bottom + 20,
					windowHeight = window.innerHeight,
					windowWidth = window.innerWidth;

				if (bbHeader) pageHeaderH = $device.mobile ? 2 : bbHeader.offsetHeight;
				if (gridRows) scrollDivWidth = gridRows.offsetWidth;

				/*
				 * windowHeight < rowsBottom
				 * checks if rows height within the viewport, so it doesn't need float scroll
				 *
				 * ref.getBoundingClientRect().top + 50 < windowHeight
				 * this ensure bottom scrollbar only visible when DataGrid into the viewport
				 */
				floatScroll = windowHeight < rowsBottom && ref.getBoundingClientRect().top + 50 < windowHeight;
				scrollParentWidth = ref.offsetWidth;

				if (windowWidth >= 1200) {
					if (scrollParentWidth == scrollDivWidth) {
						allowHorizontalScroll = false;
					} else {
						allowHorizontalScroll = true;
					}
				}

				if (cloneHdr) {
					cloneHdr.style.width = ref.offsetWidth + 'px';
					cloneHdr.style.top = pageHeaderH + 'px';
					cloneHdr.style.left = ref.getBoundingClientRect().left + 'px';
				}

				if (refGridHeader) refGridHeaderH = refGridHeader.offsetHeight;
			}
		}, 10);
	};

	const windowScroll = () => {
		clearTimeout(cScrTmr);
		cScrTmr = setTimeout(() => {
			if (ref && stickyHeader) {
				let rowsBottom = ref.getBoundingClientRect().bottom + 20,
					windowHeight = window.innerHeight;
				gridRowsTop = ref.offsetTop;
				floatScroll = windowHeight < rowsBottom && ref.getBoundingClientRect().top + 50 < windowHeight;

				if (window.scrollY + pageHeaderH + refGridHeaderH > gridRowsTop + refGridHeaderH) {
					stickHead(true);
				} else {
					stickHead(false);
				}
				// 50px is the height of the sticky header
				if (ref.getBoundingClientRect().bottom < pageHeaderH + refGridHeaderH) {
					stickHead(false);
				}
			}
		}, 10);
	};

	const stickHead = (stick) => {
		if (stick && !stuckHdr && !cloneHdr) {
			let hdr = refGridHeader;
			if (!hdr) return;

			stuckHdr = true;
			cloneHdr = hdr.cloneNode(true);
			cloneHdr.className += ' hdr_stick overflow-x-h';

			document.body.appendChild(cloneHdr);
			cloneHdr.className += ' d-flex align-items-center';
			let o_gc: any = hdr.querySelectorAll('.g-c'),
				clone_gc: any = cloneHdr.querySelectorAll('.g-c');
			for (let i in o_gc) {
				if (clone_gc[i] && typeof clone_gc[i] == 'object' && o_gc[i]) {
					clone_gc[i].style.width = o_gc[i].offsetWidth + 'px';
					clone_gc[i].style.minWidth = o_gc[i].offsetWidth + 'px';
					// clone_gc[i].className += ' pt10';
				}
			}
		} else if (!stick && stuckHdr && cloneHdr) {
			stuckHdr = false;
			document.body.removeChild(cloneHdr);
			cloneHdr = null;
		}
		resetWindow();
	};

	const wheelScroll = (e) => {
		if (!e.shiftKey) return;
		const race = Math.abs(e.deltaY) * 4;
		let direction = e.deltaY > 0 ? 'right' : 'left',
			scrollDirection = {
				right: (a, b) => (a += b),
				left: (a, b) => (a -= b),
			};
		ref.scrollLeft = scrollDirection[direction](ref.scrollLeft, race);
		if (refScoller) refScoller.scrollLeft = scrollDirection[direction](refScoller.scrollLeft, race);
		if (refGridHeader) refGridHeader.scrollLeft = scrollDirection[direction](refGridHeader.scrollLeft, race);

		e.preventDefault();
	};

	const handleScroll = () => {
		if (ref) {
			let bottomScrollBar = refScoller && refScoller.scrollLeft;
			refInner.scrollLeft = bottomScrollBar;

			if (stickyHeader) {
				let gridHeader = document.querySelector(`#gridHeader${id}.hdr_stick`);
				if (gridHeader) gridHeader.scrollLeft = bottomScrollBar;
			}
		}
	};

	let touchstartX = 0,
		touchendX = 0,
		touchDirection = '';

	const handleTouch = (e) => {
		let touchScroll = {
			right: (a, b) => a - b,
			left: (a, b) => a + b,
		};

		if (touchendX && e.changedTouches[0].screenX < touchendX) touchDirection = 'left';
		if (touchendX && e.changedTouches[0].screenX > touchendX) touchDirection = 'right';
		setTimeout(() => {
			touchendX = e.changedTouches[0].screenX;
		}, 10);

		ref.scrollLeft = touchDirection && touchScroll[touchDirection](ref.scrollLeft, 5);
	};

	const handleTableClick = (event) => {
		if (!mobileColumnsIndex) return;
		let target = event.target;
		let tHeads = ref.querySelectorAll('.grHead .g-c');
		let colCount = tHeads.length;

		if (target) {
			let parentTR = target.closest('.grTr');
			let mTable = target.closest('.g-body');
			let tData = parentTR.querySelectorAll('.grTd');

			// removing .toggled from untracked element
			mTable.querySelectorAll('.grTr').forEach((element) => {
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

					if (ref.querySelector('.gridRowToggled')) {
						ref.querySelector('.gridRowToggled').classList.remove('gridRowToggled');
					}
				}
				mTable.classList.add('tbl_row_focused');
				parentTR.classList.add('gridRowToggled');
				parentTR.classList.add('toggled'); // for change icon

				let _table = "<div  class='collapsedFieldData'>";
				tData.forEach((element, i) => {
					if (mobileColumnsIndex && !mobileColumnsIndex.includes(i.toString())) {
						if (!tHeads[i].classList.contains('action')) {
							_table += "<div class='ffff g-r grid_extra_line'>";
							_table += '<div class="g-c"><b>' + tHeads[i].textContent + ': </b></div>';
							_table += '<div class="g-c"><span>' + element.textContent + '</span></div>';
							_table += '</div>';
						}
					}
				});
				_table += '</div>';
				parentTR.insertAdjacentHTML('afterEnd', "<div class='tempTR'><div colspan='" + colCount + "'>" + _table + '</div></div>');
			}
		}
	};
	const handleTableClickWeb = (event) => {
		if (!clickable || typeof onClickWeb != 'function') return; // not processing if clickable is false
		let target = event.target;
		if (target) {
			let mTable = target.closest('.g-body');
			let parentTR = target.closest('.grTr');
			if (!parentTR.classList.contains('clickable')) return;

			if (!parentTR.classList.contains('toggled')) {
				// so its dont call api on closing the toggle
				event.fullTR = parentTR;
				onClickWeb(event);
			} else {
				clearStoreWeb();
			}
			// removing .toggled from untracked element
			mTable.querySelectorAll('.grTr').forEach((element) => {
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

<svelte:window on:resize={resetWindow} on:scroll={windowScroll} on:touchend={() => (touchendX = 0)} on:touchmove={handleTouch} on:touchstart={(e) => (touchstartX = e.changedTouches[0].screenX)} />

<div
	{id}
	bind:this={ref}
	class="bbDG {!$device.mobile ? 'grid_regular b-r' : 'dt w100'} {className} {kind ? 'kind-' + kind : ''} {compact ? 'compact' : ''} msn {allowHorizontalScroll
		? 'd-flex flex-column mb-2 hScr'
		: ''}  {mobileColumnsClass}"
	class:mobileTable={$device.mobile && mobileColumnsIndex}
	class:isCoulmnIndex={mobileColumnsIndex}
	class:shadow-ticket={!$device.mobile && kind != 'minimal'}
	on:click={$device.mobile ? handleTableClick : handleTableClickWeb}>
	{#if search && id}
		<!-- id is mendatory for search feature -->
		<div class="dgSearch d-flex flex-row gap-1 p-3">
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
	<div class="overflow-x-h" bind:this={refInner}>
		<div class="dataGrid {componentClass}" bind:this={gridRows} class:flex class:layout_columns={col}>
			{#if dynamicHeaders.length}
				<div
					id="gridHeader{id}"
					class="g-h grHead dynamic_h {$device.mobile ? 'd-flex flex-row' : ''}  {mobileColumnsClass}"
					bind:this={refGridHeader}
					class:nowrap={allowHorizontalScroll}
					class:isCoulmnIndex={mobileColumnsIndex}>
					{#each dynamicHeaders as header}
						{#if header}
							<div
								class="g-c {thClass} {col ? `col-${header.col}` : ''} {header[headerTextKey] && header[headerTextKey].toLowerCase() == 'action' ? 'action' : ''} {header[headerClassKey]
									? header[headerClassKey]
									: ''}"
								class:sortable={sortable && header.id}
								class:pt5={$device.mobile}
								on:click={!noApiSorting && sortable && header.id ? () => handleSorting(header.id) : undefined}>
								{#if header.component}
									{#if header.component == 'CheckboxBasic'}
										<CheckboxBasic bind:checked={headerCheckboxChecked} on:check={() => headerCheckboxHandle(true)} on:uncheck={() => headerCheckboxHandle(false)} />
									{/if}
								{/if}
								{#if header[headerTextKey] && header[headerTextKey].toLowerCase() != 'action'}
									{header[headerTextKey]}
									{#if sortable && header.id && sortingID === header.id}
										<SvgIcon icon="sort-down" size={12} className={sortDecending ? 'r180' : ''} />
									{/if}
								{/if}
							</div>
						{/if}
					{/each}
				</div>
			{/if}
			{#if dynamicData && dynamicData.length}
				<!-- Data processing here -->
				{#each dynamicData as row}
					<div class="g-r flex-wrap">
						{#if Array.isArray(row) && row.length}
							{#each row as column}
								<div class="g-c">
									{column[columnTextKey]}
								</div>
							{/each}
						{/if}
					</div>
				{/each}
			{:else}
				<slot />
			{/if}
		</div>
	</div>

	{#if allowHorizontalScroll && !$device.mobile}
		<div bind:this={refScoller} class="scrollable-content" class:floatScroll on:scroll={() => handleScroll()} style="width: {scrollParentWidth}px;">
			<div class="dib height-1" style="width: {scrollDivWidth}px;" />
		</div>
	{/if}
</div>

<style>
	@-moz-document url-prefix() {
		:global(.height-1) {
			height: 1px;
		}
	}
	.floatScroll {
		position: fixed;
		bottom: 3px;
	}
	.scrollable-content {
		overflow-x: auto;
		overflow-y: hidden;
		height: 11px;
	}
	.scrollable-content::-webkit-scrollbar {
		-webkit-appearance: none;
	}
	.scrollable-content::-webkit-scrollbar:horizontal {
		height: 11px;
	}
	.scrollable-content::-webkit-scrollbar-thumb {
		border-radius: 8px;
		background-color: rgba(0, 0, 0, 0.5);
	}
	.scrollable-content::-webkit-scrollbar-thumb:hover {
		background-color: var(--color-primary);
	}
	.scrollable-content::-webkit-scrollbar-track {
		background-color: var(--bg-white);
		border-radius: 8px;
	}

	:global(.g-c.sortable) {
		cursor: pointer;
		position: relative;
		padding-right: 17px !important;
	}
	:global(.g-c.sortable > svg) {
		position: absolute;
		right: 0;
		top: calc(50% - 6px);
	}

	:global(.dynamic_h.hdr_stick) {
		position: fixed;
		top: 0;
		left: 0;
		z-index: 10;
	}

	.dg-hs {
		display: flex !important;
		overflow-x: auto !important;
	}
	:global(.dg-hs .g-h > .g-c) {
		white-space: nowrap;
	}

	:global(.g-h) {
		width: 100%;
		display: table-row;
		vertical-align: middle;
		border-top: 1px solid var(--table-th-border-color);
		border-bottom: 1px solid var(--table-th-border-color);
		background: var(--table-th-bg);
		color: var(--table-th-text-color);
		font-weight: bold;
	}

	@media (min-width: 768px) {
		.dataGrid {
			display: table;
			width: 100%;
		}
		:global(.g-h) {
			height: 50px;
			font-size: 14px;
		}
		:global(.g-h .g-c:first-child) {
			padding-left: 20px;
		}
		:global(.g-h .flex-column:last-child) {
			padding-right: 20px;
		}
		:global(.g-r) {
			width: 100%;
			display: table-row;
		}
		:global(.g-r:hover) {
			box-shadow: 0 0 26px -8px rgb(16 61 138 / 13%);
		}
		:global(.g-r:nth-child(2n + 1)) {
			background: var(--table-zebra-even);
		}
		:global(.g-r .g-c:first-child) {
			padding-left: 20px;
		}
		:global(.g-r .g-c:last-child) {
			padding-right: 20px;
		}
		:global(.g-r .g-c.action) {
			padding-right: 5px;
		}
		:global(.g-c) {
			display: table-cell;
			padding: 17px 9px;
		}
		:global(.g-r .g-c) {
			border-bottom: 1px solid var(--border-color-light);
			vertical-align: top;
		}
		:global(.g-h .g-c) {
			padding: 0 9px;
			height: auto;
			vertical-align: middle;
		}
		:global(.g-h .action) {
			width: 5%;
			white-space: nowrap;
		}
		:global(.g-r .action) {
			padding: 0 5px;
			vertical-align: middle;
		}

		/* flex */
		:global(.dataGrid.flex) {
			display: flex;
			width: 100%;
			flex-direction: column;
		}
		:global(.dataGrid.flex .g-h) {
			display: flex;
			width: 100%;
			padding: 0 !important;
			margin-bottom: 8px;
		}
		:global(.dataGrid.flex .g-r) {
			display: flex;
			width: 100%;
			flex-direction: row;
			padding: 0 !important;
		}
		:global(.dataGrid.flex .g-c) {
			display: flex;
			width: auto;
			flex: 1;
			padding: 12px 10px !important;
		}
		:global(.dataGrid.flex .g-c.action) {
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
		:global(.kind-minimal .g-h) {
			background: none;
			border: none;
			font-weight: 600;
			height: 30px;
			/* color: var(--text-muted-light); */
			font-size: 11px;
		}
		:global(.kind-minimal .g-r) {
			border: none;
			background: none !important;
			box-shadow: var(--shadow-ticket);
			padding-bottom: 10px;
			margin-bottom: 0.5em;
			border-radius: var(--border-radius);
		}
		:global(.kind-minimal .g-r .g-c) {
			border: none;
			background: var(--bg-white);
		}
		:global(.kind-minimal .g-r .g-c:first-of-type) {
			border-top-left-radius: var(--border-radius);
			border-bottom-left-radius: var(--border-radius);
		}
		:global(.kind-minimal .g-r .g-c:last-of-type) {
			border-top-right-radius: var(--border-radius);
			border-bottom-right-radius: var(--border-radius);
		}

		:global(.g-r-active-temp .g-r-active-temp-content) {
			border-bottom: 1px solid var(--border-color);
		}

		/* compact */
		:global(.kind-minimal.compact .g-r) {
			border: none;
			background: none !important;
			box-shadow: none;
			padding-bottom: 0;
			margin-bottom: 0;
			border-radius: 0;
		}
		:global(.bbDG.compact .g-c) {
			padding: 2px 3px;
			border-bottom: 1px solid var(--border-color);
			border-radius: 0 !important;
		}
		:global(.bbDG.compact .g-r.active > .g-c) {
			border-bottom: none !important;
		}
		:global(.bbDG.compact .dataGrid > .g-r:hover .g-c) {
			background: var(--table-th-bg);
		}
		:global(.bbDG.compact .g-r .g-c:first-of-type) {
			padding-left: 5px;
		}
		:global(.bbDG.compact .dataGrid) {
			border-collapse: separate;
			border-spacing: 0 1px;
		}
	}

	@media (max-width: 767px) {
		:global(.g-h) {
			height: 40px;
		}
		:global(.g-r) {
			background: var(--bg-white);
			border-radius: var(--border-radius);
			padding: 2px;
			box-shadow: var(--shadow-m);
			position: relative;
			display: flex;
		}
		/* :global(.g-r:not(:last-of-type)) {
			margin-bottom: 10px;
		} */
		:global(.g-c.title) {
			order: 1;
		}
		:global(.g-r > div:not(.title)) {
			order: 2;
		}

		:global(.g-r .g-c:first-child) {
			padding-left: 5px;
		}
		:global(.g-r .g-c:last-child) {
			padding-right: 5px;
		}

		:global(.g-c) {
			display: table-cell;
			padding: 15px 7px;
		}

		:global(.g-r .g-c) {
			border-bottom: 1px solid var(--border-color-light);
			vertical-align: top;
		}
		:global(.g-h .g-c) {
			padding: 0 9px;
			height: auto;
			vertical-align: middle;
		}

		:global(.g-c.action) {
			position: absolute;
			top: 10px;
			right: 10px;
		}
	}
	:global(div.mobileTable .grHead .g-c, div.mobileTable.mc-0 .grTr .grTd) {
		display: none;
	}
	:global(div.mobileTable.mc-0 .grHead .g-c:nth-child(1), div.mobileTable.mc-0 .grTr .grTd:nth-child(1)) {
		display: table-cell;
	}
	:global(div.mobileTable.mc-1 .grHead .g-c:nth-child(2), div.mobileTable.mc-1 .grTr .grTd:nth-child(2)) {
		display: table-cell;
	}
	:global(div.mobileTable.mc-2 .grHead .g-c:nth-child(3), div.mobileTable.mc-2 .grTr .grTd:nth-child(3)) {
		display: table-cell;
	}
	:global(div.mobileTable.mc-3 .grHead .g-c:nth-child(4), div.mobileTable.mc-3 .grTr .grTd:nth-child(4)) {
		display: table-cell;
	}
	:global(div.mobileTable.mc-4 .grHead .g-c:nth-child(5), div.mobileTable.mc-4 .grTr .grTd:nth-child(5)) {
		display: table-cell;
	}
	:global(div.mobileTable.mc-5 .grHead .g-c:nth-child(6), div.mobileTable.mc-5 .grTr .grTd:nth-child(6)) {
		display: table-cell;
	}
	:global(div.mobileTable.mc-6 .grHead .g-c:nth-child(7), div.mobileTable.mc-6 .grTr .grTd:nth-child(7)) {
		display: table-cell;
	}
	:global(div.mobileTable.mc-7 .grHead .g-c:nth-child(8), div.mobileTable.mc-7 .grTr .grTd:nth-child(8)) {
		display: table-cell;
	}
	:global(div.mobileTable.mc-8 .grHead .g-c:nth-child(9), div.mobileTable.mc-8 .grTr .grTd:nth-child(9)) {
		display: table-cell;
	}
	:global(div.mobileTable.mc-9 .grHead .g-c:nth-child(10), div.mobileTable.mc-9 .grTr .grTd:nth-child(10)) {
		display: table-cell;
	}
	:global(div.mobileTable.mc-10 .grHead .g-c:nth-child(11), div.mobileTable.mc-10 .grTr .grTd:nth-child(11)) {
		display: table-cell;
	}
	:global(div.mobileTable.mc-11 .grHead .g-c:nth-child(12), div.mobileTable.mc-11 .grTr .grTd:nth-child(12)) {
		display: table-cell;
	}
	:global(div.mobileTable .grTr:not(.tempTR) .grTd:nth-child(1):before) {
		content: '';
		display: inline-block;
		background: url('/ui/public/content/icons/arrow-down.svg') no-repeat;
		background-position: 0px 3px;
		width: 13px;
		height: 14px;
		margin-right: 7px;
	}
	:global(div.mobileTable .grTr.toggled:not(.tempTR) .grTd:nth-child(1):before) {
		content: '';
		display: inline-block;
		background: url('/ui/public/content/icons/arrow-up.svg') no-repeat;
		background-position: 0px 3px;
		width: 13px;
		height: 14px;
		margin-right: 7px;
		/* transform: rotateX(180deg); */
	}
	:global(.g-body) {
		display: table-row-group;
		width: 100%;
	}

	@media (max-width: 767px) {
		:global(.g-body) {
			display: table;
			width: 100%;
		}
		:global(div.mobileTable .grTr .grTd) {
			flex: 1;
		}
		:global(div.mobileTable .grTr .grTd, .isCoulmnIndex.grHead .g-c) {
			flex: 1;
		}

		:global(.collapsedFieldData .g-r .g-c) {
			flex: 1;
			white-space: nowrap;
		}

		:global(.collapsedFieldData .g-r) {
			display: flex;
		}
		:global(.isCoulmnIndex.grHead .g-c, .mc-0 .grTr .grTd) {
			display: none;
		}
		:global(.mc-0.isCoulmnIndex.grHead .g-c:nth-child(1), .mc-1.isCoulmnIndex.grHead .g-c:nth-child(2), .mc-2.isCoulmnIndex.grHead .g-c:nth-child(3), .mc-3.isCoulmnIndex.grHead
				.g-c:nth-child(4), .mc-4.isCoulmnIndex.grHead .g-c:nth-child(5), .mc-5.isCoulmnIndex.grHead .g-c:nth-child(6), .mc-6.isCoulmnIndex.grHead .g-c:nth-child(7), .mc-7.isCoulmnIndex.grHead
				.g-c:nth-child(8), .mc-8.isCoulmnIndex.grHead .g-c:nth-child(9), .mc-9.isCoulmnIndex.grHead .g-c:nth-child(10), .mc-10.isCoulmnIndex.grHead
				.g-c:nth-child(11), .mc-11.isCoulmnIndex.grHead .g-c:nth-child(12)) {
			display: table-cell;
		}
	}
</style>
