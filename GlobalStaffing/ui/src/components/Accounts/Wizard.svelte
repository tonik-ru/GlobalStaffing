<script lang="ts">
    import { onDestroy } from 'svelte';
    import { SvgIcon, Modal, ToggleButton, Input, Dropdown, SectionReveal, ToggleSwitch, Tip, Button, ModalHandler } from '../../services/elements';
    import { accountInformation, publicTokens } from '../../services/utilities/stores';
    import { Accounts, AccountsInterface } from './services';
    import { Accounts as GlobalAccounts, getAccounts } from '../Dashboard/services';
    import ActivityLoader from '../loaders/ActivityLoader.svelte';

    export let open = false;
    export let data: any = {};

    const accounts = new Accounts();

    let revealAdvanced = false;

    onDestroy(async () => {
        accounts.resetWizard();
        const globalAccounts = new GlobalAccounts();
        await getAccounts();
    });
</script>

<svelte:component
    this={Modal}
    bind:open
    title=""
    width="600"
    kind="crystal"
    actionText="Complete"
    centerAlign={false}
    validate="nw_wiz"
    on:submit={() => accounts.create()}
    on:open={() => accounts.init()}>
    <div slot="subtitle" class="mt-2 d-flex w100 flex-column">
        <div class="d-flex i-vc justify-content-center gap-1">
            <div class="d-flex i-vc justify-content-center gap-3">
                <SvgIcon icon="/app/bill-animated" size={80} />
                <div>
                    <h5>{$AccountsInterface.ui.wizardTitle}</h5>
                </div>
            </div>
        </div>
    </div>

    <div id="nw_wiz" class="row g-3">
        <div class="col-12">
            <ToggleButton
                nav
                iconPosition="left"
                iconSize={18}
                spread
                bind:selectedValue={$AccountsInterface.account.type}
                className="w100"
                on:select={() => {
                    accounts.resetWizard(1);
                    accounts.handleType();
                }}
                items={[
                    { text: 'Wallet', value: 1, icon: 'app/wallet' },
                    { text: 'API Connector', value: 5, icon: 'plug' },
                    { text: 'Bank Connector', value: 4, icon: 'bank' },
                ]} />
        </div>

        <!--$$$$$$$ WALLET ACCOUNT $$$$$$$-->
        {#if $AccountsInterface.account.type == 1}
            <div class="col-12">
                <ToggleButton
                    bind:selectedValue={$AccountsInterface.ui.createType}
                    className="mt-3"
                    on:select={() => {
                        accounts.handleType();
                        revealAdvanced = false;
                    }}
                    items={[
                        { text: 'Create Wallet', value: 1 },
                        { text: 'Import Wallet', value: 2 },
                        { text: 'Monitor Wallet', value: 3 },
                    ]} />
            </div>

            <!-- IMPORT WALLET -->
            {#if $AccountsInterface.ui.createType == 2}
                <div class="col-12">
                    <Input label="Private Key" required placeholder="Private Key" bind:value={$AccountsInterface.account.secretKey} />
                </div>
            {/if}

            <!-- MONITOR WALLET -->
            {#if $AccountsInterface.ui.createType == 3}
                <div class="col-12">
                    <Input required label="Wallet Address" placeholder="Wallet Address" bind:value={$AccountsInterface.account.bankID} />
                </div>
            {/if}

            <!-- ONLY IF NEW WALLET -->
            {#if $AccountsInterface.ui.createType == 1}
                <div class="col-12">
                    <ToggleButton
                        label="Coin"
                        coins
                        required
                        items={$publicTokens}
                        itemsConstructor="text:coinCode,value:coinCode"
                        bind:selectedValue={$AccountsInterface.account.bankName}
                        on:select={() => {
                            accounts.availableNetwork($AccountsInterface.account.bankName);
                            accounts.handleType();
                        }} />
                </div>
            {/if}

            <div class="col-12">
                <Input label="Wallet Name" bind:value={$AccountsInterface.account.name} required />
            </div>

            <SectionReveal bind:reveal={revealAdvanced}>
                <div class="row g-3">
                    {#if $AccountsInterface.ui.createType == 2}
                        <div class="col-12 mt-4">
                            <ToggleSwitch label="Replenish Gas" bind:checked={$AccountsInterface.account.autoReplenish} />
                        </div>
                        <div class="col-12">
                            <ToggleSwitch label="Proxy Wallet" bind:checked={$AccountsInterface.account.useIntermediate} />
                        </div>
                        <!-- <div class="col-12">
            <ToggleSwitch label="Threat Monitor" className="mb-2" bind:checked={$AccountsInterface.account.threatMonitor} />
          </div> -->
                        <div class="col-12">
                            <Dropdown
                                label="Floating Wallet"
                                items={[
                                    { text: 'Off', value: '0' },
                                    { text: 'Everyday', value: '1' },
                                    { text: 'Every 3 days', value: '3' },
                                    { text: 'Every 7 days', value: '7' },
                                    { text: 'Every 30 days', value: '30' },
                                    { text: 'Every 60 days', value: '60' },
                                    { text: 'Every 90 days', value: '90' },
                                ]}
                                bind:selectedValue={$AccountsInterface.account.recreateInterval} />
                        </div>
                    {/if}

                    <div class="col-12">
                        <Dropdown
                            label="Auto-Tranfer To"
                            forceDefault={[{ name: 'Off', GroupID: 0 }]}
                            items={$AccountsInterface.objects.forwardToWallets}
                            itemsConstructor="text:name,value:GroupID"
                            bind:selectedValue={$AccountsInterface.account.forwardToGroupID} />
                    </div>
                </div>
            </SectionReveal>
        {/if}

        <!--$$$$$$$ API CONNECTOR ACCOUNT $$$$$$$-->
        {#if $AccountsInterface.account.type == 5}
            <div class="col-12">
                <ToggleButton
                    bind:selectedValue={$AccountsInterface.account.exchangeID}
                    className="mt-3"
                    on:select={() => {
                        accounts.handleType();
                        revealAdvanced = false;
                    }}
                    items={$AccountsInterface.ui.apiConnectors} />
            </div>

            {#if $AccountsInterface.objects.proxyList.length > 0}
                <div class="col-12">
                    <Dropdown
                        label="Proxy"
                        items={$AccountsInterface.objects.proxyList}
                        forceDefault={[{ name: 'Default', id: 0 }]}
                        itemsConstructor="text:name,value:id"
                        bind:selectedValue={$AccountsInterface.account.proxyID}
                        on:select={() => accounts.extractProxyName($AccountsInterface.account.proxyID, $AccountsInterface.objects.proxyList)} />
                </div>
            {/if}

            <div class="col-12">
                <Input label="API Key" required bind:value={$AccountsInterface.account.apiKey} onInput={() => accounts.handleAPIInput()} />
            </div>

            <div class="col-12">
                <Input label="Secret Key:" bind:value={$AccountsInterface.account.secretKey} onInput={() => accounts.handleAPIInput()} required />
            </div>

            {#if $AccountsInterface.objects.bankAccounts.length > 0}
                <div class="col-12">
                    <Dropdown
                        label="Bank Account"
                        items={$AccountsInterface.objects.bankAccounts}
                        itemsConstructor="text:Value,value:ID"
                        bind:selectedValue={$AccountsInterface.account.bankID} />
                </div>
            {/if}

            <div class="col-12">
                <Input label="Connector Name" bind:value={$AccountsInterface.account.name} required />
            </div>

            <SectionReveal bind:reveal={revealAdvanced}>
                <div class="row g-3">
                    {#if $accountInformation.isSuperUser}
                        <div class="col-12">
                            <Dropdown
                                label="Coin Exchange"
                                items={$AccountsInterface.objects.coinExchanges}
                                bind:selectedValue={$AccountsInterface.account.lockedType} />
                        </div>
                    {/if}
                    <div class="col-12">
                        <Input label="Tag" bind:value={$AccountsInterface.account.tag} />
                    </div>
                </div>
            </SectionReveal>
        {/if}

        <!--$$$$$$$ BANK CONNECTOR $$$$$$$-->
        {#if $AccountsInterface.account.type == 4}
            {#if !$AccountsInterface.objects.plaid.plaidLoaded}
                <div class="col-12">
                    <ActivityLoader height="160" />
                </div>
            {:else if $AccountsInterface.objects.plaid.plaidError}
                <div class="col-12">
                    <h6 class="mt-3">Plaid Error</h6>
                    <p>{$AccountsInterface.objects.plaid.plaidError}</p>
                    <Button kind="default" size="sm" text="Reload Plaid" onClick={() => accounts.loadPlaid()} />
                </div>
            {:else if $AccountsInterface.objects.plaid.plaidMeta && !$AccountsInterface.objects.plaid.plaidError}
                <div class="col-12">
                    <h6 class="mt-3">Plaid Linked Successfully</h6>
                    <p class="mb-0">
                        Plaid link to your bank account has been created. Assign a name and click on complete button to save your connector.
                    </p>
                </div>
            {/if}
            <div class="col-12">
                <Input label="Bank Connector Name" bind:value={$AccountsInterface.account.name} required />
            </div>
        {/if}
    </div>
</svelte:component>

{#if $AccountsInterface.objects.modal.open}
    <ModalHandler
        open={$AccountsInterface.objects.modal.open}
        type={$AccountsInterface.objects.modal.type ? $AccountsInterface.objects.modal.type : 'success'}
        title={$AccountsInterface.objects.modal.title}
        text={$AccountsInterface.objects.modal.text}
        singleAction={false}
        actionText="Create Another"
        differentiateCloseClick
        on:submit={() => {
            accounts.resetWizard();
            accounts.init();
        }}
        on:clickclose={() => (open = false)} />
{/if}
