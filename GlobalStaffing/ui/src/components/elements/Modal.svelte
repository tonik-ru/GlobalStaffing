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
    import { onDestroy, onMount  } from 'svelte';
    import { Button, SvgIcon } from './../../services/elements';
    import { createEventDispatcher } from 'svelte';

    /* Element options */
    export let title : string = "";
	export let text : string = "";
    export let kind:any = "primary";
    export let actionText : string = "Save";
    export let postURL : string = "";
    export let postData : any = undefined;
    export let width : number = 600;

    export let widget = false; // Widget option changes a style of modal with centered text and bigger action buttons // Default is a dialog style
    export let singleAction = false;
    export let message = false; // message type carries no further action, the only action is to close the modal box // close function will be called as submit

    export let keepOpen = false;
    export let className : string = "";
    export let icon = "";
    /* End element options */

    export let ref = null; /** Obtain a reference to the button HTML element */
    export let open = false;
    export let data = [];

    let modalBox = null;
    let sizeSet = false;
    
	const dispatch = createEventDispatcher();
    
    let hasSlots = $$slots.default != undefined ? true : false;

    const close = async () => {
        open = false;
        dispatch('close');  
    }
    
    const submit = async () => {
        //if (!keepOpen) close();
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
    });    
    
    if (kind == "success") {
        widget = true;
        message = true;
        singleAction = true;
        icon = "animated-success";
        kind = "primary round"; // resets kind into primary so action button is primary color
        actionText = "Close";
    } else if (kind == "danger" || kind =="error") {
        widget = true;
        message = true;
        singleAction = true;
        icon = "animated-error";
        kind = "danger round"; // resets kind into primary so action button is primary color
        actionText = "Close";
    }  else if (kind == "form") {
        kind = "primary"; // resets kind into primary so action button is primary color
    }  else if (kind == "noaction") {
        singleAction = true;
        message = true;
        kind = "primary round"; // resets kind into primary so action button is primary color
        actionText = "Close";
    }

    /* document event to detect clicks outside element, will close context menu */
    const documentClick = event => {
        if ( (event.target && ref) && event.target.classList.contains("bbModal") && !event.target.classList.contains("OBox") && !event.target.closest(".OBox")){
            close();
        }
    }

    /* Modal Size Logic */
    let windowHeight;
    let windowWidth;
    let modalWidth;
    let modalHeight;
    let modalH_gt_windowH = false;
    let setTopPosition = 0;
    $: if(modalBox != null) {
        //modalHeight = modalBox.offsetHeight;
        //modalWidth = modalBox.offsetWidth;
        
        if (modalHeight > windowHeight) {
            modalH_gt_windowH = true;
        } else {
            modalH_gt_windowH = false;
        }
        sizeSet = true;
    }

    $: modalBox ? modalHeight = modalHeight + (parseInt(window.getComputedStyle(modalBox).paddingTop) * 2) : undefined;
    
    let mounted = false;
    let mTmr;
    onMount(()=> {
        clearTimeout(mTmr)
        mTmr = setTimeout(() => {
            mounted = true;
        }, 500);
    });

    /* End Modal Size Logic */

</script>

{#if open}
    <div class="bbModal" bind:this="{ref}">
        <div class="OBBG" in:fade="{{duration:500, easing:expoOut}}"></div>
        <div
        in:fade="{{duration:100}}"
        bind:this="{modalBox}"
        class="OBoxWrapper df jc-c i-vc p15{className != "" ? " " + className : ""}"
        class:widget={widget}
        class:opacity0={!sizeSet}
        class:mounted={mounted}
        class:fixed={!modalH_gt_windowH}
        style="width:100%; max-width:{width}px;
            {modalWidth < windowWidth && windowWidth > 767 ? "left:calc(50% - " + modalWidth / 2 +"px)" : "left:0;" };
            {modalHeight < windowHeight ? "top:calc(50% - " + modalHeight / 2 +"px)" : "top:"+ setTopPosition +"px;" };"
        >
            <div
            in:scale="{{start: 0.7, duration: 300, easing:expoOut}}"
            class="OBox df flex-wrap flex-dc b-r shadow_l w100"
            bind:offsetWidth={modalWidth}
            bind:offsetHeight={modalHeight}
            >
                {#if icon != ""}
                <div class="OBIcons">
                    <SvgIcon icon="{icon}" className="AlignCenter" size="lg" />
                </div>
                {/if}
                {#if title != ""}
                <div class="OBTitle df w100 mb-3" class:p0={icon != ""} class:flex-jc={widget}>
                    {#if widget}
                        <h3 class="mSleek_title text-center">{title}</h3>
                    {:else}
                        <h2 class="mSleek_title">{title}</h2>
                    {/if}
                </div>
                {/if}
                {#if text != "" || hasSlots}
                <div class="OBContent df w100" class:pt0="{title != "" || (title == "" && icon != "")}" class:flex-jc={widget}>
                    <form class="w100">
                        {#if text != ""}
                        <div class="fs110" class:mb-3="{hasSlots}" class:text-center={widget}>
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
                    {#if !singleAction}
                    <Button kind="default" text="Cancel" onClick="{close}"/>
                    {/if}
                </div>
            </div>
        </div>
    </div>
{/if}

<style>
    .OBBG {position:fixed; top:0; left:0; right:0; bottom:0px; background:#050a1396; z-index: 1001;}
    .OBoxWrapper {z-index: 1002; position:absolute; top: 0;}
    .OBoxWrapper.mounted {transition:top 0.2s ease;}
    .OBoxWrapper.fixed {position:fixed;}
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

<svelte:window bind:innerHeight={windowHeight} bind:innerWidth={windowWidth} on:resize={()=>{modalWidth = modalBox.offsetWidth; setTopPosition = window.scrollY}}/>

<svelte:options accessors={true}/>