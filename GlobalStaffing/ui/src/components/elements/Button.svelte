<script lang="ts">
    import fetch from '../../services/utilities/fetch';
    import {SvgIcon} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';
	
	export let text: any = "";
    export let onClick: any = [];
    export let postURL : string = ""; // API URL where to submit serialized string after validating included form elements // checks automatically
    export let postForm : string = ""; // Either class name or ID to identify parent element of form elements // parses and validates automatically // if empty, logic will try to get it automatically for general cases
    export let postData : any = undefined; 
    export let kind:any = "primary";
    export let size:string = "";
    export let className : string = "";
    export let style : string = "";
    export let successMessage : string = ""
    export let icon : string = ""
    export let iconAlign : string = "left"
    export let iconOnly = undefined


    let postFormFunc : any = undefined;
    let OverlayBoxComponent;
    let OBProps = {};
    let OBOpen = false;

    const dispatch = createEventDispatcher();

    // if icon_only is true then no margin issue. also default icon_align is left
    //$: icon_align = icon_only ? '' : icon_align == '' ? 'left' : icon_align;

    if (postURL != "" && postForm != "") {
        postFormFunc = event => {
            let target = event.target;
            let parentForm = undefined;
            if (postForm == "") {
                if (target && target.closest(".OverlayBox").length > 0) parentForm = document.querySelector(".OverlayBox");
                else parentForm = target != undefined ? target.parentNode.parentNode : undefined;
            } else {
                parentForm = postForm.startsWith("#") ? document.querySelector(postForm) : document.querySelector("#"+postForm);
                if (parentForm == undefined) parentForm = postForm.startsWith(".") ? document.querySelector(postForm) : document.querySelector("."+postForm);
            }
            if (parentForm != undefined) {
                import('../../services/utilities/serialize').then(res => {
                    let ser = res.Serialize(parentForm);
                    if (!ser) {
                        parentForm.scrollIntoView({behavior: 'smooth'});
                    } else {
                        let resp;
                        if (successMessage == "") {
                            fetch.POST(postURL, ser).then(res => {
                                resp = res;
                                if (resp.ok) {
                                        dispatch("submit");
                                    } else {
                                        alert("Problem submitting from Button component");
                                    }
                            });
                            dispatch("submit");
                        } else {
                            fetch.POST(postURL, ser).then(res => {
                                resp = res;
                                import('../elements/Overlaybox.svelte').then(res => {
                                    if (resp.ok) {
                                        OBOpen = true;
                                        OBProps["title"] = "Success";
                                        OBProps["text"] = successMessage;
                                        OBProps["kind"] = "success";
                                        OverlayBoxComponent = res.default;
                                        
                                    } else {
                                        dispatch("submit");
                                    }
                                });
                                
                            });
                        }
                    }
                });
            }
            
        }
    } else if(postURL != "" && postData != undefined) {
        postFormFunc = event => {
            let processData;
            if (typeof postData == "string") {
                // Expected serialized string, example: ?id=1&value=100 // ? at the beginning is optional and will be added automatically if missing
                processData = postData.startsWith("?") ? postData : "?" + postData;
            } else {
                processData = postData;
            }

            let resp;
            let a = typeof processData == "object" ? postURL : postURL + processData
            let b = typeof processData == "object" ? processData : {};
            fetch.POST(a, b).then(res => {
                resp = res;
                if (resp.ok) {
                    dispatch("submit");
                } else {
                    alert("Problem submitting");
                }
            });
        }
    }

</script>

<button
    class="btn btn-{kind}{size!="" ? " btn-"+size : ""}{className != "" ? " " + className : ""}"
    style={style != "" ? style : undefined}
    on:click|preventDefault={onClick}
    on:click|preventDefault={postFormFunc}
    {...$$restProps}
    >
    {#if icon != "" && (iconAlign == 'left' || iconOnly != undefined)}
    <SvgIcon {icon} {iconAlign} {size} />
    {/if}
    {#if icon == "" || (icon != "" && iconOnly == undefined)}{text}{/if}
    {#if icon != "" && iconAlign == 'right'}
        <SvgIcon {icon} {iconAlign} {size}/>
    {/if}
    </button>

<!-- OverlayBox for post response message popups-->
{#if OBOpen}
<svelte:component bind:open={OBOpen} this={OverlayBoxComponent} {...OBProps} on:close={()=> dispatch("submit")}/>
{/if}