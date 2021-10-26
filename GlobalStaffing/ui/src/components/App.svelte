<script type="ts">
    import { onMount } from 'svelte';
    import _ from '../services/utilities/languages';
    import Components from '../services/listComponents';
    import { getCookie,deleteCookie } from '../services/utilities/cookie'
    import '../services/tippy';

    export let component = "";

    let LoadComponent : any;
    let passProps = $$props;
    let firstLoad = passProps.firstLoad ? passProps.firstLoad : false;
    let dictDate = passProps.dictDate ? passProps.dictDate : "";
    let storedDictDate = passProps.storedDictDate ? passProps.storedDictDate : "";
    let resetCookie = getCookie("reloadDict");

    onMount(async () => {
        if (firstLoad) {
            if (!resetCookie && (dictDate != "" && storedDictDate != "") && (dictDate == storedDictDate) && localStorage.getItem("dictLabel") && localStorage.getItem("dictLabel") != null && localStorage.getItem("dictLabel") != "undefined") {
                    console.log("dates match")
                    await _.LoadLanguage(false);
            } else {
                let nDate = dictDate != "" ? dictDate : "1";
                localStorage.setItem("dictDate", nDate);
                console.log("downloading dictionary");
                if (resetCookie) deleteCookie("reloadDict");
                // download languages only on first load (page refresh will trigger first load again)
                // add logic to prevent unnecessary api calls // maybe language version from server in a cached fetch?
                await _.LoadLanguage(true);
            }
        }
        // const delay = ms => new Promise(res => setTimeout(res, ms));
        // await delay(3000);

        const res = await Components.Get(component);
		LoadComponent = res.load;
        
    });
</script>
<svelte:component this={LoadComponent} {...passProps}></svelte:component>

