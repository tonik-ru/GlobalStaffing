<!--
    BBA Context Menu (left mouse click and tap)
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Context items={[
            {name: "Edit", value: "1", onclick: () => functionName(optionalArg) },
            {name: "Remove", value: "0", icon: 'cross' }
            ]}>
        </Context>
-->

<script lang="ts">
    import { fade } from 'svelte/transition';
    import {cubicInOut} from 'svelte/easing';
    import {SvgIcon} from '../../services/elements';
    
    /* Element options */
    export let items = [];
    export let keepOpen = false; // if true it will keep context menu open when item is clicked
    export let className : string = "";
    /* End element options */

    export const text : string = "";
	export const value : string|number = "";
    export const onClick = undefined;

    export let ref = null; /** Obtain a reference to the button HTML element */
    export let open = false;

    export let settingsPage = false;

    $: if (open) {
        document.addEventListener('click', documentClick, true);
    } else {
        document.removeEventListener('click', documentClick, true);
    }

    
    /* document event to detect clicks outside element, will close context menu */
    const documentClick = event => {
        if (
            (event.target && ref) &&
            (ref != event.target && !event.target.closest(".gsContextMenu") && ref.classList.contains("active")) ||
            ((event.target.classList.contains("gs_cm_item") && !keepOpen) ||
            (event.target.closest(".gs_cm_item") && !keepOpen))
        ){
            open = false;
        }
        if (ref.classList.contains("active") && event.target.classList.contains("gsContextMenu") && !event.target.classList.contains("active")) {
            open = false;
        }
    }

    const setMenuTopPosition = (context, position) => {

        position -= 5; // adding 5px for showing shadow
        context.style.top = position + "px";                   
    }

    const handleOpen = (target) => {

        open = ref.contains(target) ? !open : false;

        if(open){
            setTimeout( () => {
                let context = target.querySelector(".gs_cmw");
                let contextPosition = context.getBoundingClientRect();

                if((window.innerHeight) < (contextPosition.top + context.offsetHeight)){
                    // let topPosition = (window.innerHeight + window.scrollY) - (contextPosition.top + context.offsetHeight);
                    let topPosition = (window.innerHeight) - (contextPosition.top + context.offsetHeight);
                    setMenuTopPosition(context, topPosition);
                }
            }, 50);
        }
    }

</script>

<div
    bind:this="{ref}"
    class="gsContextMenu{className != "" ? " " + className : ""}"
    class:active="{open}"
    on:click|self="{({ target }) => { handleOpen(target)}}"
    {...$$restProps}
    >
    {#if open}
    <div class="gs_cmw animated animated-fast" class:settingsPage transition:fade="{{duration:250, easing:cubicInOut}}" >
        {#each items as item}
            <span class="gs_cm_item" value="{item.value}" on:click="{item.onClick || undefined}">
                {#if item.icon} <SvgIcon icon="{item.icon}" size="xs" /> {/if}
                {item.text}
            </span>
        {/each}
    </div>
    {/if}
</div>

<style>
    @media only screen and (max-width: 767px) {
        .gs_cmw {
            left: 100vw !important; 
            width: 98vw !important;
        }
        /* for settings page only, temporary fix */
        .settingsPage {
            left: 200vw !important; 
        }
    }
</style>