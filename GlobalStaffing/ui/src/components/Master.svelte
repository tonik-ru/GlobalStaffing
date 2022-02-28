<script type="ts">
    import { onMount } from 'svelte';
    import Components from '../services/listComponents';
    import '../../public/tippy';
    import Header from './Header/Header.svelte';

    export let component = "";
    let LoadComponent : any;
    let passProps = $$props;
    let componentName = '';

    onMount(async () => {
        const res = await Components.Get(component);
		LoadComponent = res.load;
        componentName = res.name;
    });

    let aspxRoutes = [
        '/Recipient',
        '/Profile/Income',
        '/Accounts',
        '/GiftCards',
        '/settings',
        '/wallets'
        // can add more
    ];
    
    $: url = window.location.pathname;

</script>

<!-- Need to remove Header from listComponents -->
{#if aspxRoutes.indexOf(url) == -1}

    <Header {...passProps} />
    <svelte:component this={LoadComponent} {...passProps}></svelte:component>
{:else}
    <!-- aspx route -->
    <Header {...passProps}/>
{/if}

