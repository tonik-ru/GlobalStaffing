<!--
    BBA Search
    Developer: Kawsar Ahmed
    Example of use:
        <Search element="element id or class" child="child class name inside the parent" />

-->
<script lang="ts">
	import { SvgIcon, Input, Dropdown } from '../../services/elements';
	import { mobilesearch, runA11yKeyup } from '../../services/utilities/general';
	import Fetch from '../../services/utilities/fetch';
	import { createEventDispatcher, onMount } from 'svelte';

	export let className = '',
		componentClass = '',
		element: string = '',
		child: string = '', // child elements class name
		size: string = 'md', // child elements class name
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

	let isSearching = false,
		hasResult: number[] = [],
		recSearchTmr: NodeJS.Timeout,
		ref: any;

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

			let _element: HTMLElement = getElement(element);
			if (!_element) return;
			let _child = _element && _element.querySelectorAll<HTMLElement>(`.${child}`);
			if (_child.length == 0) _child = _element && _element.querySelectorAll<HTMLElement>(`#${child}`);
			if (_child.length == 0) _child = _element && _element.querySelectorAll(`${child}`); // node type selected
			_child &&
				_child.forEach((element) => {
					if (element.textContent && element.textContent.toLowerCase().indexOf(searchString.toLowerCase()) >= 0) {
						element.classList.remove('dn-i');
						hasResult.push(1);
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
		recSearchTmr = setTimeout(async () => {
			let request = await Fetch.POSTJSONSILENT(api, apiPayload);
			if (request.ok) {
				let res = await request.json();
				apiResponse = res;
				isSearching = false;
				dispatch('apiReponse', res);
				return res;
			} else {
				isSearching = false;
			}
		}, 350);
	};

	const clearSearch = () => {
		searchString = '';
		handleSearch();
	};

	const closeMobileSearch = () => {
		clearSearch();
		$mobilesearch.search = false;
	};

	onMount(() => {
		if ($mobilesearch.search) {
			// auto scroll to the search elements functionality
			var elemSearch = <HTMLElement>getElement('bbSearch'),
				elem = <HTMLElement>getElement(element),
				topBar = elem.offsetTop - elemSearch.offsetHeight;

			window.scroll({
				top: topBar - 30,
				behavior: 'smooth',
			});
		}
	});

	$: {
		//will false only for SearchExpand component
		if (!isExpanded && hasResult.length == 0 && searchString) {
			clearSearch();
		}
	}

	const focusSearch = () => {
		if (!ref) return;
		setTimeout(() => {
			let ref_input = ref.querySelector('input');
			if (ref_input) ref_input.focus();
		}, 20);
	};

	const handleKeyUp = (e: any) => runA11yKeyup(e, clearSearch);

	const handleKeyUp2 = (e: any) => runA11yKeyup(e, closeMobileSearch);
</script>

<div bind:this={ref} class="bbSearch d-flex {className}" style={maxWidth && isExpanded ? 'width:' + maxWidth + 'px' : ''}>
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
			}} />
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
			className="d-flex w100 flex-column"
			componentClass="{searchCategories.length == 0 ? 'pl40' : 'bl-0 bbl0 btl0 nofocus'} {componentClass}"
			bind:value={searchString}
			onInput={handleSearch}
			{onFocus}
			{onBlur}
			placeholder="Search..."
			autocomplete="off" />

		{#if isSearching}
			<span class="p-a z3 top-50 translate-middle-y " style="right: 10px; cursor: pointer;" role="button" tabindex="0" on:click={clearSearch} on:keyup={handleKeyUp}>
				<span class="bg-default p5 br-100 d-flex jc-c ai-c" style="width:24px; height:24px;">
					<SvgIcon icon="/nopack/animated-fixed-loader" className="svg-16 align-vt" />
				</span>
			</span>
		{:else}
			{#if searchString != '' && isExpanded}
				<span class="p-a z3 top-50 translate-middle-y " style="right: 10px; cursor: pointer;" role="button" tabindex="0" on:click={clearSearch} on:keyup={handleKeyUp}>
					<span class="bg-default p5 br-100 d-flex jc-c ai-c" style="width:24px; height:24px;">
						<SvgIcon icon="close" className="svg-10 p0 m0" />
					</span>
				</span>
			{/if}

			{#if searchString == '' && $mobilesearch.search}
				<span
					class="p-a z3 top-50 translate-middle-y "
					style="top:28%; right: 5px; cursor: pointer;"
					role="button"
					tabindex="0"
					on:click={closeMobileSearch}
					on:keyup={handleKeyUp2}>
					<span class="bg-default p5 br-100 d-flex jc-c ai-c" style="width:24px; height:24px;">
						<SvgIcon icon="close" className="svg-13 p0 m0" />
					</span>
				</span>
			{/if}
		{/if}
	</div>
</div>

<style>
	:global(.gs_cmw #recSearchA.form-control) {
		background: var(--bg-default);
		border-radius: 25px;
	}
</style>
