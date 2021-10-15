<script lang="ts">
    import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch';
    import {Label,Button} from '../../services/elements';
    import InvoiceStatus from './InvoiceStatus.svelte';
    import QR from './QR.svelte';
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

        <div class="dt w100 mb-3">
            <h5 class="t-6 fl cl">Invoice #{invoice.invoices[0].id}</h5>
            <span class="invoiceStatus t-6 fr cr clearfix"><InvoiceStatus status={invoice.invoices[0].invoiceStatus} /></span>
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
                <span class="db fr cb wa"><span class="muted">Due Date:</span> {FormatString.Date(invoice.invoices[0].dueDate)}</span>
                <span class="db fr cb wa mb-2"><span class="muted">Expiration Date:</span> {FormatString.Date(invoice.invoices[0].expirationDate)}</span>
                {#if invoice.invoices[0].invoiceStatus == 4}
                    <span class="db fr cb wa text-success fs110"><span class="muted">Paid Amount:</span> <b>{FormatString.Currency(invoice.invoices[0].totalPaid)}</b></span>
                {/if}
                <span class="db fr cb wa fs120"><span class="muted">Due Amount:</span> <b>{FormatString.Currency(Number(invoice.invoices[0].totalValue) - invoice.invoices[0].totalPaid)}</b></span>
            </div>
        </div>

        <Label text="Items"/>

        <div class="row mb-2">
            {#each invoice.invoices[0].items as item,i}
            <div class="col-12 col-6">
                <div class="bg-white shadow_m mb-3 b-r p20">
                    <div class="row">
                        <div class="col-6">
                            <span class="muted fs80">ID: {item["id"]}</span>
                            <span class="db fs110">{item["item"]}</span>
                            <span class="db fs90">{item["description"]}</span>
                        </div>
                        <div class="col-6">
                            <div class="d-flex justify-content-end gap-5">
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
            <div class="col-6">
                {#if invoice.invoices[0]["memo"]}
                    <Label text="Additional Note"/>
                    <span class="db">{invoice.invoices[0]["memo"]}</span>
                {/if}
            </div>
            <div class="col-6">
                <span class="fr cr fs110 mb-1"><span class="muted">Total:</span> <b>{FormatString.Currency(invoice.invoices[0].totalValue)}</b></span>
                {#if invoice.invoices[0].exchangeFee > 0}
                    <span class="f-i fr cr fs90"><span class="muted">Included Exchange Fees:</span> <b>{FormatString.Currency(invoice.invoices[0].exchangeFee)}</b></span>
                {/if}
            </div>
        </div>


        {#if invoice["invoices"][0].invoiceStatus != 3 && invoice["invoices"][0].invoiceStatus != 5 } <!-- not expired or partially paid expired or not waiting payment-->
            <div class="mb-4">
                <h6 class="t-6">Unpaid Invoice</h6>
                <p>Please pay the invoice by {FormatString.Date(invoice["invoices"][0].dueDate)}.</p>
                <Button text="Pay Now" size="lg" onClick={()=>payInvoice()}/>
                <Button text="Close" size="lg" kind="default" onClick={()=> window.close()}/>
            </div>

            <div class="mmaxw100 maxw60 tmaxw100 mb-5">
                <!-- {#each invoice["invoices"][0]["paymentMethods"] as method,i}
                    {#if method["walletAddress"]}
                        <div class="d-flex bg-white p20 b-r gap-3 mb-3 shadow_m">
                            <div class="me-2 invoiceQR_sm">
                                <QR value="{method["walletAddress"]}" title="Payment Address" text="Asset: <b>{method["coinCode"]}</b><br><div class='alert alert-warning p5 mb-2 mt-3 fs90'>Only send {method["coinCode"]} to this wallet address!</div>"/>
                            </div>
                            <div class="minw10">
                                <Label text="Asset"/>
                                <SvgIcon coinCode={method["coinCode"]} size="xxs" />
                            </div>
                            <div>
                                <Label text="Payment Address"/>
                                <div class="d-flex i-vc">
                                    <span class="walletAddress t-6 fs80 nowrap lh-1 me-2">{method["walletAddress"]}</span>
                                    <Button icon="clipboard" data-tip="Copy to Clipboard" size="sm" kind="default" clipboard={method["walletAddress"]} />
                                </div>
                                
                            </div>
                        </div>
                    {/if}
                {/each} -->
            </div>
        {/if}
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