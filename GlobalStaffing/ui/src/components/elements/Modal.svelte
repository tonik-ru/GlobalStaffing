<svelte:options accessors={true} />

<!--
    BBA Modal
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Modal
            bind:open={openProp}
            on:submit={()=> functionName()}
            on:open={()=>console.log("open from outside")}
            on:close={()=>console.log("close from outside")}
            title="Are you sure?"
            text="Normal Text description"
            actionText="Remove"
            postURL=""
            postData="{}"
        </Modal>
-->
<script context="module">
    let modals = 0;
</script>

<script lang="ts">
    import { fade, scale, fly } from 'svelte/transition';
    import { expoOut, quartInOut } from 'svelte/easing';
    import _ from '../../services/utilities/languages';
    import { onDestroy, onMount } from 'svelte';
    import { Button, SvgIcon } from './../../services/elements';
    import { createEventDispatcher } from 'svelte';

    /* Element options */
    export let title: string = '';
    export let text: string = '';
    export let kind: any = '';
    export let actionKind: any = 'primary';
    export let look: any = 'default';
    export let postURL: string = '';
    export let postData: any = undefined;
    export let width: number = 600;

    export let widget = false; // Widget option changes a style of modal with centered text and bigger action buttons // Default is a dialog style
    export let singleAction = undefined; // if passed is "false" logic will change, leave this prop default to underfined!
    export let disabledAction = false;
    export let message = false; // message type carries no further action, the only action is to close the modal box // close function will be called as submit
    export let hidePrimaryButton = false;

    export let actionText: string = message ? 'Close' : 'Save';
    export let closeButtonText: string = 'Cancel';
    export let differentiateCloseClick = undefined; // click close will be handled differently from "close" event, with a separate dispatch of "clickclose" event
    export let validate: string = ''; // ID or Class or parent to validate elements in

    export let keepOpen = true;
    export let className: string = '';
    export let componentClass: string = '';
    export let contentClass: string = '';
    export let titleClass: string = '';
    export let icon = undefined;
    export let iconSize: string | number = 'lg';
    /* End element options */

    export let ref = null; /** Obtain a reference to the button HTML element */
    export let open = false;
    // export let data = [];

    export let hideContent = undefined;
    export let centerAlign = true;

    export let caller = undefined;

    let modalBox = null;
    let sizeSet = false;
    let fullSize = false;

    const dispatch = createEventDispatcher();

    let hasSlots = $$slots.default != undefined ? true : false;

    modals += 1;

    let closeRan = false;
    const close = async (click = false) => {
        closeRan = true;
        modals -= 1;
        open = false;
        if (click && differentiateCloseClick) {
            dispatch('clickclose');
        } else {
            dispatch('close');
        }
    };

    const submit = async () => {
        if (!keepOpen) close();
        dispatch('submit');
    };

    onMount(async () => {
        document.addEventListener('click', documentClick, true);
        if (ref != null) {
            document.body.insertAdjacentElement('beforeend', ref);
        }

        dispatch('open');
    });

    onDestroy(() => {
        if (!closeRan) {
            close();
        }
        document.removeEventListener('click', documentClick, true);
        if (body && !bodyScroll) {
            body.classList.remove('hideScrollBar');
        }
    });

    if (!kind) {
        if (widget) {
            actionKind = 'primary round';
        }
    } else if (kind == 'success') {
        if (singleAction == undefined) {
            singleAction = true;
            //actionText = "Close";
        }
        message = true;
        actionKind = 'primary round'; // resets kind into primary so action button is primary color
        widget = true;
        icon = icon != undefined ? icon : 'animated-success';
    } else if (kind == 'error') {
        widget = true;
        message = true;
        singleAction = true;
        icon = icon != undefined ? icon : 'animated-error';
        actionKind = 'danger round'; // resets kind into primary so action button is primary color
        //actionText = "Close";
    } else if (kind == 'form') {
        actionKind = 'primary'; // resets kind into primary so action button is primary color
    } else if (kind == 'noaction') {
        singleAction = true;
        message = true;
        actionKind = 'primary round'; // resets kind into primary so action button is primary color
        //actionText = "Close";
    } else if (kind == 'full') {
        fullSize = true;
        look = 'light';
        if (message && singleAction) {
            kind = 'default round';
        } else {
            if (message) {
                hidePrimaryButton = true;
            } else {
                actionKind = 'primary round';
            }
        }
    } else if (kind == 'crystal') {
        fullSize = true;
        look = 'crystal';
        if (message) {
            hidePrimaryButton = true;
        } else {
            actionKind = 'primary round';
        }
    }

    if (message) {
        closeButtonText = 'Close';
        if (actionText == 'Save') {
            actionText = 'Close';
        }
    }

    /* document event to detect clicks outside element, will close context menu */
    const documentClick = (event) => {};

    /* Modal Size Logic */
    let windowHeight;
    let windowWidth;
    let modalWidth;
    let modalHeight;
    let modalH_gt_windowH = false;
    let setTopPosition = window ? window.scrollY : 0;
    $: if (!fullSize && modalBox != null) {
        //modalHeight = modalBox.offsetHeight;
        //modalWidth = modalBox.offsetWidth;

        if (modalHeight > windowHeight) {
            modalH_gt_windowH = true;
        } else {
            modalH_gt_windowH = false;
        }
        sizeSet = true;
    }

    $: !fullSize && modalBox ? (modalHeight = modalHeight + parseInt(window.getComputedStyle(modalBox).paddingTop) * 2) : undefined;

    let mounted = false;
    let mTmr;
    onMount(() => {
        clearTimeout(mTmr);
        mTmr = setTimeout(() => {
            mounted = true;
        }, 500);
    });

    let body = window ? window['body'] : undefined;
    let bodyScroll = true;
    if (fullSize && body) {
        body.classList.add('hideScrollBar');
        bodyScroll = false;
    }

    /* End Modal Size Logic */

    const animate = (node, args) => {
        return fullSize
            ? fly(node, { y: 100, duration: 500, easing: expoOut, opacity: 1 })
            : scale(node, { start: 0.7, duration: 300, easing: expoOut });
    };
