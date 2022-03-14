<script lang="ts">
    import { onMount } from 'svelte';
    import {
        ModalHandler,
        Dropdown,
        Table,
        Tabs,
        Label,
        Input,
        Ticket,
        Button,
    } from '../../services/elements';
    import _ from '../../services/utilities/languages';
    import { Billing, SettingsInterface } from './services';
    import { FormatString } from '../../services/utilities/format';
    import { accountInformation } from '../../services/utilities/stores';

    export let permissions = undefined;
    const coreSettings = new Billing();

    let activeComponent = 'History',
        amount;

    onMount(async () => {
        await coreSettings.getTransactionFees();
    });

    let df, de;
    const downloadHistory = async () => {
        if (df && de) {
            let date = df + '-' + de;
            // let url = window.location.href + "?date=" + date;
            let url = 'https://www.globaltest.com/Billing' + '?date=' + date;
            window.open(url, '_blank');
        }
    };

    const formatFee = (value) => {
        return value < 0
            ? '(' + FormatString.Currency(Math.abs(value)) + ')'
            : FormatString.Currency(Math.abs(value));
    };
</script>

<div class="bg-white py-2 shadow-ticket">
    <h4 class="p-4">Gas Account</h4>
    <Tabs
        sub
        tabs={[
            { name: 'History', title: 'History' },
            { name: 'Details', title: 'Details' },
        ]}
        bind:activeComponent
    />

    <div class={activeComponent == 'History' ? '' : 'dn'}>
        <div class="billing_acc_info p30 mp0 mb-4">
            <div
                class="form_regular mb-0 borderRadius shadow-normal p-r pt-4 pb-4"
                style="max-width: 400px; z-index: 2;"
            >
                <span class="h2 t-6 db mb-0 text-center">
                    <span>{FormatString.Currency($accountInformation.escrow)}</span>
                </span>
                <span class="db text-center">{_.GetLabel('Gas Account Balance')}</span>
            </div>

            {#if !permissions || (permissions && permissions.Users)}
                <div
                    class="form_regular mt-0 borderRadius shadow-normal pt-3 pb-3 mb-4"
                    style="max-width:400px; background:#F9FAFC;"
                >
                    <div class="form-row align-items-center justify-content-center">
                        <div class="col-auto">
                            <label class="form-check-label t-6" for="inlineFormInput"
                                >Auto Replenish</label
                            >
                        </div>
                        <div class="col-auto">
                            {#if $SettingsInterface.data.customer}
                                <Dropdown
                                    items={[
                                        { text: 'Off', value: '0' },
                                        { text: '$20.00', value: '20' },
                                        { text: '$30.00', value: '30' },
                                        { text: '$40.00', value: '40' },
                                        { text: '$50.00', value: '50' },
                                        { text: '$100.00', value: '100' },
                                    ]}
                                    on:select={() => coreSettings.saveReplenishAmount()}
                                    bind:selectedValue={$SettingsInterface.data.customer
                                        .feeReplenishAmount}
                                />
                            {/if}
                        </div>
                    </div>
                </div>

                <div class="w100 dt AlignCenter text-center" style="max-width:340px;">
                    <p class="smaller">
                        In order not to delay settlement of transactions, system needs to have
                        available funds in Gas Account. Otherwise your transaction will take longer
                        to complete.
                    </p>
                    <Button
                        text="Fund Manually"
                        className="round btn-w1"
                        size="sm"
                        onClick={() => coreSettings.openModal('fundManual')}
                    />
                </div>
            {/if}
        </div>
        <div class="form_regular w100 maxw100 borderRadius shadow-normal mb-0 mp0 mshadow_n mmb-2">
            <div class="float-end">
                <button
                    type="button"
                    value="Download"
                    class="btn btn-default btn-xxs round mt-2 mmt-0"
                    on:click={() => {
                        coreSettings.openModal('download');
                    }}>Download</button
                >
            </div>
            <h3 class="mb-0 mh5 mfl mmt-1 mh5">Transaction History</h3>
        </div>

        <Table
            id="transactionHistory"
            clickable
            onClickWeb={(e) => coreSettings.getTransactionFeeDetails(e)}
            clearStoreWeb={() => coreSettings.clearTransactionID()}
            mobileColumnsIndex="0,1,2,3"
        >
            <thead>
                <tr>
                    <th>Date</th>
                    <th>ID</th>
                    <th>Type</th>
                    <th>Recipient</th>
                    <th>Amount</th>
                    <th>Fee</th>
                </tr>
            </thead>
            {#if $SettingsInterface.data.transactions}
                <tbody>
                    {#each $SettingsInterface.data.transactions as item, i}
                        <tr class="gridRow clickable">
                            <td>{FormatString.Date(item.createDate)}</td>
                            <td id="transactionID">{item.transactionID}</td>
                            <td>{item.type}</td>
                            <td
                                >{@html item.description
                                    ? `To <span class="badge bg-default">${item.description}</span>`
                                    : item.name}</td
                            >
                            <td
                                >{item.transAmount
                                    ? FormatString.Currency(item.transAmount)
                                    : ''}</td
                            >
                            <td>{formatFee(item.amount)}</td>
                        </tr>
                        <!-- {#if $SettingsInterface.data.singleTransaction && $SettingsInterface.data.transactionID == item.transactionID} -->
                        <tr
                            class="tempWeb"
                            class:dn={$SettingsInterface.data.transactionID != item.transactionID}
                        >
                            <td colspan="6" class="bg-light">
                                <p class="fw-bold">Transaction Details</p>

                                <table class="bg-white">
                                    <tr>
                                        <td>Type</td>
                                        <td>Cost</td>
                                        <td>From</td>
                                        <td>To</td>
                                    </tr>
                                    {#if $SettingsInterface.data.singleTransaction}
                                        {#each $SettingsInterface.data.singleTransaction.fees as singleItem}
                                            {#if ['Service Fee', 'Network Transfer'].includes(singleItem.Type)}
                                                <tr class="grid_extra_line">
                                                    <td>{singleItem.Type}</td>
                                                    <td>{singleItem.Cost}</td>
                                                    <td>{singleItem.From || '--'}</td>
                                                    <td>{singleItem.To || '--'}</td>
                                                </tr>
                                            {/if}
                                        {/each}
                                        <tr>
                                            <!-- <td>{$SettingsInterface.data.transactionID}</td> -->
                                        </tr>
                                    {/if}
                                </table>

                                <div class="row mt-2">
                                    {#if $SettingsInterface.data.singleTransaction}
                                        {#each $SettingsInterface.data.singleTransaction.fees as singleItem}
                                            {#if !['Service Fee', 'Network Transfer'].includes(singleItem.Type)}
                                                <div class="col-3">
                                                    <span>{singleItem.Type}</span> <br />
                                                    <span class="fw-bold">{singleItem.Cost}</span>
                                                </div>
                                            {/if}
                                        {/each}
                                    {/if}
                                </div>
                            </td>
                        </tr>
                        <!-- {/if} -->
                    {/each}
                </tbody>
            {/if}
        </Table>
    </div>

    <div class={activeComponent == 'Details' ? '' : 'dn'}>
        <div class="p-4">
            <Table id="detailsTable">
                <thead>
                    <tr>
                        <th>Type</th>
                        <th>Fee</th>
                    </tr>
                </thead>
                {#if $SettingsInterface.data.transactionFees}
                    <tbody>
                        {#each $SettingsInterface.data.transactionFees as item}
                            <tr class="gridRow">
                                <td>{_.GetLabel(item.ID)}</td>
                                <td>{item.Value}</td>
                            </tr>
                        {/each}
                    </tbody>
                {/if}
            </Table>
        </div>
    </div>

    {#if $SettingsInterface.modal.open && $SettingsInterface.modal.name == 'fundManual'}
        <ModalHandler
            title="Manual Fee Replenishment"
            type="Modal"
            on:submit={() => coreSettings.saveReplenishFeeAmount(amount)}
            bind:open={$SettingsInterface.modal.open}
            actionText="Replenish"
        >
            <span class="db mb-3 t-6">Available Replenish Packages:</span>

            <div class="d-flex justify-content-center gap-2">
                <Ticket
                    title="$100"
                    className="mb-3"
                    value="100"
                    selectable
                    group="a1"
                    on:select={() => (amount = 100)}
                />
                <Ticket
                    title="$500"
                    className="mb-3"
                    value="500"
                    selectable
                    group="a1"
                    on:select={() => (amount = 500)}
                >
                    <span>+$10 free</span>
                </Ticket>
                <Ticket
                    title="$1000"
                    className="mb-3"
                    value="1000"
                    selectable
                    group="a1"
                    on:select={() => (amount = 1000)}
                >
                    <span>+$30 free</span>
                </Ticket>
            </div>
            <p>
                Above amount will be deducted from your account right away. It will appear in your
                Gas Account within few min
            </p>
            <p>Gas Account is used to pay for future transactions and doesn't expire</p>
        </ModalHandler>
    {/if}
    {#if $SettingsInterface.modal.open && $SettingsInterface.modal.name == 'download'}
        <ModalHandler
            title="Download Your Transaction History"
            type="Modal"
            on:submit={downloadHistory}
            bind:open={$SettingsInterface.modal.open}
            actionText="Download"
        >
            <Label text="From Date:" className="mx-auto w-50 fs-6" />
            <Input type="date" className="mx-auto w-50 mb-4" bind:value={df} />
            <Label text="To Date:" className="mx-auto w-50 fs-6" />
            <Input type="date" className="mx-auto w-50" bind:value={de} />
        </ModalHandler>
    {/if}

    {#if $SettingsInterface.states.saveReplenish}
        <ModalHandler
            title="Transaction was submitted successfully"
            type="Modal"
            kind="success"
            bind:open={$SettingsInterface.states.saveReplenish}
            message
            text="Account will be funded shortly."
            on:close={() => ($SettingsInterface.modal.open = false)}
        />
    {/if}
</div>

<style>
    :global(.badge) {
        color: #000 !important;
    }
</style>
