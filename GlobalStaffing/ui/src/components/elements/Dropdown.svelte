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

<script lang="ts">
    import { fade } from 'svelte/transition';
    import {cubicInOut} from 'svelte/easing';
        
    /* Element options */
    export let items = [];
    export let forceDefault = []; // insert item on first position by adding forceDefault={[{name: "User", id: "0"}, {name: "User2", id: "1"}]} 
    export let itemsConstructor : string = ""; // adjust keys of response array keys if not matching the element construct
    export let keepOpen = false; // if true it will keep context menu open when item is clicked
    let randomN = Math.random().toString(36);
    export let id = "bbDD-" + randomN;
    export let name = "bbDD-" + randomN;
    export const selected = false;
    export let addHiddenControl = false; // add a hidden control "input" that is used to serialize name and value in a string for server processing!
    export let label = "";
    export let className : string = "";
    export let placeholder : string = "";
    export let disabled = null;
    export let hideSelectedFromList = undefined;
    /* End element options */

    export let selectedValue = "";
    let vID = "v-" + id;
    export let selectedIndex = -1;

    export const text : string = "";
	export const value : string|number = "";
    export const click : object = {};

    export let ref = null; /** Obtain a reference to the button HTML element */
    export let open = false;

    /* variables used in items/options loop */
    let itemTextKey = "text"
    let itemValueKey = "value";

    let prevItems = [];

    /* items data constructor if server object has different keys that don't match Dropdown element */
    let selectedItem;
    let isArray;
    $: {
        isArray = Array.isArray(items);
        items = items && Object.values(items).length > 0 ? Object.values(items) : []; 

        if (itemsConstructor != "") {
            let icArr = itemsConstructor.split(",");
            for (let c of icArr) {
                let cRepl = c.split(":")[1];
                c = c.split(":")[0];
                switch (c) {
                    case "text":
                        itemTextKey = cRepl;
                        if (items.length > 0 && items[0][itemTextKey] == undefined) {
                            itemTextKey = "text";
                        }
                        break;
                    case "value":
                        itemValueKey = cRepl;
                        if (items.length > 0 && items[0][itemValueKey] == undefined) {
                            itemValueKey = "value";
                        }
                        break;
                }
            }
        }

        if (forceDefault.length == 1) {
            if (!Object.values(items).find(r=> r[itemValueKey] == forceDefault[0][itemValueKey])) {
                items.unshift(forceDefault[0]);
            }
            
        } else if (forceDefault.length > 1) {
            for (let f of forceDefault) {
                if (!Object.values(items).find(r=> r[itemValueKey] == f[itemValueKey])) {
                items.unshift(f);
                }
            }
        }
        if (forceDefault.length > 0 && selectedIndex < 0) {
            selectedIndex = 0;
        }

        if (isArray) {
            let sItem = items.findIndex(i => i.selected);
            if (sItem > -1) {
                delete items[sItem].selected;
                selectedIndex = sItem;
            }
        }
        // RESET SELECTEDINDEX IF DROPDOWN ITEMS WHERE CHANGED FROM OTHER FUNCTION
        if (selectedValue != "" && selectedItem != null && prevItems != [] && prevItems.length != items.length) {
            selectedIndex = 0;
        }
        // if (selectedItem != undefined && selectedItem.selected != undefined && selectedItem.selected == true) {
        //     delete selectedItem.selected;
        // }
        selectedItem = items[selectedIndex];
        selectedValue = selectedItem && selectedItem[itemValueKey] ? selectedItem[itemValueKey] : undefined;

        if (hideSelectedFromList != undefined) {
            console.log(items)
            let hidn = items.find(r => r.hidden)
            if (hidn != undefined) {
                delete hidn.hidden;
            }
            selectedItem.hidden = true;
        }

        prevItems = items;
    }
    
    
    // $: if (items.length != prevItems.length) {
    // }
    
    
    
    $: if (open) {
        document.addEventListener('click', documentClick, true);
    } else {
        document.removeEventListener('click', documentClick, true);
    }
    /* document event to detect clicks outside element, will close context menu */
    const documentClick = event => {
        if (
            (event.target && ref) &&
            (
                (ref != event.target && !event.target.closest("#"+vID)) ||
                (event.target.classList.contains("gs_cm_item") && !keepOpen || event.target.closest(".gs_cm_item") && !keepOpen)
            )
        ){
            open = false;
        }
    }
    function ddClickOpen(target) {
        open = ref.contains(target) ? !open : false
    }

</script>

<div class="bbDD{className != "" ? " " + className : ""}">

    {#if label != ""}
    <span class="muted w100 fs80 db mb-2">{label}</span>
    {/if}
    <div
        id="{vID}"
        bind:this="{ref}"
        class="gsContextMenu"
        data-dropdown
        class:disabled="{disabled != null}"
        class:active="{open}"
        data-selected="{selectedValue}"
        data-index="{selectedIndex}"
        on:click|self="{({ target }) => {ddClickOpen(target)}}"
        >
            {#if selectedItem}
                <span on:click|self="{({ target }) => {ddClickOpen(target)}}">{selectedItem[itemTextKey]}</span>
            {:else}
                <span class:t-i={placeholder != "" && !selectedItem} on:click|self="{({ target }) => {ddClickOpen(target)}}">{items.length > 0 ? placeholder != "" ? placeholder : items[0][itemTextKey] : placeholder != "" ? placeholder : ""}</span>
            {/if}
            {#if open}
            <div class="gs_cmw" transition:fade="{{duration:250, easing:cubicInOut}}">
                {#each items as item, i}
                    <span class="gs_cm_item" class:active="{selectedItem == item}" class:dn-i="{item.hidden != undefined}" value="{item[itemValueKey]}" on:click="{() => selectedIndex = i}" on:click="{item['click'] || undefined}">{item[itemTextKey]}</span>
                {/each}
            </div>
        {/if}
    </div>
    {#if addHiddenControl}
    <input hidden id="{id}" name="{name}" bind:value="{selectedValue}" disabled={disabled != null}>
    {/if}

</div>

<svelte:options immutable={true} accessors={true}/>