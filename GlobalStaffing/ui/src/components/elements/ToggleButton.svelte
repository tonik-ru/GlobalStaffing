<!--
  BBA ToggleButton
  Developer: Nejc Fleimisch Bezlaj
  Example of use:
    
-->
<script lang="ts">
	import { createEventDispatcher, onMount } from 'svelte';
	import { SvgIcon, Label, Button } from '../../services/elements';
	import { device } from '../../services/utilities/general';
	import { fly } from 'svelte/transition';
	import { circOut } from 'svelte/easing';
	import clone from 'just-clone';

	export let forceInitialRun = false;
	export let items: any = []; // text, value, onClick
	export let required = false;
	export let disabled = false;
	export let selectedValue = undefined;
	export let selectedValue2 = undefined;
	export let multiple = false;
	export let maxSelect = 999;
	export let valueToArray = false;
	export let className = '';
	export let buttonClass = '';
	export let size = ''; //sm//lg
	export let componentClass = '';
	export let spread = false;
	export let label = '';
	export let tip = '';
	export let itemsConstructor = '';
	export let pill = undefined;
	export let nav = undefined;
	export let ticket = undefined;
	export let preselectItem: boolean | number = nav ? true : false;
	export let preserveSelectedValue = false;
	export let coins = false;
	export let iconPosition: string = nav ? 'left' : ''; //left
	export let iconSize: number = nav ? 18 : 22;
	export let hideIcons: boolean = false;
	export let maxShowItems: number = undefined;
	export let moreItemsText: string = 'Show More';
	export let lessItemsText: string = 'Show Less';
	export let moreItemsTop = false;
	export let selectedValueArray = [];

	/* addon on items constructor */
	export let itemAddonText = ''; //similar to itemsConstructor, set your object KEY
	export let itemAddonTextClass = '';
	export let itemAddonSubText = ''; //similar to itemsConstructor, set your object KEY
	export let itemAddonSubTextClass = '';
	export let addonTitle = ''; //similar to itemsConstructor, set object KEY for title/subtitle
	export let addonTitleClass = '';
	export let addonParentClass = ''; // set class name for

	if (multiple) nav = false; // nav not allowed with multiple

	let showingAllItems = false;

	let itemTextKey = 'text';
	let itemValueKey = 'value';
	let itemValue2Key = 'value2';
	let itemSubKey = 'sub';
	export let itemSelectedKey = '';
	let itemsWPreselectData = [];

	let checked = false;
	let ref;
	let isMounted = false;
	let initialMaxShowItems = maxShowItems;

	let hasValue2 = itemsConstructor && itemsConstructor.indexOf('value2') > -1;
	let showNavSelected = true;

	const dispatch = createEventDispatcher();

	let userInteraction = false;
	const handleSelect = (value, value2 = undefined) => {
		userInteraction = true;
		if (!multiple && !valueToArray) {
			selectedValue = value;
			selectedValue2 = value2;
			if (selectedValue !== undefined && prevValue == selectedValue) {
				checked = true;
				dispatch('select');
				navBGSet(selectedValue);
				return;
			}
			checked = selectedValue !== undefined ? true : false;

			if (checked) {
				dispatch('select');
				navBGSet(selectedValue);
			}
		} else {
			selectedValue = value;
			selectedValue2 = value2;
			if (multiple || valueToArray) {
				handleValueArray(selectedValue, selectedValue2);
			}
		}
	};

	let preselected = undefined;
	let currentItems: any = [];

	const navBGSet = (selValue?) => {
		if (!nav) return;

		if (selValue == undefined || selValue === '' || selValue < 0) {
			showNavSelected = false;
			return;
		}
		setTimeout(() => {
			if (!ref) return;
			showNavSelected = true;
			let navBG = ref.querySelector('.nav_active_bg');
			let tab_active = ref.querySelector('.bbTB_b.active');
			if (navBG && tab_active) {
				let ta_w = tab_active.offsetWidth;
				let ta_h = tab_active.offsetHeight;
				let ta_pos_t = tab_active.offsetTop;
				let ta_pos_l = tab_active.offsetLeft;

				navBG.style.width = ta_w + 'px';
				navBG.style.height = ta_h + 'px';
				navBG.style.top = ta_pos_t + 'px';
				navBG.style.left = ta_pos_l + 'px';
			}
		}, 50);
	};

	const fastCompare = (a, b) => {
		var lookup = {};
		let equals = true;
		for (var j in b) {
			lookup[b[j]] = b[j];
		}

		if (a.length != b.length) return false;

		for (var i in a) {
			if (typeof lookup[a[i]] != 'undefined') {
			} else {
				equals = false;
			}
			break;
		}

		return equals;
	};

	const handleValueArray = (value, value2 = undefined, initial = false) => {
		let valueExists = false;
		let value2Exists = false;
		let index = selectedValueArray.indexOf(value);
		if (!hasValue2 && index > -1) {
			valueExists = true;
		} else if (hasValue2 && selectedValueArray.length && selectedValueArray.filter((a) => a[itemValueKey] == value).length) {
			valueExists = true;
			if (selectedValueArray.filter((a) => a[itemValue2Key] == value2).length) {
				value2Exists = true;
			}
		}
		let singleValue = hasValue2 ? false : true;
		if (value === undefined) return;

		if (!multiple && valueToArray) {
			selectedValueArray = [];
		}

		if (selectedValueArray.length >= maxSelect) {
			selectedValueArray.pop();
		}

		if (!valueExists || !value2Exists) {
			if (singleValue) {
				selectedValueArray.push(value);
			} else {
				selectedValueArray.push({ [itemValueKey]: value, [itemValue2Key]: value2 });
			}
			selectedValueArray = selectedValueArray;
		}
		if (valueExists && !initial) {
			if (singleValue) {
				selectedValueArray.splice(index, 1);
			} else {
				if (value2Exists) {
					let findIndex = selectedValueArray.findIndex((a) => a[itemValueKey] == value && a[itemValue2Key] == value2);
					selectedValueArray.splice(findIndex, 1); // removes previously selected item if the same was clicked (toggle)
				}
			}
			selectedValueArray = selectedValueArray;
		}

		if (selectedValueArray.length) {
			checked = true;
		} else {
			checked = false;
		}

		dispatch('select');
	};

	let prevValue;
	let originalDataSelectedValue = undefined;
	$: {
		if (itemSelectedKey) {
			itemsWPreselectData = items.filter((i) => i[itemSelectedKey]);
		}
		let itemsChanged = false;

		if (!isMounted && selectedValue) {
			originalDataSelectedValue = selectedValue;
			// SELECTED VALUE FROM DATA (CASES LIKE EDIT MODES)
		}

		if (!preserveSelectedValue && !userInteraction && isMounted) {
			// if items are updated it resets selectedValue and runs as on onMount
			if (selectedValue != undefined && items.length > 0 && !fastCompare(currentItems, items)) {
				itemsChanged = true;
				selectedValue = undefined;
				selectedValue2 = undefined;
				initSelect();
			} else if (preselectItem && selectedValue == undefined) {
				initSelect();
			}
		}
		currentItems = items;

		if (!userInteraction && itemsWPreselectData.length && itemsChanged && isMounted) {
			selectedValue = undefined;
			selectedValue2 = undefined;
			initSelect();
		}

		// reset userInteraction
		if (userInteraction) userInteraction = false;

		if (itemsChanged && (multiple || valueToArray)) {
			handleValueArray(selectedValue, selectedValue2);
			selectedValue = undefined;
			selectedValue2 = undefined;
		}

		if (selectedValue || selectedValue2 || selectedValueArray.length) {
			if (ref && ref.classList.contains('error')) {
				ref.classList.remove('error');
			}
		}

		if (ticket && maxShowItems && items.length > maxShowItems && !showingAllItems) {
			toggleShowAll(true);
		}

		if (prevValue != selectedValue) {
			navBGSet(selectedValue);
		}
		
		if (selectedValue !== undefined) {
			prevValue = selectedValue;
		}


	}

	let prevMaxSelect = maxSelect;
	$: if (isMounted && multiple && maxSelect && maxSelect !== prevMaxSelect) {
		selectedValueArray = [];
		prevMaxSelect = maxSelect;
	}

	const initSelect = (mount = false) => {
		if (!multiple && !valueToArray) {
			if (selectedValue && prevValue == selectedValue) {
				checked = true;
				navBGSet(selectedValue);
				if (forceInitialRun) {
					dispatch('select');
				}
				return;
			}
			if (preselectItem && !selectedValue) {
				if (itemsWPreselectData.length == 1) {
					for (let item of items) {
						if (item[itemSelectedKey]) {
							preselected = item[itemValueKey];
							if (hasValue2 && preselected !== undefined && item[itemValue2Key] !== undefined) {
								selectedValue2 = item[itemValue2Key];
							}
							break;
						}
					}
				} else if (itemsWPreselectData.length > 1) {
					if (originalDataSelectedValue) {
						preselected = originalDataSelectedValue;
					} else {
						preselected = undefined;
					}
				}
			}
			if (itemsWPreselectData.length > 1 && maxShowItems < itemsWPreselectData.length) {
				maxShowItems = itemsWPreselectData.length;
			} else if (itemsWPreselectData.length != maxShowItems && initialMaxShowItems && maxShowItems != initialMaxShowItems) {
				maxShowItems = initialMaxShowItems;
			}

			if (preselected !== undefined) selectedValue = preselected;
			if (preselectItem && !selectedValue && itemsWPreselectData.length < 2) {
				// select first item if selectedValue is undefined
				selectedValue = items.length && items[0][itemValueKey] != undefined ? items[0][itemValueKey] : undefined;
				if (hasValue2 && items.length && items[0][itemValue2Key] != undefined) {
					selectedValue2 = items[0][itemValue2Key];
				}
			}

			checked = selectedValue !== undefined ? true : false;

			if (selectedValue !== undefined) {
				prevValue = selectedValue;
				dispatch('select');
			}
			navBGSet(selectedValue);
		} else {
			if (preselectItem) {
				let hasPreselected = false;
				if (itemsWPreselectData.length == 1) {
					for (let item of items) {
						if (item[itemSelectedKey]) {
							handleValueArray(item[itemValueKey], item[itemValue2Key], true);
							hasPreselected = true;
						}
					}
				} else if (itemsWPreselectData.length > 1) {
					hasPreselected = false;
					handleValueArray(undefined, undefined);
				}

				if (itemsWPreselectData.length < 2) {
					if (!hasPreselected && items.length && items[0][itemValueKey] != undefined) {
						handleValueArray(items[0][itemValueKey], items[0][itemValue2Key], true);
					}
				}
			}
			if (itemsWPreselectData.length > 1 && maxShowItems < itemsWPreselectData.length) {
				maxShowItems = itemsWPreselectData.length;
			} else if (itemsWPreselectData.length != maxShowItems && initialMaxShowItems && maxShowItems != initialMaxShowItems) {
				maxShowItems = initialMaxShowItems;
			}
		}
	};

	const runItemsConstructor = () => {
		if (itemsConstructor != '') {
			let icArr = itemsConstructor.split(',');
			for (let c of icArr) {
				let cRepl = c.split(':')[1];
				c = c.split(':')[0];
				switch (c) {
					case 'text':
						itemTextKey = cRepl;
						if (items.length > 0 && items[0][itemTextKey] == undefined) {
							itemTextKey = 'text';
						}
						break;
					case 'value':
						itemValueKey = cRepl;
						if (items.length > 0 && items[0][itemValueKey] == undefined) {
							itemValueKey = 'value';
						}
						break;
					case 'value2':
						itemValue2Key = cRepl;
						if (items.length > 0 && items[0][itemValue2Key] == undefined) {
							itemValue2Key = 'value2';
						}
						break;
					case 'sub':
						itemSubKey = cRepl;
						if (items.length > 0 && items[0][itemSubKey] == undefined) {
							itemSubKey = 'sub';
						}
						break;
				}
			}
		}
	};

	onMount(() => {
		runItemsConstructor();

		setTimeout(() => {
			initSelect(true);
			isMounted = true;
		}, 50);
	});

	const animate = (node, args) => (args.animateCondition ? fly(node, args) : undefined);

	const toggleShowAll = (initial = false) => {
		if (!initial) {
			showingAllItems = !showingAllItems;
		}
		let rememberItems = clone(items);

		if (!showingAllItems || initial) {
			if (selectedValue && maxShowItems < items.length) {
				const foundIdx = items.findIndex((i) => i[itemValueKey] == selectedValue);
				if (foundIdx > -1) {
					let itemToFind = items[foundIdx];
					itemToFind['_opos'] = foundIdx;
					items.splice(foundIdx, 1);
					items.unshift(itemToFind);
					items = items;
				}
			}
		} else {
			for (let i in items) {
				if (items[i]['_opos'] != undefined) {
					const element = items.splice(items[i], 1)[0];
					items.splice(element['_opos'], 0, element);
				}
			}
			items = items;
		}
	};
