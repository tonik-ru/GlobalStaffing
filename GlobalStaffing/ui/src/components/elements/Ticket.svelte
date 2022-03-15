<!--
    BBA Ticket
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
         <Ticket title={company["company"]} className="mb-3" value={company["id"]} selectable group="a1" on:select={handleTicket} onClick=...>
            <slot/>...
        </Ticket>
-->
<script context="module">
    const elements = new Set();
    let sharedSelectedValue = '';
</script>

<script lang="ts">
    import { onDestroy, onMount } from 'svelte';
    import { createEventDispatcher } from 'svelte';

    export let title = '';
    export let className = '';
    export let onClick: any = [];
    export let selectable = undefined; // will allow select by click / adds active class
    export let group = ''; // will allow only one selected item // removes active class from instances with same group attribute
    export let value = '';

    const dispatch = createEventDispatcher();

    let ref;
    let active = false;

    const handleSelect = async () => {
        if (group != '') {
            if (sharedSelectedValue == value) {
                active = false;
                sharedSelectedValue = '';
                elements.forEach((el) => {
                    let e: any = el;
                    if (e.getAttribute('aria-label') == group) {
                        el['dataset'].group = '';
                    }
                });
                dispatch('select', { selectedValue: '' });
                return;
            }
            sharedSelectedValue = value;
            active = false;
            elements.forEach((el) => {
                let e: any = el;
                if (e.getAttribute('aria-label') == group) {
                    e.setAttribute('aria-selected', '');
                    e['dataset'].group = sharedSelectedValue;
                    e['classList'].remove('active');
                    if (e.setAttribute('aria-valuetext', sharedSelectedValue)) {
                        active = true;
                        dispatch('select', { selectedValue: sharedSelectedValue });
                    }
                }
            });
        }
    };

    onMount(() => {
        if (group != '') {
            elements.add(ref);
            return () => elements.delete(ref);
        }
    });

    onDestroy(() => {
        sharedSelectedValue = '';
    });
</script>

<div
    bind:this={ref}
    class="bbTicket bg-white b-r p-3 ss w100 {className}"
    {...$$restProps}
    class:active
    on:click={selectable != undefined ? handleSelect() : undefined}
    on:click|preventDefault={onClick}
    aria-valuetext={value}
    aria-label={group != '' ? group : undefined}>
    <div class="bbTC">
        {#if title != ''}
            <span class="fs120 t-6 db">{title}</span>
        {/if}
        <slot />
    </div>
</div>

<style>
    .bbTicket {
        box-shadow: var(--shadow-ticket);
        border: 2px solid transparent;
        cursor: pointer;
    }
    .bbTicket:hover,
    .bbTicket.active {
        border-color: var(--ticket-border-hover);
    }
    .bbTicket.active {
        background-color: #f9fffb !important;
    }
</style>
