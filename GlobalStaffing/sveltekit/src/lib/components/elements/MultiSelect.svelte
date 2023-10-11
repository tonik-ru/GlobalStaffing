<!-- 
<script context="module" lang="ts">
	let sharedItemsGroup: any = undefined;
	let sharedItemsObj: any = [];
	let interacted = false;
</script> -->

<script lang="ts">
	import { fade, fly } from 'svelte/transition';
	import { expoOut } from 'svelte/easing';
	import { getContext, onMount, onDestroy, beforeUpdate, afterUpdate, createEventDispatcher } from 'svelte';
	import { device, arraysEqual, assets, removeItemFromArray } from '$lib/services/utilities/general';
	import { Search, SvgIcon, Label } from '$lib/services/elements';
	import { FormatString, capitalize } from '$lib/services/utilities/format';
	import clone from 'just-clone';
	import SpinLoader from '../loaders/SpinLoader.svelte';
	import { BottomSheet } from '$lib/services/elements';
	import DropdownContent from './DropdownContent.svelte';

	const dispatch = createEventDispatcher();
	let randomN = Math.floor(Math.random() * 10000);

	class DefaultConfig implements Config {
		itemTextKey: string = 'text';
		itemValueKey: string = 'value';
		keepOpen: boolean = false;
	}

	type Config = {
		itemTextKey: string;
		itemValueKey: string;
		keepOpen: boolean;
	};

	type item = {
		text: string;
		value: string | number;
	};

	export let className: string = '';
	export let componentClass: string = '';
	export let elementClass: string = '';
	export let label: string = '';
	export let tip: string = '';
	export let id = 'bbMS-' + randomN;
	export let size: string = '';
	export let disabled: boolean = false;
	export let required: boolean = false;
	export let selectedArray: any[] = [] as string[];
	export let height: number = 0;
	export let placeholder: string = '';
	export let search: boolean = false;
	export let items: item[] = [];
	export let config: Config = new DefaultConfig();

	let ref;
	let pass = false;
	let error = false;
	let selectedItems: any[] = [];
	let open = false;
	let isMouseClick = false;
	let scrollBarClicked = false;

	let loading = false;
	let scrollBar: any = undefined;
	let isInitializing = false;

	onMount(async () => {
		selectedItems = items.filter((i) => selectedArray.includes(i[config.itemValueKey]));
		renderSelectedItems(selectedItems);
	});

	const handleItemClick = (item) => {
		if (selectedArray.includes(item[config.itemValueKey])) {
			selectedArray = removeItemFromArray(selectedArray, item[config.itemValueKey]);
			selectedItems = selectedItems.filter((i) => i[config.itemValueKey] !== item[config.itemValueKey]);
		} else {
			selectedArray.push(item[config.itemValueKey]);
			selectedItems.push(item);
		}
		selectedArray = selectedArray;
		selectedItems = selectedItems;
	};
	function handleClick(event: any) {
		ddClickOpen(event.target);
	}
	function ddClickOpen(target: any) {
		isMouseClick = false;
		if (!$device.desktop) {
			open = ref.contains(target) ? !open : false;
		}
		// if (search) searchString = ''; // resetting search value
	}
	function onMouseDown(target: any) {
		isMouseClick = true;
		if ($device.desktop) {
			open = ref.contains(target) ? !open : false;
		}
	}
	function handleMouseDown(event: any) {
		onMouseDown(event.target);
	}
	const handleSelect = () => {
		if (items.length) {
		}
	};

	const onFocus = () => {};

	const scrollTo = (className: string) => {
		if (!ref) return;
		const scrollC = ref.querySelector('.scroll-content');
		if (scrollC && scrollBar) {
			const item: any = scrollC.querySelector(className);
			if (item) {
				scrollBar.scrollTo(0, item.offsetTop - (search ? 70 : 15), 0);
			}
		}
	};
	const createScrollBar = (node: any) => {
		if (items.length > 5) {
			if ($device.desktop || $device.tablet) {
				import('smooth-scrollbar').then((module) => {
					module.default.attachStyle();
					scrollBar = new module.default(node, { alwaysShowTracks: true });
					if (items.length > 8) {
						if (selectedArray.length) {
							scrollTo('.active');
						}
					}
				});
			}
		}
	};
	const destroyScrollBar = () => {
		if (scrollBar != undefined) {
			// scrollBar.constructor.detachStyle();
			scrollBar.destroy();
			scrollBar = undefined;
		}
	};

	/* document event to detect clicks outside element, will close context menu */
	const documentClick = (event: any) => {
		if (!event) return;
		let t = event.target;
		if (!$device.desktop) {
			if (t.closest('.cupertino-pane-wrapper') || t.classList.contains('cupertino-pane-wrapper')) {
				if ((t.classList.contains('gs_cm_item') && !config.keepOpen) || (t.closest('.gs_cm_item') && !config.keepOpen)) {
					setTimeout(() => {
						errorHandler();
						open = false;
					}, 1);
				} else {
					return;
				}
			}
		} else {
			try {
				if (ref && ((!scrollBarClicked && ref != t && !t.closest('#' + id)) || (t.classList.contains('gs_cm_item') && !config.keepOpen) || (t.closest('.gs_cm_item') && !config.keepOpen))) {
					setTimeout(() => {
						open = false;
						destroyScrollBar();
						errorHandler();
					}, 1);
				}
				scrollBarClicked = false;
			} catch (ex) {
				console.log(ex);
			}
		}
	};

	const errorHandler = () => {};

	const scrollBarClick = (event: any) => {
		if (event.target.classList.contains('scrollbar-thumb')) {
			scrollBarClicked = true;
		}
	};

	$: renderSelectedItems = (selectedItems) => {
		const mapNames = selectedItems.map((i) => i[config.itemTextKey]);
		const mapJoined = mapNames.join(', ');
		const replacement = `${mapNames.length} Items Selected`;
		const count = ref ? ref.clientWidth / 10 : 30;
		console.log(mapJoined.length, count);
		return mapJoined.length > count ? replacement : mapJoined;
	};