</script>

{#if items.length > 0}
	<div
		bind:this={ref}
		class="bbToggleButton {!$device.desktop && nav ? 'w100' : ''} {className}"
		class:nav
		class:moreItemsTop
		class:mount={!isMounted}
		aria-required={required || undefined}
		aria-checked={checked}
		class:disabled
		aria-disabled={disabled || undefined}>
		{#if label}
			<Label text={label} {tip} />
		{/if}
		<div
			class="bbTB_w overflow-y-h overflow-x-a d-flex flex-{ticket ? 'column gap-2' : 'row gap-1'}  ns {size} {nav ? 'nav' : ''} {nav ? 'br-100' : ''} {ticket ? 'ticket' : ''} {componentClass}"
			{...$$restProps}>
			{#each items as item, i}
				{#if !maxShowItems || showingAllItems || (ticket && maxShowItems && i < maxShowItems)}
					{#if item[itemValueKey] !== undefined}
						<span
							class="bbTB_b c-p d-flex {iconPosition == 'left' ? 'flex-row gap-2' : 'flex-row'} align-items-center justify-content-{ticket ? 'start' : 'center'} lh-1 {spread
								? 'flex-grow-1 basis-0'
								: ''} {size} {buttonClass}"
							class:active={!multiple && !valueToArray
								? selectedValue == item[itemValueKey]
								: selectedValueArray.filter((a) => a === item[itemValueKey]).length ||
								  (hasValue2 && selectedValueArray.filter((a) => a[itemValueKey] === item[itemValueKey] && a[itemValue2Key] === item[itemValue2Key]).length)}
							class:icon={item.icon && !hideIcons}
							class:pill={pill || undefined}
							class:disabled={item.disabled}
							class:ni={item.disabled}
							class:sub={item[itemSubKey]}
							in:animate={{ animateCondition: maxShowItems && showingAllItems ? true : false, duration: i < 10 ? 200 + i * 25 : 400, y: -20, easing: circOut }}
							on:click={() => handleSelect(item[itemValueKey], item[itemValue2Key])}>
							{#if item.icon && !coins && !hideIcons}
								<SvgIcon
									icon={item.icon}
									size={item.size ? ($device.mobile ? item.size - 4 : item.size) : $device.mobile ? iconSize - 4 : iconSize}
									className={iconPosition == 'left' ? '' : 'mb-2'} />
							{/if}
							{#if coins}
								<SvgIcon coinCode={item[itemValueKey]} showCoinCode={false} size={!item[itemSubKey] ? 14 : 17} />
								<div class="d-flex ms-1 flex-column lh-1 ">
									<span>{item[itemTextKey]}</span>
									{#if item[itemSubKey]}
										<span class="fs70">{item[itemSubKey]}</span>
									{/if}
								</div>
							{:else}
								<span class="lh-1 mfs90">
									<span class={ticket ? 'fs110' : ''}>{item[itemTextKey]}</span>
									{#if item[itemSubKey]}
										<span class="db w100 clear subtext t-4 fs90 mt-1">{item[itemSubKey]}</span>
									{/if}
								</span>
							{/if}

							<!-- ADDON -->
							{#if (itemAddonText && item[itemAddonText]) || (itemAddonSubText && item[itemAddonSubText])}
								<div class="bbTB_addon ms-auto text-end d-flex flex-column {addonParentClass}">
									{#if item[itemAddonText]}
										<span class="bbTB_addon_title fs90 {item[itemAddonTextClass] || undefined}">
											{item[itemAddonText]}
										</span>
									{/if}
									{#if itemAddonSubText && item[itemAddonSubText]}
										<span class="bbTB_addon_subtitle fs80 {item[itemAddonSubTextClass] || undefined}">
											{item[itemAddonSubText]}
										</span>
									{/if}
									{#if addonTitle}
										<span class="bbTB_addon_title fs70 {addonTitleClass || undefined}">
											{addonTitle}
										</span>
									{/if}
								</div>
							{/if}
						</span>
					{/if}
				{/if}
			{/each}
			{#if nav}
				<span class="nav_active_bg msn" class:opacity-0={!isMounted || !showNavSelected} />
			{/if}
		</div>
		{#if ticket && maxShowItems && items.length > maxShowItems}
			<span class="BBSR_trig c-p ns {moreItemsTop ? 'p-a text-end fs90' : 'p-r mt-2 AlignCenter text-center'}" on:click={() => toggleShowAll(false)} class:active={showingAllItems}>
				<span class="AlignCenter br-100 p-r t-6 z2 lh-1 d-inline-flex align-self-center flex-row align-content-center justify-content-center gap-2">
					<span>{!showingAllItems ? moreItemsText + ' (' + Number(items.length - maxShowItems) + ')' : lessItemsText}</span>
					<SvgIcon icon="arrow-down" className={showingAllItems ? 'r180' : ''} size={13} />
				</span>
			</span>
		{/if}
	</div>
{/if}

<svelte:window on:resize={nav ? () => navBGSet(selectedValue) : undefined} />

<style>
	.bbTB_b {
		padding: 12px;
		font-size: 13px;
		font-weight: 400;
		border-radius: var(--border-radius);
		background: var(--bg-white);
		color: var(--text-color);
		height: 40px;
	}

	.bbTB_w:not(.nav) .bbTB_b {
		border: 1px solid var(--border-color);
	}

	.bbTB_b.lg {
		height: 48px;
		padding: 12px 15px;
	}

	.bbTB_b.sm {
		height: 28px;
		padding: 6px 10px;
	}

	.bbTB_b.icon {
		padding: 8px 15px;
	}
	.bbTB_b:not(.active):hover {
		/* background: rgba(var(--bg-primary-rgb), 0.1); */
		background: var(--bg-default);
	}
	.bbTB_b.active {
		color: var(--bg-primary-text);
	}
	.bbTB_w:not(.nav) .bbTB_b.active {
		background: rgba(var(--bg-primary-rgb), 0.1);
		border: 1px solid var(--bg-primary);
		outline: 2px solid var(--bg-primary);
		outline-offset: -2px;
		color: var(--text-color);
		font-weight: 600;
	}

	/* TICKET MODE */
	.bbTB_w.ticket .bbTB_b {
		padding: 6px 15px;
		height: 42px;
	}

	/* PILL MODE */
	.bbTB_b.pill {
		border-radius: 25px;
		height: 30px;
	}

	/* NAV MODE */
	.bbTB_w.nav .bbTB_b {
		font-weight: 600;
	}
	.bbTB_w.nav .bbTB_b.sm {
		height: 31px;
		padding: 6px 12px;
	}

	.bbToggleButton.nav {
		display: table;
		width: auto;
		position: relative;
	}
	.bbToggleButton.nav .bbTB_w {
		background: var(--bg-default);
		padding: 4px;
		overflow: hidden;
	}
	.bbToggleButton.nav .bbTB_b {
		background: transparent !important;
		color: var(--text-muted);
		border-color: transparent;
		padding-left: 20px;
		padding-right: 20px;
		z-index: 2;
		white-space: nowrap;
	}
	.bbToggleButton.nav .bbTB_b:not(.active):hover {
		color: var(--text-color);
	}
	.bbToggleButton.nav .bbTB_b.active {
		color: var(--text-color);
	}
	:global(.bbToggleButton.nav .bbTB_b svg) {
		transition: all 0.15s ease;
	}
	:global(.bbToggleButton.nav .bbTB_b.active svg) {
		fill: var(--bg-primary);
	}
	.mount .nav_active_bg {
		transition: none !important;
	}
	.nav_active_bg {
		background: var(--bg-white);
		box-shadow: var(--shadow-menu);
		display: block;
		width: 100px;
		height: 0;
		border-radius: 25px;
		position: absolute;
		top: 0;
		left: 0;
		z-index: 1;
		transition: left 0.2s ease, width 0.15s ease;
	}

	.bbToggleButton.moreItemsTop {
		position: relative;
	}
	.bbToggleButton.moreItemsTop .BBSR_trig {
		top: 0;
		right: 0;
	}

	/* mobile only */
	@media only screen and (max-width: 767px) {
		.bbToggleButton.nav .bbTB_w {
			padding: 4px;
		}
		.bbToggleButton.nav .bbTB_b.icon {
			padding-top: 9px;
			padding-bottom: 9px;
		}
		.bbToggleButton.nav .bbTB_b {
			padding-left: 7px;
			padding-right: 7px;
			flex: 1;
		}

		.bbTB_w.nav .bbTB_b {
			height: 44px;
			padding: 6px 12px;
		}
		.bbTB_w.nav .bbTB_b.sm {
			height: 42px;
			padding: 6px 12px;
		}
	}
</style>
