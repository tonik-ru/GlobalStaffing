<script lang="ts">
    import { accountInformation } from '../../services/utilities/stores';
    import _ from '../../services/utilities/languages';
    import { scale } from 'svelte/transition';
    import ApprovalsLoader from '../loaders/ApprovalsLoader.svelte';
    import {
        Button,
        Input,
        Dropdown,
        DropdownGroup,
        Context,
        ModalHandler,
        ToggleSwitch,
    } from '../../services/elements';
    import { Approvals, Settings, SettingsInterface } from './services';
    import { onMount } from 'svelte';
    import { FormatString } from '../../services/utilities/format';
    import AuthCheckModal from '../modals/AuthCheck.svelte';

    let coreApprovals = new Approvals();
    let coreSettings = new Settings();

    let ID = '-1';
    let itemConst = 'text:name,value:id';

    let selectableUsers = null;
    let toAccountsList = [{ name: 'Any', id: '0', selected: true }];

    const selectAccount = () => {
        if ($SettingsInterface.objects.approval.ToType == 2) {
            // type accounts
            toAccountsList =
                $SettingsInterface.data.approvalRules != null
                    ? $SettingsInterface.data.approvalRules['accounts']
                    : null;
        } else if ($SettingsInterface.objects.approval.ToType == 3) {
            // type profiles
            toAccountsList =
                $SettingsInterface.data.approvalRules != null
                    ? $SettingsInterface.data.approvalRules['profiles']
                    : null;
        } else {
            toAccountsList = [{ name: 'Any', id: '0', selected: true }];
        }
    };

    onMount(async () => {
        await coreApprovals.getRulesData();
        await coreSettings.getNotifications(); // for ConfirmOutgoing
        selectableUsers = $SettingsInterface.data.approvalRules
            ? $SettingsInterface.data.approvalRules['users']
            : null;
    });

    /* Remove App */
    let AskRemoveRule = false;
    let cVisRules;
</script>

