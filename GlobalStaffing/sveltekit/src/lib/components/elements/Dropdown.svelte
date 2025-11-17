<!--
  BBA Dropdown
  Developer: Nejc , 
  Example of use:
  Case 1:
  <Dropdown id="appType" name="toType" label="To Account Type" bind:selectedValue={toType} items={[
    {text: "Any", value: "0", selected: true},
    {text: "Gift Cards", value: "1" },
    {text: "Account", value: "2" },
    {text: "Profile", value: "3" }
  ]} />
  Case 2:
  <Dropdown id="appTo" name="appTo" label="To Account" items={toAccountsList}"/>
  Case 3 & 4:
  <Dropdown id="appFrom" name="appFrom" label="From Account" items={data.accounts} forceDefault={[{name: "Any", id: "0"}]} itemsConstructor="text:name,value:id"/>
  <Dropdown id="appTriggerUser" name="appTriggerUser" label="Trigger By" items={data.users} placeholder="Select User" forceDefault={[{name: "Any", id: "0"}]} itemsConstructor="text:name,value:id"/>
-->

<!-- <svelte:options immutable={false} accessors={false} /> -->

<script context="module" lang="ts">
	import { writable } from 'svelte/store';
	// let sharedItemsObj: any = [];

	// let groupSelectedItems: Record<string, string | number | undefined> = {};
	// export const groupSelectedItems = writable(new Set());
</script>

