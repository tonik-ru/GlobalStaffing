<script type="ts">
    import { onMount } from 'svelte';
    import Components from '../services/listComponents';
    import '../services/tippy';
    // import Router from 'svelte-spa-router'
    // import routes from '../services/routes'

    export let component = "";

    let LoadComponent : any;
    let passProps = $$props;
    let componentName = '';
    //let firstLoad = passProps.firstLoad ? passProps.firstLoad : false;

    onMount(async () => {
        const res = await Components.Get(component);
		LoadComponent = res.load;
        componentName = res.name;
    });
</script>

<!-- Need to opt out for Header, cause it will load always -->
<!-- so when not LoadComponent its the asp.net file -->

<!-- Or Add a logic to detect asp.net pages -->
<!-- 
{#if !LoadComponent && componentName != 'Header'}
    <Router {routes} />
{/if} -->

<svelte:component this={LoadComponent} {...passProps}></svelte:component>


