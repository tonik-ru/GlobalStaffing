<script lang="ts">
    import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch';
    import { onMount } from 'svelte';
    import QrCode from "svelte-qrcode";
    import {Tabs} from '../../services/elements';

    let url = window.location.search;
    if (url) {
        url = url.split("url=")[1].split("id=")[0];
    }
    
    let invoice;
    const loadInvoice = async () => {
        const response = await fetch.POST("transactionsGetInvoices", {publicID:url})
        invoice = await response.json();  
    }

    loadInvoice();

    let activeComponent;

</script>

<div class="container">
    {#if invoice}
        <div class="db fl cb bg-white p10 ss b-r">
            <QrCode value="{invoice.invoices[0].paymentMethods[0].walletAddress}" width="100" />
        </div>
    {/if}
</div>