{#if !$SettingsInterface.data.approvalRules}
    <ApprovalsLoader width="900" height="120" />
    <ApprovalsLoader width="900" height="120" />
{:else}
    {#if $accountInformation.isMasterUser}
        <h5 class="mt-2">Admin SMS Verifications</h5>
        <p>All outgoing payments will require selected admins to confirm via SMS</p>
        {#if $SettingsInterface.data.notifications}
            <span class="fl me-2 fw-bold">SMS Verifications: </span>
            <ToggleSwitch
                on:change={() => setTimeout(() => coreSettings.saveNotifications(), 50)}
                bind:checked={$SettingsInterface.data.notifications.ConfirmOutgoing}
            />
        {/if}
        <hr />

        <h5>Custom Outgoing Rules</h5>
        <p>All outgoing payments will require Admin to confirm via SMS</p>
        <Button
            kind="primary"
            size="lg"
            icon="add-plus"
            text="Add New Rule"
            onClick={() => coreApprovals.editApproval()}
        />
    {/if}

    {#if $SettingsInterface.objects.approval && $SettingsInterface.states.approvalForm}
        <div class="appRuleCont bg-lightgrey p15 b-r mt-3">
            <div class="appRuleCont_i df flex-wrap w100 mb-3">
                <input hidden id="ID" name="id" value={ID} />
                <span class="flex-break mb-2 ha t-6 mb-0">Rule Settings</span>
                <Dropdown
                    id="toType"
                    label="To Account Type"
                    disabled={$SettingsInterface.states.approvalEdit}
                    hideSelectedFromList
                    on:select={() => selectAccount()}
                    bind:selectedValue={$SettingsInterface.objects.approval.ToType}
                    items={[
                        { text: 'Any', value: '0' },
                        { text: 'Gift Cards', value: '1' },
                        { text: 'Account', value: '2' },
                        { text: 'Profile', value: '3' },
                    ]}
                />
                <Dropdown
                    id="ToID"
                    label="To Account"
                    disabled={$SettingsInterface.states.approvalEdit}
                    items={toAccountsList}
                    bind:selectedValue={$SettingsInterface.objects.approval.ToID}
                    forceDefault={[{ name: 'Any', id: '0' }]}
                    itemsConstructor={itemConst}
                />
                <div class="flex-break mb-2" />
                <Dropdown
                    search
                    id="FromAccountID"
                    label="From Account"
                    disabled={$SettingsInterface.states.approvalEdit}
                    items={$SettingsInterface.data.approvalRules['accounts']}
                    forceDefault={[{ name: 'Any', id: '0' }]}
                    bind:selectedValue={$SettingsInterface.objects.approval.FromAccountID}
                    itemsConstructor="text:name,value:id"
                />
                <Dropdown
                    id="TriggerBy"
                    label="Trigger By"
                    disabled={$SettingsInterface.states.approvalEdit}
                    items={$SettingsInterface.data.approvalRules['users']}
                    forceDefault={[{ firstName: 'Any', id: '0' }]}
                    bind:selectedValue={$SettingsInterface.objects.approval.TriggerBy}
                    itemsConstructor="text:firstName,value:id"
                />
                <div class="flex-break mb-2" />
                <Input
                    id="AmountFiat"
                    type="text"
                    bind:value={$SettingsInterface.objects.approval.AmountFiat}
                    label="Minimum Trigger Amount"
                    format="currency"
                />
                <Input
                    id="DayInterval"
                    name="DayInterval"
                    type="number"
                    bind:value={$SettingsInterface.objects.approval.DayInterval}
                    label="Day Interval"
                />
                <span class="flex-break mb-2 ha"
                    ><label for="u" class="t-6 mb-0 mt-3">Transfer Approval Order</label></span
                >

                <DropdownGroup
                    className="df flex-wrap w100"
                    sequential="sidApps"
                    sharedItems={selectableUsers}
                    itemsConstructor="text:firstName,value:id"
                >
                    <Dropdown
                        id="approveBy1a"
                        label="Approval #1"
                        required
                        placeholder="User"
                        className="flex-1 mx5"
                        on:select={() => coreApprovals.resetUsers()}
                        bind:selectedValue={$SettingsInterface.objects.approval.ApproveBy1a}
                        hideSelectedFromList
                        forceDefault={[{ firstName: 'User', id: '0' }]}
                    />
                    <Dropdown
                        id="approveBy2a"
                        label="Approval #2"
                        className="flex-1 mx5"
                        on:select={() => coreApprovals.resetUsers()}
                        disabled={$SettingsInterface.objects.approval.ApproveBy1a == 0 ||
                            $SettingsInterface.objects.approval.ApproveBy1a == null}
                        bind:selectedValue={$SettingsInterface.objects.approval.ApproveBy2a}
                        hideSelectedFromList
                        forceDefault={[{ firstName: 'User', id: '0' }]}
                    />
                    <Dropdown
                        id="approveBy3"
                        label="Approval #3"
                        className="flex-1 mx5"
                        on:select={() => coreApprovals.resetUsers()}
                        disabled={$SettingsInterface.objects.approval.ApproveBy2a == 0}
                        bind:selectedValue={$SettingsInterface.objects.approval.ApproveBy3}
                        hideSelectedFromList
                        forceDefault={[{ firstName: 'User', id: '0' }]}
                    />
                    <Dropdown
                        id="approveBy4"
                        label="Approval #4"
                        className="flex-1 mx5"
                        on:select={() => coreApprovals.resetUsers()}
                        disabled={$SettingsInterface.objects.approval.ApproveBy3 == 0}
                        bind:selectedValue={$SettingsInterface.objects.approval.ApproveBy4}
                        hideSelectedFromList
                        forceDefault={[{ firstName: 'User', id: '0' }]}
                    />
                    <Dropdown
                        id="approveBy5"
                        label="Approval #5"
                        className="flex-1 mx5"
                        on:select={() => coreApprovals.resetUsers()}
                        disabled={$SettingsInterface.objects.approval.ApproveBy4 == 0}
                        bind:selectedValue={$SettingsInterface.objects.approval.ApproveBy5}
                        hideSelectedFromList
                        forceDefault={[{ firstName: 'User', id: '0' }]}
                    />
                </DropdownGroup>
            </div>
            <Button text="Save Rule" size="lg" onClick={() => coreApprovals.saveRulesData()} />
            <Button
                size="lg"
                text={_.GetLabel('cancel')}
                kind="default"
                onClick={() => {
                    $SettingsInterface.states.approvalForm = false;
                    $SettingsInterface.states.approvalEdit = false;
                }}
            />
        </div>
    {/if}

    <!-- Check for exisint approvals rules and show them on screen -->
    {#if Object.values($SettingsInterface.data.approvalRules['rules']).length > 0 && !$SettingsInterface.states.approvalForm}
        <h6 class="t-6 mt-4" class:dn-i={cVisRules == 0}>Approval Rules</h6>
        {#each Object.values($SettingsInterface.data.approvalRules['rules']) as rule, index}
            <div
                in:scale={{
                    duration: 150 + (index > 10 ? 400 : index * 100),
                    start: 0.95,
                }}
                class="appRule df flex-wrap w100 bg-white p15 b-r mt-2 shadow_m"
                data-id={rule['id']}
            >
                <div class="flex-1 w100">
                    <label for="" class="t-6 db mb-0 fs80">Triggered by:</label>
                    <span class="fs90">{rule['TriggerByName'] || 'Any'}</span>
                </div>
                <div class="flex-1 w100">
                    <label for="" class="t-6 db mb-0 fs80">From:</label>
                    <span class="fs90">{rule['FromAccountName'] || 'Any'}</span>
                </div>
                <div class="flex-1 w100">
                    <label for="" class="t-6 db mb-0 fs80">To:</label>
                    <span class="fs90">{rule['ToName'] || 'Any'}</span>
                </div>
                <div class="flex-1 w100">
                    <label for="" class="t-6 db mb-0 fs80">Amount:</label>
                    <span class="fs90">{FormatString.Currency(rule['AmountFiat'])}</span>
                </div>
                <div class="flex-1 w100">
                    <label for="" class="t-6 db mb-0 fs80">Day Interval::</label>
                    <span class="fs90">{rule['DayInterval']}</span>
                </div>

                {#if $accountInformation.isMasterUser}
                    <div class="wa">
                        <Context
                            items={[
                                {
                                    text: 'Edit',
                                    value: rule['ID'],
                                    onClick: () => {
                                        coreApprovals.editApproval(rule);
                                    },
                                },
                                {
                                    text: 'Remove',
                                    value: rule['ID'],
                                    onClick: () => {
                                        AskRemoveRule = true;
                                        ID = rule['ID'];
                                    },
                                },
                            ]}
                        />
                    </div>
                {/if}

                <div class="flex-break" />
                <div class="flex-1 df w100 mt-1">
                    <span class="flex-1 w100">
                        <span class="apprule-prei"
                            ><svg class="icon-payees"
                                ><use
                                    xlink:href="/ui/public/content/icons/icons.svg#icon-payees"
                                /></svg
                            ></span
                        >
                        {#if typeof rule['ApproveBy1a'] != 'undefined' && rule['ApproveBy1aName'] != ''}
                            <span class="apprule-usern">{rule['ApproveBy1aName']}</span>
                        {/if}
                        {#if typeof rule['ApproveBy2a'] != 'undefined' && rule['ApproveBy2aName'] != ''}
                            <span class="apprule-usern">{rule['ApproveBy2aName']}</span>
                        {/if}
                        {#if typeof rule['ApproveBy3'] != 'undefined' && rule['ApproveBy3Name'] != ''}
                            <span class="apprule-usern">{rule['ApproveBy3Name']}</span>
                        {/if}
                        {#if typeof rule['ApproveBy4'] != 'undefined' && rule['ApproveBy4Name'] != ''}
                            <span class="apprule-usern">{rule['ApproveBy4Name']}</span>
                        {/if}
                        {#if typeof rule['ApproveBy5'] != 'undefined' && rule['ApproveBy5Name'] != ''}
                            <span class="apprule-usern">{rule['ApproveBy5Name']}</span>
                        {/if}
                    </span>
                </div>
            </div>
        {/each}
    {/if}

    {#if AskRemoveRule}
        <ModalHandler
            bind:open={AskRemoveRule}
            on:submit={() => {
                coreApprovals.getRulesData();
                cVisRules = document.querySelectorAll('.appRule:not(.dn-i)').length;
            }}
            keepOpen={false}
            type="Modal"
            title="Are you sure?"
            text="You are about to remove the approval rule."
            kind=""
            actionKind="danger"
            actionText="Remove"
            componentClass="text-center"
            widget
            postURL="saveApprovalRules"
            postData={{ ID, status: 4 }}
        />
    {/if}
{/if}

{#if $SettingsInterface.states.authenticate && $SettingsInterface.data.authentication}
    <AuthCheckModal
        on:close={() => coreSettings.modalClose()}
        bind:open={$SettingsInterface.states.authenticate}
        bind:data={$SettingsInterface.data.authentication}
        on:submit={() => coreSettings.saveNotifications()}
    />
{/if}

{#if $SettingsInterface.states.approvalSaved}
    <ModalHandler
        bind:open={$SettingsInterface.states.approvalSaved}
        on:close={() => {
            $SettingsInterface.states.approvalForm = false;
            $SettingsInterface.states.approvalEdit = false;
        }}
        type="modal"
        kind="success"
        text="Approval rule saved."
    />
{/if}
