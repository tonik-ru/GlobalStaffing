<script lang="ts">
    import { onMount } from 'svelte';
    import { Button, ToggleSwitch, ModalHandler } from '../../services/elements';
    import { Settings, SettingsInterface } from './services';
    import AuthCheckModal from '../modals/AuthCheck.svelte';
    import { accountInformation } from '../../services/utilities/stores';

    let coreSettings = new Settings();

    onMount(async () => {
        await coreSettings.getNotifications();
    });
</script>

<div class="bg-white p30 shadow-ticket">
    <h4 class="pb30">Notifications</h4>
    <div>
        <p>
            Below information will be used for security alerts and notifications regarding your
            account.
        </p>
        <hr />
        <div class="row mb-3">
            {#if $SettingsInterface.data.notifications}
                <div class="row py-2">
                    <div class="col-4">
                        <label for="">Outgoing Payment:</label>
                    </div>
                    <div class="col-8 d-flex">
                        <div class="mb-3 row">
                            <div class="col-sm-4 text-secondary">SMS</div>
                            <div class="col-sm-8">
                                <ToggleSwitch
                                    bind:checked={$SettingsInterface.data.notifications
                                        .NotifyPaymentSMS}
                                />
                            </div>
                        </div>

                        <div class="mb-3 row">
                            <div class="col-sm-4 text-secondary">Email</div>
                            <div class="col-sm-8">
                                <ToggleSwitch
                                    bind:checked={$SettingsInterface.data.notifications
                                        .NotifyPaymentEmail}
                                />
                            </div>
                        </div>
                    </div>
                </div>

                <div class="row py-2">
                    <div class="col-4">
                        <label for="">Outgoing Payment Complete:</label>
                    </div>
                    <div class="col-8 d-flex">
                        <div class="mb-3 row">
                            <div class="col-sm-4">SMS</div>
                            <div class="col-sm-8">
                                <ToggleSwitch
                                    bind:checked={$SettingsInterface.data.notifications
                                        .NotifyPaymentCompleteSMS}
                                />
                            </div>
                        </div>

                        <div class="mb-3 row">
                            <div class="col-sm-4">Email</div>
                            <div class="col-sm-8">
                                <ToggleSwitch
                                    bind:checked={$SettingsInterface.data.notifications
                                        .NotifyPaymentCompleteEmail}
                                />
                            </div>
                        </div>
                    </div>
                </div>

                <div class="row py-2">
                    <div class="col-4">
                        <label for="">Incoming Payment:</label>
                    </div>
                    <div class="col-8 d-flex">
                        <div class="mb-3 row">
                            <div class="col-sm-4">SMS</div>
                            <div class="col-sm-8">
                                <ToggleSwitch
                                    bind:checked={$SettingsInterface.data.notifications
                                        .NotifyIncomeSMS}
                                />
                            </div>
                        </div>

                        <div class="mb-3 row">
                            <div class="col-sm-4">Email</div>
                            <div class="col-sm-8">
                                <ToggleSwitch
                                    bind:checked={$SettingsInterface.data.notifications
                                        .NotifyIncomeEmail}
                                />
                            </div>
                        </div>
                    </div>
                </div>

                <div class="row py-2">
                    <div class="col-4">
                        <label for="">New Entity Created (Payee, Wallet, App, etc):</label>
                    </div>
                    <div class="col-8 d-flex">
                        <div class="mb-3 row">
                            <div class="col-sm-4">SMS</div>
                            <div class="col-sm-8">
                                <ToggleSwitch
                                    bind:checked={$SettingsInterface.data.notifications
                                        .NotifyNewPayeeSMS}
                                />
                            </div>
                        </div>

                        <div class="mb-3 row">
                            <div class="col-sm-4">Email</div>
                            <div class="col-sm-8">
                                <ToggleSwitch
                                    bind:checked={$SettingsInterface.data.notifications
                                        .NotifyNewPayeeEmail}
                                />
                            </div>
                        </div>
                    </div>
                </div>

                {#if $accountInformation.isMasterUser || $accountInformation.isSuperUser}
                    <div class="row py-2">
                        <div class="col-4">
                            <label for="">User Sign-in:</label>
                        </div>
                        <div class="col-8 d-flex">
                            <div class="mb-3 row">
                                <div class="col-sm-4">SMS</div>
                                <div class="col-sm-8">
                                    <ToggleSwitch
                                        bind:checked={$SettingsInterface.data.notifications
                                            .SigninAlertSMS}
                                    />
                                </div>
                            </div>
                        </div>
                    </div>
                {/if}
            {/if}
        </div>
        <hr />
        <Button text="Save" className="px-4" onClick={() => coreSettings.saveNotifications()} />
    </div>
</div>

{#if $SettingsInterface.modal.open && $SettingsInterface.modal.type}
    <ModalHandler
        title="Notifications"
        kind={$SettingsInterface.modal.type}
        text={$SettingsInterface.modal.text}
        bind:open={$SettingsInterface.modal.open}
        on:close={() => coreSettings.modalClose()}
    />
{/if}

{#if $SettingsInterface.data.authentication && $SettingsInterface.states.authenticate}
    <AuthCheckModal
        bind:open={$SettingsInterface.states.authenticate}
        bind:data={$SettingsInterface.data.authentication}
        on:close
        on:submit={() => coreSettings.saveNotifications()}
    />
{/if}
