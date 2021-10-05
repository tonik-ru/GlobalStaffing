<script lang="ts">
    import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch';
    import { onMount } from 'svelte';
    import QrCode from "svelte-qrcode";

    let url = window.location.search;
    let id="";
    if (url) {
        url = url.split("url=")[1].split("id=")[0];
    }

    console.log(url);
    
    let invoice;
    const loadInvoice = async () => {
        const response = await fetch.POST("transactionsGetInvoices", {publicID:url})
        invoice = await response.json();  
        console.log(invoice["invoices"][0]);

    }

    loadInvoice();

</script>

{#if invoice}
    <QrCode value="{invoice.invoices[0].paymentMethods[0].walletAddress}" />
{/if}