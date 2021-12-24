<script type="ts">
    import { onMount } from 'svelte';
    import Components from '../services/listComponents';
    import ModalHandler from '../components/modals/ModalHandler.svelte'
    import '../services/tippy';

    export let component = "";

    let LoadComponent : any;
    let passProps = $$props;
    let componentName = '';
    let firstLoad = passProps.firstLoad ? passProps.firstLoad : false;

    onMount(async () => {
        const res = await Components.Get(component);
		LoadComponent = res.load;
        componentName = res.name;
    });
</script>

{#if firstLoad}
    <ModalHandler />
{/if}
<svelte:component this={LoadComponent} {...passProps}></svelte:component>


