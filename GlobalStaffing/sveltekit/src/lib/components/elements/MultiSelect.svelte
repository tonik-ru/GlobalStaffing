<script context="module" lang="ts">
	let trackComponentsByIntID: any[] = [];
</script>

<script lang="ts">
	type T = $$Generic;
	import { fade, fly } from 'svelte/transition';
	import { expoOut } from 'svelte/easing';
	import { getContext, onMount, onDestroy, beforeUpdate, afterUpdate, createEventDispatcher } from 'svelte';
	import { device, arraysEqual, assets, removeItemFromArray } from '$lib/services/utilities/general';
	import { Search, SvgIcon, Label } from '$lib/services/elements';
	import { FormatString, capitalize, number } from '$lib/services/utilities/format';
	import clone from 'just-clone';
	import SpinLoader from '../loaders/SpinLoader.svelte';
	import { BottomSheet } from '$lib/services/elements';
	import DropdownContent from './DropdownContent.svelte';

	const dispatch = createEventDispatcher();
	let randomN = Math.floor(Math.random() * 10000);

	class DefaultConfig implements Config {
		itemTextKey: string = 'text';
		itemValueKey: string = 'value';
		keepOpen: boolean = true;
		joinBy: string = ',';
	}

	type Config = {
		itemTextKey: string;
		itemValueKey: string;
		item2TextKey?: string;
		keepOpen?: boolean;
		joinBy?: string;
	};

	type item = {
		text: string;
		value: string | number;
	};

	export let className: string = '';
	export let componentClass: string = '';
	export let elementClass: string = '';
	export let label: string = '';
	export let labelClass: string = '';
	export let tip: string = '';
	export let id = 'bbMS-' + randomN;
	export let size: string = '';
	export let disabled: boolean = false;
	export let required: boolean = false;
	export let selectedArray: any[] = [] as string[];
	export let selectedArrayJoined: string = '';
	export let height: number = 0;
	export let placeholder: string = '';
	export let search: boolean = false;
	export let items: T[] = [];
	export let config: Config = new DefaultConfig();
	export let dropdownMinWidth: number | undefined = undefined;
	export let minWidth: number | string | undefined = undefined;
	export let width: number | undefined = undefined;

	config = { ...new DefaultConfig(), ...config };

	let internalID = `bbMS_intID-${randomN}`;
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
	let isMounted = false;
	let columns = 1;

	let itemValuesList: any[] = [];

	onMount(async () => {
		handleJoinOnMount();
		// selectedItems = items.filter((i) => selectedArray.includes(i[config.itemValueKey]));
		// renderSelectedItems(selectedItems);

		selectedItems = items.filter(
			(i) => selectedArray.includes(i[config.itemValueKey]) || selectedArray.includes(String(i[config.itemValueKey])) || selectedArray.includes(number(i[config.itemValueKey]))
		);

		itemValuesList = items.map((i) => i[config.itemValueKey]);
		if (selectedArray.length) {
			for (let selectedValue of selectedArray) {
				if (!itemValuesList.includes(selectedValue) && !itemValuesList.includes(number(selectedValue)) && !itemValuesList.includes(String(selectedValue))) {
					selectedArray = removeItemFromArray(selectedArray, selectedValue);
				}
			}
		}
		isMounted = true;
	});

	const joinSelectedArray = () => {
		selectedArrayJoined = selectedArray.join(config.joinBy);
	};

	const handleJoinOnMount = () => {
		if (selectedArrayJoined !== '') {
			const split = selectedArrayJoined.split(config.joinBy as string);
			selectedArray = [...selectedArray, ...split];
		}
	};

	const handleItemClick = (item) => {
		if (typeof selectedArray !== 'object') {
			// TRY TO FIX IF VALUE WASN'T SENT AS LIST (FROM THE SERVER)
			if (selectedArray !== '') {
				selectedArray = [selectedArray];
			} else {
				selectedArray = [];
			}
		}

		if (selectedArray.includes(item[config.itemValueKey]) || selectedArray.includes(number(item[config.itemValueKey])) || selectedArray.includes(String(item[config.itemValueKey]))) {
			selectedArray = removeItemFromArray(selectedArray, item[config.itemValueKey]);
			selectedArray = removeItemFromArray(selectedArray, number(item[config.itemValueKey]));
			selectedArray = removeItemFromArray(selectedArray, String(item[config.itemValueKey]));
			selectedItems = selectedItems.filter(
				(i) => i[config.itemValueKey] !== item[config.itemValueKey] || i[config.itemValueKey] !== number(item[config.itemValueKey]) || i[config.itemValueKey] !== String(item[config.itemValueKey])
			);
		} else {
			selectedArray.push(item[config.itemValueKey]);
			selectedItems.push(item);
		}
		selectedArray = selectedArray;
		selectedItems = selectedItems;

		joinSelectedArray();
		dispatch('select', { selectedArray, selectedItems });
	};
	function handleClick(event: any) {
		ddClickOpen(event.target);
	}
	function ddClickOpen(target: any) {
		isMouseClick = false;
		if (!$device.desktop) {
			if (ref.contains(target)) {
				onOpen();
			} else {
				onClose();
			}
		}
		// if (search) searchString = ''; // resetting search value
	}
	function onMouseDown(target: any) {
		isMouseClick = true;
		if ($device.desktop) {
			if (ref.contains(target)) {
				onOpen();
			} else {
				onClose();
			}
		}
	}
	function handleMouseDown(event: any) {
		onMouseDown(event.target);
	}

	const onOpen = () => {
		if (!open) {
			trackComponentsByIntID.push(internalID);
			document.addEventListener('click', documentClick, true);
			document.addEventListener('mousedown', clickOutsideComponent, true);
			open = true;
		} else {
			onClose();
		}
	};
	const onClose = () => {
		removeItemFromArray(trackComponentsByIntID, internalID);
		document.removeEventListener('click', documentClick, true);
		document.removeEventListener('mousedown', clickOutsideComponent, true);
		open = false;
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
			if ($device.desktop || $device.deviceSizeID > 1) {
				import('smooth-scrollbar').then((module) => {
					module.default.attachStyle();
					scrollBar = new module.default(node, { alwaysShowTracks: true, continuousScrolling: false });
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

		if (trackComponentsByIntID[trackComponentsByIntID.length - 1] !== internalID) {
			onClose();
			return;
		}
		if (!$device.desktop) {
			if (t.closest('.cupertino-pane-wrapper') || t.classList.contains('cupertino-pane-wrapper')) {
				if ((t.classList.contains('gs_cm_item') && !config.keepOpen) || (t.closest('.gs_cm_item') && !config.keepOpen)) {
					setTimeout(() => {
						errorHandler();
						onClose();
					}, 1);
				} else {
					return;
				}
			}
		} else {
			try {
				if (ref && ((!scrollBarClicked && ref != t && !t.closest('#' + id)) || (t.classList.contains('gs_cm_item') && !config.keepOpen) || (t.closest('.gs_cm_item') && !config.keepOpen))) {
					setTimeout(() => {
						onClose();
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
	const clickOutsideComponent = (event: any) => {
		if (!event) return;
		let t = event.target;
		if (t.closest('.cupertino-pane-wrapper') || t.classList.contains('cupertino-pane-wrapper')) return;
		if (t && ref && t != ref && t.id != id && !event.target.closest('#' + id)) {
			onClose();
		}
	};

	const errorHandler = () => {};

	const truncateMiddle = (node: HTMLElement, text: string) => {
		if (typeof text !== 'string') text = '';

		let canvas: HTMLCanvasElement | null = null;
		let observer: ResizeObserver | null = null;
		let currentText = text;

		const getCtx = () => {
			if (!canvas) {
				canvas = document.createElement('canvas');
			}
			return canvas.getContext('2d');
		};

		const doUpdate = () => {
			const width = node.offsetWidth;
			if (!width) return;

			const style = window.getComputedStyle(node);
			const padding = (parseFloat(style.paddingLeft) || 0) + (parseFloat(style.paddingRight) || 0);
			const availWidth = width - padding;

			const font = `${style.fontWeight} ${style.fontSize} ${style.fontFamily}`;
			const ctx = getCtx();
			if (!ctx) return;
			ctx.font = font;

			const fullWidth = ctx.measureText(currentText).width;
			if (fullWidth <= availWidth) {
				node.textContent = currentText;
				node.title = '';
				return;
			}

			node.title = currentText;

			const suffixLen = 6;
			if (currentText.length <= suffixLen) {
				node.textContent = currentText;
				return;
			}

			const ellipsis = '...';
			const suffix = currentText.slice(-suffixLen);

			const suffixW = ctx.measureText(suffix).width;
			const ellipsisW = ctx.measureText(ellipsis).width;
			const remainingW = availWidth - suffixW - ellipsisW;

			if (remainingW <= 0) {
				node.textContent = ellipsis + suffix;
				return;
			}

			const avgCharW = fullWidth / currentText.length;
			let fitLen = Math.floor(remainingW / avgCharW);

			if (fitLen >= currentText.length - suffixLen) fitLen = currentText.length - suffixLen - 1;

			let currentW = ctx.measureText(currentText.slice(0, fitLen)).width;

			if (currentW > remainingW) {
				for (let i = 0; i < 20; i++) {
					if (currentW <= remainingW) break;
					fitLen--;
					currentW = ctx.measureText(currentText.slice(0, fitLen)).width;
				}
			} else {
				for (let i = 0; i < 20; i++) {
					const nextW = ctx.measureText(currentText.slice(0, fitLen + 1)).width;
					if (nextW > remainingW) break;
					fitLen++;
				}
			}

			node.textContent = currentText.slice(0, Math.max(0, fitLen)) + ellipsis + suffix;
		};

		setTimeout(() => {
			observer = new ResizeObserver(doUpdate);
			observer.observe(node);
			doUpdate();
		}, 1);

		return {
			update(newText: string) {
				currentText = typeof newText === 'string' ? newText : '';
				doUpdate();
			},
			destroy() {
				observer?.disconnect();
			}
		};
	};

	// const scrollBarClick = (event: any) => {
	// 	if (event.target.classList.contains('scrollbar-thumb')) {
	// 		scrollBarClicked = true;
	// 	}
	// };

	const selectAll = () => {
		if (selectedArray.length == items.length) {
			selectedArray = [];
			selectedItems = [];
		} else {
			selectedArray = items.map((i) => i[config.itemValueKey]);
			selectedItems = items;
		}
		joinSelectedArray();

		dispatch('select', { selectedArray, selectedItems });
	};

	$: renderSelectedItems = (selectedItems) => {
		const mapNames = selectedItems.map((i) => i[config.itemTextKey]);
		const mapJoined = mapNames.join(', ');
		if (mapNames.length === 1) return mapJoined;
		const replacement = `${mapNames.length} Items Selected`;
		const count = ref ? ref.clientWidth / 10 : 30;

		return mapJoined.length > count ? replacement : mapJoined;
	};

	$: if (selectedArray) {
		if (selectedArray.length !== selectedItems.length) {
			console.log(internalID);
			selectedItems = items.filter(
				(i) =>
					selectedArray.includes(i[config.itemValueKey]) ||
					selectedArray.includes(String(i[config.itemValueKey])) ||
					selectedArray.includes(number(i[config.itemValueKey])) ||
					selectedArray.map(String).includes(String(i[config.itemValueKey]))
			);
		}
	}

	$: if (items) {
		itemValuesList = items.map((i) => i[config.itemValueKey]);
	}

	// $: refWidth = ref ? ref.clientWidth : 0;
	// $: console.log(refWidth);
	// $: if (refWidth > 600) {
	// 	columns = 3;
	// } else if (refWidth > 400) {
	// 	columns = 2;
	// } else {
	// 	columns = 1;
	// }
</script>

{#if isMounted}
	<div class="bbMS flex flex-col {className != '' ? ' ' + className : ''}" style="{width ? 'width:' + width + 'px;' : ''} {minWidth ? 'min-width:' + minWidth + 'px;' : ''}">
		{#if label != ''}
			<Label text={label} {tip} className={labelClass} />
		{/if}
		<div
			{id}
			data-dropdown
			tabindex="-1"
			bind:this={ref}
			class="bbDropDown flex flex-row {componentClass != '' ? ' ' + componentClass : ''} {size}"
			class:disabled={disabled != undefined && disabled != false}
			class:active={open}
			class:error
			data-required={required}
			aria-selected={selectedArray.length ? true : false}
			data-selected={selectedArray.length ? true : false}
			aria-disabled={disabled || undefined}
			on:click|self={handleClick}
			on:keyup={(e) => {
				if (e.key === 'Enter') {
					handleClick(e);
				}
			}}
			on:focus={onFocus}
			on:mousedown|self={handleMouseDown}
			role="listbox"
			aria-expanded={open}
			aria-controls=""
			{...$$restProps}
			style="{minWidth ? 'min-width:' + minWidth + 'px;' : ''} {width ? 'width:' + width + 'px;' : ''}"
		>
			{#if selectedArray.length}
				<span
					class="c-p flex flex-row items-center justify-start gap-2 ps-3 pe-4 {elementClass}"
					style={height ? 'height:' + height + 'px' : undefined}
					on:click={handleClick}
					on:keyup={(e) => {
						if (e.key === 'Enter') {
							handleClick(e);
						}
					}}
					on:mousedown={handleMouseDown}
					role="link"
					tabindex="0"
				>
					{#if selectedItems.length === 1}
						<span
							class="wb-all fs90 block w-full! overflow-hidden pe-8"
							style="flex: 1;line-height: 1.2; min-width: 0; max-height:1rem; white-space: nowrap;"
							use:truncateMiddle={selectedItems[0]?.[config.itemTextKey] ?? ''}
						/>
					{:else}
						<span class=" nowrap" style="overflow: hidden;white-space: pre-wrap;">
							{#if placeholder && !selectedArray.length}
								{placeholder}
							{:else}
								{renderSelectedItems(selectedItems)}
							{/if}
						</span>
					{/if}
					<!-- {selectedArray.join(', ')} -->

					<span class="l-r z10 ni absolute {size === 'xs' || size === 'sm' ? 'pe-2' : 'pe-3'}">
						<SvgIcon icon={open ? 'arrow-up' : 'arrow-down'} size={size === 'xs' || size === 'sm' ? 12 : 14} />
					</span>
				</span>
			{:else}
				<span
					class="{elementClass} c-p relative flex flex-row items-center ps-3 pe-4"
					class:t-i={placeholder != ''}
					class:text-muted={placeholder != ''}
					style={height ? 'height:' + height + 'px' : undefined}
					on:click|self={handleClick}
					on:keyup={(e) => {
						if (e.key === 'Enter') {
							handleClick(e);
						}
					}}
					on:mousedown|self={handleMouseDown}
					role="link"
					tabindex="0"
				>
					{items && items.length > 0 ? (placeholder != '' ? placeholder : `Select ${label?.replace('*', '')}`) : placeholder != '' ? placeholder : `Select ${label?.replace('*', '')}`}

					<span class="l-r z10 ni absolute {size === 'xs' || size === 'sm' ? 'pe-2' : 'pe-3'}">
						<SvgIcon icon={open ? 'arrow-up' : 'arrow-down'} size={size === 'xs' || size === 'sm' ? 12 : 14} />
					</span>
				</span>
			{/if}
			{#if open && $device.desktop}
				<div class="gs_cmw wfc flex flex-col" class:search={search && items.length > 8} style={dropdownMinWidth ? 'min-width:' + dropdownMinWidth + 'px' : 'min-width:100%;'}>
					{#if loading}
						<SpinLoader delay={false} className="AlignCenter my-2" />
					{:else}
						{#if search && items.length > 8}
							<div class="bg-blur px-3 py-2">
								<Search element={id} autoFocus={$device.desktop} size="sm" child="gs_cm_item" className="" />
							</div>
						{/if}
						<div class="gs_cmw_i c-p !h-full w-full! py-2 columns-{columns}" use:createScrollBar>
							{#if items.length > 1}
								<span class="gs_cm_item minW100 lh-sm flex flex-row items-center justify-start gap-2 px-3 {$device.desktop ? 'wfc py-2' : 'py-3'}" role="link" tabindex="0" on:click={selectAll}>
									<span class="msItemCheckBox checked flex items-center justify-center">
										{#if selectedArray.length === items.length}
											<SvgIcon icon="check-black" className="text-primary" size={12} />
										{/if}
									</span>
									{#if selectedArray.length === items.length && selectedArray.length > 0}
										Deselect All
									{:else}
										Select All
									{/if}
								</span>
							{/if}
							{#each items as item, i}
								<span
									class="gs_cm_item minW100 lh-sm flex flex-row items-center justify-start gap-2 px-3 {$device.desktop ? 'wfc py-2' : 'py-3'} gap-1"
									class:active={selectedArray.includes(item[config.itemValueKey]) ||
										selectedArray.includes(number(item[config.itemValueKey])) ||
										selectedArray.includes(String(item[config.itemValueKey]))}
									data-value={item[config.itemValueKey]}
									on:click={() => handleItemClick(item)}
									on:keyup={(e) => {
										if (e.key === 'Enter') {
											handleItemClick(item);
										}
									}}
									role="link"
									tabindex="0"
								>
									<!-- {#if coins}
									<span class="wfc nowrap flex items-center"><SvgIcon showCoinCode={false} coinCode={item[itemValueKey]} /></span>
								{/if} -->
									<span
										class="msItemCheckBox flex items-center justify-center"
										class:checked={selectedArray.includes(item[config.itemValueKey]) ||
											selectedArray.includes(number(item[config.itemValueKey])) ||
											selectedArray.includes(String(item[config.itemValueKey]))}
									>
										{#if selectedArray.includes(item[config.itemValueKey]) || selectedArray.includes(number(item[config.itemValueKey])) || selectedArray.includes(String(item[config.itemValueKey]))}
											<SvgIcon icon="check-black" className="text-primary" size={12} />
										{/if}
									</span>

									<!-- GENERAL ITEM DISPLAY -->
									<span class="wfc text-break" class:nowrap={$device.desktop}>
										{item[config.itemTextKey]}
									</span>
									{#if config.item2TextKey && item[config.item2TextKey]}
										<span class="wfc text-break fs80" class:nowrap={$device.desktop}>
											-&nbsp;&nbsp;{item[config.item2TextKey]}
										</span>
									{/if}
									<!-- 
								{#if flags && codes && item['phoneCode']}
									<span class="muted-light ms-2">+{item['phoneCode']}</span>
								{/if} -->

									<!-- ADDON -->
									<!-- {#if (itemAddonText && item[itemAddonText]) || (itemAddonSubText && item[itemAddonSubText])}
									<div class="BBdd_addon {!itemAddonText && itemAddonSubText ? '' : 'ms-auto text-right'} flex flex-col {addonParentClass}">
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
				<span class="gs_cm_item minW100 lh-sm flex flex-row items-center justify-start gap-2 px-3 {$device.desktop ? 'wfc py-2' : 'py-3'}" role="link" tabindex="0" on:click={selectAll}>
					<span class="msItemCheckBox checked flex items-center justify-center">
						{#if selectedArray.length === items.length}
							<SvgIcon icon="check-black" className="text-primary" size={12} />
						{/if}
					</span>
					{#if selectedArray.length === items.length}
						Deselect All
					{:else}
						Select All
					{/if}
				</span>
				{#each items as item, i}
					<span
						class="gs_cm_item minW100 lh-sm flex flex-row items-center justify-start gap-2 px-3 {$device.desktop ? 'wfc py-2' : 'py-3'} gap-1"
						class:active={selectedArray.includes(item[config.itemValueKey]) || selectedArray.includes(number(item[config.itemValueKey])) || selectedArray.includes(String(item[config.itemValueKey]))}
						data-value={item[config.itemValueKey]}
						on:click={() => handleItemClick(item)}
						on:keyup={(e) => {
							if (e.key === 'Enter') {
								handleItemClick(item);
							}
						}}
						role="link"
						tabindex="0"
					>
						<!-- {#if coins}
						<span class="wfc nowrap flex items-center"><SvgIcon showCoinCode={false} coinCode={item[itemValueKey]} /></span>
					{/if} -->
						<span
							class="msItemCheckBox flex items-center justify-center"
							class:checked={selectedArray.includes(item[config.itemValueKey]) ||
								selectedArray.includes(number(item[config.itemValueKey])) ||
								selectedArray.includes(String(item[config.itemValueKey]))}
						>
							{#if selectedArray.includes(item[config.itemValueKey]) || selectedArray.includes(number(item[config.itemValueKey])) || selectedArray.includes(String(item[config.itemValueKey]))}
								<SvgIcon icon="check-black" className="text-primary" size={12} />
							{/if}
						</span>

						<!-- GENERAL ITEM DISPLAY -->
						<div class="flex flex-col gap-0">
							<span class="wfc text-break lh-sm" class:nowrap={$device.desktop}>
								{item[config.itemTextKey]}
							</span>
							{#if config.item2TextKey}
								<span class="wfc text-break fs80 lh-sm" class:nowrap={$device.desktop}>
									{item[config.item2TextKey]}
								</span>
							{/if}
						</div>
						<!-- 
					{#if flags && codes && item['phoneCode']}
						<span class="muted-light ms-2">+{item['phoneCode']}</span>
					{/if} -->

						<!-- ADDON -->
						<!-- {#if (itemAddonText && item[itemAddonText]) || (itemAddonSubText && item[itemAddonSubText])}
						<div class="BBdd_addon {!itemAddonText && itemAddonSubText ? '' : 'ms-auto text-right'} flex flex-col {addonParentClass}">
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
			</BottomSheet>
		{/if}
	</div>
{/if}

<style>
	.msItemCheckBox {
		width: 20px;
		height: 20px;
		border: 1px solid var(--border-color);
		border-radius: 5px;
	}
	.bbMS {
		width: 100%;
	}

	.bbDropDown {
		width: 100%;
		position: relative;
		height: auto;
	}
	.bbDropDown > span {
		display: flex;
		border: 1px solid var(--border-color);
		width: 100%;
		background: var(--input-bg);
		border-radius: var(--border-radius);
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
		min-width: 100%;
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
		border-radius: var(--border-radius);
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

	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
		.gs_cm_item:hover {
			color: var(--bba-primary) !important;
		}

		:global(.columns-2 > .scroll-content) {
			column-count: 2;
		}
		:global(.columns-3 > .scroll-content) {
			column-count: 3;
		}
	}

	/* MOBILE ONLY */
	@media only screen and (max-width: 767px) {
	}
</style>
