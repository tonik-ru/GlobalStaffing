<!--
  BBA ToggleButton
  Developer: Nejc 
  Example of use:
    
-->
<script lang="ts">
	import { createEventDispatcher, onMount, onDestroy } from 'svelte';
	import { SvgIcon, Label, Button } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { fly } from 'svelte/transition';
	import { circOut } from 'svelte/easing';
	import clone from 'just-clone';
	import { number } from '$services/utilities/format';

	export let forceInitialRun = false,
		forceInitialRunIfDisabled = false,
		items: (any & { text: string; value: string; icon?: string; iconSize?: number; iconClass?: string; onClick?: () => void })[] = [], // text, value, onClick
		required = false,
		disabled = false,
		selectedValue: string | number | boolean | undefined = undefined,
		selectedValue2: string | number | boolean | undefined = undefined,
		multiple = false,
		maxSelect = 999,
		valueToArray = false,
		className = '',
		buttonClass = '',
		size: 'xs' | 'sm' | 'md' | 'lg' | 'xl' | '' = '', //xs//sm//md//lg//xl
		componentClass = '',
		spread = false,
		equalButtonSize = false,
		label = '',
		tip = '',
		itemsConstructor = '',
		pill: boolean | undefined = undefined,
		nav: boolean | undefined = undefined,
		navRounded: boolean = true,
		light: boolean | undefined = undefined,
		ticket: boolean | undefined = undefined,
		kind: 'primary' | 'default' | 'success' | 'danger' | 'warning' | 'info' | 'primary light' | 'primary wire' | 'white' | 'white wire' | 'default wire' | '' = '',
		preselectItem: boolean | number = nav ? true : false,
		preserveSelectedValue = false,
		allowDeselect = false,
		coins = false,
		iconPosition: 'left' | 'right' | '' = 'left',
		iconSize: number = nav ? 18 : 22,
		hideIcons: boolean = false,
		maxShowItems: number = 0,
		moreItemsText: string = 'Show More',
		lessItemsText: string = 'Show Less',
		moreItemsTop = false,
		selectedValueArray: Array<any> = [],
		/* addon on items constructor */
		itemAddonText = '', //similar to itemsConstructor, set your object KEY
		itemAddonTextClass = '',
		itemAddonSubText = '', //similar to itemsConstructor, set your object KEY
		itemAddonSubTextClass = '',
		addonTitle = '', //similar to itemsConstructor, set object KEY for title/subtitle
		addonTitleClass = '',
		addonParentClass = '', // set class name for
		itemSelectedKey = '';

	if (multiple) nav = false; // nav not allowed with multiple

	let showingAllItems = false,
		itemTextKey = 'text',
		itemValueKey = 'value',
		itemValue2Key = 'value2',
		itemVisibilityKey = 'visibility',
		itemSubKey = 'sub',
		itemsWPreselectData: any[] = [],
		checked = false,
		ref: HTMLElement,
		isMounted = false,
		initialMaxShowItems = maxShowItems,
		hasValue2 = itemsConstructor && itemsConstructor.indexOf('value2') > -1,
		showNavSelected = true,
		userInteraction = false,
		prevValue: string | number | boolean | undefined,
		prevValue2: string | number | boolean | undefined,
		prevMultiple = false,
		originalDataSelectedValue: string | number | undefined = undefined,
		preselected: string | number | undefined = undefined,
		currentItems: Array<[]> = [],
		prevMaxSelect = maxSelect,
		initClass: boolean = true;

	const dispatch = createEventDispatcher();

	let ready = false;

	const handleSelect = (item) => {
		const value = item[itemValueKey] !== undefined ? item[itemValueKey] : undefined;
		const value2 = item[itemValue2Key] !== undefined ? item[itemValue2Key] : undefined;
		if (item.onClick) {
			item.onClick();
		}
		userInteraction = true;
		if (!multiple && !valueToArray) {
			selectedValue = value;
			selectedValue2 = value2;

			if (allowDeselect && prevValue && prevValue === selectedValue && !multiple && (!selectedValue2 || (selectedValue2 && selectedValue2 === prevValue2))) {
				selectedValue = undefined;
				selectedValue2 = undefined;
				selectedValueArray = [];
				updateActive('91');
				prevValue = selectedValue;
				prevValue2 = selectedValue2;
				return;
			}

			let selectedItem = items.find((item: any) => item[itemValueKey] === selectedValue);
			if (selectedItem) {
				let selObject = {
					[itemValueKey]: selectedValue
				};
				if (selectedValue2) {
					selObject[itemValue2Key] = selectedValue2;
				}
				selectedValueArray = [selObject];
			}

			if (selectedValue !== undefined && prevValue == selectedValue) {
				checked = true;
				dispatchSelect();
				navBGSet(selectedValue);
				prevValue = selectedValue;
				prevValue2 = selectedValue2;
				updateActive('112');
				return;
			}
			checked = selectedValue !== undefined ? true : false;

			if (checked) {
				dispatchSelect();
				navBGSet(selectedValue);
			}
		} else {
			// Always update the direct selectedValue for reference when in multiple mode
			selectedValue = value;
			selectedValue2 = value2;

			if (multiple || valueToArray) {
				// Call handleValueArray which will maintain the array selection
				handleValueArray(selectedValue, selectedValue2);

				// Now update the main selectedValue to match the first item in the array (if any)
				if (selectedValueArray.length > 0) {
					if (typeof selectedValueArray[0] === 'object') {
						selectedValue = selectedValueArray[0][itemValueKey];
						selectedValue2 = hasValue2 ? selectedValueArray[0][itemValue2Key] : undefined;
					} else {
						selectedValue = selectedValueArray[0];
						selectedValue2 = undefined;
					}
				} else {
					selectedValue = undefined;
					selectedValue2 = undefined;
				}
			}
		}

		updateActive('129');
		prevValue = selectedValue;
		prevValue2 = selectedValue2;

		setTimeout(() => {
			userInteraction = false;
		}, 50);
	};

	const updateActive = (where) => {
		for (let item of items || []) {
			if (!item) continue;
			item._active = false; // Reset active state

			if (selectedValueArray.length > 0) {
				// Handle selection from array
				for (let selectedValueArrayItem of selectedValueArray || []) {
					// Handle both primitive values and object values
					if (typeof selectedValueArrayItem === 'object') {
						if (selectedValueArrayItem && selectedValueArrayItem[itemValueKey] === item[itemValueKey]) {
							item._active = true;
							// Additional check for value2 if needed
							if (hasValue2 && selectedValueArrayItem[itemValue2Key] !== item[itemValue2Key]) {
								item._active = false;
							}
							if (item._active) {
								break;
							}
						}
					} else {
						// Handle primitive values (string, number, boolean)
						if (selectedValueArrayItem === item[itemValueKey]) {
							item._active = true;
							break;
						}
					}
				}
			} else {
				// Handle direct selection via selectedValue
				item._active = item[itemValueKey] === selectedValue ? true : false;
				if (selectedValue2 && item._active) {
					item._active = item[itemValue2Key] === selectedValue2 ? true : false;
				}
			}
		}

		// if selectedValue is something but not in items, then look for if items contain "custom" value and set it as selectedValue
		if (selectedValue && !items.some((i: any) => i?.value && i.value === selectedValue)) {
			let customItem = items.find((i: any) => i.value === 'custom');
			if (customItem) {
				// selectedValue = customItem[itemValueKey];
				customItem._active = true;
			}
		}

		items = items;
	};

	const navBGSet = (selValue?: number | string | boolean | undefined) => {
		if (!nav) return;

		if (selValue == undefined || selValue === '' || (selValue as number) < 0) {
			showNavSelected = false;
			return;
		}
		setTimeout(() => {
			if (!ref) return;
			showNavSelected = true;
			let navBG: HTMLElement | null = ref.querySelector<HTMLElement>('.nav_active_bg');
			let tab_active: HTMLElement | null = ref.querySelector<HTMLElement>('.bbTB_b.active');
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
		}, 10);
	};

	const fastCompare = (a: any, b: any) => {
		var lookup: any = {};
		let equals = true;
		for (var j in b) {
			lookup[b[j]] = b[j];
		}

		if (a.length != b.length) return false;
		let _a = { ...a[0] };
		let _b = { ...b[0] };
		delete _a._active;
		delete _b._active;
		if (Object.values(_a).toString() !== Object.values(_b).toString()) {
			equals = false;
			return equals;
		}

		for (var i in a) {
			if (typeof lookup[a[i]] != 'undefined') {
			} else {
				equals = false;
			}
			break;
		}

		return equals;
	};

	const handleValueArray = (value: number | string | boolean | undefined, value2: number | string | boolean | undefined = undefined, initial: boolean = false) => {
		const singleValue = hasValue2 ? false : true;
		let valueExists = false;
		let value2Exists = false;

		if (singleValue) {
			valueExists = selectedValueArray.includes(value);
		} else {
			valueExists = !!selectedValueArray.filter((a: any) => a[itemValueKey] == value).length;
			if (valueExists) {
				value2Exists = !!selectedValueArray.filter((a: any) => a[itemValue2Key] == value2).length;
			}
		}

		// Early return only if we're not in initial mode and value is undefined
		if (value === undefined && !initial) {
			return;
		}

		// For single selection mode with valueToArray, we clear the array first
		if (!multiple && valueToArray) {
			selectedValueArray = [];
		}

		// Enforce maxSelect limit
		if (selectedValueArray.length >= maxSelect) {
			selectedValueArray.pop();
		}

		// Add to array if value doesn't exist yet
		if (value !== undefined && (!valueExists || !value2Exists)) {
			if (singleValue) {
				selectedValueArray.push(value);
			} else {
				selectedValueArray.push({ [itemValueKey]: value, [itemValue2Key]: value2 });
			}
			selectedValueArray = selectedValueArray;
		}
		// Toggle off if clicking an already selected item (and not in initial mode)
		else if (valueExists && !initial) {
			if (singleValue) {
				const index = selectedValueArray.indexOf(value);
				if (index > -1) {
					selectedValueArray.splice(index, 1);
				}
			} else {
				if (value2Exists) {
					let findIndex = selectedValueArray.findIndex((a: any) => a[itemValueKey] == value && a[itemValue2Key] == value2);
					if (findIndex > -1) {
						selectedValueArray.splice(findIndex, 1); // removes previously selected item if the same was clicked (toggle)
					}
				}
			}
			selectedValueArray = selectedValueArray;
		}

		// Update checked state
		if (selectedValueArray.length) {
			checked = true;
		} else {
			checked = false;
			selectedValue = undefined;
			selectedValue2 = undefined;
		}

		// Update direct selectedValue in multiple mode to reference the first item
		if (multiple && selectedValueArray.length > 0) {
			if (singleValue) {
				selectedValue = selectedValueArray[0];
				selectedValue2 = undefined;
			} else {
				selectedValue = selectedValueArray[0][itemValueKey];
				selectedValue2 = selectedValueArray[0][itemValue2Key];
			}
		}
		// For single selection mode, always update selectedValue from the array
		else if (!multiple && selectedValueArray.length === 1) {
			if (singleValue) {
				selectedValue = selectedValueArray[0];
			} else {
				selectedValue = selectedValueArray[0][itemValueKey];
				selectedValue2 = selectedValueArray[0][itemValue2Key];
			}
		}

		dispatchSelect();
	};

	$: if (multiple !== prevMultiple) {
		// Store the current state before any changes
		const previousSelectedValue = selectedValue;
		const previousSelectedValue2 = selectedValue2;
		const previousSelectedValueArray = [...selectedValueArray];

		// Determine which items in our current selection are still valid
		const stillValidItems = items.filter((item) => {
			if (previousSelectedValue !== undefined && item[itemValueKey] === previousSelectedValue) {
				if (hasValue2) {
					return previousSelectedValue2 === undefined || item[itemValue2Key] === previousSelectedValue2;
				}
				return true;
			}

			// Also check in the array if we had array selections
			if (previousSelectedValueArray.length > 0) {
				return previousSelectedValueArray.some((selected) => {
					if (typeof selected === 'object') {
						return selected[itemValueKey] === item[itemValueKey] && (!hasValue2 || selected[itemValue2Key] === item[itemValue2Key]);
					} else {
						return selected === item[itemValueKey];
					}
				});
			}

			return false;
		});

		// If we have valid items, ensure they stay selected through the transition
		if (stillValidItems.length > 0) {
			if (multiple) {
				// Going from single to multiple
				// Keep the direct selectedValue pointing to the first item
				selectedValue = stillValidItems[0][itemValueKey];
				selectedValue2 = hasValue2 ? stillValidItems[0][itemValue2Key] : undefined;

				// Build the array format
				selectedValueArray = stillValidItems.map((item) => {
					if (hasValue2) {
						return { [itemValueKey]: item[itemValueKey], [itemValue2Key]: item[itemValue2Key] };
					}
					return item[itemValueKey];
				});
			} else {
				// Going from multiple to single
				// Keep only the first item
				selectedValue = stillValidItems[0][itemValueKey];
				selectedValue2 = hasValue2 ? stillValidItems[0][itemValue2Key] : undefined;

				// Create a single-item array to match
				if (hasValue2) {
					selectedValueArray = [{ [itemValueKey]: selectedValue, [itemValue2Key]: selectedValue2 }];
				} else {
					selectedValueArray = [selectedValue];
				}
			}
		} else {
			// No valid items, clear everything
			selectedValue = undefined;
			selectedValue2 = undefined;
			selectedValueArray = [];
		}

		// Ensure the component knows about the updated state
		updateActive('multiple-toggle');
		prevMultiple = multiple;
	}

	$: {
		if (itemSelectedKey) {
			itemsWPreselectData = items.filter((i: any) => i[itemSelectedKey]);
		}
		let itemsChanged = false;

		if (!isMounted && $$props.selectedValue) {
			originalDataSelectedValue = $$props.selectedValue;
			// SELECTED VALUE FROM DATA (CASES LIKE EDIT MODES)
		}

		if (selectedValue && originalDataSelectedValue && selectedValue !== originalDataSelectedValue) {
		}
		if (!preserveSelectedValue && !userInteraction && isMounted) {
			// if items are updated it resets selectedValue and runs as on onMount
			if (selectedValue != undefined && items.length > 0 && !fastCompare(currentItems, items)) {
				itemsChanged = true;

				// Check if current selections still exist in the new items array
				if (multiple) {
					// For multiple selection, keep only valid selections that still exist in items
					const validSelections = selectedValueArray.filter((selected: any) =>
						items.some((item: any) => item[itemValueKey] === selected[itemValueKey] && (!hasValue2 || item[itemValue2Key] === selected[itemValue2Key]))
					);

					if (validSelections.length > 0) {
						selectedValueArray = validSelections;
					} else {
						// If no valid selections remain, clear everything
						selectedValue = undefined;
						selectedValue2 = undefined;
						selectedValueArray = [];
					}
				} else {
					// For single selection, check if the current selection still exists
					const selectionStillValid = items.some((item: any) => item[itemValueKey] === selectedValue && (!hasValue2 || item[itemValue2Key] === selectedValue2));

					if (!selectionStillValid) {
						selectedValue = undefined;
						selectedValue2 = undefined;
						selectedValueArray = [];
					}
				}

				// Only run initSelect if nothing is selected
				if (!selectedValue && selectedValueArray.length === 0) {
					initSelect();
				} else {
					updateActive('modified');
				}
			} else if (preselectItem && selectedValue == undefined) {
				initSelect();
			}
		}

		if (!userInteraction && itemsWPreselectData.length) {
			if (items.length > 0 && currentItems.length > 0 && !fastCompare(currentItems, items)) {
				itemsChanged = true;

				// Check if preselected items still exist in new items array
				const validPreselectedItems = itemsWPreselectData.filter((preselected: any) =>
					items.some((item: any) => item[itemValueKey] === preselected[itemValueKey] && (!hasValue2 || item[itemValue2Key] === preselected[itemValue2Key]))
				);

				if (validPreselectedItems.length === 0) {
					// If no valid preselected items remain, clear everything
					selectedValue = undefined;
					selectedValue2 = undefined;
					selectedValueArray = [];
				}

				initSelect();
			}
		}

		//currentItems each items text compare to items text is different
		// if (currentItems.some((i: any) => i.text !== items.find((j: any) => j.value === i.value)?.text)) {
		// 	itemsChanged = true;
		// 	setTimeout(() => {
		// 		navBGSet(selectedValue);
		// 		console.log('navBGSet', selectedValue, currentItems, items);
		// 	}, 100);
		// }

		currentItems = items;

		// reset userInteraction
		if (userInteraction) userInteraction = false;

		if (itemsChanged && (multiple || valueToArray) && !selectedValueArray.length) {
			selectedValue = undefined;
			selectedValue2 = undefined;
			handleValueArray(selectedValue, selectedValue2);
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

		if (!multiple && selectedValueArray.length) {
			let i: any = 0;
			for (i in selectedValueArray as any) {
				if (selectedValueArray[i][itemValueKey] !== selectedValue) {
					selectedValueArray.splice(i, 1);
				}
			}
		}
		if ($$props.selectedValue === undefined && $$props.selectedValueArray !== undefined && selectedValue) {
			let foundInArray = selectedValueArray.find((i) => i[itemValueKey] === selectedValue);
			if (!foundInArray) {
				selectedValue = undefined;
				selectedValue2 = undefined;
			}
		}

		updateActive('329');
	}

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
					dispatchSelect('mount');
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

			if (selectedValue !== undefined && prevValue !== selectedValue) {
				prevValue = selectedValue;
				prevValue2 = selectedValue2;
				dispatchSelect();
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

		updateActive('416');
	};

	const dispatchSelect = (type: string = 'click') => {
		// console.log(selectedValue,  lastSelectDispactValue);
		if ((ready && ref?.ariaValueText === String(selectedValue)) || (disabled && !forceInitialRunIfDisabled) || !ref) return;
		let sendSelect = true;
		if ((selectedValue || selectedValue === 0) && $$props.selectedValue === selectedValue && !forceInitialRun) {
			sendSelect = false;
		}
		if (sendSelect && !disabled) {
			dispatch('select', { value: selectedValue, type });
			ready = true;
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
					case 'visibility':
						itemVisibilityKey = cRepl;
						if (items.length > 0 && items[0][itemVisibilityKey] == undefined) {
							itemVisibilityKey = 'visibility';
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

		setTimeout(() => {
			initClass = false;
		}, 150);
	});

	const animate = (node: any = '', args: any) => (args.animateCondition ? fly(node, args) : fly(node, { duration: 0 }));

	const toggleShowAll = (initial = false) => {
		if (!initial) {
			showingAllItems = !showingAllItems;
		}
		let rememberItems = clone(items);

		if (!showingAllItems || initial) {
			if (selectedValue && maxShowItems < items.length) {
				const foundIdx = items.findIndex((i: any) => i[itemValueKey] == selectedValue);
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

	const handleFilter = (item: any) => {
		return selectedValueArray.filter((a: any) => a[itemValueKey] === item[itemValueKey] && a[itemValue2Key] === item[itemValue2Key]).length > 0;
	};

	const defineActive = (item) => {
		console.log('defineActive run');
		let active = false;
		if (!multiple && !valueToArray && selectedValue === item[itemValueKey]) {
			active = true;
		} else if (!hasValue2 && selectedValueArray.filter((a) => a === item[itemValueKey]).length) {
			active = true;
		} else if (hasValue2 && handleFilter(item)) {
			active = true;
		}
		console.log(active);
		return active;
	};
</script>

{#if items?.length > 0}
	<div
		bind:this={ref}
		class="bbToggleButton scrollbar-thin relative {!$device.desktop && nav ? 'w-full' : ''} ns {size} {className}"
		class:nav
		class:light
		class:moreItemsTop
		class:mount={!isMounted}
		data-required={required || undefined}
		aria-checked={checked}
		aria-valuetext={String(selectedValue)}
		class:disabled
		aria-disabled={disabled || undefined}
	>
		{#if label}
			<Label text={label} {tip} />
		{/if}
		<div
			class="bbTB_w scrollbar-thin overflow-y-v overflow-x-a flex flex-{ticket ? 'col gap-2' : 'row gap-1'}  ns {size} {nav ? 'nav w-full!' : ''} {nav
				? navRounded && size != 'xs'
					? 'br-100'
					: 'b-r'
				: ''} {ticket ? 'ticket' : ''} {componentClass}"
			class:b-1={$device.darkMode && nav}
			{...$$restProps}
		>
			{#each items.filter((i) => i) as item, i}
				{#if !maxShowItems || showingAllItems || (ticket && maxShowItems && i < maxShowItems)}
					{#if item[itemValueKey] !== undefined && item[itemVisibilityKey] !== false}
						<span
							class="bbTB_b c-p flex {iconPosition == 'left' ? 'flex-row gap-2' : 'flex-row'} items-center justify-content-{ticket ? 'start' : 'center'} lh-1 {spread
								? 'flex-grow-1 basis-0'
								: ''} {size} {kind} {pill ? `btn-${kind} btn-${size}` : ''} {buttonClass}"
							class:active={item._active}
							class:icon={item.icon && !hideIcons}
							class:pill={pill || undefined}
							class:btn={pill || undefined}
							class:round={pill || undefined}
							class:disabled={item.disabled}
							class:ni={item.disabled}
							class:sub={item[itemSubKey]}
							class:flex-1={equalButtonSize}
							role="button"
							tabindex="0"
							in:animate={{
								animateCondition: maxShowItems && showingAllItems ? true : false,
								duration: i < 10 ? 200 + i * 25 : 400,
								y: -20,
								easing: circOut
							}}
							on:click={() => handleSelect(item)}
							on:keyup={(e) => {
								if (e.key === 'Enter') {
									handleSelect(item);
								}
							}}
						>
							{#if item.icon && !coins && !hideIcons && iconPosition != 'right'}
								<SvgIcon
									icon={item.icon}
									size={item.size ? ($device.mobile ? item.size - 4 : item.size) : $device.mobile ? iconSize - 4 : iconSize}
									className="{iconPosition == 'left' ? '' : 'mb-2'} {item.iconClass ?? ''}"
								/>
							{/if}
							{#if coins}
								<SvgIcon coinCode={item[itemValueKey]} showCoinCode={false} size={!item[itemSubKey] ? 14 : 17} />
								<div class="lh-1 flex flex-col">
									<span>{item[itemTextKey]}</span>
									{#if item[itemSubKey]}
										<span class="fs70">{item[itemSubKey]}</span>
									{/if}
								</div>
							{:else}
								<span class="lh-1">
									<span class={ticket ? 'fs110' : ''}>{item[itemTextKey]}</span>
									{#if item[itemSubKey]}
										<span class="db clear subtext t-4 fs90 mt-1 w-full!">{item[itemSubKey]}</span>
									{/if}
								</span>
							{/if}
							{#if item.icon && !coins && !hideIcons && iconPosition == 'right'}
								<SvgIcon icon={item.icon} size={item.size ? ($device.mobile ? item.size - 4 : item.size) : $device.mobile ? iconSize - 4 : iconSize} className="ms-1 {item.iconClass ?? ''}" />
							{/if}

							<!-- ADDON -->
							{#if (itemAddonText && item[itemAddonText]) || (itemAddonSubText && item[itemAddonSubText])}
								<div class="bbTB_addon ms-auto flex flex-col text-right {addonParentClass}">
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
				<span class="nav_active_bg" class:init={initClass} class:opacity-0={!isMounted || !showNavSelected} />
			{/if}
		</div>
		{#if ticket && maxShowItems && items.length > maxShowItems}
			<span
				class="BBSR_trig c-p ns {moreItemsTop ? 'fs90 absolute text-right' : 'AlignCenter relative mt-2 text-center'}"
				on:click={() => toggleShowAll(false)}
				on:keyup={(e) => e.key === 'Enter' && toggleShowAll(false)}
				class:active={showingAllItems}
				role="button"
				tabindex="0"
			>
				<span class="AlignCenter br-100 t-6 z2 lh-1 ac-c relative inline-flex flex-row justify-center gap-2 self-center">
					<span>{!showingAllItems ? moreItemsText + ' (' + Number(items.length - maxShowItems) + ')' : lessItemsText}</span>
					<SvgIcon icon="arrow-down" className={showingAllItems ? 'r180' : ''} size={13} />
				</span>
			</span>
		{/if}
	</div>
{/if}

<svelte:window on:resize={nav ? () => navBGSet(selectedValue) : undefined} />

<style>
	.bbTB_b:not(.btn) {
		padding: 12px;
		font-size: 13px;
		font-weight: 400;
		border-radius: var(--border-radius);
		background: var(--bg-white);
		color: var(--text-color);
		height: calc(var(--control-size-md) - 4px);
	}

	.bbTB_w {
		padding-bottom: 2px;
	}

	.bbTB_w:not(.nav) .bbTB_b:not(.btn) {
		border: 1px solid var(--border-color);
	}

	.bbTB_b.lg:not(.btn) {
		height: 48px;
		padding: 12px 15px;
	}

	.bbTB_b.xs:not(.btn) {
		height: var(--control-size-xs);
		padding: 3px 5px;
	}

	.bbTB_b.sm:not(.btn) {
		height: calc(var(--control-size-sm) - 4px);
		padding: 5px 10px;
	}
	.bbTB_b.md:not(.btn) {
		height: calc(var(--control-size-md) - 4px);
	}
	.bbTB_b.lg:not(.btn) {
		height: calc(var(--control-size-lg) - 4px);
	}
	.bbTB_b.xl:not(.btn) {
		height: calc(var(--control-size-xl) - 4px);
	}

	.bbTB_b.icon {
		padding: 8px 15px;
	}

	.bbTB_b.active:not(.btn) {
		color: var(--bg-primary-text);
	}
	.bbTB_w:not(.nav) .bbTB_b:not(.btn).active {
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
		/* height: 30px; */
	}

	/* NAV MODE */
	.bbTB_w.nav .bbTB_b {
		font-weight: 600;
		flex: 1;
	}

	.bbTB_w.nav .bbTB_b.xs {
		height: calc(var(--control-size-xs) - 4px);
		padding: 3px 7px;
		font-size: 10px;
		flex-grow: 1;
		border-radius: var(--border-radius) !important;
	}

	.bbTB_w.nav .bbTB_b.sm {
		height: calc(var(--control-size-sm) - 4px);
		padding: 6px 12px;
	}

	.bbToggleButton.nav {
		display: table;
		position: relative;
		flex-wrap: nowrap !important;
		-ms-flex-wrap: nowrap !important;
	}
	.bbToggleButton.nav .bbTB_w {
		background: var(--bg-darksmoke);
		padding: 4px;
		overflow: hidden;
		flex-wrap: nowrap !important;
		-ms-flex-wrap: nowrap !important;
	}
	.bbToggleButton.nav.light .bbTB_w {
		background: var(--bg-frame);
		border: 1px solid var(--border-color);
	}
	.bbToggleButton.nav.light .nav_active_bg {
		background: var(--bg-darksmoke);
	}
	:global(html[data-theme='dark'] .bbToggleButton.nav.light .nav_active_bg) {
		background: var(--bg-white) !important;
	}

	.bbToggleButton.nav .bbTB_w.xs {
		padding: 2px;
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
		opacity: 0;
	}
	.nav_active_bg {
		background: var(--bg-white);
		box-shadow: var(--shadow-menu);
		display: block;
		width: 100px;
		height: 0;
		position: absolute;
		top: 0;
		left: 0;
		z-index: 1;
		opacity: 1;
		transition:
			left 0.2s ease,
			width 0.15s ease,
			opacity 0.2s ease;
	}
	.bbTB_w.br-100 .nav_active_bg {
		border-radius: 50px;
	}
	.bbTB_w.b-r .nav_active_bg {
		border-radius: var(--border-radius);
	}
	.nav_active_bg.init {
		transition: none !important;
	}

	.bbToggleButton.moreItemsTop {
		position: relative;
	}
	.bbToggleButton.moreItemsTop .BBSR_trig {
		top: 0;
		right: 0;
	}

	.bbTB_b.btn.active {
		font-weight: 600 !important;
	}
	:global(.bbTB_b.btn svg) {
		margin-right: 0 !important;
		margin-left: 0 !important;
	}

	.bbTB_b.btn-default.wire {
		border-width: 2px;
	}
	.bbTB_b.btn-default.active {
		background: var(--bg-primary);
		color: var(--bg-primary-text);
	}
	.bbTB_b.btn-default.wire.active {
		background: var(--bg-white);
		border-color: var(--bg-primary);
		border-width: 2px;
		color: var(--bg-primary);
	}

	/* ==========================================================================
   MOBILE ONLY
   ========================================================================== */
	@media (max-width: 992px) {
		.bbTB_b:not(.btn) {
			height: calc(var(--control-size-lg) - 4px);
			padding: 12px 15px;
		}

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
			min-width: fit-content !important;
		}

		.bbTB_w.nav .bbTB_b {
			height: calc(var(--control-size-lg) - 4px);
			padding: 6px 11px;
			min-width: 40px;
		}
		.bbTB_w.nav .bbTB_b.sm {
			height: calc(var(--control-size-sm) - 4px);
			padding: 5px 8px;
		}
		.bbTB_w.nav .bbTB_b.xs {
			height: calc(var(--control-size-xs) - 4px);
			padding: 3px 8px;
		}
	}

	/* DESKTOP ONLY */
	@media (min-width: 992px) {
		.bbToggleButton.nav .bbTB_b:not(.active):hover {
			color: var(--text-color);
		}
		.bbTB_b:not(.active):not(.btn):hover {
			/* background: rgba(var(--bg-primary-rgb), 0.1); */
			background: var(--bg-default);
		}
	}
</style>
