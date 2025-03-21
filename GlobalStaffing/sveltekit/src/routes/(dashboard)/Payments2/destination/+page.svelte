<script lang="ts">
    import type { PageData } from './$types';

    export let data: PageData;
</script>

<h6 class="w100 text-center m0 p0 lh-1">
    {#if $PaymentsInterface.ui.wizardStep == 2 && $PaymentsInterface.ui.newRecipient}
        Recipient's Information
    {:else if $PaymentsInterface.ui.isSpritz}
        {#if $SpritzApp.ui.step === eSpritzUI.SelectSpritzPayType}
            <ToggleButton
                nav
                className="AlignCenter"
                iconPosition="left"
                iconSize={18}
                forceInitialRun
                items={[
                    {
                        text: 'New Bill',
                        value: true,
                        icon: 'add-plus',
                        title: 'New Bill'
                    },
                    {
                        text: 'Existing Bill',
                        value: false,
                        icon: 'search-find',
                        title: 'Existing Bill'
                    }
                ]}
                bind:selectedValue={$SpritzApp.ui.newBillAccount}
                on:select={() => (!$SpritzApp.ui.newBillAccount ? payments.getSpritzBillAccounts($SpritzApp.id) : undefined)}
            />
        {:else if $SpritzApp.ui.step === eSpritzUI.SelectProfile}
            Select Spritz Destination
        {:else if $SpritzApp.ui.step === eSpritzUI.EditProfile}
            Edit Spritz Destination
        {:else if $SpritzApp.ui.step === eSpritzUI.SelectApp}
            Select Spritz Account
        {:else if $SpritzApp.ui.step === eSpritzUI.CreateApp}
            {#if $SpritzApp.spritzConstructor.linkExisting}
                Link Existing Spritz Account
            {:else}
                Create a New Spritz Account
            {/if}
        {:else if $SpritzApp.ui.step === eSpritzUI.SpritzEnterAccount}
            Enter Account Number
        {:else if $SpritzApp.ui.step === eSpritzUI.EnterBankingInformation}
            Enter Banking Information
        {:else if $SpritzApp.ui.step === eSpritzUI.LinkAccountEnterCode}
            Verification
        {/if}
    {:else if $PaymentsInterface.ui.newProfile && !$PaymentsInterface.ui.editProfile}
        {#if $PaymentsInterface.ui.ignoreRecipient}
            Select Destination
        {:else}
            New Destination
        {/if}
    {:else if $PaymentsInterface.ui.editProfile}
        Edit Destination
    {:else if $PaymentsInterface.ui.editRecipient}
        Edit Recipient
    {:else if $PaymentsInterface.ui.enterDynamicWalletAddress}
        Enter Wallet Address
    {:else}
        Select Payment Destination
    {/if}
</h6>