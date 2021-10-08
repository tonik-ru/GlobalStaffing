<script lang="ts">
    import fetch from '../../services/utilities/fetch';
    import {SvgIcon} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';
	
	export let text: any = "";
    export let onClick: any = [];
    export let postURL : string = ""; // API URL where to submit serialized string after validating included form elements // checks automatically
    export let postForm : string = ""; // Either class name or ID to identify parent element of form elements // parses and validates automatically // if empty, logic will try to get it automatically for general cases
    export let postData : any = undefined; 
    export let postJSON : object = undefined; 
    export let kind:any = "primary";
    export let size:string = "";
    export let className : string = "";
    export let successMessage : string = ""
    export let icon : string = ""
    export let iconAlign : string = "left"
    export let iconSize : string = "sm"
    export let iconOnly = undefined;
    export let coinCode : string = ""; 
    export let showCoinCode = false;
    export let clipboard : string = "";


    let postFunction : any = undefined;
    let modalComponent;
    let modalOpen = false;
    let modalProps = {};
    let responseData=[];

    let responseOK = false;

    const dispatch = createEventDispatcher();

    // if icon_only is true then no margin issue. also default icon_align is left
    //$: icon_align = icon_only ? '' : icon_align == '' ? 'left' : icon_align;

    if (postURL != "" && postForm != "") {
        postFunction = event => {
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
                                import('./Modal.svelte').then(res => {
                                    if (resp.ok) {
                                        modalOpen = true;
                                        modalProps["title"] = "Success";
                                        modalProps["text"] = successMessage;
                                        modalProps["kind"] = "success";
                                        modalComponent = res.default;
                                        responseOK = true;
                                    }
                                });
                            });
                        }
                    }
                });
            }
            
        }
    } else if(postURL != "" && (postData != undefined)) {
        postFunction = event => {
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
    } else if (postURL != "" && postJSON != undefined) {
        postFunction = async () =>  {
            const save = await fetch.SAVEJSON(postURL,postJSON);
            
            let resp = await save;
            let respBody = await save.json();
            
            if (resp.ok) {
                import('../modals/Success.svelte').then(res => {
                    modalOpen = true;
                    if (successMessage != "") {
                        modalProps["text"] = successMessage;
                    }
                    modalComponent = res.default;
                });
                responseOK = true;
            } else {
                import('../modals/Error.svelte').then(res => {
                    modalOpen = true;
                    responseData = respBody;
                    // if (respBody.ExceptionType != undefined && respBody.ExceptionType != "") {
                    //     modalProps["text"] = "<span class='dt wa AlignCenter fs70'>"+respBody.ExceptionType+"</span>" + "<div class='dt w100 text-center mb-2'>" + respBody.Message +"</div>" + "<div class='db w100 text-center' style='font-size:11px; max-height:200px; overflow-y:auto;'>" + respBody.StackTrace + "</div>" ;
                    // } else {
                    //     if (respBody.Message != undefined && respBody.Message != "") {
                    //         modalProps["text"] = respBody.Message;
                    //     }
                    // }
                    modalComponent = res.default;
                });
                responseOK = false;
            }
        }
    }

    let hcTmr;
    let hcTmr2;
    let originalIcon = icon;
    const handleClipboard = async () => {
        navigator.clipboard.writeText(clipboard).then(function() {
            icon = "animated-fixed-loader";
            clearTimeout(hcTmr);
            hcTmr = setTimeout(function() {
                icon = "check-black";
                clearTimeout(hcTmr2);
                hcTmr2 = setTimeout(() => {
                    icon = originalIcon;
                    clearTimeout(hcTmr);
                }, 2000);
            }, 950);
        }); 
    }

</script>
<button
    class="btn btn-{kind}{size!="" ? " btn-"+size : ""}{className != "" ? " " + className : ""}{text==""?" iconOnly":""}"
    on:click|preventDefault={onClick}
    on:click|preventDefault={postFunction}
    on:click|preventDefault={clipboard!=""? ()=>handleClipboard() : undefined}
    {...$$restProps}
    >
    {#if (icon != "" || coinCode != "") && (iconAlign == 'left' || iconOnly != undefined)}
    <SvgIcon {icon} size={iconSize} {coinCode} {showCoinCode} {iconAlign} className="button-{size}{text==""?" iconOnly":""}" />
    {/if}
    {#if icon == "" || ((icon != "" || coinCode != "") && iconOnly == undefined)}{text}{/if}
    {#if (icon != "" || coinCode != "") && iconAlign == 'right'}
        <SvgIcon {icon} size={iconSize} {coinCode} {showCoinCode} {iconAlign} className="button-{size}{text==""?" iconOnly":""}"/>
    {/if}
    </button>

<!-- OverlayBox for post response message popups-->
{#if modalOpen}
<svelte:component
    bind:open={modalOpen}
    this={modalComponent}
    data={responseData}
    {...modalProps}
    on:close={()=> responseOK ? dispatch("submit") : undefined}
/>
{/if}