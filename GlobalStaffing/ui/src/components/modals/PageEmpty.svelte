<script lang="ts">
    import {Modal} from '../../services/elements';
    export let open = false;
    export let title = "";
    export let text = "";
    export let data = [];

   
</script>


{#if open}
<svelte:component
    bind:open={open}
    text={text}
    this={Modal}
    title=""
    width=600
    kind="full"
    actionText=""
    {...$$restProps}
>
    <slot/>
</svelte:component>
{/if}

<style>

</style>