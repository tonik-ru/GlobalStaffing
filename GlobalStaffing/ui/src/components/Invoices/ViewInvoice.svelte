<script lang="ts">
    import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch';
    import {Label,Button} from '../../services/elements';
    import InvoiceStatus from './InvoiceStatus.svelte';
    import {FormatString} from '../../services/utilities/format';

    let url = window.location.search;
    if (url) {
        url = url.split("url=")[1].split("id=")[0];
    }
    
    let invoice;
    const loadInvoice = async () => {
        const response = await fetch.POSTJSON("transactionsGetInvoices", {publicID:url});
        if (response.ok) {
            invoice = await response.json();  
        }
        console.log(invoice);
        
    }

    loadInvoice();

    let modalComponent;
    let modalOpen;
    let passData;

    const payInvoice = async () => {
        const response = await fetch.POSTJSON("RequestInvoicePayment", {publicID:invoice.invoices[0].publicURL, amountFiat: invoice.invoices[0].totalValue});
        if (response.ok) {
            let payObject = await response.json();
            import('./../modals/InvoicePay.svelte').then(component => {
                modalComponent = component.default;
                modalOpen = true;
                passData = {invoice:invoice.invoices[0], payment:payObject}
            });
        }
        
    }

</script>

<div class="container page_main clearfix">
    {#if invoice}

        <div class="d-flex d-md-table w100 mb-3 flex-column-reverse align-items-center">
            <h5 class="t-6 fl cl">Invoice #{invoice.invoices[0].id}</h5>
            <span class="invoiceStatus t-6 fr cr clearfix mz8 mb-2 mb-lg-0"><InvoiceStatus status={invoice.invoices[0].invoiceStatus} /></span>
        </div>

        <div class="w100 d-flex gap-5 justify-content-between mb-4">
            <div class="d-flex align-items-start flex-column">
                <Label text="Invoice Information"/>
                <div>{invoice.invoices[0].toCustomer.company}</div>
                <div>{invoice.invoices[0].toCustomer.address1}</div>
                {#if invoice.invoices[0].toCustomer.state}
                    <div>{invoice.invoices[0].toCustomer.city} {invoice.invoices[0].toCustomer.state} {invoice.invoices[0].toCustomer.zip}</div>
                {/if}
                <div>{invoice.invoices[0].toCustomer.country}</div>
                {#if invoice.invoices[0].toCustomer.email}
                    <div>{invoice.invoices[0].toCustomer.email}</div>
                {/if}
            </div>
            <div class="d-flex align-items-end flex-column">
                <span class="db fr cb wa mfs90"><span class="muted">Due Date:</span> {FormatString.Date(invoice.invoices[0].dueDate)}</span>
                <span class="db fr cb wa mb-0 mb-lg-2 mfs90"><span class="muted">Expiration Date:</span> {FormatString.Date(invoice.invoices[0].expirationDate)}</span>
                {#if invoice.invoices[0].invoiceStatus == 4}
                    <span class="db fr cb wa text-success fs110 mfs90"><span class="muted">Paid Amount:</span> <b>{FormatString.Currency(invoice.invoices[0].totalPaid)}</b></span>
                {/if}
                <span class="db fr cb wa fs110 mfs100 mfs90"><span class="muted">Due Amount:</span> <b>{FormatString.Currency(Number(invoice.invoices[0].totalValue) - invoice.invoices[0].totalPaid)}</b></span>
            </div>
        </div>

        <Label text="Items"/>

        <div class="row mb-2">
            {#each invoice.invoices[0].items as item,i}
            <div class="col-12 col-6">
                <div class="bg-white shadow_m mb-3 b-r p20">
                    <div class="row">
                        <div class="col-12 col-md-6">
                            <span class="muted fs80">ID: {item["id"]}</span>
                            <span class="db fs110">{item["item"]}</span>
                            <span class="db fs90">{item["description"]}</span>
                        </div>
                        <div class="col-12 col-md-6 mt-2 mt-md-0">
                            <div class="d-flex justify-content-md-end justify-content-between gap-5">
                                <div class="minw20">
                                    <Label text="Quantity"/>
                                    <span>{item["qty"]}</span>
                                </div>
                                <div class="minw20">
                                    <Label text="Price/Unit" />
                                    <span>{FormatString.Currency(item["price"])}</span>
                                </div>
                                <div class="text-end minw15">
                                    <Label text="Total" />
                                    <span><b>{FormatString.Currency(Number(item["price"] * item["qty"]))}</b></span>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
            {/each}
        </div>

        <div class="row mb-4">
            {#if invoice.invoices[0]["memo"]}
            <div class="col-12 col-md-6 mb-3 mb-md-0">
                    <Label text="Additional Note"/>
                    <span class="db">{invoice.invoices[0]["memo"]}</span>
                </div>
            {/if}
            <div class="col-12 {invoice.invoices[0]["memo"] ? "col-md-6" : ""}">
                <span class="fr cr fs110 mfs120 mb-1 mfn mAlignCenter"><span class="muted">Total:</span><b class="ms-1">{FormatString.Currency(invoice.invoices[0].totalValue)}</b></span>
                {#if invoice.invoices[0].exchangeFee > 0}
                    <span class="f-i fr cr fs90"><span class="muted">Included Exchange Fees:</span> <b>{FormatString.Currency(invoice.invoices[0].exchangeFee)}</b></span>
                {/if}
            </div>
        </div>

        <div class="mb-4 text-center text-md-start">
            <!--None = 0
                Paid = 1
                NotPaid = 2
                Expired = 3
                PartialPaid = 4
                ExpiredPartialPaid = 5
                WaitingPayment = 6-->
            {#if invoice["invoices"][0].invoiceStatus == 0 || invoice["invoices"][0].invoiceStatus == 2 ||invoice["invoices"][0].invoiceStatus == 4} 
                <h6 class="t-6">Unpaid Invoice</h6>
                <p>Please pay the invoice by {FormatString.Date(invoice["invoices"][0].dueDate)}.</p>
                <div class="d-flex gap-2 justify-content-md-start justify-content-center flex-column flex-md-row">
                    <Button text="Pay Now" size="lg" onClick={()=>payInvoice()}/>
                    <Button text="Close" size="lg" kind="default" onClick={()=> window.close()}/>
                </div>
            {:else}
                <Button text="Close" size="lg" kind="primary btn-w1" onClick={()=> window.close()}/>
            {/if}
        </div>
    {/if}
</div>

{#if modalOpen}
    <svelte:component
        this={modalComponent}
        bind:open={modalOpen}
        data={passData}
    />
{/if}
        
        <!-- data={passData}
        bind:passAction={passAction}
        on:newRecipient={()=>addNewRecipient()}
        on:save={()=>reloadRecipients()}
        on:close={typeof modalCloseEvent == "function" ? ()=>modalCloseEvent() : undefined} -->
<style>
    :global(.invoiceQR_sm img) {max-width:50px;}
</style>