<!-- routify:meta reset -->
<script context="module">
    import {writable} from 'svelte/store'
    export const headerH = writable(undefined);

</script>
<script lang="ts">
    import { url,goto } from '@roxi/routify'
    import Header from "../../components/Header/Header.svelte";
    import {accountInformation} from '../../services/utilities/stores'
    import { onMount } from 'svelte';

    if (!$accountInformation || $accountInformation.loginStatus != 200) {
        $goto("./login")
    }

    $headerH = 117;
    let header;
    onMount(async ()=> {
        header = document.getElementById("bbHeader");
        setTimeout(async()=> {
            await handleResize();
        },100)
    });

    const handleResize = async () => {
        if (header) {
            $headerH = header.clientHeight;
        }
    }

</script>
{#if $accountInformation && $accountInformation.loginStatus === 200}
    <Header/>
    <slot options={{noScroll: true}} />
{/if}

<svelte:window on:resize={handleResize}/>