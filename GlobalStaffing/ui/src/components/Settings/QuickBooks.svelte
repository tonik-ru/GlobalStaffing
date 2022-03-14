<script lang="ts">
    import { Button, Tabs, Input, Dropdown, ModalHandler } from '../../services/elements';
    import { Settings, SettingsInterface } from './services';
    import { onMount } from 'svelte';
    import { device } from '../../services/utilities/general';

    const coreSettings = new Settings();

    let activeComponent = 'Billing';
    let addCategoryModal = false;
    let categoryName = '';
    let proxyZones = [{ ID: -1, Value: 'Default Proxy' }];

    onMount(async () => {
        await coreSettings.getLookupData();
        proxyZones.push(...$SettingsInterface.data.lookup.proxyZones);
    });
</script>

<div class="bg-white shadow-ticket">
    <h4 class="p30">Accounting Information</h4>

    <Tabs
        sub
        tabs={[
            { name: 'Billing', title: 'Billing' },
            { name: 'QuickBooks', title: 'QuickBooks', icon: 'payees' },
        ]}
        bind:activeComponent
    />

    <div class="px-4 pb-4">
        {#if activeComponent == 'Billing'}
            <div class="bg-white col-10">
                <h5 class="my-4">Billing Information</h5>
                <p>Invoice bill to block (Name / Address):</p>

                {#if $SettingsInterface.data.customer}
                    <div class="mb-3">
                        <Input
                            type="text"
                            label="Company"
                            bind:value={$SettingsInterface.data.customer.company}
                        />
                    </div>
                    <div class="mb-3">
                        <Input
                            type="text"
                            label="Phone"
                            bind:value={$SettingsInterface.data.customer.phone}
                        />
                    </div>
                    <div class="mb-3">
                        <Input
                            type="text"
                            label="Country"
                            bind:value={$SettingsInterface.data.customer.country}
                        />
                    </div>

                    <div class="mb-3">
                        <Input
                            type="text"
                            label="Address 1"
                            bind:value={$SettingsInterface.data.customer.address1}
                        />
                    </div>
                    <div class="mb-3">
                        <Input
                            type="text"
                            label="Address 2"
                            bind:value={$SettingsInterface.data.customer.address2}
                        />
                    </div>
                    <div class="mb-3">
                        <Input
                            type="text"
                            label="City"
                            bind:value={$SettingsInterface.data.customer.city}
                        />
                    </div>
                    <div class="mb-3">
                        <Input
                            type="text"
                            label="State"
                            bind:value={$SettingsInterface.data.customer.state}
                        />
                    </div>
                    <div class="mb-3">
                        <Input
                            type="text"
                            label="Zip"
                            bind:value={$SettingsInterface.data.customer.zip}
                        />
                    </div>

                    <Button
                        text="Save"
                        className="px-5 mt-3"
                        onClick={() => coreSettings.saveCustomer(true)}
                    />
                {/if}
            </div>
        {/if}

        {#if activeComponent == 'QuickBooks'}
            <div class="bg-white col-10">
                <h5 class="my-4">Quickbooks Information</h5>
                <p>Accounting Company ID:</p>

                {#if $SettingsInterface.data.customer}
                    <div class="d-flex">
                        {#if $SettingsInterface.data.customer.accountingCompanyPrivate == ''}
                            <Input
                                bind:value={$SettingsInterface.data.customer
                                    .accountingCompanyPrivate}
                                className="me-1"
                                style="height:44px"
                            />
                        {:else}
                            <Input
                                placeholder={$SettingsInterface.data.customer
                                    .accountingCompanyPrivate}
                                disabled
                                className="me-1"
                                style="height:44px"
                            />
                        {/if}
                        {#if $SettingsInterface.data.lookup}
                            <Dropdown items={proxyZones} itemsConstructor="text:Value,value:ID" />
                        {/if}
                    </div>
                    <div class="d-flex mt-2">
                        {#if $SettingsInterface.data.customer.accountingCompanyPrivate == ''}
                            <Button className="me-2" kind="secondary" text="Get Token" />
                        {:else}
                            <Button
                                className="me-2"
                                kind="secondary"
                                text="Refreash Token"
                                onClick={() =>
                                    window.open(
                                        $SettingsInterface.objects.qburl.qbPublicURL,
                                        '_blank'
                                    )}
                            />
                            <Button
                                kind="secondary"
                                text="New Income Category"
                                onClick={() => (addCategoryModal = true)}
                            />
                        {/if}
                    </div>
                    <hr />

                    <div class="d-flex justify-content-between">
                        <div>
                            <Button text="Save" className={$device.mobile ? '' : 'px-5'} />
                        </div>
                        <div>
                            <Button
                                kind="default"
                                text="Reset Quickbooks Cache"
                                className="mb-1"
                                onClick={() => coreSettings.resetQBCache()}
                            />
                            <br />
                            <div class="d-flex justify-content-end">
                                <Button
                                    kind="default"
                                    text="Remove"
                                    onClick={() => coreSettings.remvoveQB()}
                                />
                            </div>
                        </div>
                    </div>
                {/if}
            </div>
        {/if}
    </div>
    {#if addCategoryModal}
        <ModalHandler
            title="New Income Category"
            type="Modal"
            on:submit={() => coreSettings.addQBCategory(categoryName)}
            bind:open={addCategoryModal}
        >
            <div class="px-4">
                <Input type="text" label="Category Name" bind:value={categoryName} />
            </div>
        </ModalHandler>
    {/if}

    {#if $SettingsInterface.states.resetQbCache}
        <ModalHandler
            title="Cache was cleared"
            type="Modal"
            kind="success"
            bind:open={$SettingsInterface.states.resetQbCache}
        />
    {/if}

    {#if $SettingsInterface.states.saveSuccess}
        <ModalHandler
            title="Save Successful"
            type="Modal"
            kind="success"
            bind:open={$SettingsInterface.states.saveSuccess}
        />
    {/if}
</div>