</script>

{#if open}
    <div class="bbModal {fullSize ? 'full' : ''}" bind:this={ref} data-count={modals} data-caller={caller || undefined}>
        <div class="OBBG" class:full={fullSize} class:bg-blur={look == 'crystal'} in:fade={{ duration: 150, easing: quartInOut }} />
        <div
            in:fade={{ duration: 100 }}
            bind:this={modalBox}
            class="OBoxWrapper df jc-c {centerAlign ? 'i-vc' : 'align-items-start'} p15{className != '' ? ' ' + className : ''}"
            class:widget
            class:opacity0={!fullSize && !sizeSet}
            class:full={fullSize}
            class:mounted
            class:fixed={!modalH_gt_windowH}
            style="width:100%; max-width:{width}px;
            {!fullSize && modalWidth < windowWidth && windowWidth > 767 ? 'left:calc(50% - ' + modalWidth / 2 + 'px)' : 'left:0;'};
            {!fullSize ? (modalHeight < windowHeight ? 'top:calc(50% - ' + modalHeight / 2 + 'px)' : 'top:' + setTopPosition + 'px;') : 'top:0px'};">
            <div
                in:animate
                class="OBox df flex-wrap flex-row flex-dc {!fullSize ? 'b-r shadow_l' : ''} {look == 'crystal'
                    ? 'bg-transparent'
                    : ''} w100 {componentClass}"
                class:justify-content-center={fullSize}
                class:align-items-center={fullSize}
                style={fullSize ? (!centerAlign ? 'padding-top:10vh;max-width:' + width + 'px;' : 'max-width:' + width + 'px;') : undefined}
                bind:offsetWidth={modalWidth}
                bind:offsetHeight={modalHeight}>
                <!-- OB TITLE AND ICON -->
                {#if icon != '' && icon != undefined}
                    <div class="OBIcons AlignCenter">
                        <SvgIcon {icon} className="AlignCenter" size={iconSize} />
                    </div>
                {/if}
                {#if title != ''}
                    <div class="OBTitle df w100 {titleClass}" class:pt0={icon} class:flex-jc={widget} class:justify-content-center={fullSize}>
                        {#if widget}
                            <h3 class="mSleek_title text-center wrap">{title}</h3>
                        {:else}
                            <h2 class="mSleek_title">{title}</h2>
                        {/if}
                    </div>
                {/if}
                <slot name="subtitle" />
                <!-- OB CONTENT -->
                {#if text != '' || (hasSlots && !hideContent)}
                    <div
                        class="OBContent df w100 {contentClass}"
                        class:flex-jc={widget}
                        class:my-4={fullSize}
                        class:pt0={title || icon}
                        class:bg-white={look == 'crystal'}>
                        <form class="w100">
                            {#if text != ''}
                                <div class="fs110" class:mb-3={hasSlots} class:text-center={widget}>
                                    {@html text}
                                </div>
                            {/if}
                            <slot />
                        </form>
                    </div>
                {/if}
                <!-- OB FOOT -->
                <div class="OBFoot df w100 jc-c i-vc b-r-b-l b-r-b-r {fullSize ? 'gap-2' : 'gap-1'}" class:flex-dc={widget || fullSize}>
                    {#if !hidePrimaryButton}
                        <Button
                            kind={actionKind}
                            text={actionText}
                            size="lg"
                            disabled={disabledAction}
                            onClick={postURL == '' && !validate ? (message || singleAction ? () => close(false) : submit) : undefined}
                            postURL={postURL || undefined}
                            postData={postData || undefined}
                            validate={validate || undefined}
                            on:submit={submit} />
                    {/if}
                    {#if !singleAction || hidePrimaryButton}
                        <Button
                            kind="default"
                            className={widget || fullSize ? 'round' : ''}
                            size={widget || fullSize ? 'sm' : 'lg'}
                            text={closeButtonText}
                            onClick={() => close(true)} />
                    {/if}
                </div>
            </div>
        </div>
    </div>
{/if}

<svelte:window
    bind:innerHeight={windowHeight}
    bind:innerWidth={windowWidth}
    on:resize={() => {
        modalWidth = modalBox.offsetWidth;
        setTopPosition = window.scrollY;
    }} />

<style>
    .bbModal {
        position: absolute;
        z-index: 500;
        width: 100% !important;
        height: 100% !important;
        min-height: 100vh !important;
        top: 0 !important;
        left: 0 !important;
        right: 0 !important;
        bottom: 0 !important;
    }
    .bbModal[data-count='2'] {
        z-index: 502;
    }
    .bbModal[data-count='3'] {
        z-index: 503;
    }

    .bbModal.full + .bbModal[data-count='2'] .OBBG,
    .bbModal.full + .bbModal[data-count='3'] + .bbModal[data-count='3'] .OBBG {
        -webkit-backdrop-filter: blur(3px);
        backdrop-filter: blur(3px);
        background: hsl(0deg 0% 96% / 83%);
    }
    .bbModal.full + .bbModal[data-count='2'] .OBox,
    .bbModal.full + .bbModal[data-count='2'] + .bbModal[data-count='3'] .OBox {
        box-shadow: var(--shadow-xl);
    }

    .OBBG {
        position: fixed;
        top: 0;
        left: 0;
        right: 0;
        bottom: 0px;
        background: #050a1396;
        z-index: 1;
    }
    .OBoxWrapper {
        z-index: 2;
        position: absolute;
        top: 0;
    }
    .OBoxWrapper.mounted {
        transition: top 0.2s ease;
    }
    .OBoxWrapper.fixed {
        position: fixed;
    }
    .OBox {
        background-color: white;
    }
    .OBoxWrapper.full .OBox {
        width: 100%;
        height: 100%;
    }
    .OBIcons {
        padding: 25px;
    }
    .OBTitle {
        padding: 25px;
    }
    .OBTitle h2,
    .OBTitle h3 {
        margin: 0 !important;
    }
    .OBContent {
        padding: 25px;
    }
    .OBoxWrapper:not(.full) .OBFoot {
        padding: 25px;
        background-color: #f8f9fb;
    }
    .widget .OBFoot {
        background-color: none;
    }
    :global(.OBFoot button) {
        font-size: 14px;
        font-weight: 600;
        margin: 0 3px;
        border-width: 2px;
        min-width: 100px;
    }
    :global(.widget .OBFoot button) {
        margin-bottom: 5px;
    }
    :global(.widget .OBFoot button:last-child) {
        margin-bottom: 0;
    }

    /* full page modal version */
    .OBBG.full {
        background: white;
    }
    .OBoxWrapper.full {
        overflow-y: auto;
        z-index: 2;
        position: fixed;
        top: 0;
        width: 100vw !important;
        height: 100vh !important;
        max-width: 100% !important;
        max-height: 100% !important;
        padding: 0 !important;
        margin: 0 !important;
    }
    .OBoxWrapper.full .OBox {
        max-height: 90vh !important;
        height: auto !important;
    }
    .OBoxWrapper.full .OBIcons {
        padding-top: 0;
    }
    .OBoxWrapper.full .OBContent {
        box-shadow: var(--shadow-l);
        border-radius: var(--border-radius);
    }
    .OBoxWrapper.full .OBFoot {
        padding-bottom: 30px;
    }

    :global(.OBoxWrapper.full .OBFoot button.btn-primary) {
        width: 100%;
    }

    /* DESKTOP */
    @media (min-width: 992px) {
        :global(.OBoxWrapper.full .OBFoot button.btn-primary) {
            max-width: 250px;
        }
        .OBoxWrapper.full {
            overflow-y: scroll;
        }
    }

    /* MOBILE */
    @media (max-width: 767px) {
        .OBoxWrapper.full .OBox {
            max-height: 95vh !important;
            height: auto !important;
        }
    }
</style>
