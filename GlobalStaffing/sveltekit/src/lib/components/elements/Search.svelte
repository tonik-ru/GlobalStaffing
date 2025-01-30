<!--
    BBA Search
    Developer: 
    Example of use:
        <Search element="element id or class" child="child class name inside the parent" />

-->
<script lang="ts">
	import { SvgIcon, Input, Dropdown } from '$lib/services/elements';
	import { runA11yKeyup } from '$lib/services/utilities/general';
	import Fetch, { abortFetch } from '$lib/services/utilities/fetch';
	import { deepSearch } from '$lib/services/utilities/array';
	import { createEventDispatcher, onMount } from 'svelte';

	export let className = '',
		componentClass = '',
		element: string = '',
		child: string = '', // child elements class name
		items: any[] = [],
		size: 'xs' | 'sm' | 'md' | 'lg' | 'xl' | 'xxl' = 'md', // child elements class name
		onFocus: any = undefined,
		onBlur: any = undefined,
		autoFocus = false,
		searchString = '',
		isExpanded = true, // for SearchExpand
		maxWidth: number | undefined = undefined,
		searchCategories: any = [],
		selectedCategory: any = undefined,
		totalVisible: number | null = null,
		api = '',
		apiPayload: any = undefined,
		apiResponse = undefined;

	export let filteredItems: any[] = [];
	export let isSearching: boolean = false;

	let hasResult: number[] = [],
		recSearchTmr: NodeJS.Timeout,
		ref: any;

	let currentFetch: abortFetch; // Add instance for tracking current fetch

	const dispatch = createEventDispatcher();

	const getElement = (idClass: string) => {
		let el = ref.closest('#' + idClass);
		if (!el) el = ref.closest('.' + idClass);
		if (!el) el = document.getElementById(idClass) || document.getElementsByClassName(idClass)[0];
		return el;
	};

	const handleSearch = () => {
		if (api) {
			handleAPISearch();
			return;
		}

		clearTimeout(recSearchTmr);

		recSearchTmr = setTimeout(() => {
			isSearching = true;
			hasResult = [];

			// Handle items array search if provided
			if (items.length > 0) {
				if (searchString) {
					filteredItems = items.filter((item) => deepSearch(item, searchString));
					hasResult = new Array(filteredItems.length).fill(1);
					dispatch('filtered', { items: filteredItems });
				} else {
					hasResult = [];
					filteredItems = [];
					dispatch('filtered', { items: [] });
				}
				isSearching = false;
				totalVisible = hasResult.length;
				dispatch('complete');
				return;
			}

			// Original DOM-based search logic
			let _element: HTMLElement = getElement(element);
			if (!_element) return;
			let _child = _element && _element.querySelectorAll<HTMLElement>(`.${child}`);
			if (_child.length == 0) _child = _element && _element.querySelectorAll<HTMLElement>(`#${child}`);
			if (_child.length == 0) _child = _element && _element.querySelectorAll(`${child}`); // node type selected
			_child &&
				_child.forEach((element) => {
					if (element?.textContent && searchString) {
						if (element.textContent.toLowerCase().includes(searchString.toLowerCase())) {
							element.classList.remove('dn-i');
							hasResult.push(1);
						} else {
							element.classList.add('dn-i');
						}
					} else if (!searchString) {
						element.classList.remove('dn-i');
					} else {
						element.classList.add('dn-i');
					}
				});

			setTimeout(function () {
				isSearching = false;
				totalVisible = hasResult.length;
				dispatch('complete');
			}, 150);
		}, 1);
	};

	const handleAPISearch = async () => {
		clearTimeout(recSearchTmr);
		isSearching = true;
		dispatch('apiSearchStart');

		// Abort any pending fetch request
		if (currentFetch) {
			currentFetch.abortFetchCall();
		}

		// Create new abort controller for this request
		currentFetch = new abortFetch();

		recSearchTmr = setTimeout(async () => {
			try {
				let request = await currentFetch.POSTJSONSILENT(api, apiPayload);
				if (request.ok) {
					let res = await request.json();
					apiResponse = res;
					dispatch('apiReponse', res);
					return res;
				}
			} catch (error) {
				// Handle aborted request case
				if (error instanceof Error && error.name === 'AbortError') {
					console.log('Search request aborted');
				} else {
					console.error('Search error:', error);
				}
			} finally {
				isSearching = false;
			}
		}, 350);
	};

	const clearSearch = () => {
		searchString = '';
		filteredItems = [];
		dispatch('filtered', { items: [] });
		handleSearch();
	};

	$: {
		//will false only for SearchExpand component
		if (!isExpanded && hasResult.length == 0 && searchString) {
			clearSearch();
		}
	}

	// $: if (searchString === '') {
	// 	console.log('%csrclibcomponentselementsSearch.svelte:153 "empty"', 'color: #007acc;', 'empty');
	// 	filteredItems = [];
	// 	dispatch('filtered', { items: [] });
	// }

	const focusSearch = () => {
		if (!ref) return;
		setTimeout(() => {
			let ref_input = ref.querySelector('input');
			if (ref_input) ref_input.focus();
		}, 20);
	};

	const handleKeyUp = (e: any) => runA11yKeyup(e, clearSearch);
