<svelte:options immutable={false} accessors={true} />

<!--
  BBA Dropdown
  Developer: Nejc Fleimisch Bezlaj
  Example of use:
  Case 1:
  <Dropdown id="appType" name="toType" label="To Account Type" bind:selectedValue={toType} addHiddenControl items={[
    {text: "Any", value: "0", selected: true},
    {text: "Gift Cards", value: "1" },
    {text: "Account", value: "2" },
    {text: "Profile", value: "3" }
  ]} />
  Case 2:
  <Dropdown id="appTo" name="appTo" label="To Account" addHiddenControl items={toAccountsList}"/>
  Case 3 & 4:
  <Dropdown id="appFrom" name="appFrom" label="From Account" addHiddenControl items={data.accounts} forceDefault={[{name: "Any", id: "0"}]} itemsConstructor="text:name,value:id"/>
  <Dropdown id="appTriggerUser" name="appTriggerUser" label="Trigger By" addHiddenControl items={data.users} placeholder="Select User" forceDefault={[{name: "Any", id: "0"}]} itemsConstructor="text:name,value:id"/>
-->
<script context="module">
    let sharedItemsGroup = undefined;
    let sharedItemsObj = [];
</script>

<script lang="ts">
    import { fade, fly } from 'svelte/transition';
    import { expoOut } from 'svelte/easing';
    import { getContext, onMount } from 'svelte';
    import { onDestroy, beforeUpdate, afterUpdate } from 'svelte';
    import { createEventDispatcher } from 'svelte';
    import { device, arraysEqual } from '../../services/utilities/general';
    import { Search, SvgIcon } from '../../services/elements';
    import { FormatString } from '../../services/utilities/format';

    const dispatch = createEventDispatcher();
    let randomN = Math.floor(Math.random() * 10000);

    /* Element options */
    //export let items = [];
    export let items = [];
    export let forceDefault = []; // insert item on first position by adding forceDefault={[{name: "User", id: "0"}, {name: "User2", id: "1"}]}
    export let itemsConstructor: string = ''; // adjust keys of response array keys if not matching the element construct
    export let keepOpen = false; // if true it will keep context menu open when item is clicked
    export let id = 'bbDD-' + randomN;
    //export let name = "bbDD-" + randomN;
    export const selected = false;
    //export let addHiddenControl = false; // add a hidden control "input" that is used to serialize name and value in a string for server processing!
    export let required = undefined;
    export let label = '';
    export let className: string = '';
    export let componentClass: string = '';
    export let elementClass: string = '';
    export let disabled = undefined;
    export let hideSelectedFromList = false;
    export let sequential = '';
    export let size: string = ''; //lg, xl
    export let style: string = ''; // inline css style attribute applied to bbDD parent element
    /* End element options */
    export let selectedValue: string | number = undefined;
    export let selectedValue2: string | number = undefined; // alternative value, example phone area code in countries/flags case
    export let placeholder: string = '';

    export let allowInitialRun = false; //

    export let flags = undefined; // will render flag icons in dropdown
    export let codes = undefined; // must pass code object with array of items
    export let minimal = false;

    export let coins = undefined; // will render asset type (coins) icon
    // export let availableAssets = [];
    export let accounts = [];

    export const value: string | number = '';
    export const onclick: object = {};

    export let ref = null; /** Obtain a reference to the button HTML element */
    export let open = false;
    export let search = false;

    export let addressAutocomplete = {
        addressInputID: '',
        postcodeInputID: '',
        stateSelectID: '',
        cityInputID: '',
    };
    let initPlaces = undefined;

    if (disabled) required = false;

    /* variables used in items/options loop */
    let itemTextKey = 'text';
    let itemValueKey = 'value';

    let prevItems = [];

    let sharedItems = undefined;
    let parentItemsConstructor: string = '';
    /* items data constructor if server object has different keys that don't match Dropdown element */

    let selectedItem = undefined;
    let selectedIndex = undefined;
    let isArray = false;

    let error = false;
    let pass = required != undefined ? !required : true;
    let searchString = '';
    let dd = null; // dropdown ref for getting all text from dropdown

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

    let deselectedItem = undefined;
    let currentValue: string | number = undefined;

    let dispatchTmr;
    let newItemsObj = [];

    let body = document.body;

    let mountRun = true;
    onMount(async () => {
        mountRun = false;

        if (addressAutocomplete.addressInputID) {
            await import('../../services/misc/placesAutocomplete').then((res) => {
                initPlaces = res.default;
                initPlaces(
                    addressAutocomplete.addressInputID,
                    handleAutocomplete,
                    selectedValue as string
                );
            });
        }
    });

    const handleAutocomplete = async (placesData) => {
        let address_input = window['address_input']
            ? window['address_input']
            : document.getElementById(addressAutocomplete.addressInputID);
        let postcodeInputID = window['postcodeInputID']
            ? window['postcodeInputID']
            : document.getElementById(addressAutocomplete.postcodeInputID);
        let stateSelectID = window['stateSelectID']
            ? window['stateSelectID']
            : document.getElementById(addressAutocomplete.stateSelectID);
        let cityInputID = window['cityInputID']
            ? window['cityInputID']
            : document.getElementById(addressAutocomplete.cityInputID);

        if (!placesData) {
            placesData = { address: {} };
            placesData.address.address1 = '';
            placesData.address.postcode = '';
            placesData.address.state = '';
            placesData.address.city = '';
        }

        let change = new Event('input');
        if (address_input) address_input.value = placesData.address.address1;
        if (postcodeInputID) postcodeInputID.value = placesData.address.postcode;
        if (stateSelectID) stateSelectID.dataset.selected = placesData.address.state;
        if (stateSelectID.refreshValue) {
            stateSelectID.refreshValue();
        }

        if (cityInputID) cityInputID.value = placesData.address.city;

        address_input.dispatchEvent(change);
        setTimeout(() => {
            let pc: any = document.querySelector('.pac-container');
            address_input.blur();
            if (pc) pc.classList.add('dn-i');
        }, 10);
        postcodeInputID.dispatchEvent(change);
        cityInputID.dispatchEvent(change);

        console.log(placesData);
    };

    const processForceDefault = () => {
        if (forceDefault.length == 1) {
            if (
                !Object.values(items).find((r) => r[itemValueKey] == forceDefault[0][itemValueKey])
            ) {
                items.unshift(forceDefault[0]);
                if (selectedValue == undefined && placeholder == '')
                    selectedValue = forceDefault[0][itemValueKey];
            } else if (
                items.length > 0 &&
                items[0][itemValueKey] != 0 &&
                forceDefault[0][itemValueKey] == 0
            ) {
                //prevents value 0 problem if one of items carries value 0 and is not in first place (assuming that's a bug for now)
                items.unshift(forceDefault[0]);
                if (selectedValue == undefined && placeholder == '')
                    selectedValue = forceDefault[0][itemValueKey];
            }
        } else if (forceDefault.length > 1) {
            for (let f of forceDefault) {
                if (!Object.values(items).find((r) => r[itemValueKey] == f[itemValueKey])) {
                    items.unshift(f);
                    if (selectedValue == undefined && placeholder == '')
                        selectedValue = f[itemValueKey];
                }
            }
        }
    };

    $: {
        // add refreshValue function to ref element for programatically changing selected value // example in google place autofill of state dropdown
        if (ref && !ref.refreshValue) {
            ref.refreshValue = () => {
                selectedValue = ref.dataset.selected;
            };
        }

        if (
            (items.length == 0 && accounts.length > 0) ||
            (items.length > 0 &&
                accounts.length > 0 &&
                (items.length != accounts.length || !arraysEqual(accounts, items)))
        ) {
            items = accounts;
            itemTextKey = 'name';
            itemValueKey = 'id';
        }

        //console.log("dd run");
        let process = true;
        let dispatchSelect = true;

        if (currentValue != undefined && currentValue == selectedValue && selectedItem) {
            process = false;
        }

        // if (!currentValue && !selectedValue && !selectedItem) {
        //     process = false;
        // }

        // prevents infinite loop when data object reloaded and binded selectedValue could go into loop, debug later example function reloadRecipients
        if (currentValue && selectedValue == undefined && !selectedItem) {
            selectedValue = currentValue;
            // console.log("dd current value update");
        }

        /* RESET Dropdown if prevItems exists and not match new items - means dropdown data was changed */
        if (
            forceDefault.length == 0 &&
            prevItems &&
            prevItems.length > 0 &&
            items &&
            items.length > 0 &&
            (prevItems.length != items.length || !arraysEqual(prevItems, items))
        ) {
            process = true;
            selectedValue = '';
        }

        // sometimes API brings object instead of array (dictionary). Convert to array in this case otherwise html render will fail
        if (!process && typeof items == 'object' && !Array.isArray(items)) {
            process = true;
        }

        if (process) {
            //console.log("dd run");
            if (selectedValue || selectedValue == 0) {
                currentValue = selectedValue;
            }

            if (selectedItem != undefined) {
                deselectedItem = selectedItem;
            }
            if (sharedItems != undefined && sharedItems != undefined) {
                items = sharedItems;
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
                    }
                }
            }

            /* consturct object if array of not objects */
            if (items.length > 0 && !items[0][itemTextKey]) {
                if (newItemsObj.length == 0) {
                    for (let i of items) {
                        newItemsObj.push({ text: i, value: i });
                    }
                    // console.log(newItemsObj);
                }
                items = newItemsObj;
            }

            if (items.length > 0) {
                processForceDefault();
            }

            // IF NOT PLACEHOLDER SELECT FIRST ITEM IF SELECTION IS NULL
            if (selectedValue == undefined && placeholder == '' && items.length > 0) {
                selectedValue = items[0][itemValueKey];
            }

            // IF SELECTED IN ARRAY OF ITEMS
            let findItemInList;
            if (isArray) {
                let sItem = items.findIndex((i) => {
                    if (
                        selectedValue != undefined &&
                        selectedValue != '-1' &&
                        selectedValue != ''
                    ) {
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

            // RESET SELECTEDINDEX IF DROPDOWN ITEMS WHERE CHANGED FROM OTHER FUNCTION
            if (
                items[0] &&
                selectedValue != undefined &&
                selectedValue != '-1' &&
                selectedValue != '' &&
                prevItems.length > 0 &&
                prevItems.length != items.length
            ) {
                selectedValue = items[0][itemValueKey];
            }

            selectedItem = items[findItemInList] || undefined;

            if (placeholder != '' && forceDefault.length > 0) {
                for (let i in items) {
                    if (
                        items[i][itemTextKey] == placeholder &&
                        items[i][itemValueKey] != selectedValue
                    ) {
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

            if (
                required &&
                (selectedValue == undefined || selectedValue == '-1' || selectedValue == '')
            ) {
                if (forceDefault.length > 0) {
                    let hasValueof0 =
                        forceDefault[0][itemValueKey] == '0' && selectedValue == '0' ? true : false;
                    pass = hasValueof0;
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

            if (
                deselectedItem != undefined &&
                sharedItemsObj[deselectedItem[itemValueKey]] != undefined
            ) {
                delete sharedItemsObj[deselectedItem[itemValueKey]];
            }

            if (
                pass &&
                sequential == sharedItemsGroup &&
                sharedItemsObj[selectedValue] == undefined
            ) {
                if (
                    sharedItems != undefined &&
                    selectedValue != undefined &&
                    selectedValue != '-1' &&
                    selectedValue != ''
                ) {
                    sharedItemsObj[selectedValue] = selectedValue;
                }
            }

            /* TIMEOUT TO PREVENT TIMING ISSUE WHEN DATA BINDED FROM A FUNCTION DEPENDED ON ANOTHER DROPDOWN SELECTED VALUE (example getting states from country dd) */
            // if (id =="invoiceRecipient") {
            //     debugger
            // }
            if (selectedValue == undefined && !selectedItem) dispatchSelect = false;
            if (
                !dispatchSelect &&
                selectedValue != undefined &&
                selectedValue != '-1' &&
                selectedValue != '' &&
                (!mountRun || (mountRun && allowInitialRun))
            )
                dispatchSelect = true;
            if (
                selectedValue != undefined &&
                selectedValue != '-1' &&
                selectedValue != '' &&
                mountRun &&
                !allowInitialRun
            )
                dispatchSelect = false;

            if (
                dispatchSelect &&
                ((selectedValue != undefined && selectedValue != '-1' && selectedValue != '') ||
                    (currentValue != undefined && currentValue != '-1' && currentValue != '') ||
                    selectedItem)
            ) {
                clearTimeout(dispatchTmr);
                dispatchTmr = setTimeout(() => {
                    // CONFIRM A SELECTION
                    dispatch('select');

                    // reinit google places logic
                    if (addressAutocomplete.addressInputID && initPlaces) {
                        handleAutocomplete(null);
                        initPlaces(
                            addressAutocomplete.addressInputID,
                            handleAutocomplete,
                            selectedValue as string
                        );
                    }
                }, 10);
            }

            // selectedValue2 Alternative Value
            if (flags && selectedItem && selectedItem['phoneCode']) {
                selectedValue2 = '+' + selectedItem['phoneCode'];
            }
            /* Save previous items to compare if different to reset selected value */
            prevItems = items;
        }
    }

    let mBar = document.getElementById('mBar');
    let firstOpen = false;
    //let searchBar;
    $: if (open) {
        processForceDefault();

        document.addEventListener('click', documentClick, true);
        document.addEventListener('keydown', documentKeydown, true);

        firstOpen = true;
        if (search) {
            setTimeout(() => {
                //searchBar.focus({preventScroll: true});
            }, 400);
        }
        if (body) {
            body.classList.add('sheetOpen');
        }
        if ($device.mobile && mBar) {
            mBar.style.display = 'none';
        }
    } else {
        if (body) {
            body.classList.remove('sheetOpen');
        }
        if ($device.mobile && mBar) {
            mBar.style.display = '';
        }
        if (firstOpen) {
            document.removeEventListener('click', documentClick, true);
            document.removeEventListener('keydown', documentKeydown, true);
        }
    }
    /* document event to detect clicks outside element, will close context menu */
    const documentClick = (event) => {
        try {
            if (
                event.target &&
                ref &&
                ((ref != event.target && !event.target.closest('#' + id)) ||
                    (event.target.classList.contains('gs_cm_item') && !keepOpen) ||
                    (event.target.closest('.gs_cm_item') && !keepOpen))
            ) {
                setTimeout(() => {
                    open = false;
                    destroyScrollBar();

                    errorHandler();
                }, 50);
            }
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
                if (item.getAttribute('value') == element.id) {
                    filteredItems.push(element);
                }
            });
        });

        if (!search || items.length < 5) {
            filteredItems = items;
        }
        // Enter key
        if (event.key == 'Enter') {
            event.preventDefault();
            if (selectedItem) {
                open = false;
                destroyScrollBar();
                dispatch('select');
            }
        }
        // Escape key
        if (event.key == 'Escape') {
            event.preventDefault();
            open = false;
            destroyScrollBar();
            selectedItem = undefined;
            selectedValue = undefined;
        }
        // Up key
        if (event.key == 'ArrowUp') {
            event.preventDefault();
            if (!selectedItem) {
                selectedItem = filteredItems[0];
            } else {
                let prevItem = filteredItems.findIndex((i) => i == selectedItem) - 1;
                if (prevItem >= 0) {
                    selectedItem = filteredItems[prevItem];
                }
            }
        }
        // Down key
        if (event.key == 'ArrowDown') {
            event.preventDefault();
            if (!selectedItem) {
                selectedItem = filteredItems[0];
            } else {
                let nextItem = filteredItems.findIndex((i) => i == selectedItem) + 1;
                if (nextItem < filteredItems.length) {
                    selectedItem = filteredItems[nextItem];
                }
            }
        }
    };

    var scrollBar = undefined;
    const createScrollBar = (node) => {
        if (items.length > 5 || (sharedItems != undefined && sharedItems.length > 5)) {
            if ($device.desktop) {
                import('smooth-scrollbar').then((module) => {
                    module.default.attachStyle();
                    scrollBar = new module.default(node, { alwaysShowTracks: true });
                    if (items.length > 8) {
                        if (
                            selectedValue != undefined &&
                            selectedValue != '-1' &&
                            selectedValue != ''
                        ) {
                            let scrollC = ref.querySelector('.scroll-content');
                            let activeItem = scrollC.querySelector('.active');
                            if (
                                activeItem &&
                                !scrollC.querySelector('.gs_cm_item').classList.contains('active')
                            ) {
                                scrollBar.scrollTo(0, activeItem.offsetTop, 0);
                            }
                        }
                    }
                });
            }
        }
    };
    const destroyScrollBar = () => {
        if (scrollBar != undefined) {
            scrollBar.constructor.detachStyle();
            scrollBar.destroy();
            scrollBar = undefined;
        }
    };

    function ddClickOpen(target) {
        open = ref.contains(target) ? !open : false;
        if (search) searchString = ''; // resetting search value
    }

    onDestroy(() => {
        // RESEARCH IF THIS SHOULD EXIST OR NOT?
        sharedItemsObj = [];
        // selectedValue = "";
        // selectedValue2 = "";
    });

    // checks on cycle update if component was in error state (cases where binded to data object updates it runs a new cycle on all binded components)
    let hadErrorState = false;
    beforeUpdate(() => {
        if (ref && ref.classList.contains('error')) {
            hadErrorState = true;
        }
    });
    afterUpdate(() => {
        if (mountRun) mountRun = false;
        if (hadErrorState) {
            errorHandler();
            hadErrorState = false;
        }
    });

    const errorHandler = () => {
        if (
            required &&
            (selectedValue == undefined || selectedValue == '-1' || selectedValue == '')
        ) {
            if (forceDefault.length > 0) {
                let hasValueof0 =
                    forceDefault[0][itemValueKey] == '0' && selectedValue == '0' ? false : true;
                error = hasValueof0;
            } else {
                error = true;
            }
        } else {
            error = false;
        }
    };

    function ddAnimate(node, params) {
        let type = $device.mobile
            ? fly(node, { y: 200, duration: 600, easing: expoOut, opacity: 1 })
            : fade(node, { duration: 250, easing: expoOut });
        return type;
    }
</script>

<div class="bbDD{className != '' ? ' ' + className : ''}" style={style ? style : undefined}>
    {#if label != ''}
        <span class="form-label">{label}</span>
    {/if}
    <div
        {id}
        data-dropdown
        bind:this={ref}
        class="gsContextMenu{componentClass != '' ? ' ' + componentClass : ''} {size} {flags
            ? 'flags'
            : ''}"
        class:disabled={disabled != undefined && disabled != false}
        class:active={open}
        class:bordered={accounts.length > 0}
        class:error
        aria-required={required}
        aria-selected={pass}
        data-selected={selectedValue}
        data-sequential={sequential != '' ? sequential : undefined}
        aria-disabled={disabled || undefined}
        on:click|self={({ target }) => {
            ddClickOpen(target);
        }}
        {...$$restProps}>
        {#if selectedItem}
            <span
                class="d-flex gap-2 flex-row justify-content-start align-items-center {elementClass}"
                on:click={({ target }) => {
                    ddClickOpen(target);
                }}>
                {#if accounts.length > 0 && selectedIndex != undefined}
                    <SvgIcon
                        coinCode={accounts[selectedIndex].coins[0].coinCode}
                        showCoinCode={false} />
                {/if}

                {#if coins}
                    <span class="wfc nowrap"
                        ><SvgIcon
                            showCoinCode={false}
                            coinCode={selectedItem[itemValueKey]} /></span>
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
                    <div class="d-flex flex-column ms-auto align-items-end justify-content-center">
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
            </span>
        {:else}
            <span
                class="{elementClass} d-flex flex-row align-items-center"
                class:t-i={placeholder != ''}
                on:click|self={({ target }) => {
                    ddClickOpen(target);
                }}>
                {items.length > 0
                    ? placeholder != ''
                        ? placeholder
                        : ''
                    : placeholder != ''
                    ? placeholder
                    : ''}
            </span>
        {/if}
        {#if open}
            <div
                class="gs_cmw wfc"
                class:search={search && items.length > 10}
                bind:this={dd}
                in:ddAnimate
                use:createScrollBar>
                <!-- {#if availableAssets.length > 0}
      coins
      {/if} -->

                {#if search && items.length > 5}
                    <div class="p-3">
                        <Search element={id} autoFocus size="" child="gs_cm_item" className="" />
                    </div>
                {/if}

                {#each items as item, i}
                    <span
                        class="gs_cm_item wfc minw100 d-flex gap-2 flex-row justify-content-start align-items-center"
                        class:active={selectedItem == item}
                        class:dn-i={(hideSelectedFromList && selectedItem == item) ||
                            item.hidden ||
                            (sharedItemsObj && sharedItemsObj[item[itemValueKey]] != undefined)}
                        value={item[itemValueKey]}
                        on:click={() => (selectedValue = item[itemValueKey])}
                        on:click={item['click'] || undefined}>
                        {#if flags}
                            <div class="fflag fflag-{item[itemValueKey].toUpperCase()} db me-2" />
                        {/if}
                        {#if coins}
                            <span class="wfc nowrap"
                                ><SvgIcon
                                    showCoinCode={false}
                                    coinCode={item[itemValueKey]} /></span>
                        {/if}

                        {#if accounts.length > 0 && accounts[i]}
                            <span class="d-flex flex-column gap-1">
                                <span class="d-flex flex-row gap-2 align-items-center">
                                    {item[itemTextKey]}
                                    {#if accounts[i].isBB}
                                        <span class="d-flex flex-row gap-0 fs70 align-items-center">
                                            <SvgIcon
                                                icon="bolt"
                                                size={11}
                                                className="bba-primary bbCoinBolt" />BB
                                        </span>
                                    {/if}
                                </span>
                                {#if accounts[i].coins[0] && accounts[i].coins[0].balanceFiat != undefined}
                                    <div class="d-flex flex-row gap-2 align-items-center">
                                        <span class="text-muted fs90 t-6">
                                            {FormatString.Currency(
                                                accounts[i].coins[0].balanceFiat
                                            )}
                                        </span>
                                        <span class="text-muted fs100">
                                            <SvgIcon
                                                fiatAmountHide
                                                size={16}
                                                coinCode={accounts[i].coins[0].coinCode}
                                                coinAmount={accounts[i].coins[0].balanceCoin} />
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
                    </span>
                {/each}
            </div>
        {/if}
    </div>
    <!-- {#if addHiddenControl}
  <input hidden id="{id}" name="{name}" bind:value="{selectedValue}" disabled={disabled != null}>
  {/if} -->
</div>

<svelte:head>
    {#if flags}
        <link rel="stylesheet" href="/ui/public/content/flags/flags.css" />
    {/if}
</svelte:head>

<style>
    .gs_cmw.search {
        padding-top: 0px;
    }
    .bbDD {
        width: 100%;
    }
    .gsContextMenu[data-dropdown] .gs_cmw {
        min-width: 100% !important;
    }
    .gsContextMenu[data-dropdown].bordered .gs_cmw {
        padding: 0;
    }
    .gsContextMenu[data-dropdown].bordered .gs_cm_item {
        border-bottom: 1px solid var(--border-color);
    }
    .gsContextMenu[data-dropdown].bordered .gs_cm_item:first-of-type {
        border-top: 1px solid var(--border-color);
    }
    .gsContextMenu[data-dropdown].bordered .gs_cm_item:last-of-type {
        border-bottom: none;
    }
    :global(.gsContextMenu.sm[data-dropdown] > span) {
        height: 38px;
        padding-top: 5px;
        padding-bottom: 5px;
    }
    .search_item {
        display: block;
        position: absolute;
        top: 0;
        left: 0;
        z-index: 5;
        width: 100%;
        clear: both;
    }
    :global(.scroll-content .search_item) {
        top: -50px !important;
    }

    .fflag {
        width: 24px;
        height: 16px;
        min-width: 24px;
    }
    .gs_cmw .fflag {
        width: 24px;
        height: 16px;
    }

    :global(.gsContextMenu.xs[data-dropdown] > span) {
        height: 35px;
    }

    @media only screen and (max-width: 767px) {
        .gs_cmw {
            opacity: 1 !important;
        }
    }
</style>
