<!--
  BBA ToggleButton
  Developer: Nejc Fleimisch Bezlaj
  Example of use:
    
-->
<script lang="ts">
    import { createEventDispatcher, onMount } from 'svelte';
    import { SvgIcon, Label } from '../../services/elements';
    import { device } from '../../services/utilities/general';
    export let items: any = []; // text, value, onClick
    export let required = false;
    export let selectedValue = undefined;
    export let className = '';
    export let buttonClass = '';
    export let size = ''; //sm
    export let componentClass = '';
    export let spread = false;
    export let label = '';
    export let itemsConstructor = '';
    export let pill = undefined;
    export let nav = undefined;
    export let coins = false;
    export let iconPosition: string = ''; //left
    export let iconSize: number = 22;
    let itemTextKey = 'text';
    let itemValueKey = 'value';
    let itemSubKey = 'sub';

    let checked = false;
    let ref;
    let isMounted = false;

    const dispatch = createEventDispatcher();

    let userInteraction = false;
    const handleSelect = (value) => {
        userInteraction = true;
        selectedValue = value;
        if ((selectedValue || selectedValue == 0) && prevValue == selectedValue) return;
        checked = selectedValue || selectedValue == 0 ? true : false;

        if (checked) {
            dispatch('select');
            navBGSet();
        }
    };

    let preselected = undefined;
    let currentItems: any = [];

    const navBGSet = () => {
        setTimeout(() => {
            if (!ref) return;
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

        for (var i in a) {
            if (typeof lookup[a[i]] != 'undefined') {
            } else {
                equals = false;
            }
            break;
        }

        return equals;
    };

    let prevValue;
    $: {
        if (selectedValue || selectedValue == 0) {
            prevValue = selectedValue;
        }

        if (!userInteraction) {
            // if items are updated it resets selectedValue and runs as on onMount
            if (
                selectedValue != undefined &&
                items.length > 0 &&
                !fastCompare(currentItems, items)
            ) {
                // debugger
                currentItems = items;
                selectedValue = undefined;
                initSelect();
                console.log('updating toggles');
            }
        }
        // reset userInteraction
        if (userInteraction) userInteraction = false;
    }

    const initSelect = () => {
        if ((selectedValue || selectedValue == 0) && prevValue == selectedValue) {
            navBGSet();
            return;
        }

        for (let item of items) {
            if (item.selected) {
                preselected = item[itemValueKey];
                break;
            }
        }

        if (preselected || preselected == 0) selectedValue = preselected;

        if (!selectedValue && selectedValue != 0) {
            // select first item if selectedValue is undefined
            selectedValue =
                items.length > 0 && items[0][itemValueKey] != undefined
                    ? items[0][itemValueKey]
                    : undefined;
        }

        if (selectedValue || selectedValue == 0) {
            prevValue = selectedValue;
            dispatch('select');
        }
        navBGSet();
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
        initSelect();

        setTimeout(() => {
            isMounted = true;
        }, 50);
    });
</script>

{#if items.length > 0}
    <div bind:this={ref} class="bbToggleButton {className}" class:nav class:mount={!isMounted}>
        {#if label}
            <Label text={label} />
        {/if}
        <div
            class="bbTB_w d-flex flex-row gap-1 ns {nav ? 'br-100' : ''} {componentClass}"
            aria-required={required || undefined}
            aria-checked={checked}
            {...$$restProps}>
            {#each items as item, i}
                {#if item[itemValueKey] || item[itemValueKey] == 0}
                    <span
                        class="bbTB_b c-p d-flex {iconPosition == 'left'
                            ? 'flex-row gap-2'
                            : 'flex-column'} align-items-center justify-content-center lh-1 {spread
                            ? 'flex-grow-1 basis-0'
                            : ''} {size} {buttonClass}"
                        class:active={selectedValue == item[itemValueKey]}
                        class:icon={item.icon}
                        class:pill
                        class:disabled={item.disabled}
                        class:ni={item.disabled}
                        class:sub={item[itemSubKey]}
                        on:click={() => handleSelect(item[itemValueKey])}>
                        {#if item.icon && !coins}
                            <SvgIcon
                                icon={item.icon}
                                size={item.size
                                    ? $device.mobile
                                        ? item.size - 4
                                        : item.size
                                    : $device.mobile
                                    ? iconSize - 4
                                    : iconSize}
                                className={iconPosition == 'left' ? '' : 'mb-2'} />
                        {/if}
                        {#if coins}
                            <SvgIcon coinCode={item[itemValueKey]} size={14} />
                        {:else}
                            <span class="lh-1 mfs80">
                                {item[itemTextKey]}
                                {#if item[itemSubKey]}
                                    <span class="db w100 clear fs75 text-muted-light"
                                        >{item[itemSubKey]}</span>
                                {/if}
                            </span>
                        {/if}
                    </span>
                {/if}
            {/each}
            {#if nav}
                <span class="nav_active_bg" class:opacity-0={!isMounted} />
            {/if}
        </div>
    </div>
{/if}

<svelte:window on:resize={nav ? () => navBGSet() : undefined} />

<style>
    .bbTB_b {
        padding: 12px;
        font-size: 13px;
        font-weight: 600;
        border-radius: var(--border-radius);
        background: var(--bg-white);
        border: 1px solid var(--bg-primary);
        color: var(--text-color);
        height: 36px;
    }
    .bbTB_b.sm {
        padding: 6px 10px;
    }
    .bbTB_b.pill {
        border-radius: 25px;
    }
    .bbTB_b.icon {
        padding: 8px 15px;
    }
    .bbTB_b:not(.active):hover {
        background: rgba(var(--bg-primary-rgb), 0.1);
    }
    .bbTB_b.active {
        background: var(--bg-primary);
        border: 1px solid var(--bg-primary);
        color: var(--bg-primary-text);
    }

    .bbToggleButton.nav {
        display: table;
        width: auto;
        position: relative;
    }
    .bbToggleButton.nav .bbTB_w {
        background: var(--bg-default);
        padding: 6px;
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
        height: 20px;
        border-radius: 25px;
        position: absolute;
        top: 0;
        left: 0;
        z-index: 1;
        transition: left 0.2s ease, width 0.15s ease;
    }

    .bbTB_b.sub {
        padding: 4px;
    }
    .bbTB_b.sub > span {
        text-align: left;
    }
    .bbTB_b.sub > span > span {
        margin-top: 2px;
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
    }
</style>
