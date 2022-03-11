<script lang="ts">
    import {Modal} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';

    export let open = false;
    export let title = "";
    export let text = "";
    // export let data = [];
    export let width = 900;
    export let actionText = "";
    export let kind = "full"

    const dispatch = createEventDispatcher();
   
</script>


{#if open}
    <svelte:component
        bind:open={open}
        text={text}
        this={Modal}
        title={title}
        width={width}
        kind={kind}
        actionText={actionText ? actionText : undefined}
        message= {!actionText ? true : undefined}
        singleAction= {!actionText ? true : undefined}
        {...$$restProps}
        on:close={()=> dispatch("close")}
        on:clickclose={()=> dispatch("clickclose")}
    >
    <div slot="subtitle" class="w100" class:dn-i={!$$slots.subtitle}><slot name="subtitle"/></div>
    <slot/>
    </svelte:component>
{/if}

<style>

</style>
