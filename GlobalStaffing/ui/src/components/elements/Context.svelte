<!--
    BBA Context Menu (left mouse click and tap)
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Context items={[
            {text: "Edit", value: "1", onClick: () => functionName(optionalArg) },
            {text: "Remove", value: "0", icon: 'cross' },
            {},  // this is replaced with separator (<hr/>)
            {text: "Something", value: "1", onClick: () => location.replace("/something") }
            ]}>
        </Context>
-->

<script lang="ts">
    import { fade, fly } from 'svelte/transition';
    import {expoOut} from 'svelte/easing';
    import {SvgIcon} from '../../services/elements';
    import {device} from '../../services/utilities/general'
    
    /* Element options */
    export let items = [];
    export let keepOpen = false; // if true it will keep context menu open when item is clicked
    export let activate = false; // will toggle active class on item when clicked
    export let single = false; // works with activate prop, it will only allow one item to be active at a time
    export let className : string = "";
    export let contextClass : string = "";
    export let icon = "menu-dots"
    export let iconSize = "xxs"
    export let kind = "" // white
    /* End element options */

    export const text : string = "";
	export const value : string|number = "";
    export const onClick = undefined;

    export let ref = null; /** Obtain a reference to the button HTML element */
    export let open = false;

    let body = document.body;

    let mBar = document.getElementById("mBar");
    $: if (open) {
        document.addEventListener('click', documentClick, true);
        if (body) {
            body.classList.add("sheetOpen");
        }
        if ($device.mobile && mBar) {
            mBar.style.display = "none";
        }
    } else {
        document.removeEventListener('click', documentClick, true);
        if (body) {
            body.classList.remove("sheetOpen");
        }
        if ($device.mobile && mBar) {
            mBar.style.display = "";
        }
    }

    
    /* document event to detect clicks outside element, will close context menu */
    const documentClick = event => {
        if (
            (event.target && ref) &&
            (ref != event.target && !event.target.closest(".gsContextMenu") && ref.classList.contains("active")) ||
            ((event.target.classList.contains("gs_cm_item") && !keepOpen) ||
            (event.target.closest(".gs_cm_item") && !keepOpen))
        ){
            setTimeout(()=> {
                open = false;
            },50)
        }
        if (ref && ref.classList.contains("active") && event.target.classList.contains("gsContextMenu") && !event.target.classList.contains("active")) {
            setTimeout(()=> {
                open = false;
            },50)
        }
        
        if (activate && keepOpen && (event.target.classList.contains("gs_cm_item") || event.target.closest(".gs_cm_item"))) {
            
            if (event.target.classList.contains("gs_cm_item")) {
                if (event.target.classList.contains("active")) {
                    event.target.classList.remove("active");
                } else {
                    if (single) {
                        ref.querySelectorAll(".gs_cm_item").forEach(el => {
                            el.classList.remove("active");
                        })
                    }
                    event.target.classList.add("active");
                }
            } else if (event.target.closest(".gs_cm_item")) {
                if (event.target.closest(".gs_cm_item").classList.contains("active")) {
                    event.target.closest(".gs_cm_item").classList.remove("active");
                } else {
                    if (single) {
                        ref.querySelectorAll(".gs_cm_item").forEach(el => {
                            el.classList.remove("active");
                        })
                    }
                    event.target.closest(".gs_cm_item").classList.add("active");
                }
            }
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

    function ddAnimate(node, params) {
        let type = $device.mobile ? fly(node, {y: 200, duration:600 , easing:expoOut, opacity:1}) : fade(node, {duration:250 , easing:expoOut})
        return type;
    }

</script>

<div
    bind:this="{ref}"
    class="gsContextMenu{className != "" ? " " + className : ""} {kind ? "kind-"+kind : ""}"
    class:active="{open}"
    on:click|self="{({ target }) => { handleOpen(target)}}"
    {...$$restProps}
    >
    <SvgIcon icon={open ? "close" : icon} size="{open ? "xxxxxs" : iconSize}" className="ns ni"/>
    {#if open}
    <div class="gs_cmw animated animated-fast {contextClass}" in:ddAnimate >
        {#if items.length > 0}
        {#each items as item}
            {#if item} 
                {#if Object.keys(item).length == 0 }
                    <hr>
                {:else}
                    <span class="gs_cm_item {item.class}" value="{item.value}" on:click="{item.onClick || undefined}">
                        {#if item.icon} <SvgIcon icon="{item.icon}" size="xs" /> {/if}
                        {item.text}
                    </span>
                {/if}
            {/if}
        {/each}
        {/if}
        <slot/>
    </div>
    {/if}
</div>

<style>
    .gsContextMenu {display:flex; align-items: center; justify-content: center; min-width: 40px;}
    .gsContextMenu.btn-primary {background: var(--bg-primary) !important; } /* old code has background set and is confilcting with this case // example dashboard filter context button gets btn-primary if filters exists*/
    .gsContextMenu.btn-primary:hover {background: var(--bg-primary-hover) !important; color:var(--bg-primary-hover-text) !important; } /* old code has background set and is confilcting with this case // example dashboard filter context button gets btn-primary if filters exists*/
    .gsContextMenu.btn-primary * {color:var(--text-color);}

    .gsContextMenu.kind-white {background-color: var(--bg-white);}

    /* desktop only */
    @media only screen and (min-width: 991px) {
        .gsContextMenu:before {display:none !important;}
        .gsContextMenu.kind-white:hover {background-color: var(--menu-button-bg-hover);}
    }
    .gsContextMenu:after {background: none !important;}

    /* mobile only */
    @media only screen and (max-width: 767px) {
        .gsContextMenu.active {z-index: 101;}
       .gsContextMenu:not(.active):before {display:none !important;}
    }
</style>