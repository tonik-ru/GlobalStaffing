<script lang="ts">
    import {Modal} from './../../../services/elements';

    export let open = false;
    export let title = "Success";
    export let text = "";
</script>


{#if open}
<svelte:component bind:open={open} this={Modal} title={title} kind="success" text={text} />
{/if}