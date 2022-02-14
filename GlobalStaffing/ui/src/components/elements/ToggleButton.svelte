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
    export let componentClass = "";
    export let spread = false;
    export let label = "";

    let checked = false;

    const dispatch = createEventDispatcher();

    const handleSelect = (value) => {
        selectedValue = value;
        checked = selectedValue ? true : false;
    }

    let preselected = undefined;
    let currentItems:any = [];

    beforeUpdate(()=> {
        // if items are updated it resets selectedValue and runs as on onMount
        if (selectedValue != undefined && items.length > 0 && currentItems != items) {
            currentItems = items;
            selectedValue = undefined;
            initSelect();
            console.log("updating toggles")

        }
    });

    const initSelect = () => {
        for (let item of items) {
            if (item.selected) {
                preselected = item.value;
                break;
            }
        }

        if (preselected) selectedValue = preselected;

        if (!selectedValue)
            // select first item if selectedValue is undefined
            selectedValue = items.length > 0 && items[0].value != undefined ? items[0].value : undefined; 
    }

    onMount(()=> {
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
                    {#if item.value}
                        <span
                            class="bbTB_b c-p d-flex flex-column align-items-center justify-content-center lh-1 {spread ? "flex-grow-1 basis-0" : ""}"
                            class:active={selectedValue == item.value} class:icon={item.icon}
                            class:disabled={item.disabled}
                            class:ni={item.disabled}
                            on:click={()=>handleSelect(item.value)}
                            >
                                {#if item.icon}
                                    <SvgIcon icon={item.icon} size={item.size ? item.size : 22} className="mb-2" />
                                {/if}
                                <span class="lh-1">{item.text}</span>
                        </span>
                    {/if}
                {/each}
        </div>
    </div>
{/if}

<style>

    .bbTB_b {padding:12px; font-size:13px; font-weight: 600; border-radius: var(--border-radius); background: none; border:1px solid var(--bba-primary); color:var(--bba-primary);}
    .bbTB_b.icon {padding:8px 15px;}
    .bbTB_b:not(.active):hover {background: rgba(var(--bba-primary-rgb), 0.1);}
    .bbTB_b.active { background: var(--bba-primary); border:1px solid var(--bba-primary); color:var(--bba-primary-text);}

</style>