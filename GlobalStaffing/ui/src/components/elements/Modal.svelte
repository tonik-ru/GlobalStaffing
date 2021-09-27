<!--
    BBA Context Menu (left mouse click and tap)
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Context items={[
            {name: "Edit", value: "1", click: () => functionName(optionalArg) },
            {name: "Remove", value: "0" }
            ]}>
        </Context>
-->

<script lang="ts">
    import { fade, scale } from 'svelte/transition';
    import {expoOut} from 'svelte/easing';
    import _ from '../../services/utilities/languages';
    import { onDestroy, onMount } from 'svelte';
    import { Button, SvgIcon } from './../../services/elements';

    /* Element options */
    export let title : string = "";
	export let text : string = "";
    export let kind:any = "primary";
    export let actionText : string = "Save";
    export let postURL : string = "";
    export let postData : any = undefined

    export let keepOpen = false; // if true it will keep context menu open when item is clicked
    export let className : string = "";
    export let icon = "";
    /* End element options */

    export let ref = null; /** Obtain a reference to the button HTML element */
    export let open = false;

    
    import { createEventDispatcher } from 'svelte';
	const dispatch = createEventDispatcher();
    
    let hasSlots = $$slots.default != undefined ? true : false;

    const close = async () => {
        open = false;
        dispatch('close');  
    }
    
    const submit = async () => {
        if (!keepOpen) close();
        dispatch('submit'); 
    }
    
    onMount(() => {
        document.addEventListener('click', documentClick, true);
        if (ref != null) {
            document.body.insertAdjacentElement("beforeend", ref);
        }
        dispatch('open'); 
    });
    
    onDestroy(()=> {
        document.removeEventListener('click', documentClick, true);
    })
    
    
    let widget = false;
    let message = false;
    if (kind =="success") {
        widget = true; // Widget option changes a style of modal with centered text and bigger action buttons // Default is a dialog style
        message = true; // message type carries no further action, the only action is to close the modal box // close function will be called as submit
        icon = "animated-success";
        kind = "primary round"; // resets kind into primary so action button is primary color
        actionText = "Close";
    } else if (kind =="danger") {
        widget = true; // Widget option changes a style of modal with centered text and bigger action buttons // Default is a dialog style
        message = true; // message type carries no further action, the only action is to close the modal box // close function will be called as submit
        icon = "animated-error";
        kind = "danger round"; // resets kind into primary so action button is primary color
        actionText = "Close";
    } 

    /* document event to detect clicks outside element, will close context menu */
    const documentClick = event => {
        if ( (event.target && ref) && event.target.classList.contains("OBoxWrapper") && !event.target.classList.contains("OBox") && !event.target.closest(".OBox")){
            close();
        }
    }

</script>

{#if open}
    <div
    bind:this="{ref}"
    in:fade="{{duration:100}}"
    class="OBoxWrapper df jc-c i-vc p15{className != "" ? " " + className : ""}"
    class:widget={widget}
    >
        <div
        in:scale="{{start: 0.7, duration: 300, easing:expoOut}}"
        class="OBox df flex-wrap flex-dc b-r shadow_l"
        style="width:600px;"
        >
            {#if icon != ""}
            <div class="OBIcons">
                <SvgIcon icon="{icon}" className="AlignCenter" size="lg" />
            </div>
            {/if}
            {#if title != ""}
            <div class="OBTitle df w100" class:p0={icon != ""} class:flex-jc={widget}>
                {#if widget}
                    <h3 class="mSleek_title text-center">{title}</h3>
                {:else}
                    <h2 class="mSleek_title">{title}</h2>
                {/if}
            </div>
            {/if}
            {#if text != "" || hasSlots}
            <div class="OBContent df w100" class:pt0="{title != "" || (title == "" && icon != "")}" class:flex-jc={widget}>
                <form class="w100 df flex-wrap" class:flex-jc={widget}>
                    {#if text != ""}
                    <div class="fs110" class:mb25="{hasSlots}">
                        {@html text}
                    </div>
                    {/if}
                    <slot/>
                </form>
            </div>
            {/if}
            <div class="OBFoot df w100 jc-c i-vc b-r-b-l b-r-b-r" class:flex-dc={widget}>
                <Button
                    kind={kind}
                    text={actionText}
                    onClick={postURL == "" ? message ? close : submit : undefined}
                    postURL={postURL || undefined}
                    postData={postData || undefined}
                    on:submit={submit}
                />
                {#if !widget}
                <Button kind="default wire black" text="Cancel" onClick="{close}"/>
                {/if}
            </div>
        </div>
    </div>
{/if}

<style>
    .OBoxWrapper {position:fixed; top:0; left:0; right:0; bottom:0px; background:#050a1396; z-index: 1001;}
    .OBox {background-color: white;}
    .OBIcons {padding: 25px;}
    .OBTitle {padding: 25px;}
    .OBTitle h2, .OBTitle h3 {margin:0 !important;}
    .OBContent {padding:25px;}
    .OBFoot {padding:25px; background-color: #f3f3f3;}
    .widget .OBFoot {background-color: none;}
    :global(.OBFoot button) {font-size: 14px; font-weight: 600; padding: 10px 20px; margin:0 3px; border-width: 2px; min-width: 100px;}
    :global(.widget .OBFoot button) {margin-bottom: 5px;}
    :global(.widget .OBFoot button:last-child) {margin-bottom: 0;}
</style>

<svelte:options accessors={true}/>