</script>

<div class="bbDD d-flex flex-column {className != '' ? ' ' + className : ''}">
	{#if label != ''}
		<Label text={label} {tip} />
	{/if}
	<div
		{id}
		data-dropdown
		tabindex="-1"
		bind:this={ref}
		class="bbDropDown d-flex flex-row {componentClass != '' ? ' ' + componentClass : ''} {size}"
		class:disabled={disabled != undefined && disabled != false}
		class:active={open}
		class:error
		data-required={required}
		aria-selected={pass ? true : false}
		data-selected={selectedArray.length}
		aria-disabled={disabled || undefined}
		on:click|self={handleClick}
		on:keyup
		on:focus={onFocus}
		on:mousedown|self={handleMouseDown}
		role="listbox"
		aria-expanded={open}
		aria-controls=""
		{...$$restProps}
	>
		{#if selectedArray.length}
			<span
				class="d-flex gap-2 flex-row jc-s ai-c ps-3 pe-5 c-p {elementClass}"
				style={height ? 'height:' + height + 'px' : undefined}
				on:click={handleClick}
				on:keyup
				on:mousedown={handleMouseDown}
				role="link"
				tabindex="0"
			>
				<span style="overflow: hidden;white-space: pre-wrap;">
					{renderSelectedItems(selectedItems)}
					<!-- {selectedArray.join(', ')} -->
				</span>

				<span class="p-a l-r z10 pe-3 text-default ni">
					<SvgIcon icon={open ? 'arrow-up' : 'arrow-down'} size={16} />
				</span>
			</span>
		{:else}
			<span
				class="{elementClass} d-flex flex-row ai-c p-r ps-3 pe-5 c-p"
				class:t-i={placeholder != ''}
				class:text-muted={placeholder != ''}
				style={height ? 'height:' + height + 'px' : undefined}
				on:click|self={handleClick}
				on:keyup
				on:mousedown|self={handleMouseDown}
				role="link"
				tabindex="0"
			>
				{items && items.length > 0 ? (placeholder != '' ? placeholder : '') : placeholder != '' ? placeholder : ''}

				<span class="p-a l-r z10 pe-3 text-default ni">
					<SvgIcon icon={open ? 'arrow-up' : 'arrow-down'} size={16} />
				</span>
			</span>
		{/if}
		{#if open && $device.desktop}
			<div class="gs_cmw d-flex flex-column wfc" class:search={search && items.length > 10}>
				{#if loading}
					<SpinLoader delay={false} className="AlignCenter my-2" />
				{:else}
					{#if search && items.length > 5}
						<div class="p-3">
							<Search element={id} autoFocus={$device.desktop} size="" child="gs_cm_item" className="" />
						</div>
					{/if}
					<div class="gs_cmw_i w100 h100 c-p py-2" use:createScrollBar>
						{#each items as item, i}
							<span
								class="gs_cm_item minW100 d-flex px-3 lh-sm gap-2 flex-row jc-s ai-c {$device.desktop ? 'wfc py-2' : 'py-3'}"
								class:active={selectedArray.includes(item[config.itemValueKey])}
								data-value={item[config.itemValueKey]}
								on:click={() => handleItemClick(item)}
								on:keyup
								role="link"
								tabindex="0"
							>
								<!-- {#if coins}
									<span class="wfc nowrap d-flex ai-c"><SvgIcon showCoinCode={false} coinCode={item[itemValueKey]} /></span>
								{/if} -->
								<span class="msItemCheckBox b-r d-flex ai-c jc-c" class:checked={selectedArray.includes(item[config.itemValueKey])}>
									{#if selectedArray.includes(item[config.itemValueKey])}
										<SvgIcon icon="check-black" className="text-primary" size={12} />
									{/if}
								</span>

								<!-- GENERAL ITEM DISPLAY -->
								<span class="wfc text-break" class:nowrap={!$device.mobile}>
									{item[config.itemTextKey]}
								</span>
								<!-- 
								{#if flags && codes && item['phoneCode']}
									<span class="muted-light ms-2">+{item['phoneCode']}</span>
								{/if} -->

								<!-- ADDON -->
								<!-- {#if (itemAddonText && item[itemAddonText]) || (itemAddonSubText && item[itemAddonSubText])}
									<div class="BBdd_addon {!itemAddonText && itemAddonSubText ? '' : 'ms-auto text-end'} d-flex flex-column {addonParentClass}">
										{#if item[itemAddonText]}
											<span class="BBdd_addon_title fs90 {item[itemAddonTextClass] || undefined}">
												{item[itemAddonText]}
											</span>
										{/if}
										{#if itemAddonSubText && item[itemAddonSubText]}
											<span class="BBdd_addon_subtitle fs80 {item[itemAddonSubTextClass] || undefined}">
												{item[itemAddonSubText]}
											</span>
										{/if}
										{#if addonTitle}
											<span class="BBdd_addon_title fs70 {addonTitleClass || undefined}">
												{addonTitle}
											</span>
										{/if}
									</div>
								{/if} -->
							</span>
						{/each}
					</div>
				{/if}
			</div>
		{/if}
	</div>

	{#if !$device.desktop}
		<BottomSheet bind:open parentElement="body" bind:isInitializing>
			<!-- <DropdownContent
				{items}
				{itemAddonText}
				{itemAddonSubText}
				bind:selectedValue
				bind:selectedItem
				{itemValueKey}
				{itemTextKey}
				{itemValue2Key}
				{hideSelectedFromList}
				{sharedItemsObj}
				{hoverItem}
				{flags}
				{coins}
				{accounts}
				{codes}
				{addonParentClass}
				{itemAddonTextClass}
				{itemAddonSubTextClass}
				{addonTitle}
				{addonTitleClass}
				bind:interacted
			/> -->
		</BottomSheet>
	{/if}
</div>

<style>
	.msItemCheckBox {
		width: 20px;
		height: 20px;
		border: 1px solid var(--border-color);
	}
	.bbDD {
		width: 100%;
	}

	.bbDropDown {
		width: 100%;
		position: relative;
		height: auto;
	}
	.bbDropDown > span {
		display: block;
		border: 1px solid var(--border-color);
		width: 100%;
		background: var(--input-bg);
		border-radius: 5px;
		transition: all 0.2s ease;
		box-shadow: none;
		white-space: nowrap;
		overflow: hidden;
		position: relative;
		z-index: 3;
		font-size: 14px;
		line-height: 23px;
		height: var(--control-size);
		user-select: none;
	}

	:global(.bbDropDown.xl > span) {
		height: var(--control-size-xl) !important;
	}
	:global(.bbDropDown.md > span) {
		height: var(--control-size-md) !important;
	}
	:global(.bbDropDown.sm > span) {
		height: var(--control-size-sm) !important;
		padding-top: 5px;
		padding-bottom: 5px;
	}
	:global(.bbDropDown.xs > span) {
		height: var(--control-size-xs) !important;
	}
	:global(.bbDropDown.tiny > span) {
		height: var(--control-size-sm) !important;
		padding: 7px 27px 6px 13px;
		font-size: 13px;
		line-height: 23px;
	}

	.gs_cmw {
		background: var(--input-bg);
		min-width: 100% !important;
		right: 0;
		left: 0;
		top: calc(100% + 2px);
		position: absolute !important;
		width: 100%;
		min-width: 200px;
		max-height: 300px;
		box-shadow: 0 9px 26px rgba(7, 17, 51, 0.12);
		user-select: none;
		overflow: hidden !important;
		z-index: 4;
		border-radius: 5px;
	}
	.gs_cmw.search {
		padding-top: 0px;
	}
	.gs_cm_item.active {
		color: var(--bba-primary) !important;
		font-weight: 600 !important;
	}
	.gs_cm_item.disabled {
		opacity: 0.3;
		pointer-events: none;
		touch-action: none;
	}

	:global(.fflag) {
		width: 24px;
		height: 16px;
		min-width: 24px;
	}

	/* MOBILE ONLY */
	@media only screen and (max-width: 767px) {
	}
</style>
