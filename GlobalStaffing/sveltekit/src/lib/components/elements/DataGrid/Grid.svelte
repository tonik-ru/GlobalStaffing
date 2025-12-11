<script lang="ts">
	import { onMount, createEventDispatcher, onDestroy } from 'svelte';
	import { SvgIcon, Dropdown, CheckboxBasic, Cell } from '$lib/services/elements';
	import { device, src, assets } from '$lib/services/utilities/general';
	import { sortTable, filterTable } from '$lib/services/utilities/tablehandler';
	import { deepSearch } from '$lib/services/utilities/array';
	import Row from './Row.svelte';
	import CellContentProcessor from './CellContentProcessor.svelte';

	type cellIndexType = {
		[key: number]: { searchFiltered; class?: string; width?: number; unit?: 'px' | '%' };
	};

	type tHeaderConfiguration = {
		cellIndex?: cellIndexType;
		stickyHeader?: boolean;
	};

	type T = $$Generic;

	let randomN = Math.floor(Math.random() * 10000);
	export let id: string = 'dg-' + randomN,
		search: boolean | Array<number> = false, // [0,1,2] will only allow to search TD indexes from this array // empty [] will hide dropdown
		searchSize: 'xs' | 'sm' | 'md' | 'lg' = 'md',
		searchItems: any[] = [],
		searchResultItems: any[] = [],
		className: string = '',
		componentClass: string = '',
		thClass: string = '',
		rowClass: string = '',
		cellClass: string = '',
		actionCellClass: string = '',
		searchClass: string = '',
		height: number | undefined | string = undefined,
		maxHeight: number | undefined | string = undefined,
		kind = '', // minimal
		mode: 'flex' | 'col' | 'table' = 'table',
		modeMobile: 'flex' | 'col' | 'table' = 'flex',
		compact = false,
		semiCompact = false,
		selectable = false,
		sortable = false,
		sortableColumnsIndex: string | string[] | undefined = undefined,
		allowToggle = true,
		sortingID: string | number | undefined = undefined,
		sortDecending = false,
		apiSorting: boolean = false,
		allowHorizontalScroll = false,
		fixColWidths = false, // recommended to set to true when using with virtual list
		headerConfiguration: tHeaderConfiguration = {} as tHeaderConfiguration,
		headerConstructor = '',
		items: Array<T> = [],
		rowClick: undefined | ((item: T) => void) = undefined,
		rowSelectable: boolean = false,
		headerItems: (iDataGridDynamicHeader | null)[] = [],
		minTHWidth: number = 50,
		headerCheckboxChecked = false,
		columnConstructor = '',
		tabletColumnsIndex: string | undefined = undefined,
		mobileColumnsIndex: string | string[] | undefined = undefined,
		pinColumnIndex: number[] = [],
		pinnedLeftValues: number[] = [], // for using value on slotted rows
		filterColumns: string | string[] | undefined = undefined,
		pinLast: boolean = false,
		stickyHeader: boolean = false,
		highlightSameValueOnHover: boolean = false;
	// pinLastLeft: number | null = null;
	export let searchString = '',
		isSearching = false;

	let headerTextKey = 'text';
	let headerTypeKey = 'type';
	let headerClassKey = 'class';
	let columnTextKey = 'text';
	let columnTypeKey = 'type';
	let selectedItemID: number | undefined = undefined;

	let gridWidth = 0;

	// defaults
	const headerConfigurationDefaults: tHeaderConfiguration = {
		cellIndex: {},
		stickyHeader: true
	};

	headerConfiguration = { ...headerConfigurationDefaults, ...headerConfiguration };

	if (tabletColumnsIndex && ($device.deviceSizeID === 2 || ($device.mobile && (mobileColumnsIndex === undefined || mobileColumnsIndex.length === 0 || mobileColumnsIndex === '')))) {
		mobileColumnsIndex = tabletColumnsIndex;
	}

	if (mobileColumnsIndex && mobileColumnsIndex.indexOf(',') > -1 && typeof mobileColumnsIndex === 'string') {
		mobileColumnsIndex = mobileColumnsIndex.split(',');
	}
	if (sortableColumnsIndex && sortableColumnsIndex.indexOf(',') > -1 && typeof sortableColumnsIndex === 'string') {
		sortableColumnsIndex = sortableColumnsIndex.split(',');
	}
	if (filterColumns && filterColumns.indexOf(',') > -1 && typeof filterColumns === 'string') {
		filterColumns = filterColumns.split(',');
	}

	$: if (items.length) {
		items.forEach((item) => {
			if (typeof item === 'object' && item) {
				item['_rowID'] = item['_rowID'] ?? Math.floor(Math.random() * 10000);
			}
		});
	}

	// export let headerItems: Array<header> = [];
	// export let dynamicColumns: Array<column> = []; // must match desired key names from data object to create columns of the grid

	const dispatch = createEventDispatcher();

	let ref: HTMLDivElement,
		gridRows: HTMLElement,
		THs: { text: string; value: number }[] = [],
		recSearchTmr: NodeJS.Timeout,
		searchIsolate: number = 0,
		prevSortingID: string | number | undefined = undefined,
		floatScroll = true,
		scrollDivWidth: number,
		gridRowsTop,
		mobileColumnsClass = '';

	let rwTmr: NodeJS.Timeout,
		cScrTmr: NodeJS.Timeout,
		refScoller: HTMLDivElement,
		refInner: HTMLDivElement,
		stuckHdr = false,
		cloneHdr: HTMLElement | null,
		refGridHeader: HTMLDivElement,
		refSearch: HTMLDivElement,
		touchendX = 0,
		touchDirection = '',
		refGridHeaderH = 0,
		pageHeaderH = 0;

	if (sortableColumnsIndex && sortableColumnsIndex.indexOf(',') > -1 && typeof sortableColumnsIndex === 'string') {
		sortableColumnsIndex = sortableColumnsIndex.split(',');
	}

	// if (pinColumnIndex && pinColumnIndex.indexOf(',') > -1 && typeof pinColumnIndex === 'string') {
	// 	pinColumnIndex = pinColumnIndex.split(',');
	// }

	if (mobileColumnsIndex && (($device.deviceSizeID === 2 && tabletColumnsIndex) || $device.mobile)) {
		console.log('mobileColumnsIndex', mobileColumnsIndex);
		for (let col of mobileColumnsIndex) {
			mobileColumnsClass += ' mc-' + col;
		}
	}

	onMount(async () => {
		await runConstructors();
		if (selectable && !items.length) {
			setTimeout(() => {
				slotSelectable();
			}, 2000); // temp change to async
		}
		collectTHs();
		if (fixColWidths) {
			runFixColWidths();
		}

		if (!apiSorting && sortableColumnsIndex && sortableColumnsIndex.length) {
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

		gridWidthGet();

		if (sortable && headerItems.length) {
			const sortDefaultHeader = headerItems.find((header) => header?.sortDefault);
			if (sortDefaultHeader) {
				handleSorting(sortDefaultHeader.id);
			}
		}
	});

	onDestroy(() => {
		if (ref) {
			ref.removeEventListener('wheel', wheelScroll);
		}
		if (document.querySelector('.hdr_stick')) {
			const hdrStick = document.querySelector('.hdr_stick');
			if (hdrStick) {
				document.body.removeChild(hdrStick);
				cloneHdr = null;
			}
		}
		selectedItemID = undefined;
	});

	const gridWidthGet = () => {
		if (ref) {
			gridWidth = ref.offsetWidth;
		}
	};

	const runConstructors = async () => {
		if (headerConstructor != '') {
			let icArr = headerConstructor.split(',');
			for (let c of icArr) {
				let cRepl = c.split(':')[1];
				c = c.split(':')[0];
				switch (c) {
					case 'text':
						headerTextKey = cRepl;
						if (headerItems.length > 0 && headerItems[0] && headerItems[0][headerTextKey] == undefined) {
							headerTextKey = 'text';
						}
						break;
					case 'class':
						headerClassKey = cRepl;
						if (headerItems.length > 0 && headerItems[0] && headerItems[0][headerClassKey] == undefined) {
							headerClassKey = 'class';
						}
						break;
					case 'type':
						headerTypeKey = cRepl;
						if (headerItems.length > 0 && headerItems[0] && headerItems[0][headerTypeKey] == undefined) {
							headerTypeKey = 'type';
						}
						break;
				}
			}
		}

		if (columnConstructor && items.length) {
			let icArr = columnConstructor.split(',');
			for (let c of icArr) {
				let cRepl = c.split(':')[1];
				c = c.split(':')[0];
				switch (c) {
					case 'text':
						columnTextKey = cRepl;
						if (items.length > 0 && items[0][columnTextKey] == undefined && items[0][0] != undefined && items[0][0][columnTextKey] == undefined) {
							columnTextKey = 'text';
						}
						break;
					case 'type':
						columnTypeKey = cRepl;
						if (items.length > 0 && items[0][columnTypeKey] == undefined && items[0][0] != undefined && items[0][0][columnTypeKey] == undefined) {
							columnTypeKey = 'type';
						}
						break;
				}
			}
		}
	};

	const sort = (event: MouseEvent) => {
		const target = event.target as Element;
		if (ref && event.target && (target.classList.contains('sort-asc') || target.classList.contains('sort-desc'))) {
			changeSort(event);
		}
	};

	const addSortIcons = (THs: NodeListOf<Element>, sortableColumnsIndex: string | string[]) => {
		if (THs.length) {
			for (let i = 0; i < THs.length; i++) {
				if (sortableColumnsIndex.includes(i.toString())) {
					const TH = THs[i] as HTMLElement;
					TH.style.zIndex = (THs.length - i).toString();
					TH.insertAdjacentHTML('beforeend', `<span class='sort-icon'><img class='sort-asc' src='${assets}/content/icons/icons/sort-amount-asc.svg' alt='sort' /></span>`);
				}
			}
		}
	};

	const changeSort = (event: MouseEvent) => {
		if (event && event.target) {
			const target = event.target as Element;
			let th = target.closest('div.g-c'),
				_THs = Array.prototype.slice.call(ref.querySelectorAll('div.g-h > div.g-c'));
			/* converting to Array for getting the div index from th reference */

			if (!th || !_THs.length) return;
			let thImg = th.querySelector('img');
			if (!thImg) return;

			if (thImg.classList.contains('sort-asc')) {
				thImg.setAttribute('src', `${assets}/content/icons/icons/sort-amount-desc.svg`);
				thImg.classList.remove('sort-asc');
				thImg.classList.add('sort-desc');
				// sort that column ascending
				sortRows(_THs.indexOf(th), true);
			} else {
				thImg.setAttribute('src', `${assets}/content/icons/icons/sort-amount-asc.svg`);
				thImg.classList.add('sort-asc');
				thImg.classList.remove('sort-desc');
				// sort that column descending
				sortRows(_THs.indexOf(th));
			}
			return;
		}
	};

	const compareValues = (a: string, b: string) => {
		if (!isNaN(Number(a)) && !isNaN(Number(b))) {
			return Number(a) - Number(b);
		}
		a = a && a.toLowerCase();
		b = b && b.toLowerCase();
		return a < b ? -1 : a > b ? 1 : 0;
	};

	const compareValuesDesc = (a: string, b: string) => {
		// if a and b are numbers, return the difference
		if (!isNaN(Number(a)) && !isNaN(Number(b))) {
			return Number(a) - Number(b);
		}
		a = a && a.toLowerCase();
		b = b && b.toLowerCase();
		return a > b ? -1 : a < b ? 1 : 0;
	};

	const runFixColWidths = () => {
		setTimeout(() => {
			if (!ref) return;
			let el_Head = ref.querySelector('.g-h');
			if (!el_Head) return;
			let el_THs = el_Head.querySelectorAll('.g-c') as NodeListOf<HTMLElement>;

			el_THs.forEach((t: HTMLElement, index) => {
				t.style.minWidth = `${minTHWidth}px`;
				const unit = 'px';
				const w = headerConfiguration.cellIndex && headerConfiguration.cellIndex[index] && headerConfiguration.cellIndex[index].width ? headerConfiguration.cellIndex[index].width : t.offsetWidth;
				const width = w && w < minTHWidth ? minTHWidth + unit : w + unit;
				t.style.width = width;
				t.style.minWidth = width;
				t.style.maxWidth = width;
			});
		}, 30);
	};

	const sortRows = (column: number, desc = false) => {
		// get all the rows in this grid:
		let rows = Array.from(ref.querySelectorAll('div.g-r')),
			qs = `div:nth-child(${column + 1})`; //nth child start from 1, nothing on 0 index

		rows.sort((r1: Element, r2: Element) => {
			let t1 = r1.querySelector(qs) as Node,
				t2 = r2.querySelector(qs) as Node;

			if (!t1 || !t2 || !t1.firstChild || !t2.firstChild || !t1.firstChild.textContent || !t2.firstChild.textContent) return 0;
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
		return THs;
	};

	const searchTable = () => {
		clearTimeout(recSearchTmr);
		isSearching = true;
		recSearchTmr = setTimeout(function () {
			if (searchItems.length) {
				if (searchString) {
					searchResultItems = searchItems.filter((item) => deepSearch(item, searchString));
				} else {
					searchResultItems = [];
				}
			} else {
				const filter = searchString.toUpperCase();
				const table = document.getElementById(id);
				const tr = table?.querySelectorAll('.g-r');
				if (tr) {
					// Loop through all table rows, and hide those who don't match the search query
					for (let i = 0; i < tr.length; i++) {
						if (filter === '') {
							tr[i]['style'].display = '';
							continue;
						}
						let td;
						if (searchIsolate && searchIsolate !== -100) {
							td = [tr[i].querySelectorAll('.g-c')[searchIsolate]];
						} else {
							td = tr[i].querySelectorAll('.g-c');
						}
						let found = false;
						tdsearch: for (let a = 0; a < td.length; a++) {
							if (td[a]) {
								const txtValue = td[a].textContent || td[a].innerText;
								if (txtValue.toUpperCase().indexOf(filter) > -1) {
									found = true;
									break tdsearch;
								}
							}
						}
						tr[i]['style'].display = found ? '' : 'none';
					}
				}
			}

			setTimeout(function () {
				isSearching = false;
			}, 200);
		}, 250);
	};

	const clearSearch = () => {
		searchString = '';
		searchTable();
	};

	const slotSelectable = () => {
		if (!ref) return;
		let el_Head = ref.querySelector('.g-h');
		let el_Rows = ref.querySelectorAll('.g-r');
		let checkbox = "<input type='checkbox' />";
		el_Head?.insertAdjacentHTML('afterbegin', '<div class="g-c hc_ignore align-vm w1">' + checkbox + '</div>');
		el_Rows.forEach((row) => {
			row.insertAdjacentHTML('afterbegin', '<div class="g-c hc_ignore align-vm w1">' + checkbox + '</div>');
		});
	};

	/* header checkbox */
	const headerCheckboxHandle = (checked: boolean) => {
		if (checked) {
			dispatch('check');
		} else {
			dispatch('uncheck');
		}
	};

	const handleSorting = (id: string | number | undefined) => {
		sortingID = id;

		if (prevSortingID != sortingID) {
			sortDecending = false;
		} else {
			sortDecending = !sortDecending;
		}
		prevSortingID = sortingID;
		if (items.length && sortingID !== undefined) {
			const sortedItems = [...items].sort((a, b) => {
				const aVal = a[sortingID as keyof typeof a];
				const bVal = b[sortingID as keyof typeof b];
				if (aVal == null && bVal == null) return 0;
				if (aVal == null) return sortDecending ? 1 : -1;
				if (bVal == null) return sortDecending ? -1 : 1;
				const isNumber = !isNaN(Number(aVal)) && !isNaN(Number(bVal));
				const isDate = isNumber ? false : new Date(String(aVal)).toString() !== 'Invalid Date' && new Date(String(bVal)).toString() !== 'Invalid Date';
				const aNum = isDate ? new Date(String(aVal)).getTime() : parseFloat(String(aVal));
				const bNum = isDate ? new Date(String(bVal)).getTime() : parseFloat(String(bVal));
				if (!isNaN(aNum) && !isNaN(bNum)) {
					return sortDecending ? aNum - bNum : bNum - aNum;
				}

				const aStr = String(aVal).toLowerCase();
				const bStr = String(bVal).toLowerCase();
				if (aStr < bStr) return sortDecending ? 1 : -1;
				if (aStr > bStr) return sortDecending ? -1 : 1;
				return 0;
			});

			items = sortedItems;
		}
		dispatch('sorted');
	};

	$: scrollParentWidth = ref && ref.offsetWidth;

	const resetWindow = (event?: boolean | Event) => {
		clearTimeout(rwTmr);
		rwTmr = setTimeout(() => {
			if (ref) {
				if (fixColWidths) {
					runFixColWidths();
				}

				// let bbHeader = document.getElementById('bbHeader');
				let bbHeader = document.querySelector('header'), // so it will use height without notice of the header
					rowsBottom = ref.getBoundingClientRect().bottom + 20,
					windowHeight = window.innerHeight,
					windowWidth = window.innerWidth;

				if (bbHeader) pageHeaderH = $device.mobile ? 2 : bbHeader.offsetHeight;
				if (gridRows) scrollDivWidth = gridRows.offsetWidth;

				const hdrStick = document.querySelector('.hdr_stick');
				/*
				 * removing stikcy header on mobile devices when its by resizing the window
				 */
				if (event && typeof event !== 'boolean' && event.type == 'resize' && hdrStick && $device.mobile) {
					document.body.removeChild(hdrStick);
					cloneHdr = null;
				}
				/*
				 * windowHeight < rowsBottom
				 * checks if rows height within the viewport, so it doesn't need float scroll
				 *
				 * ref.getBoundingClientRect().top + 50 < windowHeight
				 * this ensure bottom scrollbar only visible when DataGrid into the viewport
				 */
				floatScroll = windowHeight < rowsBottom && ref.getBoundingClientRect().top + 50 < windowHeight;
				scrollParentWidth = ref.offsetWidth;

				if (windowWidth >= 992) {
					if (scrollParentWidth == scrollDivWidth) {
						allowHorizontalScroll = false;
					} else {
						if ($$props.allowHorizontalScroll) {
							allowHorizontalScroll = true;
						}
					}
				}

				if (cloneHdr) {
					cloneHdr.style.width = ref.offsetWidth + 'px';
					cloneHdr.style.top = pageHeaderH + 'px';
					cloneHdr.style.left = ref.getBoundingClientRect().left + 'px';
				}
				if (refGridHeader) refGridHeaderH = refGridHeader.offsetHeight;

				gridWidthGet();
			}
		}, 10);
	};

	const windowScroll = () => {
		clearTimeout(cScrTmr);
		cScrTmr = setTimeout(() => {
			if (ref && headerConfiguration.stickyHeader) {
				let rowsBottom = ref.getBoundingClientRect().bottom + 20,
					searchDivHeight = 0,
					windowHeight = window.innerHeight;
				gridRowsTop = ref.offsetTop;
				floatScroll = windowHeight < rowsBottom && ref.getBoundingClientRect().top + 50 < windowHeight;
				if (search && refSearch) searchDivHeight = refSearch.offsetHeight;

				if (window.scrollY + pageHeaderH + refGridHeaderH > gridRowsTop + refGridHeaderH + searchDivHeight) {
					stickHead(true);
				} else {
					stickHead(false);
				}
				// removing header when table is scrolled to the bottom
				if (ref.getBoundingClientRect().bottom < pageHeaderH + refGridHeaderH) {
					stickHead(false);
				}
				resetWindow(true);
			}
		}, 10);
	};

	let stickTmr: NodeJS.Timeout;
	const stickHead = (stick: boolean) => {
		clearTimeout(stickTmr);
		stickTmr = setTimeout(() => {
			if (stick && !stuckHdr && !cloneHdr) {
				let hdr = refGridHeader;
				if (!hdr) return;

				stuckHdr = true;
				cloneHdr = hdr.cloneNode(true) as HTMLElement;
				if (cloneHdr) {
					cloneHdr.className += ' hdr_stick overflow-x-h';
					if (compact) {
						cloneHdr.className += ' compact';
					} else if (semiCompact) {
						cloneHdr.className += ' semiCompact';
					}

					document.body.appendChild(cloneHdr);
					cloneHdr.className += ' flex items-center';
					cloneHdr.style.width = ref.getBoundingClientRect().width + 'px';
					cloneHdr.style.height = 30 + 'px';

					let o_gc = hdr.querySelectorAll('.g-c') as NodeListOf<HTMLElement>,
						clone_gc = cloneHdr.querySelectorAll('.g-c') as NodeListOf<HTMLElement>;
					for (let i in o_gc) {
						const gci = o_gc[i];
						const clone_gci = clone_gc[i];
						if (typeof gci === 'object' && gci !== null && 'getBoundingClientRect' in gci) {
							const calcDimensions = gci.getBoundingClientRect();
							if (clone_gci && typeof clone_gci == 'object' && gci) {
								clone_gci.style.width = calcDimensions.width + 'px';
								clone_gci.style.minWidth = calcDimensions.width + 'px';
							}
						}
					}
					cloneHdr.scrollLeft = refInner && refInner.scrollLeft;
				}
			} else if (!stick && stuckHdr && cloneHdr) {
				stuckHdr = false;
				document.body.removeChild(cloneHdr);
				cloneHdr = null;
			}
			// resetWindow(); // redundency, it shouldn't call in this method
		}, 10);
	};

	const wheelScroll = (e: WheelEvent) => {
		if (!e.shiftKey) return;
		const race = Math.abs(e.deltaY) * 4;
		let direction = e.deltaY > 0 ? 'right' : 'left',
			scrollDirection = {
				right: (a: number, b: number) => (a += b),
				left: (a: number, b: number) => (a -= b)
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

			if (headerConfiguration.stickyHeader) {
				let gridHeader = document.querySelector(`#gridHeader${id}.hdr_stick`);
				if (gridHeader) gridHeader.scrollLeft = bottomScrollBar;
			}
		}
	};

	const handleTouch = (e: TouchEvent) => {
		if (touchendX && e.changedTouches[0].screenX < touchendX) touchDirection = 'left';
		if (touchendX && e.changedTouches[0].screenX > touchendX) touchDirection = 'right';
		setTimeout(() => {
			touchendX = e.changedTouches[0].screenX;
		}, 10);

		if (touchDirection && cloneHdr) {
			cloneHdr.scrollLeft = refInner.scrollLeft;
		}
	};

	const handleTableClick = (event: MouseEvent) => {
		const target = event.target as HTMLElement;
		if (!mobileColumnsIndex || target.closest('.g-h')) return;
		let tHeads = ref.querySelectorAll('.g-h .g-c');
		let colCount = tHeads.length;
		if (target) {
			let parentTR = target.closest('.g-r') as HTMLElement;
			let closeTD = target.closest('.g-c');
			if (closeTD && closeTD.classList.contains('action')) {
				let bbContext = closeTD.querySelectorAll('.bbContext');
				if (bbContext) return;
			}

			// removing .toggled from untracked element
			gridRows.querySelectorAll('div.g-r').forEach((element: Element) => {
				if (element.classList.contains('g-r-toggled')) {
					element.classList.remove('g-r-toggled');
				}
			});

			let tData = parentTR?.querySelectorAll('.g-c');
			if (parentTR?.classList.contains('active')) {
				if (ref.querySelector('.g-r-temp')) {
					ref.querySelector('.g-r-temp')?.remove();
				}
				parentTR.classList.remove('active');
				gridRows.classList.remove('g-r-focused');
			} else {
				if (parentTR?.classList.contains('g-r-temp')) return;

				if (ref.querySelector('.g-r-temp')) {
					ref.querySelector('.g-r-temp')?.remove();
				}
				gridRows.classList.add('g-r-focused');
				parentTR?.classList.add('g-r-toggled');

				let dataGrid = target.closest('.dataGrid');
				dataGrid?.querySelectorAll('.g-r').forEach((element: Element) => {
					if (element.classList.contains('active')) {
						element.classList.remove('active');
					}
				});

				const w = parentTR?.offsetWidth - 40;
				let _table = `<div class="w0"><div class="relative overflow-h" style="width: ${w}px">`;
				tData.forEach((element: Element, i: number) => {
					if (mobileColumnsIndex && !mobileColumnsIndex.includes(i.toString())) {
						if (!tHeads[i].classList.contains('action')) {
							_table += "<div class='g-r-temp-c'>";
							_table += '<div class=""><b>' + tHeads[i].textContent + ': </b></div>';
							_table += '<div class=""><span>' + element.textContent + '</span></div>';
							_table += '</div>';
						}
					}
				});
				_table += '</div></div>';
				let colsHtml = '<div class="g-c"></div>';
				colsHtml = colsHtml.repeat(colCount - 1);
				parentTR?.insertAdjacentHTML(
					'afterend',
					`<div class="${parentTR.classList.toString()} g-r-temp">
                        <div class="g-c">${_table}</div>
                        ${colsHtml}
                    </div>`
				);
				parentTR?.classList.add('active'); // for change icon
			}
		}
	};

	const getHeaderLeft = (node: HTMLElement, i: number) => {
		setTimeout(() => {
			if (pinColumnIndex && pinColumnIndex.includes(i)) {
				pinnedLeftValues[i] = node.offsetLeft;
			}
		});
	};

	const highlightSameValueOnHoverF = (node: HTMLElement) => {
		if (highlightSameValueOnHover) {
		}
	};

	const handleRowClick = (item: T) => {
		if (rowClick) {
			rowClick(item);
		}
		selectedItemID = item['_rowID'] ?? undefined;
		//handleRowActive(item);
	};

	// const handleRowActive = (item: T) => {
	// 	let active = false;
	// 	if (rowSelectable) {
	// 		active = item['_rowID'] === selectedItemID;
	// 		console.log('handleRowActive', item['_rowID'], selectedItemID);
	// 		return active;
	// 	}
	// 	return active;
	// };
</script>

<svelte:window on:resize={resetWindow} on:scroll={windowScroll} on:touchend={() => (touchendX = 0)} />

<div
	{id}
	bind:this={ref}
	class="bbDG grid_regular b-r {className} {kind ? 'kind-' + kind : ''} {mode === 'flex' ? 'mode_flex' : ''} {modeMobile === 'flex' ? 'mode_mobileFlex' : ''} {mode === 'col'
		? 'mode_col'
		: ''} {compact ? 'compact' : ''} {allowHorizontalScroll ? 'hScr mb-2 flex flex-col' : ''}  {mobileColumnsClass}"
	class:isTable={allowHorizontalScroll || (mode !== 'flex' && mode !== 'col' && ($device.desktop || modeMobile !== 'flex'))}
	class:mTbl_tgl={$device.mobile && modeMobile !== 'flex' && mobileColumnsIndex && mobileColumnsClass && allowToggle}
	class:mTbl_coli={mobileColumnsIndex && mobileColumnsClass}
	class:semiCompact
	on:click={$device.mobile && modeMobile !== 'flex' && mobileColumnsClass && allowToggle ? handleTableClick : undefined}
	on:keyup={(e) => e.key === 'Enter' && ($device.mobile && modeMobile !== 'flex' && mobileColumnsClass && allowToggle ? handleTableClick(e) : undefined)}
	tabindex="0"
	role="button"
	{...$$restProps}
>
	{#if search || $$slots['toolbar-left'] || $$slots['toolbar-right'] || $$slots['additionalToolbar']}
		<div class="!w-full mb-2 flex flex-col items-end gap-2 md:flex-row" style="cursor:default !important;">
			{#if $$slots['toolbar-left'] || $$slots['toolbar-right']}
				<div class="!w-full flex flex-row items-center justify-between">
					<slot name="toolbar-left" class="" />
					{#if !$device.desktop}
						<slot name="toolbar-right" class="ms-auto" />
					{/if}
				</div>
			{/if}

			{#if search && id}
				<div class="dgSearch !w-full dw25 ms-auto flex flex-row gap-1 {searchClass ?? ''}" bind:this={refSearch} style={$device.desktop ? 'min-width: 240px;' : ''}>
					<div class="z2 relative flex flex-1">
						<span class="z3 translate-middle-y absolute top-1/2 ms-2" style="height:16px">
							{#if isSearching}
								<SvgIcon icon="/nopack/animated-fixed-loader" fill="grey" className="svg-16" />
							{:else}
								<SvgIcon icon="search-find" fill="grey" className="svg-16" />
							{/if}
						</span>
						<input type="text" id="recSearchA" class="recSearch form-control {searchSize} pl30 pr30" bind:value={searchString} on:input={searchTable} placeholder="Search..." autocomplete="off" />

						{#if searchString != ''}
							<span class="z3 translate-middle-y absolute top-1/2" style="right: 10px; cursor: pointer;" on:click={clearSearch}>
								<span class="bg-default p5 br-100 flex items-center justify-center" style="width:24px; height:24px;">
									<SvgIcon icon="close" className="svg-10 p0 m0" />
								</span>
							</span>
						{/if}
					</div>
					{#if $$slots['additionalToolbar']}
						<slot name="additionalToolbar" {gridWidth} />
					{/if}
				</div>
			{/if}
			{#if $device.desktop}
				{#if $$slots['toolbar-right']}
					<slot name="toolbar-right" />
				{/if}
			{/if}
		</div>
	{/if}
	<div
		class="{allowHorizontalScroll ? `${$device.mobile ? 'overflow-s' : 'overflow-x-h'}` : ''} scrollbar-thin"
		bind:this={refInner}
		on:touchmove={handleTouch}
		class:limitsHeight={height || maxHeight ? true : false}
		style:height={height ? `${typeof height === 'number' ? height + 'px' : height}` : ''}
		style:max-height={maxHeight ? `${typeof maxHeight === 'number' ? maxHeight + 'px' : maxHeight}` : ''}
	>
		<div class="dataGrid {componentClass} mode-{mode}" bind:this={gridRows} class:flex={mode === 'flex'} class:layout_columns={mode === 'col'} style:position="relative">
			{#if headerItems.length}
				<div
					id="gridHeader{id}"
					class="g-h sticky-container bg-blur dynamic_h items-center {$device.mobile && modeMobile === 'flex' && !allowHorizontalScroll ? 'flex flex-row' : ''} {mobileColumnsClass}"
					bind:this={refGridHeader}
					class:nowrap={allowHorizontalScroll}
					class:mTbl_coli={mobileColumnsIndex && mobileColumnsClass}
				>
					{#each headerItems as header, i}
						{#if header && Object.keys(header).length && header.visible !== false}
							<div
								use:getHeaderLeft={i}
								class="g-c nowrap {thClass} {mode === 'col' ? `col-${header.col}` : ''} grid_hcell_{i} {header[headerClassKey] ? header[headerClassKey] : ''} {header.mobile?.class
									? header.mobile?.class
									: ''} {pinLast && i === Object.keys(headerItems).length - 1 ? 'l-r sticky' : ''}"
								style={pinColumnIndex && pinColumnIndex.includes(i) ? `left:${pinnedLeftValues[i]}px;` : '' + ``}
								class:pinnedHeader={(pinColumnIndex && pinColumnIndex.includes(i)) || (pinLast && i === Object.keys(headerItems).length - 1)}
								class:sortable={sortable && header.id}
								class:sorting={sortable && header.id && sortingID === header.id}
								class:pt5={$device.mobile}
								class:grid_hcell_first={i === 0}
								class:grid_hcell_last={i === headerItems.length - 1}
								class:text-right={($device.desktop && header.align === 'end') || ($device.mobile && header.mobile?.align === 'end')}
								class:text-left={($device.desktop && header.align === 'start') || ($device.mobile && header.mobile?.align === 'start')}
								class:text-center={($device.desktop && header.align === 'center') || ($device.mobile && header.mobile?.align === 'center')}
								class:action={header[headerTextKey]?.toLowerCase() === 'action' || thClass.indexOf('action') > -1 || header[headerClassKey]?.indexOf('action') > -1}
								on:click={!apiSorting && sortable && header.id ? () => (header ? handleSorting(header.id) : undefined) : undefined}
								on:keyup={(e) => e.key === 'Enter' && (!apiSorting && sortable && header.id ? () => (header ? handleSorting(header.id) : undefined) : undefined)}
								role="button"
								tabindex="0"
								style:width={header.mobileWidth && !$device.desktop
									? `${typeof header.mobileWidth === 'number' ? header.mobileWidth + 'px' : header.mobileWidth}`
									: header.width
										? `${typeof header.width === 'number' ? header.width + 'px' : header.width}`
										: ''}
								style:min-Width={header.minWidth ? `${typeof header.minWidth === 'number' ? header.minWidth + 'px' : header.minWidth}` : minTHWidth ? `${minTHWidth}px` : ''}
								style:max-Width={header.maxWidth ? `${typeof header.maxWidth === 'number' ? header.maxWidth + 'px' : header.maxWidth}` : ''}
							>
								{#if header.component}
									{#if header.component == 'CheckboxBasic'}
										<CheckboxBasic bind:checked={headerCheckboxChecked} on:check={() => headerCheckboxHandle(true)} on:uncheck={() => headerCheckboxHandle(false)} />
									{/if}
								{/if}
								{#if header[headerTextKey] && header[headerTextKey].toLowerCase() != 'action'}
									<span class="lh-1 flex items-center gap-1">
										{header[headerTextKey]}
										{#if sortable && header.id && sortingID === header.id}
											<SvgIcon icon="sort-down" size={12} className={sortDecending ? 'r180' : ''} />
										{/if}
									</span>
								{/if}
							</div>
						{/if}
					{/each}
					{#if $$slots.actions}
						<div class="g-c action {actionCellClass}"></div>
					{/if}
				</div>
			{/if}
			{#if items && items.length}
				{#each items as item}
					<Row className="{rowClass} {rowClick ? 'c-p' : ''}" onClick={() => handleRowClick(item)} active={rowSelectable && item['_rowID'] === selectedItemID}>
						{#each headerItems as header, i}
							{#if header && header.customCellID}
								<Cell
									className={(cellClass ?? '') + ' ' + (header.cellClass ?? '')}
									align={$device.desktop && header.align ? header.align : $device.mobile && header.mobile?.align ? header.mobile?.align : undefined}
								>
									<slot name="customCell" {item} {header} />
								</Cell>
							{:else}
								<Cell
									className={(cellClass ?? '') + ' ' + (header?.cellClass ?? '')}
									align={$device.desktop && header?.align ? header?.align : $device.mobile && header?.mobile?.align ? header?.mobile?.align : undefined}
								>
									<CellContentProcessor {header} {item} />
								</Cell>
							{/if}
						{/each}
						{#if $$slots.actions}
							<Cell className={(cellClass ?? '') + ' ' + (actionCellClass ?? '')}>
								<slot name="actions" {item} />
							</Cell>
						{/if}
					</Row>
				{/each}
			{:else}
				<slot {pinnedLeftValues} {gridWidth} />
			{/if}
		</div>
	</div>

	{#if allowHorizontalScroll && $device.desktop}
		<div bind:this={refScoller} class="scrollable-content" class:floatScroll on:scroll={() => handleScroll()} style:width={scrollParentWidth + 'px'}>
			<div class="dib height-1" style:width={scrollDivWidth + 'px'} />
		</div>
	{/if}
</div>

<style>
	@-moz-document url-prefix() {
		:global(.height-1) {
			height: 1px;
		}
	}
	:global(.pinnedHeader) {
		position: sticky;
		background-color: var(--table-th-bg);
		border-right: 2px solid var(--border-color);
	}
	:global(.g-h .g-c) {
		background-color: var(--table-th-bg);
	}
	:global(.g-h .g-c:last-child:is(.pinnedHeader)) {
		border-right: none;
		border-left: 2px solid var(--border-color);
	}

	:global(.g-r .g-c.sticky) {
		border-right: 2px solid var(--border-color);
	}
	:global(.g-r .g-c:last-child:is(.sticky)) {
		border-right: none;
		border-left: 2px solid var(--border-color);
	}

	:global(.pinned) {
		position: sticky;
		/* background-color: var(--table-zebra-even); */
	}

	/* REMOVE AFTER ROUTER */
	:global(table.cell-valignMiddle th.action) {
		width: 65px;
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

	:global(.g-h .g-c.sortable.sorting) {
		cursor: pointer;
		position: relative;
		padding-right: 17px !important;
	}
	:global(.g-c.sortable > svg) {
		/* position: absolute;
		margin-left: 3px;
		margin-top: 1px;
		opacity: 0.8;
		zoom: 0.9;
		top: calc(50% - 7px); */
	}

	:global(.dynamic_h.hdr_stick) {
		position: fixed;
		top: 0;
		left: 0;
		z-index: 3;
		overflow: hidden;
	}
	:global(.hdr_stick .g-c) {
		padding: 0 9px !important;
	}
	:global(.hdr_stick .g-c:first-child) {
		padding-left: 20px !important;
	}
	:global(.hdr_stick.compact .g-c) {
		padding: 2px 3px !important;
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
		/* background: var(--table-th-bg); */
		color: var(--table-th-text-color);
		font-weight: 600;
		font-size: 0.73rem;
	}

	.isTable .dataGrid {
		display: table;
		width: 100%;
	}
	:global(.isTable .g-h) {
		height: 32px;
	}

	:global(.isTable.compact .g-h) {
		height: 40px;
	}

	/*semiCompact*/
	:global(.isTable.semiCompact .g-h) {
		height: 40px;
	}
	:global(.hdr_stick.semiCompact .g-c:first-child) {
		padding-left: 15px !important;
	}
	:global(.hdr_stick.semiCompact .g-c) {
		padding: 0 5px !important;
	}

	:global(.isTable .g-r) {
		width: 100%;
		display: table-row;
		cursor: auto;
	}

	/* :global(.isTable .g-r:nth-child(2n + 1)) {
		background: var(--table-zebra-even);
	} */

	:global(.isTable .g-r .g-c) {
		/* border-bottom: 1px solid var(--border-color-light); */
		vertical-align: middle;
	}
	:global(.isTable .g-r .g-c:first-child) {
		border-top-left-radius: var(--border-radius);
		border-bottom-left-radius: var(--border-radius);
	}
	:global(.isTable .g-r .g-c:last-child) {
		border-top-right-radius: var(--border-radius);
		border-bottom-right-radius: var(--border-radius);
	}
	:global(.isTable .g-r:not(.active):nth-child(odd) .g-c) {
		background: var(--table-td-bg);
	}
	:global(.isTable .g-r:not(.active):nth-child(even) .g-c) {
		background: var(--table-zebra-even);
	}
	:global(.isTable .g-h .g-c) {
		/* padding: 6px 5px !important; */
		height: auto;
		vertical-align: middle;
		text-transform: capitalize;
		border-top: 1px solid var(--table-th-border-color);
		border-bottom: 1px solid var(--table-th-border-color);
	}
	:global(.isTable .g-h .action) {
		width: 5%;
		white-space: nowrap;
	}
	:global(.isTable .g-r .action) {
		padding: 0 5px;
		vertical-align: middle;
	}

	:global(.grid_regular > div:not(.dgSearch) .bbContext) {
		width: 40px;
		height: 40px;
		/* min-width: 40px !important; */
		background: none;
		border-radius: var(--border-radius);
		margin-left: 5px;
	}
	:global(.grid_regular > div:not(.dgSearch) .bbContext:hover, .grid_regular > div:not(.dgSearch) .bbContext.active) {
		background: var(--menu-button-bg);
	}

	:global(.grid_regular .g-r-temp-c) {
		display: flex;
		margin: 5px 0;
	}
	:global(.grid_regular .g-r-temp-c > div) {
		flex: 1;
	}

	/* DESKTOP ONLY */
	@media (min-width: 992px) {
		:global(.isTable .g-h .g-c:first-child) {
			padding-left: 10px;
		}
		:global(.isTable .g-h .flex-col:last-child) {
			padding-right: 10px;
		}
		:global(.isTable .g-r .g-c:first-child, .dynamic_h.hdr_stick .g-c:first-child) {
			padding-left: 10px;
		}
		:global(.isTable .g-r .g-c:last-child, .dynamic_h.hdr_stick .g-c:last-child) {
			padding-right: 10px;
		}
		:global(.isTable .g-c) {
			display: table-cell;
			padding: 6px 5px;
		}
		:global(.isTable .g-r .g-c.action) {
			padding-right: 5px;
		}
		:global(.dataGrid:not(.flex) .g-r:not(.active):hover > .g-c) {
			background: var(--table-tr-hover) !important;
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
			margin-bottom: 5px;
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
			padding: 10px 10px;
		}
		:global(.dataGrid.flex .g-c.action) {
			display: flex;
			width: 50px;
			max-width: 50px;
			flex: auto;
			padding: 0;
			padding-right: 8px;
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
		:global(.bbDG.compact .g-r) {
			border-bottom: 1px solid var(--border-color);
		}
		:global(.bbDG.compact .g-c) {
			padding: 2px 3px;
			/* border-bottom: 1px solid var(--border-color); */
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
		:global(.bbDG.compact .g-h .g-c:first-of-type) {
			padding-left: 5px;
		}
		:global(.bbDG.compact .dataGrid) {
			border-collapse: separate;
			border-spacing: 0 1px;
		}

		/* semiCompact */
		:global(.kind-minimal.semiCompact .g-r) {
			border: none;
			background: none !important;
			box-shadow: none;
			padding-bottom: 0;
			margin-bottom: 0;
			border-radius: 0;
		}
		:global(.bbDG.semiCompact .g-r) {
			border-bottom: 1px solid var(--border-color);
		}
		:global(.bbDG.semiCompact .g-c) {
			padding: 5px 5px;
			/* border-bottom: 1px solid var(--border-color); */
			border-radius: 0 !important;
		}
		:global(.bbDG.semiCompact .g-r.active > .g-c) {
			border-bottom: none !important;
		}
		:global(.bbDG.semiCompact .dataGrid > .g-r:hover .g-c) {
			background: var(--table-th-bg);
		}
		:global(.bbDG.semiCompact .g-r .g-c:first-of-type) {
			padding-left: 15px;
		}
		:global(.bbDG.semiCompact .g-h .g-c:first-of-type) {
			padding-left: 15px;
		}
		:global(.bbDG.semiCompact .g-r .g-c:last-of-type) {
			padding-right: 15px;
		}
		:global(.bbDG.semiCompact .g-h .g-c:last-of-type) {
			padding-right: 15px;
		}
		:global(.bbDG.semiCompact .dataGrid) {
			border-collapse: separate;
			border-spacing: 0 1px;
		}
	}

	/* MOBILE ONLY */
	@media (max-width: 992px) {
		:global(.isTable .g-h .g-c:first-child) {
			padding-left: 10px;
		}
		:global(.isTable .g-h .flex-col:last-child) {
			padding-right: 10px;
		}
		:global(.isTable .g-r .g-c:first-child, .dynamic_h.hdr_stick .g-c:first-child) {
			padding-left: 10px;
		}
		:global(.isTable .g-r .g-c:last-child, .dynamic_h.hdr_stick .g-c:last-child) {
			padding-right: 10px;
		}
		:global(.bbDG.isTable .g-c) {
			display: table-cell;
			padding: 7px 5px;
		}
		:global(.isTable .g-r .g-c) {
			font-size: 12px;
		}
		:global(.isTable .g-r .g-c.action) {
			padding-right: 0px;
		}

		:global(.bbDG:not(.isTable) .g-h) {
			height: 50px;
		}
		:global(.bbDG:not(.isTable) .g-r) {
			background: var(--bg-white);
			border-radius: var(--border-radius);
			padding: 2px;
			box-shadow: var(--shadow-m);
			position: relative;
			display: flex;
		}

		:global(.bbDG:not(.isTable) .g-c.title) {
			order: 1;
		}
		:global(.bbDG:not(.isTable) .g-r > div:not(.title)) {
			order: 2;
		}

		:global(.bbDG:not(.isTable) .g-r .g-c:first-child) {
			padding-left: 5px;
		}
		:global(.bbDG:not(.isTable) .g-r .g-c:last-child) {
			padding-right: 5px;
		}

		:global(.bbDG:not(.isTable) .g-c) {
			display: table-cell;
			padding: 15px 7px;
		}

		:global(.bbDG:not(.isTable) .g-r .g-c) {
			border-bottom: 1px solid var(--border-color-light);
			vertical-align: top;
		}
		:global(.bbDG:not(.isTable) .g-h .g-c) {
			padding: 0 9px;
			height: auto;
			vertical-align: middle;
		}

		:global(.bbDG:not(.isTable) .g-c.action) {
			position: absolute;
			top: 10px;
			right: 10px;
		}

		:global(div.mTbl_tgl .g-r .g-c) {
			flex: 1;
		}
		:global(div.mTbl_tgl .g-r .g-c, .mTbl_coli.g-h .g-c) {
			flex: 1;
		}
		:global(div.mTbl_tgl.isTable .g-r .g-c:first-child) {
			padding-left: 15px;
		}

		:global(.mTbl_coli.g-h .g-c:not(.action), .mTbl_coli .g-r .g-c:not(.action)) {
			display: none;
		}
		:global(div.mTbl_coli.mc-0.g-h .g-c:nth-child(1), div.mTbl_coli.mc-0 .g-r .g-c:nth-child(1)) {
			display: table-cell;
		}
		:global(div.mTbl_coli.mc-1.g-h .g-c:nth-child(2), div.mTbl_coli.mc-1 .g-r .g-c:nth-child(2)) {
			display: table-cell;
		}
		:global(div.mTbl_coli.mc-2.g-h .g-c:nth-child(3), div.mTbl_coli.mc-2 .g-r .g-c:nth-child(3)) {
			display: table-cell;
		}
		:global(div.mTbl_coli.mc-3.g-h .g-c:nth-child(4), div.mTbl_coli.mc-3 .g-r .g-c:nth-child(4)) {
			display: table-cell;
		}
		:global(div.mTbl_coli.mc-4.g-h .g-c:nth-child(5), div.mTbl_coli.mc-4 .g-r .g-c:nth-child(5)) {
			display: table-cell;
		}
		:global(div.mTbl_coli.mc-5.g-h .g-c:nth-child(6), div.mTbl_coli.mc-5 .g-r .g-c:nth-child(6)) {
			display: table-cell;
		}
		:global(div.mTbl_coli.mc-6.g-h .g-c:nth-child(7), div.mTbl_coli.mc-6 .g-r .g-c:nth-child(7)) {
			display: table-cell;
		}
		:global(div.mTbl_coli.mc-7.g-h .g-c:nth-child(8), div.mTbl_coli.mc-7 .g-r .g-c:nth-child(8)) {
			display: table-cell;
		}
		:global(div.mTbl_coli.mc-8.g-h .g-c:nth-child(9), div.mTbl_coli.mc-8 .g-r .g-c:nth-child(9)) {
			display: table-cell;
		}
		:global(div.mTbl_coli.mc-9.g-h .g-c:nth-child(10), div.mTbl_coli.mc-9 .g-r .g-c:nth-child(10)) {
			display: table-cell;
		}
		:global(div.mTbl_coli.mc-10.g-h .g-c:nth-child(11), div.mTbl_coli.mc-10 .g-r .g-c:nth-child(11)) {
			display: table-cell;
		}
		:global(div.mTbl_coli.mc-11.g-h .g-c:nth-child(12), div.mTbl_coli.mc-11 .g-r .g-c:nth-child(12)) {
			display: table-cell;
		}
		:global(span.sort-icon > img) {
			margin-top: 0px !important;
		}
	}

	:global(div.mTbl_tgl .g-h .g-c:not(.action), div.mTbl_tgl .g-r .g-c:not(.action)) {
		display: none;
	}
	:global(div.mTbl_tgl.mc-0 .g-h .g-c:nth-child(1), div.mTbl_tgl.mc-0 .g-r .g-c:nth-child(1)) {
		display: table-cell;
	}
	:global(div.mTbl_tgl.mc-1 .g-h .g-c:nth-child(2), div.mTbl_tgl.mc-1 .g-r .g-c:nth-child(2)) {
		display: table-cell;
	}
	:global(div.mTbl_tgl.mc-2 .g-h .g-c:nth-child(3), div.mTbl_tgl.mc-2 .g-r .g-c:nth-child(3)) {
		display: table-cell;
	}
	:global(div.mTbl_tgl.mc-3 .g-h .g-c:nth-child(4), div.mTbl_tgl.mc-3 .g-r .g-c:nth-child(4)) {
		display: table-cell;
	}
	:global(div.mTbl_tgl.mc-4 .g-h .g-c:nth-child(5), div.mTbl_tgl.mc-4 .g-r .g-c:nth-child(5)) {
		display: table-cell;
	}
	:global(div.mTbl_tgl.mc-5 .g-h .g-c:nth-child(6), div.mTbl_tgl.mc-5 .g-r .g-c:nth-child(6)) {
		display: table-cell;
	}
	:global(div.mTbl_tgl.mc-6 .g-h .g-c:nth-child(7), div.mTbl_tgl.mc-6 .g-r .g-c:nth-child(7)) {
		display: table-cell;
	}
	:global(div.mTbl_tgl.mc-7 .g-h .g-c:nth-child(8), div.mTbl_tgl.mc-7 .g-r .g-c:nth-child(8)) {
		display: table-cell;
	}
	:global(div.mTbl_tgl.mc-8 .g-h .g-c:nth-child(9), div.mTbl_tgl.mc-8 .g-r .g-c:nth-child(9)) {
		display: table-cell;
	}
	:global(div.mTbl_tgl.mc-9 .g-h .g-c:nth-child(10), div.mTbl_tgl.mc-9 .g-r .g-c:nth-child(10)) {
		display: table-cell;
	}
	:global(div.mTbl_tgl.mc-10 .g-h .g-c:nth-child(11), div.mTbl_tgl.mc-10 .g-r .g-c:nth-child(11)) {
		display: table-cell;
	}
	:global(div.mTbl_tgl.mc-11 .g-h .g-c:nth-child(12), div.mTbl_tgl.mc-11 .g-r .g-c:nth-child(12)) {
		display: table-cell;
	}

	:global(div.mTbl_tgl .g-r:not(.g-r-temp) .g-c:nth-child(1)) {
		position: relative;
	}
	:global(div.mTbl_tgl .g-r:not(.g-r-temp) .g-c:nth-child(1):before) {
		content: '';
		display: block;
		top: calc(32% - 4px);
		left: 4px;
		position: absolute;
		background: url('/assets/content/icons/icons/arrow-down.svg') no-repeat;
		background-position: 0px 3px;
		width: 9px;
		height: 9px;
	}
	:global(div.mTbl_tgl .g-r.active:not(.g-r-temp) .g-c:nth-child(1):before) {
		background: url('/assets/content/icons/icons/arrow-up.svg') no-repeat;
	}

	/*  mobile toggled row style */

	div.g-r-toggled,
	.g-r-temp {
		background: white;
	}
	.g-r-focused > div {
		opacity: 0.5;
		transition: opacity 0.2s ease;
		-webkit-transition: opacity 0.2s ease;
	}
	.g-r-focused div.g-r-toggled,
	.g-r-focused div.g-r-temp {
		opacity: 1;
	}
	.g-r-focused div.g-r-toggled div.g-c {
		background: white !important;
	}
	.g-r-focused div.g-r-toggled div:first-of-type {
		border-top-left-radius: 5px;
	}
	.g-r-focused div.g-r-toggled div:last-of-type {
		border-top-right-radius: 5px;
	}
	.g-r-focused div.g-r-temp {
		position: relative;
		z-index: 4;
	}
	.grid_regular .g-r-toggled .bbContext,
	.g-r-toggled td.action .bbContext {
		background: var(--menu-button-bg);
	}

	.limitsHeight {
		overflow-y: scroll;
	}

	:global(div[slot='actions']) {
		display: flex;
		text-align: right;
		justify-content: flex-end;
		align-items: center;
	}
</style>