<script lang="ts">
	import DownloadMPCKeys from '$components/MPC/DownloadMPCKeys.svelte';

	import { fade, fly } from 'svelte/transition';
	import { expoOut } from 'svelte/easing';
	import { onMount, onDestroy, beforeUpdate, afterUpdate, createEventDispatcher } from 'svelte';
	import { device, arraysEqual, assets } from '$lib/services/utilities/general';
	import { Search, SvgIcon, Label, Image } from '$lib/services/elements';
	import { FormatString, capitalize, number } from '$lib/services/utilities/format';
	import clone from 'just-clone';
	import SpinLoader from '../loaders/SpinLoader.svelte';
	import { BottomSheet } from '$lib/services/elements';
	import DropdownContent from './DropdownContent.svelte';
	import { key } from 'localforage';

	type T = $$Generic;

	interface $$Slots {
		dropdownItem: { item?: T };
		searchRightSlot: any;
	}

	const dispatch = createEventDispatcher();
	let randomN = Math.floor(Math.random() * 10000);
	let dropdown: HTMLDivElement;
	$: interacted = false;
	/* Element options */
	export let items: Array<T> = [],
		allowInitialRun = false, // IMPORTANT - IF YOU NEED DROPDOWN TO TRIGGER SELECT EVENTS ON MOUNT, THIS PROP NEEDS TO BE SET TO TRUE
		forceDefault: Array<any> = [], // insert item on first position by adding forceDefault={[{name: "User", id: "0"}, {name: "User2", id: "1"}]}
		itemsConstructor: string = '', // adjust keys of response array keys if not matching the element construct
		itemSelectedKey = 'selected',
		keepOpen = false, // if true it will keep context menu open when item is clicked
		id = 'bbDD-' + randomN,
		required: any = undefined,
		label = '',
		labelClass = '',
		tip = '',
		tipClass = '',
		className: string = '',
		tipSize: number = 16,
		height: number | undefined = undefined,
		componentClass: string = '',
		elementClass: string = '',
		elementStyle: string = '',
		itemClass: string = '',
		disabled: boolean | undefined = undefined,
		hideSelectedFromList = false,
		hideArrow = false,
		// sequential = '',
		size: string = '', //lg, xl
		style: string = '', // inline css style attribute applied to bbDD parent element
		dropdownMinWidth: number | undefined = undefined,
		minWidth: number | string | undefined = undefined,
		width: number | undefined = undefined,
		portalToBody = false,
		/* End element options */
		selectedValue: number | string | null | undefined = undefined,
		selectedValue2: number | string | null | undefined = undefined, // as value2 (itemValue2Key) or alternative value, example phone area code in countries/flags case
		selectedValue3: number | string | null | undefined = undefined,
		selectedValue4: number | string | null | undefined = undefined,
		selectedValueArray: Array<string | number> | undefined = undefined,
		prevValueArray: Array<string | number> | undefined = undefined,
		placeholder: string = '',
		placeholderRemoveIfSingleItem = false,
		preselectItem: boolean | number = !placeholder ? 0 : false;

	export let flags: any = undefined, // will render flag icons in dropdown
		codes: any = undefined, // must pass code object with array of items
		minimal: boolean = false,
		coins: any = undefined, // will render asset type (coins) icon
		icon: boolean = false, // will render icon from object, use constructor "itemIconKey" to assign the key
		accounts: any = [],
		group: string = '',
		ref: any = null /** Obtain a reference to the button HTML element */,
		open = false,
		search = false,
		/* addon on items constructor */
		itemAddonText = '', //similar to itemsConstructor, set key name for text
		itemAddonTextClass = '',
		itemAddonSubText = '', //similar to itemsConstructor, set key name for text
		itemAddonSubTextClass = '',
		itemSvgIconKey = '',
		itemSvgCoinCodeKey = '',
		addonTitle = '', //similar to itemsConstructor, set key name for title/subtitle
		addonTitleClass = '',
		addonParentClass = '', // set class name for
		addonFlexDirection: 'row' | 'column' = 'row',
		destroyCleanupValue: any = -999,
		selectedIndex: number | undefined = undefined,
		itemFunction1Icon = '',
		itemFunction1ClassName = '',
		itemFunction1IconSize = 16,
		itemFunction2Icon = '',
		itemFunction2ClassName = '',
		itemFunction2IconSize = 16;

	export const value: string | number = '';
	export const onclick: object = {};

	/* Mobile BS specific */
	let isInitializing = false;
	/* Mobile BS specific */

	/* variables used in items/options loop */
	let itemTextKey: string = 'text',
		itemValueKey = 'value',
		itemValue2Key = 'value2',
		itemValue3Key = 'value3',
		itemValue4Key = 'value4',
		itemIconKey = 'icon',
		prevItems: Array<T> = [],
		prevSelectedValue: number | string | null | undefined = undefined,
		sharedItems: { ID: string; sharedItems: Array<T> } | undefined = undefined,
		parentItemsConstructor: { ID: string; itemsConstructor: string } | undefined = undefined;
	/* items data constructor if server object has different keys that don't match Dropdown element */

	let selectedItem: any = undefined,
		isArray = false,
		error = false,
		pass = required ? false : true,
		loading = false,
		// let searchString = '';
		deselectedItem: any = undefined,
		currentValue: string | number | null | undefined = undefined,
		dispatchTmr: NodeJS.Timeout,
		newItemsObj: any = [],
		body = document.body,
		firstOpen = false,
		hoverItem: any = undefined,
		initPlaces: any = undefined,
		ref_i_selectedValue: any = undefined,
		iteration = 0,
		scrollBarClicked = false,
		mountRun = true,
		isMouseClick = false;

	let itemValuesArray: Array<any> = [];
	var scrollBar: any = undefined;

	if (disabled) required = false;

	/* code specific for DropdownGroup parent wrapper */
	// sharedItems = getContext('DDGroup-sharedItems');
	// if (sharedItems?.ID !== groupID) {
	// 	sharedItems = undefined
	// }
	// // if (sharedItems?.ID === groupID && items.length === 0) {
	// 	debugger
	// 	items = sharedItems.sharedItems;
	// } else {
	// 	sharedItems = undefined;
	// }
	// parentItemsConstructor = getContext('DDGroup-itemsConstructor') || undefined;

	// sequential = getContext('DDGroup-sequential') || '';

	/* ///////// START ADDITIONAL GOOGLE PLACES LOGIC ///////// */
	export let addressAutocomplete = {
		addressInputID: '',
		postcodeInputID: '',
		stateSelectID: '',
		cityInputID: ''
	};
	export let allowProgrammaticUpdate = false; // used for programatically updating dropdown
	export const updateProgrammaticValue = (ref_iID: string, value: string | number) => {
		let ref_i: any = document.getElementById(ref_iID);
		if (!ref_i) ref_i = document.getElementsByClassName(ref_iID);
		if (!ref_i) return;
		ref_i.value = value;
		const ref_i_event = new Event('input', { bubbles: true, cancelable: true });
		try {
			ref_i?.dispatchEvent(ref_i_event);
		} catch (error) {
			console.log('Error dispatching event', error, ref_i, ref_i_event);
		}
	};

	const handleRefiInput = () => {
		// special address case
		if (selectedValue === 'XX' && items && items.length == 1 && items[0][itemValueKey] && items[0][itemValueKey] === 'XX') return;
		// special address case

		if (ref_i_selectedValue !== selectedValue) {
			setSelectedValue(ref_i_selectedValue);
		}
	};

	const setSelectedValue = (value: string | number | null | undefined) => {
		selectedValue = value;

		// if (group) {
		// 	if (group.indexOf(id) < 0) {
		// 		group = group + '***' + id;
		// 	}
		// 	if (value !== undefined && !groupSelectedItems[group]) {
		// 		$groupSelectedItems[group] = value;
		// 	} else if (value !== undefined && groupSelectedItems[group]) {
		// 		$groupSelectedItems[group] = value;
		// 	} else {
		// 		delete $groupSelectedItems[group];
		// 	}
		// }
	};
	// const removeGroupFromSelectedItems = async () => {
	// 	if (group && $groupSelectedItems[group]) {
	// 		delete $groupSelectedItems[group];

	// 		cleanupGroupHiddenItems();
	// 	}
	// };

	// const cleanupGroupHiddenItems = () => {
	// 	if (accounts.length) {
	// 		let accountItems = accounts.filter((a) => a['_group_hidden']);
	// 		for (let account of accountItems) {
	// 			delete account['_group_hidden'];
	// 		}
	// 	}
	// };

	// const groupSelectChanged = async () => {
	// 	const _groupSelectedItems = $groupSelectedItems;
	// 	if (group) {
	// 		if (group.indexOf(id) < 0) {
	// 			group = group + '***' + id;
	// 		}
	// 		let groupSelectedItemsArray = Object.keys(_groupSelectedItems);
	// 		cleanupGroupHiddenItems();
	// 		for (let key of groupSelectedItemsArray) {
	// 			if (accounts.length) {
	// 				let accountItem = accounts.find((a) => a[itemValueKey] === _groupSelectedItems[key]);

	// 				if (accountItem) {
	// 					accountItem['_group_hidden'] = true;
	// 				}
	// 			}
	// 		}
	// 	}
	// };

	// $: group && $groupSelectedItems, groupSelectChanged();

	$: if (placeholder && placeholderRemoveIfSingleItem && items.length === 1) {
		placeholder = '';
	}

	$: if (!isInitializing && !items?.length && !placeholder && !forceDefault.length) {
		disabled = true;
		placeholder = 'Not available';
	} else {
		disabled = $$props.disabled || false;
	}

	// $: if (!isInitializing && !interacted && items && selectedItem && selectedValue !== undefined) {
	// 	const rescanItem = items.find((i) => i[itemValueKey] === selectedItem[itemValueKey]);
	// 	console.log('rescan items');
	// 	if (!rescanItem) {
	// 		setSelectedItem(undefined);
	// 	}
	// }

	const setSelectedItem = (item) => {
		selectedItem = item;
	};

	/* ///////// END ADDITIONAL GOOGLE PLACES LOGIC ///////// */

	const handleAutocomplete = async (placesData: any) => {
		let address_input: any = window['address_input'] ? window['address_input'] : document.getElementById(addressAutocomplete.addressInputID);
		let postcodeInputID: any = window['postcodeInputID'] ? window['postcodeInputID'] : document.getElementById(addressAutocomplete.postcodeInputID);
		let stateSelectID: any = window['stateSelectID'] ? window['stateSelectID'] : document.getElementById(addressAutocomplete.stateSelectID);
		let cityInputID: any = window['cityInputID'] ? window['cityInputID'] : document.getElementById(addressAutocomplete.cityInputID);

		if (!placesData) {
			placesData = { address: {} };
			placesData.address.address1 = address_input && address_input.value ? address_input.value : '';
			placesData.address.postcode = postcodeInputID && postcodeInputID.value ? postcodeInputID.value : '';
			if (stateSelectID && stateSelectID.getAttribute('data-selected')) {
				placesData.address.state = stateSelectID.getAttribute('data-selected');
			} else {
				placesData.address.state = '';
			}
			placesData.address.city = cityInputID && cityInputID.value ? cityInputID.value : '';
		}

		let change = new Event('input');
		if (address_input) address_input.value = placesData.address.address1;
		if (postcodeInputID) postcodeInputID.value = placesData.address.postcode;
		// if (stateSelectID) stateSelectID.dataset.selected = placesData.address.state;

		if (stateSelectID) {
			updateProgrammaticValue(addressAutocomplete.stateSelectID + '_i', placesData.address.state);
		}

		if (cityInputID) cityInputID.value = placesData.address.city;

		if (address_input) {
			address_input.dispatchEvent(change);
			setTimeout(() => {
				let pc: any = document.querySelector('.pac-container');
				address_input.blur();
				if (pc) pc.classList.add('dn-i');
			}, 10);
			postcodeInputID.dispatchEvent(change);
			cityInputID.dispatchEvent(change);
		}
	};

	const processForceDefault = () => {
		if (accounts && accounts.length) {
			items = accounts;
		}
		let _items = clone(items);
		if (forceDefault.length == 1) {
			if (!Object.values(_items).find((r) => r[itemValueKey] == forceDefault[0][itemValueKey])) {
				_items.unshift(forceDefault[0]);
				if (selectedValue == undefined && placeholder == '') setSelectedValue(forceDefault[0][itemValueKey]);
			} else if (_items.length > 0 && items[0][itemValueKey] != 0 && (forceDefault[0][itemValueKey] === 0 || forceDefault[0][itemValueKey] === '0')) {
				//prevents value 0 problem if one of items carries value 0 and is not in first place (assuming that's a bug for now)
				_items.unshift(forceDefault[0]);
				if (selectedValue == undefined && placeholder == '') setSelectedValue(forceDefault[0][itemValueKey]);
			}
		} else if (forceDefault.length > 1) {
			let forcedItems: Array<T> = [];
			for (let f of forceDefault) {
				if (!Object.values(_items).find((r) => r[itemValueKey] == f[itemValueKey])) {
					forcedItems.push(f);
					if (selectedValue == undefined && placeholder == '') setSelectedValue(f[itemValueKey]);
				}
			}
			_items.unshift(...forcedItems);
		}

		items = _items;
		if (accounts && accounts.length) {
			accounts = items;
		}
	};

	const handleItemClick = async (selValue: any) => {
		interacted = true;
		setSelectedValue(selValue);
	};

	const itemsValuesToArray = () => {
		itemValuesArray = [];
		if (items && items.length > 0) {
			for (let i of items) {
				itemValuesArray.push(i[itemValueKey]);
			}
		}
		// console.log('itemValuesArray', itemValuesArray);
		return itemValuesArray;
	};

	const handleSelection = async () => {
		if (
			(items && items.length == 0 && accounts && accounts.length > 0) ||
			(items && items.length > 0 && accounts && accounts.length > 0 && (items.length != accounts.length || !arraysEqual(accounts, items)))
		) {
			items = accounts;
			itemTextKey = 'displayName';
			itemValueKey = 'id';
			itemValue2Key = 'address';
		}
		if (!items?.length && !accounts?.length && selectedValue) {
			return;
		}
		if (selectedValue !== undefined && selectedValue === prevSelectedValue && selectedItem) {
			const findItem = items.find((i) => i[itemValueKey] === selectedItem[itemValueKey]);
			if (!findItem) {
				// If ITEMS changed, check if selectedValue is still in the list
				setSelectedItem(undefined);
				setSelectedValue(undefined);
			} else if (findItem && findItem[itemTextKey] !== selectedItem[itemTextKey]) {
				// If ITEMS changed, check if selectedValue is still in the list
				if (findItem[itemValueKey] === selectedValue) {
					setSelectedItem(findItem);
					setSelectedValue(selectedValue);
				}
			}

			return;
		}

		/* Read custom items contructor string and change variable/keys to match the items object */
		itemsConstructorPrepare();
		// if (selectedValue !== undefined && selectedValue === prevSelectedValue) return;
		let dispatchSelect = true;
		if ((!items || (items && !items.length)) && selectedValue === '') {
			setSelectedValue(undefined);
			setSelectedItem(undefined);
		} else if (items && items.length && selectedValue === '' && !selectedItem) {
			setSelectedValue(undefined);
			setSelectedItem(undefined);
		}

		// if (sharedItems != undefined && sharedItems?.sharedItems !== items && sharedItems?.ID === groupID) {
		// 	// console.log('dd-261');
		// 	items = sharedItems.sharedItems;
		// }

		// console.log(`dd-init`);
		if (selectedValue !== undefined) {
			currentValue = selectedValue;
		}

		if (selectedItem != undefined) {
			deselectedItem = selectedItem;
		}

		items = items && Object.values(items).length > 0 ? Object.values(items) : [];
		isArray = Array.isArray(items);

		/* consturct object if array of not objects */
		if (items.length > 0 && !items[0][itemTextKey] && items[0][itemTextKey] !== '') {
			if (newItemsObj.length == 0) {
				for (let i of items) {
					newItemsObj.push({ text: i, value: i });
				}
			}
			items = newItemsObj;
		}

		processForceDefault();
		if (selectedValue !== undefined && itemValuesArray.includes(selectedValue) && selectedValue === prevSelectedValue) {
			return;
		}

		let findItemInList;
		if (isArray) {
			let sItem = items.findIndex((i) => {
				if (selectedValue !== undefined && (i[itemValueKey] === selectedValue || (isNaN(Number(i[itemValueKey])) === false && Number(i[itemValueKey]) === Number(selectedValue)))) {
					return true;
				} else if (selectedValue === undefined || !itemValuesArray.includes(selectedValue)) {
					if (i[itemSelectedKey] || i[capitalize(itemSelectedKey)] || i[itemSelectedKey.toLowerCase()] || i[itemSelectedKey.toUpperCase()]) {
						if (interacted || (!interacted && i[itemValueKey] === selectedValue)) {
							return true;
						}
					}
				}
			});

			if (sItem < 0 && selectedValue === undefined && !placeholder) {
				if (preselectItem !== false && typeof preselectItem == 'number' && preselectItem > 0 && items[preselectItem]) {
					setSelectedValue(items[preselectItem][itemValueKey]);
					sItem = preselectItem;
				} else if (items[0]) {
					setSelectedValue(items[0][itemValueKey]);
					sItem = 0;
				}
			} else if (sItem < 0) {
				if (!preselectItem && selectedValue !== undefined && selectedValue === $$props.selectedValue && !itemValuesArray.includes(selectedValue) && placeholder == '' && items.length) {
					setSelectedValue(items[0][itemValueKey]);
					sItem = 0;
				}
			}

			selectedIndex = sItem;

			findItemInList = sItem;

			if (findItemInList > -1) {
				if (selectedItem == undefined) {
					if (hideSelectedFromList) {
						delete items[findItemInList][itemSelectedKey];
					}
					let itmVal = items[findItemInList][itemValueKey];
					setSelectedValue(itmVal);
				}
				setSelectedItem(items[findItemInList] || undefined);
				if (selectedItem) {
					setSelectedValue(selectedItem[itemValueKey]);
				}
			}
		}

		// IF NOT PLACEHOLDER SELECT FIRST ITEM IF SELECTION IS NULL
		if (preselectItem !== false && typeof preselectItem == 'number' && !selectedValue && !selectedItem && placeholder == '' && items.length > 0) {
			setSelectedValue(preselectItem > 0 && items[preselectItem] ? items[preselectItem][itemValueKey] : items[0][itemValueKey]);
		} else if (preselectItem === true && !selectedValue && !interacted && items.length) {
			setSelectedValue(items[0][itemValueKey]);
			selectedItem = items[0];
		}

		if (placeholder != '' && forceDefault.length > 0) {
			for (let i in items) {
				if (items[i][itemTextKey] == placeholder && items[i][itemValueKey] != selectedValue) {
					if (selectedItem == null) {
						items[i]['hidden'] = true;
						items[i]['_group_hidden'] = true;
					} else {
						delete items[i]['hidden'];
						delete items[i]['_group_hidden'];
					}
					break;
				}
			}
			// Prevent selection of item with same name as placeholder (used for sequential cases)
			if (selectedItem != undefined && selectedItem[itemTextKey] == placeholder) {
				setSelectedValue(undefined);
				setSelectedItem(undefined);
			}
		}

		if (required && (selectedValue == undefined || selectedValue === '0' || selectedValue === 0 || (typeof selectedValue === 'number' && selectedValue < 0))) {
			if (forceDefault.length > 0) {
				let hasValueof0 =
					(forceDefault[0][itemValueKey] === '0' && selectedValue === '0') ||
					(forceDefault[0][itemValueKey] === 0 && selectedValue === 0) ||
					(forceDefault[0][itemValueKey] < 0 && typeof selectedValue === 'number' && selectedValue < 0)
						? true
						: false;
				pass = hasValueof0;
			} else if (items && items[0] && (items[0][itemValueKey] === 0 || items[0][itemValueKey] < 0 || items[0][itemValueKey] === '0')) {
				pass = true;
			} else {
				pass = false;
			}
		} else if (selectedValue !== undefined && (typeof selectedValue === 'string' || typeof selectedValue === 'number') && number(selectedValue) < 0) {
			pass = false;
		} else {
			pass = true;
			error = false;

			if (ref != null && ref.classList.contains('error')) {
				ref.classList.remove('error');
			}
		}

		// if (deselectedItem != undefined && sharedItemsObj[deselectedItem[itemValueKey]] != undefined) {
		// 	delete sharedItemsObj[deselectedItem[itemValueKey]];
		// }

		// if (pass && groupID === sharedItems?.ID && selectedValue !== undefined && selectedValue !== null && sharedItemsObj[selectedValue] == undefined) {
		// 	if (sharedItems != undefined && selectedValue !== undefined) {
		// 		sharedItemsObj[selectedValue] = selectedValue;
		// 	}
		// }
		/* TIMEOUT TO PREVENT TIMING ISSUE WHEN DATA BINDED FROM A FUNCTION DEPENDED ON ANOTHER DROPDOWN SELECTED VALUE (example getting states from country dd) */
		if (selectedValue == undefined && !selectedItem) dispatchSelect = false;
		if (!dispatchSelect && selectedValue !== undefined && selectedValue !== '' && (!mountRun || (mountRun && allowInitialRun))) dispatchSelect = true;

		if (selectedValue !== undefined && selectedValue !== '' && mountRun && !allowInitialRun) dispatchSelect = false;

		if (!mountRun && selectedValue !== undefined && selectedValue === previousDispatchedSelectedValue) {
			dispatchSelect = false;
		}

		if (!allowInitialRun && !interacted) dispatchSelect = false;
		// console.log('dd', selectedValue, prevSelectedValue, dispatchSelect);
		// if (ddReset) dispatchSelect = true;
		if (dispatchSelect && (selectedValue !== undefined || currentValue != undefined || selectedItem)) {
			// console.log(selectedValue, selectedItem);
			// CONFIRM A SELECTION

			if (selectedItem && selectedItem[itemValueKey] === selectedValue) {
				// console.log('dd_select');
				// ONLY DISPATCH SELECT IF ITEM SELECTED ACTUALLY EXISTS, OTHER IT WILL GO INTO INFINITE LOOP!
				mountRun = false;
				await sendDispatchSelect();
			}

			// reinit google places logic
			if (addressAutocomplete.addressInputID && initPlaces) {
				handleAutocomplete(null);
				initPlaces(addressAutocomplete.addressInputID, handleAutocomplete, selectedValue as string);
			}
		}

		if (prevSelectedValue && prevSelectedValue !== selectedValue && !selectedValue && !selectedItem) {
			dispatch('unselect');
		}

		prevSelectedValue = selectedValue;

		// selectedValue2 Alternative Value
		if (flags && selectedItem && selectedItem['phoneCode']) {
			selectedValue2 = '+' + selectedItem['phoneCode'];
		}
		if (selectedItem && selectedItem[itemValue2Key]) {
			selectedValue2 = selectedItem[itemValue2Key];
		} else {
			selectedValue2 = undefined;
		}
		if (selectedItem && selectedItem[itemValue3Key]) {
			selectedValue3 = selectedItem[itemValue3Key];
		} else {
			selectedValue3 = undefined;
		}
		if (selectedItem && selectedItem[itemValue4Key]) {
			selectedValue4 = selectedItem[itemValue4Key];
		} else {
			selectedValue4 = undefined;
		}

		if (allowProgrammaticUpdate) {
			if (ref_i_selectedValue !== selectedValue) {
				ref_i_selectedValue = selectedValue;
			}
		}

		if ($$props.selectedValueArray !== undefined && selectedValue !== undefined) {
			selectedValueArray = selectedValue === null ? [] : [selectedValue];
			prevValueArray = clone(selectedValueArray);
		}

		if (selectedItem && selectedValue === undefined) {
			setSelectedItem(undefined);
		} else if (selectedItem && selectedValue !== undefined && selectedItem[itemValueKey] !== selectedValue) {
			setSelectedItem(undefined);
		}

		/* Save previous items to compare if different to reset selected value */
		prevItems = items;
		interacted = false;
		previousDispatchedSelectedValue = selectedValue;
	};

	$: if (selectedValue !== undefined && selectedValue !== prevSelectedValue) {
		// console.log('run selectedValue update');
		handleSelection();
	}

	$: if (!interacted && accounts && accounts.length && !items.length) {
		// console.log('run account to items');
		handleSelection();
	}
	$: if (!interacted && items && prevItems && !arraysEqual(items, prevItems)) {
		// console.log('run items update');
		if (selectedItem && selectedItem[itemValueKey] !== selectedValue) {
			// console.log(selectedItem, selectedValue, prevSelectedValue);
			setSelectedValue(undefined);
			setSelectedItem(undefined);
		} else if ($$props.selectedValueArray !== undefined && selectedItem && !selectedValueArray?.includes(selectedItem[itemValueKey])) {
			// console.log(selectedItem, selectedValueArray, selectedValue, prevSelectedValue);
			setSelectedValue(undefined);
			setSelectedItem(undefined);
		}
		itemsConstructorPrepare();
		processForceDefault();
		itemsValuesToArray();
		handleSelection();
	}

	$: if (items && (items.length || accounts.length)) {
		loading = false;
	}

	let mBar = document.getElementById('mBar'),
		posTmr;
	$: if (open) {
		if ($device.desktop && portalToBody && dropdown) {
			body?.appendChild(dropdown as HTMLDivElement);
			handleDropdownRefPosition();
		}

		interacted = true;
		if (!items || (items && !items.length && !accounts.length)) {
			loading = true;
		}
		processForceDefault();

		hoverItem = undefined;
		document.addEventListener('click', documentClick, true);
		document.addEventListener('mousedown', clickOutsideComponent, true);
		document.addEventListener('keydown', documentKeydown, true);
		document.addEventListener('mousedown', scrollBarClick, true);

		// if (dd && dd != null) {
		// 	clearTimeout(posTmr);
		// 	posTmr = setTimeout(() => {
		// 		let contextPosition = dd && dd.getBoundingClientRect();
		// 		if (dd && contextPosition) {
		// 			if (window.innerHeight < contextPosition.bottom) {
		// 				let topPosition = contextPosition.bottom - window.innerHeight;
		// 				topPosition -= 45; // this placed the list to bottom
		// 				dd.style.top = -topPosition + 'px';
		// 			}
		// 		}
		// 	}, 50);
		// }

		firstOpen = true;
		document.body.classList.add('sheetOpen');
		document.documentElement.classList.add('sheetOpen');
		if ($device.mobile && mBar) {
			mBar.style.display = 'none';
		}
	} else {
		document.body.classList.remove('sheetOpen');
		document.documentElement.classList.remove('sheetOpen');
		interacted = false;
		if ($device.mobile && mBar) {
			mBar.style.display = '';
		}
		if (firstOpen) {
			document.removeEventListener('click', documentClick, true);
			document.removeEventListener('mousedown', clickOutsideComponent, true);
			document.removeEventListener('keydown', documentKeydown, true);
			document.removeEventListener('mousedown', scrollBarClick, true);
		}
		if ($device.desktop && portalToBody && dropdown) {
			body.removeChild(dropdown as HTMLDivElement);
			handleDropdownRefPosition();
		}
	}

	// if (import.meta.hot) {
	// 	import.meta.hot.accept();
	// 	import.meta.hot.dispose(() => {
	// 		console.log('dispose');
	// 		let portals = body?.querySelectorAll('#' + 'bbDD-*_portal');
	// 		if (portals) {
	// 			portals.forEach((portal) => {
	// 				body.removeChild(portal as HTMLDivElement);
	// 			});
	// 		}
	// 	});
	// }

	let previousDispatchedSelectedValue: string | number | null | undefined = undefined;
	const sendDispatchSelect = async () => {
		if (selectedValue !== undefined && (selectedValue !== previousDispatchedSelectedValue || (mountRun && allowInitialRun))) {
			previousDispatchedSelectedValue = selectedValue;
			setTimeout(() => {
				dispatch('select');
			}, 0);
		}
	};

	const handleDropdownRefPosition = () => {
		// console.log('handleDropdownRefPosition');
		if (dropdown) {
			dropdown.style.position = 'fixed';
			dropdown.style.left = ref?.getBoundingClientRect().left + 'px';
			dropdown.style.top = ref?.getBoundingClientRect().top + ref?.getBoundingClientRect().height + 'px';
			dropdown.style.width = ref?.getBoundingClientRect().width + 'px';

			// if dropdown goes over the screen, move it to the top of the ref and open it upwards
			if (dropdown.getBoundingClientRect().bottom > window.innerHeight) {
				dropdown.style.top = ref?.getBoundingClientRect().top - dropdown.getBoundingClientRect().height + 'px';
			}
			// but if now dropdown goes over the window on top, move it back down
			if (dropdown.getBoundingClientRect().top < 0) {
				dropdown.style.top = ref?.getBoundingClientRect().top + ref?.getBoundingClientRect().height + 'px';
			}
		}
	};

	const itemsConstructorPrepare = () => {
		// if (parentItemsConstructor && itemsConstructor === '' && parentItemsConstructor.ID === groupID) {
		// 	itemsConstructor = parentItemsConstructor.itemsConstructor;
		// }
		/* Read custom items contructor string and change variable/keys to match the items object */
		if (itemsConstructor != '') {
			let icArr = itemsConstructor.split(',');
			for (let c of icArr) {
				let cRepl: string | object = c.split(':')[1];
				c = c.trim();
				c = c.replace(/\s/g, '');
				c = c.split(':')[0];
				switch (c) {
					case 'text':
						itemTextKey = cRepl;
						if (items.length > 0 && items[items.length - 1][itemTextKey] == undefined) {
							itemTextKey = 'text';
						}
						break;
					case 'value':
						itemValueKey = cRepl;
						if (items.length > 0 && items[items.length - 1][itemValueKey] == undefined) {
							itemValueKey = 'value';
						}
						break;
					case 'value2':
						itemValue2Key = cRepl;
						if (items.length > 0 && items[items.length - 1][itemValue2Key] == undefined) {
							itemValue2Key = 'value2';
						}
						break;
					case 'value3':
						itemValue3Key = cRepl;
						if (items.length > 0 && items[items.length - 1][itemValue3Key] == undefined) {
							itemValue3Key = 'value3';
						}
						break;
					case 'value4':
						itemValue4Key = cRepl;
						if (items.length > 0 && items[items.length - 1][itemValue4Key] == undefined) {
							itemValue4Key = 'value4';
						}
						break;
					case 'icon':
						itemIconKey = cRepl;
						if (items.length > 0 && items[items.length - 1][itemIconKey] == undefined) {
							itemIconKey = 'icon';
						}
						break;
					case 'svgIcon':
						itemSvgIconKey = cRepl;
						if (items.length > 0 && items[items.length - 1][itemSvgIconKey] == undefined) {
							itemSvgIconKey = 'svgIcon';
						}
						break;
					case 'svgCoinCode':
						itemSvgCoinCodeKey = cRepl;
						if (items.length > 0 && items[items.length - 1][itemSvgCoinCodeKey] == undefined) {
							itemSvgCoinCodeKey = 'svgCoinCode';
						}
						break;
				}
			}
		}
	};

	const scrollBarClick = (event: any) => {
		if (event.target.classList.contains('scrollbar-thumb')) {
			scrollBarClicked = true;
		}
	};

	const clickOutsideComponent = (event: any) => {
		if (!event) return;
		let t = event.target;

		if (t.closest('.cupertino-pane-wrapper') || t.classList.contains('cupertino-pane-wrapper')) return;
		if (event.target.closest('#' + id) || t.closest('[data-id="' + id + '"]')) return;
		if (t && ref && t != ref && t.id != id) {
			open = false;
		}
	};

	/* document event to detect clicks outside element, will close context menu */
	const documentClick = (event: any) => {
		if (!event) return;
		let t = event.target;
		if (!$device.desktop) {
			if (t.closest('.cupertino-pane-wrapper') || t.classList.contains('cupertino-pane-wrapper')) {
				if ((t.classList.contains('gs_cm_item') && !keepOpen) || (t.closest('.gs_cm_item') && !keepOpen)) {
					setTimeout(() => {
						errorHandler();
						console.log('asds');
						open = false;
					}, 1);
				} else {
					return;
				}
			}
		} else {
			try {
				if (
					ref &&
					!t.classList.contains('BBdd_itemF_wrap') &&
					!t.closest('.BBdd_itemF_wrap') &&
					((!scrollBarClicked && ref != t && !t.closest('#' + id)) || (t.classList.contains('gs_cm_item') && !keepOpen) || (t.closest('.gs_cm_item') && !keepOpen))
				) {
					if (portalToBody && t.closest('[data-id="' + id + '"]') && !t.closest('.gs_cm_item')) return;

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

	const documentKeydown = (event: any) => {
		if (!ref) return;
		let _items: HTMLElement[] = [],
			_visible: HTMLElement[] = [],
			filteredItems: any = [];
		_items = ref.querySelectorAll('.gs_cm_item');
		if (_items.length > 0) {
			for (let i = 0; i < _items.length; i++) {
				if (!_items[i].classList.contains('dn-i')) {
					_visible.push(_items[i]);
				}
			}
		}
		_visible.forEach(function (item, index) {
			items.forEach((element: any) => {
				if (itemValueKey != 'id' || (itemValueKey == 'id' && item.getAttribute('value') == element.id)) {
					filteredItems.push(element);
				}
			});
		});
		if (!search || items.length < 5) {
			filteredItems = items;
		}
		// Tab key
		if (event.key == 'Tab' && $device.desktop && open) {
			open = false;
			destroyScrollBar();
		}
		// Enter key
		if (event.key == 'Enter') {
			event.preventDefault();
			open = false;
			destroyScrollBar();
			if (hoverItem) {
				if (search && hoverItem[itemValueKey] != undefined) {
					handleItemClick(hoverItem[itemValueKey]);
				} else if (!search && hoverItem.value != undefined) {
					handleItemClick(hoverItem.value);
				}
			}
		}
		// Escape key
		if (event.key == 'Escape') {
			event.preventDefault();
			open = false;
			destroyScrollBar();
		}
		// Up key
		if (event.key == 'ArrowUp') {
			event.preventDefault();
			let prevIndex = -1;
			if (hoverItem) {
				prevIndex = filteredItems.findIndex((i) => i == hoverItem) - 1;
			} else if (!selectedItem) {
				prevIndex = 0;
			} else {
				prevIndex = filteredItems.findIndex((i) => i == selectedItem) - 1;
			}
			prevIndex = Math.max(prevIndex, 0);
			hoverItem = filteredItems[prevIndex];
			scrollTo('.hover');
		}
		// Down key
		if (event.key == 'ArrowDown') {
			event.preventDefault();
			let nextIndex = -1;
			if (hoverItem) {
				nextIndex = filteredItems.findIndex((i) => i == hoverItem) + 1;
			} else if (!selectedItem) {
				nextIndex = 0;
			} else {
				nextIndex = filteredItems.findIndex((i) => i == selectedItem) + 1;
			}
			nextIndex = Math.min(nextIndex, filteredItems.length - 1);
			hoverItem = filteredItems[nextIndex];
			scrollTo('.hover');
		}
	};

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
		setTimeout(() => {
			if (items.length > 5) {
				if ($device.desktop || $device.deviceSizeID > 1) {
					import('smooth-scrollbar').then((module) => {
						module.default.attachStyle();
						scrollBar = new module.default(node, { alwaysShowTracks: true, continuousScrolling: false });
						if (items.length > 8) {
							if (selectedValue !== undefined && selectedValue != '') {
								scrollTo('.active');
							}
						}
					});
				}
			}
		}, 100);
	};
	const destroyScrollBar = () => {
		if (scrollBar != undefined) {
			// scrollBar.constructor.detachStyle();
			scrollBar.destroy();
			scrollBar = undefined;
		}
	};

	onMount(async () => {
		mountRun = false;

		if (addressAutocomplete.addressInputID) {
			await import('$lib/services/misc/placesAutocomplete').then((res) => {
				initPlaces = res.default;
				initPlaces(addressAutocomplete.addressInputID, handleAutocomplete, selectedValue as string);
			});
		}
		itemsValuesToArray();
		await handleSelection();

		// if (group) {
		// 	ref.addEventListener('groupSelectChanged', async () => {
		// 		await groupSelectChanged();
		// 	});
		// }
	});

	onDestroy(async () => {
		// RESEARCH IF THIS SHOULD EXIST OR NOT?
		// sharedItemsObj = [];
		if (destroyCleanupValue !== -999) {
			setSelectedValue(destroyCleanupValue);
			selectedValue2 = destroyCleanupValue;
			selectedValue3 = destroyCleanupValue;
			selectedValue4 = destroyCleanupValue;
			selectedValueArray = [];
		}

		if (initPlaces && window['google']) {
			let el_pc: any = document.querySelectorAll('.pac-container');
			el_pc.forEach((el: any) => {
				el.remove();
			});
		}

		// if (group) {
		// 	await removeGroupFromSelectedItems();
		// }
	});

	// checks on cycle update if component was in error state (cases where binded to data object updates it runs a new cycle on all binded components)
	let hadErrorState = false;
	beforeUpdate(async () => {
		if (ref && ref.classList.contains('error')) {
			hadErrorState = true;
		}
	});
	afterUpdate(async () => {
		if (mountRun) mountRun = false;

		if (hadErrorState) {
			errorHandler();
			hadErrorState = false;
		}
	});

	const errorHandler = () => {
		if (required == 'silent') return;

		if (
			required &&
			(selectedValue == undefined ||
				selectedValue == '-1' ||
				selectedValue == '' ||
				(selectedValue === '0' && !itemValuesArray.includes(selectedValue)) ||
				(selectedValue === 0 && !itemValuesArray.includes(selectedValue)))
		) {
			if (forceDefault.length > 0) {
				let hasValueof0 =
					(forceDefault[0][itemValueKey] === '0' && selectedValue === '0') || (forceDefault[0][itemValueKey] === 0 && selectedValue === 0) || itemValuesArray.includes(selectedValue) ? false : true;
				error = hasValueof0;
			} else {
				error = true;
			}
		} else {
			error = false;
		}
	};

	function ddAnimate(node: any) {
		let type = $device.mobile ? fly(node, { y: 200, duration: 600, easing: expoOut, opacity: 1 }) : fade(node, { duration: 250, easing: expoOut });
		return type;
	}

	function ddClickOpen(target: any) {
		isMouseClick = false;
		if (!$device.desktop) {
			open = ref.contains(target) ? !open : false;
		}
	}

	function onFocus(event: any) {
		if ($device.desktop && !isMouseClick && !open) {
			open = true;
		}
	}

	function onMouseDown(target: any) {
		isMouseClick = true;
		if ($device.desktop) {
			open = ref.contains(target) ? !open : false;
		}
	}

	function handleClick(event: any) {
		ddClickOpen(event.target);
	}

	function handleMouseDown(event: any) {
		onMouseDown(event?.target);
	}

	const handleItemFunctionClick = (event, number, item) => {
		event.preventDefault();
		event.stopPropagation();
		if (number === 1) {
			dispatch('itemFunction1Click', { ...item });
		} else {
			dispatch('itemFunction2Click', { ...item });
		}
		open = true;
	};

	let textRef: HTMLSpanElement;
	const displaySelectedItemText = (text: string) => {
		if (Array.isArray(accounts) && accounts.length) {
			setTimeout(() => {
				if (!textRef) return text ? text : '';
				const originalText = text;
				if (!originalText) return text ? text : '';
				const computedStyle = window.getComputedStyle(textRef);
				const paddingLeft = parseFloat(computedStyle.paddingLeft) || 0;
				const paddingRight = parseFloat(computedStyle.paddingRight) || 0;
				const availableWidth = textRef.offsetWidth - paddingLeft - paddingRight - 2; // 2px buffer for safety
				const measure = (text) => {
					textRef.textContent = text;
					const range = document.createRange();
					range.selectNodeContents(textRef);
					return range.getBoundingClientRect().width;
				};
				const fullTextWidth = measure(originalText);
				if (fullTextWidth <= availableWidth) {
					textRef.textContent = originalText;
					return;
				}
				if (originalText.length <= 10) {
					textRef.textContent = originalText;
					return;
				}
				const ellipsis = '...';
				const suffix = originalText.slice(-6);
				const minText = ellipsis + suffix;
				const minWidth = measure(minText);
				if (minWidth > availableWidth) {
					for (let i = 5; i >= 0; i--) {
						const reducedText = ellipsis + originalText.slice(-i);
						if (measure(reducedText) <= availableWidth) {
							textRef.textContent = reducedText;
							return;
						}
					}
					textRef.textContent = ellipsis;
					return;
				}
				let left = 0;
				let right = originalText.length - 6;
				let bestFit = 0;
				while (left <= right) {
					const mid = Math.floor((left + right) / 2);
					const testText = originalText.slice(0, mid) + ellipsis + suffix;
					const testWidth = measure(testText);

					if (testWidth <= availableWidth) {
						bestFit = mid;
						left = mid + 1;
					} else {
						right = mid - 1;
					}
				}
				textRef.textContent = bestFit > 0 ? originalText.slice(0, bestFit) + ellipsis + suffix : minText;
			}, 0);
		} else {
			return text ? text : '';
		}
	};
</script>

<div class="bbDD d-flex flex-column {className != '' ? ' ' + className : ''}" style="{style ? style : ''} {width ? 'width:' + width + 'px;' : ''} {minWidth ? 'min-width:' + minWidth + 'px;' : ''}">
	{#if label != ''}
		<Label text={label} {tip} {tipClass} {tipSize} className={labelClass} />
	{/if}
	<div
		{id}
		data-dropdown
		tabindex="-1"
		bind:this={ref}
		class="bbDropDown d-flex flex-row {componentClass != '' ? ' ' + componentClass : ''} {size} {flags ? 'flags' : ''}"
		class:disabled={(disabled != undefined && disabled != false) || !items || items?.length == 0}
		class:ni={isInitializing}
		class:active={open}
		class:bordered={accounts.length > 0 || search}
		class:error
		data-required={required}
		aria-selected={pass ? true : false}
		data-selected={selectedValue}
		aria-disabled={disabled || undefined}
		on:click|self={handleClick}
		on:keyup={(e) => {
			if (e.key === 'Enter') {
				handleMouseDown(e);
				handleClick(e);
			}
		}}
		on:focus={onFocus}
		on:mousedown|self={handleMouseDown}
		role="listbox"
		style="{minWidth ? 'min-width:' + minWidth + 'px;' : ''} {width ? 'width:' + width + 'px;' : ''}"
		{...$$restProps}
	>
		<!-- data-sequential={sequential != '' ? sequential : undefined} -->
		{#if selectedItem}
			<span
				class="d-flex wb-all gap-1 flex-row jc-s ai-c {size === 'xs' || size === 'sm'
					? `fs95 dd_ps-25 ${hideArrow ? 'dd_pe-2' : 'dd_pe-42'}`
					: `dd_ps-25 ${hideArrow ? 'dd_pe-3' : 'dd_pe-48'}`} c-p {elementClass}"
				style="{height ? 'height:' + height + 'px' : ''} {elementStyle}"
				on:click={handleClick}
				on:keyup={(e) => {
					if (e.key === 'Enter') {
						handleClick(e);
					}
				}}
				on:mousedown={handleMouseDown}
				role="button"
				tabindex="0"
			>
				{#if accounts.length > 0 && selectedItem && selectedIndex != undefined && accounts[selectedIndex] && accounts[selectedIndex]?.coins?.[0].coinCode}
					<SvgIcon size={16} coinCode={selectedItem?.coins?.[0]?.coinCode ?? accounts[selectedIndex]?.coins?.[0].coinCode} showCoinCode={false} />
				{/if}

				{#if coins}
					<span class="wfc nowrap d-flex ai-c"><SvgIcon showCoinCode={false} size={18} coinCode={selectedItem[itemValueKey]} /></span>
				{/if}
				{#if icon && selectedItem[itemIconKey]}
					<span class="wfc nowrap d-flex ai-c"><Image src={selectedItem[itemIconKey]} height={20} width={20} /></span>
				{/if}
				{#if itemSvgIconKey && selectedItem[itemSvgIconKey]}
					<span class="wfc nowrap d-flex ai-c"><SvgIcon icon={selectedItem[itemSvgIconKey]} /></span>
				{/if}
				{#if itemSvgIconKey && selectedItem[itemSvgIconKey]}
					<span class="wfc nowrap d-flex ai-c"><SvgIcon icon={selectedItem[itemSvgIconKey]} /></span>
				{/if}
				{#if itemSvgCoinCodeKey && selectedItem[itemSvgCoinCodeKey]}
					<span class="wfc nowrap d-flex ai-c"><SvgIcon showCoinCode={false} coinCode={selectedItem[itemSvgCoinCodeKey]} /></span>
				{/if}
				{#if flags}
					<div class="fflag fflag-{selectedItem[itemValueKey].toUpperCase()} db" />
				{/if}
				{#if !minimal}
					<span
						bind:this={textRef}
						class="d-block wb-all overflow-hidden text-truncate fs90"
						style="overflow: hidden;flex: 1;line-height: 1.2; min-width: 0; white-space: nowrap !important; max-height:1rem; text-overflow: ellipsis !important;"
					>
						{#if selectedItem[itemTextKey]}
							{displaySelectedItemText(selectedItem[itemTextKey]) ?? selectedItem[itemTextKey] ?? placeholder ?? ''}
						{/if}
					</span>
				{/if}
				{#if flags && codes && selectedItem['phoneCode']}
					<span class="muted-light">+{selectedItem['phoneCode']}</span>
				{/if}

				{#if accounts.length > 0 && selectedIndex != undefined && accounts[selectedIndex] && accounts[selectedIndex]?.coins?.[0] && accounts[selectedIndex].coins[0].balanceFiat != undefined}
					<div class="bDD_i_r d-flex flex-column ms-auto ai-e jc-c fs90">
						<span class="text-muted fs90 t-6 lh-1">
							<!-- {accounts[selectedIndex].coins[0].balanceCoin}
							{accounts[selectedIndex].coins[0].coinCode} -->
							{FormatString.Currency(accounts[selectedIndex].coins[0].balanceCoin, { forceCrypto: true, currency: accounts[selectedIndex].coins[0].coinCode })}
						</span>
						<span class="text-muted fs80 lh-1 mt-1">
							<span>
								≈{FormatString.Currency(accounts[selectedIndex].coins[0].balanceFiat)}
							</span>
						</span>
					</div>
				{/if}

				{#if !hideArrow}
					<span class="p-a l-r z10 ni {size === 'xs' || size === 'sm' ? 'pe-2' : 'pe-25'}">
						<SvgIcon icon={open ? 'arrow-up' : 'arrow-down'} size={size === 'xs' || size === 'sm' ? 12 : 14} />
					</span>
				{/if}
			</span>
		{:else}
			<span
				class="{elementClass} d-flex flex-row ai-c p-r fs95 {size === 'xs' || size === 'sm' ? `ps-2 ${hideArrow ? 'pe-2' : 'pe-42'}` : `ps-3 ${hideArrow ? 'pe-3' : 'pe-5'}`} c-p"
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
				role="button"
				tabindex="0"
			>
				<!-- {items && items.length > 0 ? (placeholder != '' ? placeholder : '') : placeholder != '' ? placeholder : ''} -->

				{#if items && items?.length}
					{#if placeholder}
						{placeholder}
					{/if}
				{:else}
					Not Available
				{/if}

				{#if !hideArrow}
					<span class="p-a l-r z10 ni {size === 'xs' || size === 'sm' ? 'pe-2' : 'pe-25'}">
						<SvgIcon icon={open ? 'arrow-up' : 'arrow-down'} size={size === 'xs' || size === 'sm' ? 12 : 14} />
					</span>
				{/if}
			</span>
		{/if}
		{#if open && $device.desktop}
			<div
				id={id + '_portal'}
				data-id={id}
				bind:this={dropdown}
				class="gs_cmw d-flex flex-column"
				class:search={search && items?.length > 10}
				in:ddAnimate
				style={`top: calc(100% + 2px); ${dropdownMinWidth ? `min-width: ${dropdownMinWidth}px;` : undefined}`}
			>
				{#if loading}
					<SpinLoader delay={false} className="AlignCenter my-2" />
				{:else}
					{#if search && items.length > 5}
						<div class="d-flex flex-row gap-2 ai-c p-3 w100">
							<Search element={portalToBody ? id + '_portal' : id} autoFocus={$device.desktop} size="sm" child="gs_cm_item" className="w100" />
							<slot name="searchRightSlot" />
						</div>
					{/if}
					<div class="gs_cmw_i w100 h100 c-p py-0" class:p0={accounts.length > 0 || search} use:createScrollBar>
						<DropdownContent
							{items}
							{id}
							{itemAddonText}
							{itemAddonSubText}
							bind:selectedValue
							bind:selectedItem
							{itemValueKey}
							{itemTextKey}
							{itemValue2Key}
							{itemIconKey}
							{hideSelectedFromList}
							{hoverItem}
							{flags}
							{coins}
							{icon}
							{accounts}
							{codes}
							{itemClass}
							{addonParentClass}
							{addonFlexDirection}
							{itemAddonTextClass}
							{itemAddonSubTextClass}
							{itemSvgIconKey}
							{itemSvgCoinCodeKey}
							{addonTitle}
							{addonTitleClass}
							{itemFunction1Icon}
							{itemFunction1ClassName}
							{itemFunction1IconSize}
							{itemFunction2Icon}
							{itemFunction2ClassName}
							{itemFunction2IconSize}
							slots={$$slots}
							bind:interacted
							on:select={handleSelection}
							on:itemF1Click={(e) => handleItemFunctionClick(e, 1, e.detail)}
							on:itemF2Click={(e) => handleItemFunctionClick(e, 2, e.detail)}
							{...$$restProps}
						>
							<div slot="dropdownItem" let:item let:i>
								{#if item}
									<slot name="dropdownItem" {item} />
								{/if}
							</div>
						</DropdownContent>
					</div>
				{/if}
			</div>
		{/if}
	</div>
	{#if allowProgrammaticUpdate}
		<input hidden id="{id}_i" bind:value={ref_i_selectedValue} readonly on:input={handleRefiInput} />
	{/if}
	{#if !$device.desktop}
		<BottomSheet {id} bind:open parentElement="body" bind:isInitializing {search}>
			{#if search && items.length > 5}
				<div class="d-flex flex-row gap-2 ai-c w100 px-3 mb-3">
					<Search element={id} size="xl" child="gs_cm_item" className="w100" />
				</div>
			{/if}
			<DropdownContent
				{items}
				{id}
				{itemAddonText}
				{itemAddonSubText}
				bind:selectedValue
				bind:selectedItem
				{itemValueKey}
				{itemTextKey}
				{itemValue2Key}
				{itemIconKey}
				{hideSelectedFromList}
				{hoverItem}
				{flags}
				{coins}
				{icon}
				{accounts}
				{codes}
				{itemClass}
				{addonParentClass}
				{itemAddonTextClass}
				{itemAddonSubTextClass}
				{itemSvgIconKey}
				{itemSvgCoinCodeKey}
				{addonTitle}
				{addonTitleClass}
				{addonFlexDirection}
				{itemFunction1Icon}
				{itemFunction1ClassName}
				{itemFunction1IconSize}
				{itemFunction2Icon}
				{itemFunction2ClassName}
				{itemFunction2IconSize}
				slots={$$slots}
				bind:interacted
				{...$$restProps}
			>
				<div slot="dropdownItem" let:item let:i>
					{#if item}
						<slot name="dropdownItem" {item} />
					{/if}
				</div>
			</DropdownContent>
		</BottomSheet>
	{/if}
</div>

<svelte:head>
	{#if flags}
		<link rel="stylesheet" href="{assets}/content/flags/flags.css" />
	{/if}
</svelte:head>

<style>
	.bbDD {
		width: 100%;
		flex-grow: 0;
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
		height: var(--control-size-md);
		user-select: none;
	}
	.bbDropDown.active > span {
		border-color: var(--border-color-active);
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
		min-width: 150px;
		max-width: 100%;
		/* min-width: 100% !important; */
		right: 0;
		left: 0;
		position: absolute !important;
		width: 100%;
		max-height: 300px;
		box-shadow: 0 9px 26px rgba(7, 17, 51, 0.12);
		user-select: none;
		overflow: hidden !important;
		z-index: 4;
		border-radius: 5px;
	}
	:global(html[data-theme='dark'] .gs_cmw) {
		border: 1px solid var(--border-color);
	}

	.gs_cmw.search {
		padding-top: 0px;
	}
	:global(.gs_cm_item.active) {
		background-color: var(--bg-darksmoke) !important;
		color: var(--bba-primary) !important;
		font-weight: 600 !important;
	}
	:global(html[data-theme='dark'] .gs_cm_item.active) {
		color: var(--link-color) !important;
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

	div[slot='dropdownItem'] {
		width: 100%;
	}

	.dd_ps-25 {
		padding-left: 0.8rem;
	}
	.dd_pe-42 {
		padding-right: 1.7rem;
	}
	.dd_pe-2 {
		padding-right: 0.5rem;
	}

	.dd_pe-3 {
		padding-right: 1rem;
	}
	.dd_pe-48 {
		padding-right: 2.5rem;
	}

	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
		.gs_cmw {
			min-width: 150px;
			max-width: 100%;
		}
	}
</style>
