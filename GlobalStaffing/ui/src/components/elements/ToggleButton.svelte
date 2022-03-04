<!--
    BBA ToggleButton
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->
<script lang="ts">
    
    import { beforeUpdate, createEventDispatcher, onMount } from 'svelte';
    import {SvgIcon, Label} from '../../services/elements'
    export let items:any = []; // text, value, onClick
    export let required = false;
    export let selectedValue = undefined;
    export let className = "";
    export let buttonClass = "";
    export let size = ""; //sm
    export let componentClass = "";
    export let spread = false;
    export let label = "";
    export let itemsConstructor = "";
    export let pill = undefined;
    export let coins = false;
    let itemTextKey = "text"
    let itemValueKey = "value";

    let checked = false;

    const dispatch = createEventDispatcher();

    let userInteraction = false;
    const handleSelect = (value) => {
        userInteraction = true;
        selectedValue = value;
        if (selectedValue && prevValue == selectedValue) return;
        checked = selectedValue ? true : false;

        if (checked) dispatch("select");
    }

    let preselected = undefined;
    let currentItems:any = [];

    const fastCompare = (a,b) => {
        var lookup = {};
        let equals = true;
        for (var j in b) {
            lookup[b[j]] = b[j];
        }

        for (var i in a) {
            if (typeof lookup[a[i]] != 'undefined') {
            } else {
                equals = false;
            }
            break;
        }

        return equals;
    }

    let prevValue;
    $: {
        if (selectedValue) {
            prevValue = selectedValue;
        }

        if (!userInteraction) {
            // if items are updated it resets selectedValue and runs as on onMount
           if (selectedValue != undefined && items.length > 0 && !fastCompare(currentItems, items)) {
               // debugger
               currentItems = items;
               selectedValue = undefined;
               initSelect();
               console.log("updating toggles")
           }
        }
        // reset userInteraction
        if (userInteraction) userInteraction = false;
    }

    const initSelect = () => {
        if (selectedValue && prevValue == selectedValue) return;

        for (let item of items) {
            if (item.selected) {
                preselected = item[itemValueKey];
                break;
            }
        }

        if (preselected) selectedValue = preselected;

        if (!selectedValue) {
            // select first item if selectedValue is undefined
            selectedValue = items.length > 0 && items[0][itemValueKey] != undefined ? items[0][itemValueKey] : undefined; 
        }

        if (selectedValue) {
            prevValue = selectedValue;
            dispatch("select");
        }
    }

    const runItemsConstructor = () => {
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
    }

    onMount(()=> {
        runItemsConstructor();
        initSelect();
    });

</script>

{#if items.length > 0}
    <div class="bbToggleButton {className}">   
        {#if label}
            <Label text={label}/>
        {/if}
        <div
            class="bbTB_w d-flex flex-row gap-1 ns {componentClass}"
            aria-required={required || undefined}
            aria-checked={ checked }
            {...$$restProps}>
                {#each items as item,i}
                    {#if item[itemValueKey]}
                        <span
                            class="bbTB_b c-p d-flex flex-column align-items-center justify-content-center lh-1 {spread ? "flex-grow-1 basis-0" : ""} {size} {buttonClass}"
                            class:active={selectedValue == item[itemValueKey]} class:icon={item.icon}
                            class:pill={pill}
                            class:disabled={item.disabled}
                            class:ni={item.disabled}
                            on:click={()=>handleSelect(item[itemValueKey])}
                            >
                                {#if item.icon && !coins}
                                    <SvgIcon icon={item.icon} size={item.size ? item.size : 22} className="mb-2" />
                                {/if}
                                {#if coins}
                                    <SvgIcon coinCode={item[itemValueKey]} size={14} />
                                {:else}
                                    <span class="lh-1">{item[itemTextKey]}</span>
                                {/if}
                        </span>
                    {/if}
                {/each}
        </div>
    </div>
{/if}

<style>

    .bbTB_b {padding:12px; font-size:13px; font-weight: 600; border-radius: var(--border-radius); background: none; border:1px solid var(--bg-primary); color:var(--text-color);}
    .bbTB_b.sm {padding:6px 10px;}
    .bbTB_b.pill {border-radius: 25px;}
    .bbTB_b.icon {padding:8px 15px;}
    .bbTB_b:not(.active):hover {background: rgba(var(--bg-primary-rgb), 0.1);}
    .bbTB_b.active { background: var(--bg-primary); border:1px solid var(--bg-primary); color:var(--bg-primary-text);}

</style>