<script lang="ts">
    import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
    import {Modal, Link} from '../../services/elements';
    import QrCode from "svelte-qrcode";
    import { createEventDispatcher } from 'svelte';

    export let value = "";
    export let size = "60";
    export let title = "";
    export let text = "";

    let open = false;
    const dispatch = createEventDispatcher();

 
</script>

<Link onClick={()=>open=true}>
    <QrCode value={value} size={size} padding="0" />
</Link>

{#if open}
    <svelte:component bind:open={open} this={Modal} title={title} text={text} width="500" widget kind="noaction" on:close={()=> dispatch("close")}>
        <span class="AlignCenter">
            <QrCode value={value} size="300" padding="0" />
        </span>
    </svelte:component>
{/if}