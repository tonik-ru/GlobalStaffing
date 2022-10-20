<svelte:options immutable={false} accessors={true} />

<!--
  BBA Dropdown
  Developer: Nejc Fleimisch Bezlaj, Kawsar Ahmed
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
<script context="module">
	let sharedItemsGroup = undefined;
	let sharedItemsObj = [];
</script>

<script lang="ts">
	import { fade, fly } from 'svelte/transition';
	import { expoOut } from 'svelte/easing';
	import { getContext, onMount, onDestroy, beforeUpdate, afterUpdate, createEventDispatcher } from 'svelte';
	import { device, arraysEqual, src } from '../../services/utilities/general';
	import { Search, SvgIcon, Label } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';
	import clone from 'just-clone';
	import SpinLoader from '../loaders/SpinLoader.svelte';

	const dispatch = createEventDispatcher();
	let randomN = Math.floor(Math.random() * 10000);

	/* Element options */
	export let items = [],
		forceDefault = [], // insert item on first position by adding forceDefault={[{name: "User", id: "0"}, {name: "User2", id: "1"}]}
		itemsConstructor: string = '', // adjust keys of response array keys if not matching the element construct
		keepOpen = false, // if true it will keep context menu open when item is clicked
		id = 'bbDD-' + randomN,
		required = undefined,
		label = '',
		tip = '',
		className: string = '',
		height: number = undefined,
		componentClass: string = '',
		elementClass: string = '',
		disabled = undefined,
		hideSelectedFromList = false,
		sequential = '',
		size: string = '', //lg, xl
		style: string = '', // inline css style attribute applied to bbDD parent element
		/* End element options */
		selectedValue: string | number = undefined,
		selectedValue2: string | number = undefined, // as value2 (itemValue2Key) or alternative value, example phone area code in countries/flags case
		selectedValue3: string | number = undefined,
		selectedValue4: string | number = undefined,
		createSelectedValueArray = false,
		selectedValueArray: Array<string | number> = undefined,
		prevValueArray: Array<string | number> = undefined,
		placeholder: string = '',
		preselectItem: any = !placeholder ? 0 : false,
		allowInitialRun = false; //

	export let flags = undefined, // will render flag icons in dropdown
		codes = undefined, // must pass code object with array of items
		minimal = false,
		coins = undefined, // will render asset type (coins) icon
		accounts = [],
		ref = null /** Obtain a reference to the button HTML element */,
		open = false,
		search = false,
		/* addon on items constructor */
		itemAddonText = '', //similar to itemsConstructor, set key name for text
		itemAddonTextClass = '',
		itemAddonSubText = '', //similar to itemsConstructor, set key name for text
		itemAddonSubTextClass = '',
		addonTitle = '', //similar to itemsConstructor, set key name for title/subtitle
		addonTitleClass = '',
		addonParentClass = '', // set class name for
		destroyCleanupValue: any = -999,
		selectedIndex = undefined;

	export const value: string | number = '';
	export const onclick: object = {};

	/* variables used in items/options loop */
	let itemTextKey = 'text',
		itemValueKey = 'value',
		itemValue2Key = 'value2',
		itemValue3Key = 'value3',
		itemValue4Key = 'value4',
		prevItems = [],
		prevSelectedValue = undefined,
		sharedItems = undefined,
		parentItemsConstructor: string = '';
	/* items data constructor if server object has different keys that don't match Dropdown element */

	let selectedItem = undefined,
		isArray = false,
		error = false,
		pass = required ? false : true,
		interacted = false,
		loading = false,
		// let searchString = '';
		dd = null, // dropdown ref for getting all text from dropdown
		deselectedItem = undefined,
		currentValue: string | number = undefined,
		dispatchTmr,
		newItemsObj = [],
		body = document.body,
		firstOpen = false,
		hoverItem = undefined,
		initPlaces = undefined,
		ref_i_selectedValue = undefined,
		iteration = 0,
		scrollBarClicked = false,
		mountRun = true,
		isMouseClick = false;

	var scrollBar = undefined;

	if (disabled) required = false;

	/* code specific for DropdownGroup parent wrapper */
	sharedItems = getContext('DDGroup-sharedItems');
	parentItemsConstructor = getContext('DDGroup-itemsConstructor') || '';

	if (parentItemsConstructor != '' && itemsConstructor == '') {
		itemsConstructor = parentItemsConstructor;
	}
	sequential = getContext('DDGroup-sequential') || '';

	if (sequential != '') {
		sharedItemsGroup = sequential;
	}

	/* ///////// START ADDITIONAL GOOGLE PLACES LOGIC ///////// */
	export let addressAutocomplete = {
		addressInputID: '',
		postcodeInputID: '',
		stateSelectID: '',
		cityInputID: '',
	};
	export let allowProgrammaticUpdate = false; // used for programatically updating dropdown
	export const updateProgrammaticValue = (ref_iID: string, value: string | number) => {
		let ref_i: any = document.getElementById(ref_iID);
		if (!ref_i) ref_i = document.getElementsByClassName(ref_iID);
		if (!ref_i) return;
		ref_i.value = value;
		const ref_i_event = new Event('input', { bubbles: true, cancelable: true });
		ref_i.dispatchEvent(ref_i_event);
	};

	const handleRefiInput = () => {
		// special address case
		if (selectedValue === 'XX' && items && items.length == 1 && items[0][itemValueKey] && items[0][itemValueKey] === 'XX') return;
		// special address case

		if (ref_i_selectedValue !== selectedValue) {
			selectedValue = ref_i_selectedValue;
		}
	};
	/* ///////// END ADDITIONAL GOOGLE PLACES LOGIC ///////// */

	const handleAutocomplete = async (placesData) => {
		let address_input = window['address_input'] ? window['address_input'] : document.getElementById(addressAutocomplete.addressInputID);
		let postcodeInputID = window['postcodeInputID'] ? window['postcodeInputID'] : document.getElementById(addressAutocomplete.postcodeInputID);
		let stateSelectID = window['stateSelectID'] ? window['stateSelectID'] : document.getElementById(addressAutocomplete.stateSelectID);
		let cityInputID = window['cityInputID'] ? window['cityInputID'] : document.getElementById(addressAutocomplete.cityInputID);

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
		if (forceDefault.length == 1) {
			if (!Object.values(items).find((r) => r[itemValueKey] == forceDefault[0][itemValueKey])) {
				items.unshift(forceDefault[0]);
				if (selectedValue == undefined && placeholder == '') selectedValue = forceDefault[0][itemValueKey];
			} else if (items.length > 0 && items[0][itemValueKey] != 0 && (forceDefault[0][itemValueKey] === 0 || forceDefault[0][itemValueKey] === '0')) {
				//prevents value 0 problem if one of items carries value 0 and is not in first place (assuming that's a bug for now)
				items.unshift(forceDefault[0]);
				if (selectedValue == undefined && placeholder == '') selectedValue = forceDefault[0][itemValueKey];
			}
		} else if (forceDefault.length > 1) {
			let forcedItems = [];
			for (let f of forceDefault) {
				if (!Object.values(items).find((r) => r[itemValueKey] == f[itemValueKey])) {
					forcedItems.push(f);
					if (selectedValue == undefined && placeholder == '') selectedValue = f[itemValueKey];
				}
			}
			items.unshift(forcedItems);
		}
	};

	const handleItemClick = async (selValue) => {
		interacted = true;
		selectedValue = selValue;
	};

	$: {
		if (!items.length && selectedValue === '') {
			selectedValue = undefined;
		} else if (items.length && selectedValue === '' && !selectedItem) {
			selectedValue = undefined;
		}

		if (
			(items && items.length == 0 && accounts && accounts.length > 0) ||
			(items && items.length > 0 && accounts && accounts.length > 0 && (items.length != accounts.length || !arraysEqual(accounts, items)))
		) {
			items = accounts;
			itemTextKey = 'displayNameShort';
			itemValueKey = 'id';
			itemValue2Key = 'address';
		}

		if (sharedItems != undefined && sharedItems != undefined) {
			items = sharedItems;
		}

		// when binded array changes not selectedValue
		if (createSelectedValueArray && currentValue === selectedValue) {
			// only allows single item for now
			if (selectedValueArray && selectedValueArray.length && selectedValue !== selectedValueArray[0]) {
				selectedValue = selectedValueArray[0];
			} else if (selectedValueArray && !selectedValueArray.length && prevValueArray && prevValueArray.length) {
				console.log('dd-254');
				selectedValue = undefined;
				currentValue = undefined;
			}
		}

		let process = true;
		let dispatchSelect = true;

		if (currentValue != undefined && currentValue == selectedValue && selectedItem && selectedItem[itemValueKey] === selectedValue) {
			process = false;
		}

		// prevents infinite loop when data object reloaded and binded selectedValue could go into loop, debug later example function reloadRecipients
		if (currentValue != undefined && selectedValue == undefined && !selectedItem) {
			console.log('dd-270');
			selectedValue = currentValue;
		}
		if (selectedValue !== undefined && prevSelectedValue !== undefined && selectedValue === prevSelectedValue && selectedItem) {
			process = false;
			console.log('dd-280');
		}

		/* RESET Dropdown if prevItems exists and not match new items - means dropdown data was changed */
		/* test cases: tranfer source/destination accounts switching */
		if (forceDefault.length == 0 && prevItems && prevItems.length > 0 && items && items.length > 0 && (prevItems.length != items.length || !arraysEqual(prevItems, items))) {
			let findValueInItems = items.filter((i) => i[itemValueKey] === selectedValue);
			if (!findValueInItems.length) {
				selectedValue = undefined;
				currentValue = undefined;
				console.log('dd-280');
			}
			process = true;
		}

		// sometimes API brings object instead of array (dictionary). Convert to array in this case otherwise html render will fail
		if (!process && typeof items == 'object' && !Array.isArray(items)) {
			process = true;
		}

		// ITEMS WHERE DYNAMICALLY UPDATED AND DROPDOWN NEEDS RESET IF SELECTED VALUE DOESN'T MATCH NEW ITEMS ANYMORE
		let unprocessedPrevItemsLength = 0;
		let ddReset = false;
		if (prevItems.length) unprocessedPrevItemsLength = prevItems.length - forceDefault.length;
		if (
			!process &&
			!interacted &&
			selectedValue != undefined &&
			items.length &&
			items.length != unprocessedPrevItemsLength &&
			items.filter((i) => i[itemValueKey] == selectedValue).length == 0 &&
			forceDefault.filter((i) => i[itemValueKey] == selectedValue).length == 0
		) {
			console.log('dd 300');
			selectedValue = undefined;
			process = true;
			ddReset = true;
		}

		// SELECTED VALUE UPDATE AUTOMATICALLY - IF BLANK - RESELECT FIRST WHEN POSSIBLE
		if (!interacted && !selectedValue && !placeholder && !forceDefault.length && prevItems.length == items.length && items.length && items[0][itemValueKey] !== selectedValue) {
			console.log('dd new update logic, monitor');
			selectedValue = items[0][itemValueKey];
			process = true;
			ddReset = true;
		}

		if (process && ref && iteration < 500) {
			console.log(`dd-init`);
			if (selectedValue !== undefined) {
				currentValue = selectedValue;
			}

			if (selectedItem != undefined) {
				deselectedItem = selectedItem;
			}

			items = items && Object.values(items).length > 0 ? Object.values(items) : [];
			isArray = Array.isArray(items);

			/* Read custom items contructor string and change variable/keys to match the items object */
			if (itemsConstructor != '') {
				let icArr = itemsConstructor.split(',');
				for (let c of icArr) {
					let cRepl = c.split(':')[1];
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
					}
				}
			}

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

			// if (!interacted && !process && prevItems.length && items.length && prevItems.length != items.length) {
			// 	debugger;
			// }
			// IF NOT PLACEHOLDER SELECT FIRST ITEM IF SELECTION IS NULL
			if (preselectItem !== false && selectedValue == undefined && placeholder == '' && items.length > 0) {
				selectedValue = preselectItem !== false && preselectItem > 0 && items[preselectItem] ? items[preselectItem][itemValueKey] : items[0][itemValueKey];
			}

			// RESET SELECTEDINDEX IF DROPDOWN ITEMS WHERE CHANGED FROM OTHER FUNCTION
			// debugger;
			// if (!interacted && items[0] && selectedValue != undefined && selectedValue != '-1' && selectedValue !== '' && prevItems.length > 0 && prevItems.length != items.length) {
			// 	selectedValue = items[0][itemValueKey];
			// }

			// IF SELECTED IN ARRAY OF ITEMS
			let findItemInList;
			if (isArray) {
				let sItem = items.findIndex((i) => {
					if (selectedValue != undefined) {
						if (i[itemValueKey] == selectedValue) {
							return true;
						}
					} else {
						if (i['selected']) {
							return true;
						}
					}
				});

				selectedIndex = sItem;

				findItemInList = sItem;

				if (findItemInList > -1) {
					if (selectedItem == undefined) {
						if (hideSelectedFromList) {
							delete items[findItemInList]['selected'];
						}
						let itmVal = items[findItemInList][itemValueKey];
						selectedValue = itmVal;
					}
				}
			}

			selectedItem = items[findItemInList] || undefined;

			if (placeholder != '' && forceDefault.length > 0) {
				for (let i in items) {
					if (items[i][itemTextKey] == placeholder && items[i][itemValueKey] != selectedValue) {
						if (selectedItem == null) {
							items[i]['hidden'] = true;
						} else {
							delete items[i]['hidden'];
						}
						break;
					}
				}
				// Prevent selection of item with same name as placeholder (used for sequential cases)
				if (selectedItem != undefined && selectedItem[itemTextKey] == placeholder) {
					selectedValue = undefined;
				}
			}

			if (required && (selectedValue == undefined || selectedValue == '0')) {
				if (forceDefault.length > 0) {
					let hasValueof0 = (forceDefault[0][itemValueKey] === '0' && selectedValue === '0') || (forceDefault[0][itemValueKey] === 0 && selectedValue === 0) ? true : false;
					pass = hasValueof0;
				} else if (items && items[0] && (items[0][itemValueKey] === 0 || items[0][itemValueKey] === '0')) {
					pass = true;
				} else {
					pass = false;
				}
			} else {
				pass = true;
				error = false;

				if (ref != null && ref.classList.contains('error')) {
					ref.classList.remove('error');
				}
			}

			if (deselectedItem != undefined && sharedItemsObj[deselectedItem[itemValueKey]] != undefined) {
				delete sharedItemsObj[deselectedItem[itemValueKey]];
			}

			if (pass && sequential == sharedItemsGroup && sharedItemsObj[selectedValue] == undefined) {
				if (sharedItems != undefined && selectedValue != undefined) {
					sharedItemsObj[selectedValue] = selectedValue;
				}
			}

			/* TIMEOUT TO PREVENT TIMING ISSUE WHEN DATA BINDED FROM A FUNCTION DEPENDED ON ANOTHER DROPDOWN SELECTED VALUE (example getting states from country dd) */
			if (selectedValue == undefined && !selectedItem) dispatchSelect = false;
			if (!dispatchSelect && selectedValue != undefined && selectedValue !== '' && (!mountRun || (mountRun && allowInitialRun))) dispatchSelect = true;
			if (selectedValue != undefined && selectedValue !== '' && mountRun && !allowInitialRun) dispatchSelect = false;

			if (!allowInitialRun && !interacted) dispatchSelect = false;

			if (ddReset) dispatchSelect = true;

			if (dispatchSelect && (selectedValue != undefined || currentValue != undefined || selectedItem)) {
				clearTimeout(dispatchTmr);
				dispatchTmr = setTimeout(() => {
					// CONFIRM A SELECTION
					if (selectedValue && selectedItem) {
						console.log('dd_select');
						prevSelectedValue = selectedValue;
						// ONLY DISPATCH SELECT IF ITEM SELECTED ACTUALLY EXISTS, OTHER IT WILL GO INTO INFINITE LOOP!
						dispatch('select');
					}

					// reinit google places logic
					if (addressAutocomplete.addressInputID && initPlaces) {
						handleAutocomplete(null);
						initPlaces(addressAutocomplete.addressInputID, handleAutocomplete, selectedValue as string);
					}
				}, 10);
			}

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

			if (createSelectedValueArray && selectedValue != undefined) {
				if (typeof selectedValue == 'number' && selectedValue < 0) {
					selectedValueArray = []; // currently only data's values are allowed, not forceDefault or placeholder or "ANY"
				} else {
					selectedValueArray = [selectedValue];
				}
				prevValueArray = clone(selectedValueArray);
			}

			iteration += 1;
			// console.log('dd updated', iteration, selectedValue);
			// prevent hidden infinite loop
			if (iteration > 1000) {
				selectedValue = -999;
				currentValue = -999;
				selectedValueArray = [];
				prevValueArray = [];
			}

			// if (!selectedItem && !selectedValue && !placeholder && !forceDefault.length && items.length && preselectItem == 0) {
			// 	console.log('dd weird case');
			// 	selectedValue = items[0][itemValueKey];
			// }

			/* Save previous items to compare if different to reset selected value */
			prevItems = items;
			interacted = false;
		}
	}
	$: if (items && (items.length || accounts.length)) {
		loading = false;
	}

	let mBar = document.getElementById('mBar'),
		posTmr;
	$: if (open) {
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
		if ($device.mobile && mBar) {
			mBar.style.display = 'none';
		}
	} else {
		document.body.classList.remove('sheetOpen');
		if ($device.mobile && mBar) {
			mBar.style.display = '';
		}
		if (firstOpen) {
			document.removeEventListener('click', documentClick, true);
			document.removeEventListener('mousedown', clickOutsideComponent, true);
			document.removeEventListener('keydown', documentKeydown, true);
			document.removeEventListener('mousedown', scrollBarClick, true);
		}
	}

	const scrollBarClick = (event) => {
		if (event.target.classList.contains('scrollbar-thumb')) {
			scrollBarClicked = true;
		}
	};

	const clickOutsideComponent = (event) => {
		if (!event) return;
		let t = event.target;
		if (t && ref && t != ref && t.id != id && !event.target.closest('#' + id)) {
			open = false;
		}
	};

	/* document event to detect clicks outside element, will close context menu */
	const documentClick = (event) => {
		try {
			if (
				event.target &&
				ref &&
				((!scrollBarClicked && ref != event.target && !event.target.closest('#' + id)) ||
					(event.target.classList.contains('gs_cm_item') && !keepOpen) ||
					(event.target.closest('.gs_cm_item') && !keepOpen))
			) {
				setTimeout(() => {
					open = false;
					destroyScrollBar();

					errorHandler();
				}, 1);
			}
			// always set to false on any click
			scrollBarClicked = false;
		} catch (ex) {
			console.log(ex);
		}
	};

	const documentKeydown = (event) => {
		if (!ref) return;
		let _items = [],
			_visible = [],
			filteredItems = [];
		_items = ref.querySelectorAll('.gs_cm_item');
		if (_items.length > 0) {
			for (let i = 0; i < _items.length; i++) {
				if (!_items[i].classList.contains('dn-i')) {
					_visible.push(_items[i]);
				}
			}
		}
		_visible.forEach(function (item, index) {
			items.forEach((element) => {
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

	const scrollTo = (className) => {
		if (!ref) return;
		const scrollC = ref.querySelector('.scroll-content');
		if (scrollC && scrollBar) {
			const item = scrollC.querySelector(className);
			if (item) {
				scrollBar.scrollTo(0, item.offsetTop - (search ? 70 : 15), 0);
			}
		}
	};

	const createScrollBar = (node) => {
		if (items.length > 5 || (sharedItems != undefined && sharedItems.length > 5)) {
			if ($device.desktop || $device.tablet) {
				import('smooth-scrollbar').then((module) => {
					module.default.attachStyle();
					scrollBar = new module.default(node, { alwaysShowTracks: true });
					if (items.length > 8) {
						if (selectedValue != undefined && selectedValue != '') {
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

	onMount(async () => {
		mountRun = false;

		if (addressAutocomplete.addressInputID) {
			await import('../../services/misc/placesAutocomplete').then((res) => {
				initPlaces = res.default;
				initPlaces(addressAutocomplete.addressInputID, handleAutocomplete, selectedValue as string);
			});
		}
	});

	onDestroy(() => {
		// RESEARCH IF THIS SHOULD EXIST OR NOT?
		sharedItemsObj = [];
		if (destroyCleanupValue !== -999) {
			selectedValue = destroyCleanupValue;
			selectedValue2 = destroyCleanupValue;
			selectedValue3 = destroyCleanupValue;
			selectedValue4 = destroyCleanupValue;
			selectedValueArray = [];
		}

		if (initPlaces && window['google']) {
			let el_pc: any = document.querySelectorAll('.pac-container');
			el_pc.forEach((el) => {
				el.remove();
			});
		}
		// selectedValue = "";
		// selectedValue2 = "";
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

		if (required && (selectedValue == undefined || selectedValue == '-1' || selectedValue == '')) {
			if (forceDefault.length > 0) {
				let hasValueof0 = forceDefault[0][itemValueKey] == '0' && selectedValue == '0' ? false : true;
				error = hasValueof0;
			} else {
				error = true;
			}
		} else {
			error = false;
		}
	};

	function ddAnimate(node) {
		let type = $device.mobile ? fly(node, { y: 200, duration: 600, easing: expoOut, opacity: 1 }) : fade(node, { duration: 250, easing: expoOut });
		return type;
	}

	function ddClickOpen(target) {
		isMouseClick = false;
		if (!$device.desktop) {
			open = ref.contains(target) ? !open : false;
		}
		// if (search) searchString = ''; // resetting search value
	}

	function onFocus(event) {
		if ($device.desktop && !isMouseClick && !open) {
			open = true;
		}
	}

	function onMouseDown(target) {
		isMouseClick = true;
		if ($device.desktop) {
			open = ref.contains(target) ? !open : false;
		}
	}

	// const resetListPosition = () => {
	// 	dd &&
	// 		setTimeout(() => {
	// 			let context = dd,
	// 				contextPosition = context.getBoundingClientRect();
	// 			// top to bottom resize
	// 			if (window.innerHeight > contextPosition.bottom && contextPosition.top < ref.getBoundingClientRect().bottom) {
	// 				let topPosition = window.innerHeight - contextPosition.bottom;
	// 				context.style.top = parseInt(context.style.top) + topPosition + 'px';
	// 			}
	// 		}, 50);
	// };
	// $: if ($viewportSize) {
	// 	resetListPosition();
	// }
</script>

<div class="bbDD d-flex flex-column {className != '' ? ' ' + className : ''}" style={style ? style : undefined}>
	{#if label != ''}
		<Label text={label} {tip} />
	{/if}
	<div
		{id}
		data-dropdown
		tabindex="-1"
		bind:this={ref}
		class="bbDropDown d-flex flex-row {componentClass != '' ? ' ' + componentClass : ''} {size} {flags ? 'flags' : ''}"
		class:disabled={disabled != undefined && disabled != false}
		class:active={open}
		class:bordered={accounts.length > 0 || search}
		class:error
		aria-required={required}
		aria-selected={pass ? true : false}
		data-selected={selectedValue}
		data-sequential={sequential != '' ? sequential : undefined}
		aria-disabled={disabled || undefined}
		on:click|self={({ target }) => {
			ddClickOpen(target);
		}}
		on:keyup
		on:focus={onFocus}
		on:mousedown|self={({ target }) => {
			onMouseDown(target);
		}}
		{...$$restProps}>
		{#if selectedItem}
			<span
				class="d-flex gap-2 flex-row jc-s ai-c ps-3 pe-5 c-p {elementClass}"
				style={height ? 'height:' + height + 'px' : undefined}
				on:click={({ target }) => {
					ddClickOpen(target);
				}}
				on:mousedown|self={({ target }) => {
					onMouseDown(target);
				}}>
				{#if accounts.length > 0 && selectedIndex != undefined}
					<SvgIcon coinCode={accounts[selectedIndex].coins[0].coinCode} showCoinCode={false} />
				{/if}

				{#if coins}
					<span class="wfc nowrap d-flex ai-c"><SvgIcon showCoinCode={false} coinCode={selectedItem[itemValueKey]} /></span>
				{/if}
				{#if flags}
					<div class="fflag fflag-{selectedItem[itemValueKey].toUpperCase()} db" />
				{/if}
				{#if !minimal}
					{selectedItem[itemTextKey]}
				{/if}
				{#if flags && codes && selectedItem['phoneCode']}
					<span class="muted-light">+{selectedItem['phoneCode']}</span>
				{/if}

				{#if accounts.length > 0 && selectedIndex != undefined && accounts[selectedIndex].coins[0] && accounts[selectedIndex].coins[0].balanceFiat != undefined}
					<div class="bDD_i_r d-flex flex-column ms-auto ai-e jc-c">
						<span class="text-muted fs90 t-6 lh-1">
							{FormatString.Currency(accounts[selectedIndex].coins[0].balanceFiat)}
						</span>
						<span class="text-muted fs80 lh-1 mt-1">
							<span
								>{accounts[selectedIndex].coins[0].balanceCoin}
								{accounts[selectedIndex].coins[0].coinCode}</span>
						</span>
					</div>
				{/if}

				<span class="p-a l-r z10 pe-3 text-default">
					<SvgIcon icon={open ? 'arrow-up' : 'arrow-down'} size={16} />
				</span>
			</span>
		{:else}
			<span
				class="{elementClass} d-flex flex-row ai-c p-r ps-3 pe-5 c-p"
				class:t-i={placeholder != ''}
				class:text-muted={placeholder != ''}
				style={height ? 'height:' + height + 'px' : undefined}
				on:click|self={({ target }) => {
					ddClickOpen(target);
				}}
				on:keyup
				on:mousedown|self={({ target }) => {
					onMouseDown(target);
				}}>
				{items.length > 0 ? (placeholder != '' ? placeholder : '') : placeholder != '' ? placeholder : ''}

				<span class="p-a l-r z10 pe-3 text-default">
					<SvgIcon icon={open ? 'arrow-up' : 'arrow-down'} size={16} />
				</span>
			</span>
		{/if}
		{#if open}
			<div class="gs_cmw d-flex flex-column wfc" class:search={search && items.length > 10} bind:this={dd} in:ddAnimate>
				{#if loading}
					<SpinLoader delay={false} className="AlignCenter my-2" />
				{:else}
					{#if search && items.length > 5}
						<div class="p-3">
							<Search element={id} autoFocus={$device.desktop} size="" child="gs_cm_item" className="" />
						</div>
					{/if}
					<div class="gs_cmw_i w100 h100 c-p py-2" class:p0={accounts.length > 0 || search} use:createScrollBar>
						{#each items as item, i}
							<span
								class="gs_cm_item wfc minW100 d-flex px-3 py-2 lh-sm {!itemAddonText && itemAddonSubText ? 'flex-column' : 'gap-2 flex-row jc-s ai-c'} "
								class:active={selectedValue == item[itemValueKey]}
								class:dn-i={(hideSelectedFromList && selectedItem == item) || item.hidden || (sharedItemsObj && sharedItemsObj[item[itemValueKey]] != undefined)}
								class:hover={hoverItem == item}
								value={item[itemValueKey]}
								on:click={() => handleItemClick(item[itemValueKey])}
								on:click={item['click'] || undefined}>
								{#if flags}
									<div class="fflag fflag-{item[itemValueKey].toUpperCase()} db me-2" />
								{/if}
								{#if coins}
									<span class="wfc nowrap d-flex ai-c"><SvgIcon showCoinCode={false} coinCode={item[itemValueKey]} /></span>
								{/if}

								{#if accounts.length > 0 && accounts[i]}
									<span class="d-flex flex-column gap-1">
										<span class="d-flex flex-row gap-2 ai-c">
											{item[itemTextKey]}
											{#if accounts[i].isBB}
												<span class="d-flex flex-row gap-0 fs70 ai-c">
													<SvgIcon icon="bolt" size={11} className="bba-primary bbCoinBolt" />BB
												</span>
											{/if}
											<span class="dn-i">{item[itemValue2Key]}</span>
										</span>
										{#if accounts[i].coins[0] && accounts[i].coins[0].balanceFiat != undefined}
											<div class="d-flex flex-row gap-2 ai-c">
												<span class="text-muted fs90 t-6">
													{FormatString.Currency(accounts[i].coins[0].balanceFiat)}
												</span>
												<span class="text-muted fs100">
													<SvgIcon fiatAmountHide size={16} coinCode={accounts[i].coins[0].coinCode} coinAmount={accounts[i].coins[0].balanceCoin} />
												</span>
											</div>
										{/if}
									</span>
								{:else}
									<!-- GENERAL ITEM DISPLAY -->
									<span class="wfc text-break" class:nowrap={!$device.mobile}>
										{item[itemTextKey]}
									</span>
								{/if}

								{#if flags && codes && item['phoneCode']}
									<span class="muted-light ms-2">+{item['phoneCode']}</span>
								{/if}

								<!-- ADDON -->
								{#if (itemAddonText && item[itemAddonText]) || (itemAddonSubText && item[itemAddonSubText])}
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
								{/if}
							</span>
						{/each}
					</div>
					<!-- AWAIT CAUSING INFINITE LOOP!!!-->
					<!-- {#await wait(accounts.length > 100 || items.length > 300 ? 700 : 10)}
						<SpinLoader delay={false} className="AlignCenter my-2" />
					{:then a}
					{/await} -->
				{/if}
			</div>
		{/if}
	</div>
	{#if allowProgrammaticUpdate}
		<input hidden id="{id}_i" bind:value={ref_i_selectedValue} readonly on:input={handleRefiInput} />
	{/if}
</div>

<svelte:head>
	{#if flags}
		<link rel="stylesheet" href="{src}/assets/content/flags/flags.css" />
	{/if}
</svelte:head>

<style>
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
		z-index: 5;
		font-size: 14px;
		line-height: 23px;
		height: 45px;
		user-select: none;
	}

	:global(.bbDropDown.xl > span) {
		height: 50px;
	}
	:global(.bbDropDown.sm > span) {
		height: 38px;
		padding-top: 5px;
		padding-bottom: 5px;
	}
	:global(.bbDropDown.xs > span) {
		height: 35px;
	}
	:global(.bbDropDown.tiny > span) {
		height: 38px;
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
		z-index: 99;
		border-radius: 5px;
	}
	.gs_cmw.search {
		padding-top: 0px;
	}
	.gs_cm_item.active {
		color: var(--bba-primary) !important;
		font-weight: 600 !important;
	}

	/* bordered style // accounts example */
	.bbDropDown.bordered .gs_cmw {
		padding: 0;
	}
	.bbDropDown.bordered .gs_cm_item {
		border-bottom: 1px solid var(--border-color);
	}
	.bbDropDown.bordered .gs_cm_item:first-of-type {
		border-top: 1px solid var(--border-color);
	}
	.bbDropDown.bordered .gs_cm_item:last-of-type {
		border-bottom: none;
	}

	.fflag {
		width: 24px;
		height: 16px;
		min-width: 24px;
	}

	/* MOBILE ONLY */
	@media only screen and (max-width: 767px) {
	}

	/* DESKTOP ONLY */
	@media only screen and (min-width: 992px) {
		.gs_cm_item:hover {
			font-weight: 600;
		}

		.bbDropDown.bordered .gs_cm_item:hover {
			background: var(--bg-whitesmoke);
		}
	}
</style>
