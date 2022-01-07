<script lang="ts">
    import _ from '../../services/utilities/languages'
    import {Dropdown, ToggleGroup, SvgIcon, Toggle, Label, Modal, Countdown, Button} from '../../services/elements';
    import {FormatString} from './../../services/utilities/format';
    import QR from './../Invoices/QR.svelte';
    import { createEventDispatcher } from 'svelte';
    import fetch from '../../services/utilities/fetch'

    export let open = false;
    export let title = "Pay Invoice";
    export let text = "";
    export let data = [];

    let asset;
    let availableAssets;
    let networks = [];
    let network;
    let depositInfo;
    let invoice;
    console.log(data);

    if (data) {
        invoice = data["invoice"];
        title = "Pay Invoice #" + data["invoice"]["id"];
        availableAssets = data["payment"];
    }

    const selectAsset = () => {
        network = "";
        depositInfo = undefined;
        for (let a of availableAssets) {
            if (asset == a.coinCode) {
                networks = a.currencies;
                break;
            }
        }
    }

    const generateDeposit = () => {
        for (let a of availableAssets) {
            if (asset == a.coinCode) {
                for (let n of a.currencies) {
                    if (n.network == network) {
                        depositInfo = n
                        break;
                    }
                }
                break;
            }
        }
    }

    const markPaid = async () => {
        if (depositInfo && depositInfo["depositAddress"]) {
            const response = await fetch.POSTJSON("SaveSelectedInvoicePayment", {publicID:invoice.publicURL, coinCode:asset, network:network, walletAddress:depositInfo["depositAddress"] });
            if (response.ok) {
                location.reload();
            }
        } else {
            alert("Please select the asset you want to pay with.")
        }
        
    }

    const dispatch = createEventDispatcher();
</script>


{#if open}
<svelte:component
    bind:open={open}
    text={text}
    this={Modal}
    title=""
    width=600
    kind="full"
    actionText="Invoice Paid"
    {...$$restProps}
    on:submit={()=> markPaid()}
    on:close={()=> dispatch("close")}
    >
    
    <div slot="subtitle" class="mt-2 d-flex w100 flex-column">

        <div class="d-flex i-vc justify-content-between gap-1">
            <div class="d-flex i-vc justify-content-center gap-3">
                <SvgIcon icon="/app/bill-animated" size="xl"/>
                <div>
                    <h5>{title}</h5>
                    <h6><span class="t-4">Invoice From:</span> {invoice.toCustomer.company}</h6>
                    <h6><span class="t-4">Invoice Total:</span> {FormatString.Currency(invoice.totalValue)}</h6>
                </div>
            </div>

            <div class="d-flex align-items-end flex-column">
                <h6 class="fs90">Pay within 15 minutes</h6>
                <Countdown className="invoiceTimer" countdown={900} circle={false} on:done={()=> open = false}/>
            </div>
        </div>
        <div class="d-flex flex-wrap"></div>

    </div>

    <Dropdown label="Paying Asset" required placeholder="Select Asset..." bind:selectedValue={asset} className="mb-3" items={data["payment"]} itemsConstructor="text:coinCode,value:coinCode" on:select={()=>selectAsset()}/>
    
    {#if asset != ""}
    <ToggleGroup label="Preffered Network" required group="payNetwork" className="mb-3">
        {#each networks as n}
        <Toggle text={n["network"]} kind="pill" size="sm" checked={network == n["network"]} onClick={()=>{network = n["network"]; generateDeposit()}}/>
        {/each}
    </ToggleGroup>
    {/if}

    {#if asset != "" && network != "" && depositInfo}
        <Label text="Payment Amount"/>
        <h2 class="d-flex align-items-center gap-2">
            {depositInfo.amountFormatted}<span class="muted fs50 ns pa">{asset}</span>
            <Button icon="clipboard" size="sm" kind="default" clipboard={depositInfo.amountFormatted} />
        </h2>
        <Label text="Payment Address"/>
        <div class="d-flex gap-3 align-items-center mb-3">
            <!-- <QR size="80" value="{depositInfo["depositAddress"]}?amount={depositInfo.amountFormatted}" title="Payment Address" text="Asset: <b>{depositInfo["coinCode"]}</b><br><div class='alert alert-warning p5 mb-2 mt-3 fs90'>Only send {depositInfo["coinCode"]} to this wallet address!</div>"/> -->
            <QR size="80" value="{depositInfo["depositAddress"]}" title="Payment Address" text="Asset: <b>{depositInfo["coinCode"]}</b><br><div class='alert alert-warning p5 mb-2 mt-3 fs90'>Only send {depositInfo["coinCode"]} to this wallet address!</div>"/>
            <div class="d-flex gap-2 align-items-center">
                <span class="walletAddress t-6 fs100 nowrap lh-1">{depositInfo["depositAddress"]}</span>
                <Button icon="clipboard" size="sm" kind="default" clipboard={depositInfo["depositAddress"]} />
            </div>
        </div>
        <span class="db fs90 text-center alert alert-warning p5 b-r">
            <b>Transfer exact amount ({depositInfo.amountFormatted}), otherwise transfer might get lost!</b>
            <br>
            Only transfer <b>{depositInfo["coinCode"]}</b> using <b>{depositInfo["network"]}</b> network to the address generated above!
            <br>
            After transferring, please click on <b>"Invoice Paid"</b> button to close the invoice.
        </span>
    {/if}

</svelte:component>
{/if}

<style>
    :global(.invoiceTimer) {max-width:180px;}
</style>