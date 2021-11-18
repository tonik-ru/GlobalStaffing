<script lang="ts">
    import fetch from '../../services/utilities/fetch';
    import { createEventDispatcher } from 'svelte';
	
    export let id = "";
    export let onClick: any = [];
    export let POSTURL : string = ""; // API URL where to submit serialized string after validating included form elements // checks automatically
    export let POSTJSON : object = undefined; 
    export let POSTJSONSAVE : object = undefined; 
    export let response : object = undefined;
    export let className : string = "";
    export let successMessage : string = ""
    export let validate : string = ""; // pass id or class of parent that wraps fields to validate before save
    let valid = true; // default set to valid unless validate function returns false

    let postFunction : any = undefined;
    let validateFunction = undefined;
    let modalComponent;
    export let modalOpen = false;
    let modalProps = {};
    let responseData=[];

    let responseOK = false;

    const dispatch = createEventDispatcher();

    // VALIDATE
    if (validate) {
        import('../../services/utilities/validate').then(validator => {
            validateFunction = validator.Validate;
        });
    }
    
    const handleValidateOnClick = async () => {
        if (onClick && validateFunction) {
            valid = await validateFunction(validate);
            if (valid && typeof onClick == "function") {
                onClick();
            }
        }
    }

    if (POSTURL != "" && POSTJSON) {

        postFunction = async () =>  {
            if (validateFunction) {
                valid = await validateFunction(validate);
                if (!valid) return;
            }

            const save = await fetch.POSTJSON(POSTURL,POSTJSON);
            
            let resp = await save;
            let respBody = await save.json();
            
            if (resp.ok) {
                if (successMessage) {
                    import('../modals/Success.svelte').then(res => {
                        modalProps["text"] = successMessage;
                        modalComponent = res.default;
                        modalOpen = true;
                    });
                }
                responseOK = true;
                if (!modalOpen) {
                    response = respBody;
                    dispatch("submit", {detail : response});
                }
            } else {
                import('../modals/Error.svelte').then(res => {
                    responseData = respBody;
                    modalComponent = res.default;
                    modalOpen = true;
                });
                responseOK = false;
            }
        }

    } else if (POSTURL != "" && POSTJSONSAVE) {
        postFunction = async () =>  {
            if (validateFunction) {
                valid = await validateFunction(validate);
                if (!valid) return;
            }

            const save = await fetch.SAVEJSON(POSTURL,POSTJSONSAVE);
            
            let resp = await save;
            let respBody = await save.json();
            
            if (resp.ok) {
                if (successMessage) {
                    import('../modals/Success.svelte').then(res => {
                        modalProps["text"] = successMessage;
                        modalComponent = res.default;
                        modalOpen = true;
                    });
                }
                responseOK = true;
                if (!modalOpen) {
                    response = respBody;
                    dispatch("submit", {detail : response});
                }
            } else {
                import('../modals/Error.svelte').then(res => {
                    responseData = respBody;
                    modalComponent = res.default;
                    modalOpen = true;
                });
                responseOK = false;
            }
        }
    }


</script>

<div
    id={id || undefined}
    class={className}
    on:click|preventDefault={!validate ? onClick : handleValidateOnClick}
    on:click|preventDefault={postFunction || undefined}
    {...$$restProps}
    >
        <slot />
</div>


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
