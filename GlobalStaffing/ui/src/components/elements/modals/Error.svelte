<script lang="ts">
    import {Modal} from './../../../services/elements';

    export let open = false;
    export let title = "Error";
    export let text = "";
</script>


{#if open}
<svelte:component bind:open={open} this={Modal} title={title} kind="danger" text={text} />
{/if}