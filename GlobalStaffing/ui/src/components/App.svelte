<script type="ts">
    import { onMount } from 'svelte';
    import _ from '../services/utilities/languages';

    export let component = "";
    let LoadComponent : any;
    let passProps = $$props;
    let firstLoad = passProps.firstLoad ? passProps.firstLoad : false;

    onMount(async () => {
        if (firstLoad) {
            // download languages only on first load (page refresh will trigger first load again)
            // add logic to prevent unnecessary api calls // maybe language version from server in a cached fetch?
            await _.LoadLanguage();
        }
        // const delay = ms => new Promise(res => setTimeout(res, ms));
        // await delay(3000);

        switch (component) {
            // List of all callable components from outside svelte app
            // !! ONLY INCLUDE COMPONENTS THAT ARE CALLED FROM OUTSIDE SVELTE APP !!
            // When new component is created, please add it as a case here
            // case name ie "GiftCards" is extract from ID that calls it from outside svelte app
            // example <div id="bbaSvelte-GiftCards"></div> splits ID "bbaSvelte-" "GiftCards" and takes second part as case
            case "GiftCards":           
                    LoadComponent = (await import('./GiftCards.svelte')).default;          
                break;
            case "Approvals":           
                    LoadComponent = (await import('./Approvals.svelte')).default;          
                break;   
            case "Test":
                    LoadComponent = (await import('./Test.svelte')).default;
                break;
            // End Components List 
        }
    });
</script>
<svelte:component this={LoadComponent} {...passProps}></svelte:component>
