<script lang="ts">
    import { Button } from '../services/elements';
    import { url,goto, node, activeRoute } from '@roxi/routify'
    import Header from "../components/Header/Header.svelte";
    import {accountInformation} from '../services/utilities/stores'

    if (!$accountInformation || $accountInformation.loginStatus != 200) {
        $goto("./login")
    }

</script>

{#if $accountInformation && $accountInformation.loginStatus === 200}
    <Header/>
    <main class="{$activeRoute.leaf?.node?.meta?.wide ? "mt-0 mb-4" : "my-4"}">
        <div class="{$activeRoute.leaf?.node?.meta?.wide ? "container-fluid p-0" : "container"} mainContainer">
            <slot />
        </div>
    </main>
{/if}