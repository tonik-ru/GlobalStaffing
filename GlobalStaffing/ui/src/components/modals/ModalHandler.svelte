<!--
    BBA Modal Handler
    Developer: Nejc Fleimisch Bezlaj
    *This component has two different approaches to usage. It can be used to easily trigger a modal box from services/js/ts files.
    ** One instance is added on App.svelte which serves as a universal modal box component, it is accessed using stores, class to use it is ModalCreate
        -> This method supports all features, except dispatching into parent component. If you need dispatch, use second approach
    *** Second way of using it is by adding it as component into your component <ModalHandler/> and accessing normally using props. Dispatch will work normally.
-->
<script type="ts">
    import {modalHandler, modalReset} from './modalHandler';
    import { createEventDispatcher, onMount } from 'svelte';

    export let type:string = "";
    export let open: boolean = false;
    export let data:any = undefined;
    export let title : string ="";
    export let text: string = "";
    export let uniqueID = 0;
    
    let component = undefined;

    let isInsert = false;
    let beforeMount = true;

    let uniqueIDMount;
    onMount(async ()=> {
        isInsert = true;
        await importModule(type)
        console.log("modalhandler mount")
        uniqueIDMount = uniqueID;
        beforeMount = false;
    });

    const dispatch = createEventDispatcher();

    const importModule = async (type) => {
        console.log("run type select");
        component = undefined;
        type = type.toLowerCase();
        
        switch (type) {
            case "modal":
                await import('../elements/Modal.svelte').then(res => {
                    component = res.default;
                });
                break; 
            case "empty":
            case "":
                await import('../modals/Empty.svelte').then(res => {
                    component = res.default;
                });
                break; 
            case "error":
                await import('../modals/Error.svelte').then(res => {
                    component = res.default;
                });
                break; 
            case "success":
                await import('../modals/Success.svelte').then(res => {
                    component = res.default;
                });
                break; 
            case "pageempty":
                await import('../modals/PageEmpty.svelte').then(res => {
                    component = res.default;
                });
                break;
            case "helpdesk":
                await import('../modals/HelpdeskModal.svelte').then(res => {
                    component = res.default;
                });
                break;
            default:
                await import('../elements/Modal.svelte').then(res => {
                    component = res.default;
                });
                break; 
        }
    }

    $: if (uniqueID && uniqueIDMount == uniqueID && $modalHandler.modalOpen && !beforeMount) {
        console.log("modalhandler create");
        importModule($modalHandler.modalType);
    }

    // $: if ((open) || ($modalHandler && $modalHandler.modalOpen)) { 
    //     importModule(isInsert ? type : $modalHandler.modalType);
    // }

    const handleClose = () => {
        modalReset();
    }

</script>
<!-- MODAL INSERT VERSION -->
{#if component && open && !uniqueID}
    <svelte:component
        bind:open={open}
        this={component}
        data={data ? data : undefined}
        title={title ? title : undefined}
        text={text ? text : undefined}
        caller="mh-i"
        {...$$restProps}
        on:submit={()=> dispatch("submit")}
        on:clickclose={()=> dispatch("clickclose")}
        on:close={()=> {dispatch("close")}}
    >
        <slot/>
    </svelte:component>
{/if}

<!-- MODAL CREATE VERSION -->
{#if component && $modalHandler.modalOpen && uniqueID && uniqueIDMount == uniqueID}
    <svelte:component
        bind:open={$modalHandler.modalOpen}
        this={component}
        data={$modalHandler.modalData ? $modalHandler.modalData : undefined}
        {...$modalHandler.modalProps ? $modalHandler.modalProps : undefined}
        title={$modalHandler.modalTitle ? $modalHandler.modalTitle : undefined}
        text={$modalHandler.modalText ? $modalHandler.modalText : undefined}
        actionText={$modalHandler.modalActionText ? $modalHandler.modalActionText : undefined}
        caller="mh-c"
        {...$$restProps}
        on:close={handleClose}
        on:submit={()=> dispatch("submit")}
        on:clickclose={()=> dispatch("clickclose")}
        on:close={()=> dispatch("close")}
    />
{/if}