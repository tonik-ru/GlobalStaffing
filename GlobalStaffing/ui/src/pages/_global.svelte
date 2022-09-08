<script lang="ts">
    import { ModalHandler } from '../services/elements';
    let modalOpen = false
    export let context
    const isRoot = !context.parentContext.parentContext;

</script>

{#if isRoot}
    <ModalHandler bind:open={modalOpen} uniqueID={1} />
{/if}
<slot options={{noScroll: true}} />