</script>

<div bind:this={ref} class="bbSearch d-flex {className}" style={maxWidth && isExpanded ? 'width:' + maxWidth + 'px' : ''} {...$$restProps}>
	{#if searchCategories.length > 0}
		<Dropdown
			className="wfc"
			elementClass="br-0 btr0 bbr0 fs90"
			forceDefault={[{ text: 'Any', value: 0 }]}
			items={searchCategories}
			{size}
			bind:selectedValue={selectedCategory}
			on:select={() => {
				searchString ? handleSearch() : null;
				focusSearch();
			}}
		/>
	{/if}
	<div class="p-r d-flex w100">
		{#if searchCategories.length == 0}
			<div class="searchIcon p-a ms-3 l-t50 ns z3 c-p" style="width:16px; height:16px;">
				{#if isSearching}
					<SvgIcon icon="/nopack/animated-fixed-loader" className="svg-16 align-vt" />
				{:else}
					<SvgIcon icon="search-find" className="svg-16 align-vt" />
				{/if}
			</div>
		{/if}
		<Input
			type="text"
			{autoFocus}
			{size}
			id="recSearchA"
			className="d-flex w100 flex-column bg-blur"
			componentClass="{searchCategories.length == 0 ? 'pl40' : 'bl-0 bbl0 btl0 nofocus'} {componentClass}"
			bind:value={searchString}
			onInput={handleSearch}
			{onFocus}
			{onBlur}
			placeholder="Search..."
			autocomplete="off"
		/>

		{#if isSearching}
			<span class="p-a z3 top-50 translate-middle-y" style="right: 10px; cursor: pointer;" role="button" tabindex="0" on:click={clearSearch} on:keyup={handleKeyUp}>
				<span class="bg-default p5 br-100 d-flex jc-c ai-c" style="width:24px; height:24px;">
					<SvgIcon icon="/nopack/animated-fixed-loader" className="svg-16 align-vt" />
				</span>
			</span>
		{:else if searchString !== '' && searchString !== undefined && searchString !== null && isExpanded}
			<span class="p-a z3 top-50 translate-middle-y" style="right: 10px; cursor: pointer;" role="button" tabindex="0" on:click={clearSearch} on:keyup={handleKeyUp}>
				<span class="bg-default p5 br-100 d-flex jc-c ai-c" style="width:24px; height:24px;">
					<SvgIcon icon="close" className="svg-10 p0 m0" />
				</span>
			</span>
		{/if}
	</div>
</div>

<style>
	:global(.gs_cmw #recSearchA.form-control) {
		border-radius: 25px;
	}
</style>
