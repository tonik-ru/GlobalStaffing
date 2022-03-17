<script lang="ts">
    import { onMount } from 'svelte';
    import { Notifications } from './services';
    import { Link, SvgIcon } from '../../services/elements';
    import { device } from '../../services/utilities/general';

    let core_notify = new Notifications();
    let notifications;
    let actionLink;

    onMount(async () => {
        notifications = await core_notify.getNotifications();
        if (!notifications) return;

        // console.log(notifications)
    });
</script>

{#if notifications && notifications.showNotifications}
    <div class="topNotice">
        <div class="container{$device.mobile ? '-fluid p0' : ''}">
            {#if notifications.approvals && notifications.approvals.length > 0}
                <Link
                    className="tn_msg d-flex flex-row justify-content-between align-items-center gap-2 td-n c-p b-r"
                    kind="white"
                    onClick={() => window['approveRules']()}>
                    <span class="d-flex flex-{$device.mobile ? 'column align-items-start' : 'row align-items-center'} gap-2 lh-1 mfs80">
                        <span class="t-6 d-flex flex-row align-items-center gap-2"
                            ><SvgIcon icon="flag" size={14} /> Approval{notifications.approvals.length > 1 ? 's' : ''} Pending:</span>
                        <span class=""
                            >{notifications.approvals.length} pending transaction{notifications.approvals.length > 1 ? 's' : ''} require{notifications.approvals
                                .length == 1
                                ? 's'
                                : ''} your approval.</span>
                    </span>
                    <SvgIcon icon="arrow-right" size={13} />
                </Link>
            {/if}
            {#if notifications.kycNeeded}
                <Link
                    className="tn_msg d-flex flex-row justify-content-between align-items-center gap-2 td-n c-p b-r"
                    kind="white"
                    onClick={() => window.location.replace('/login?getKYC')}>
                    <span class="d-flex flex-{$device.mobile ? 'column align-items-start' : 'row align-items-center'} gap-2 lh-1 mfs80">
                        <span class="t-6 d-flex flex-row align-items-center gap-2"
                            ><SvgIcon icon="warning-black" size={14} /> <span>Action Required:</span></span>
                        <span class="">Please fill the KYC form before continuing using your account.</span>
                    </span>
                    <SvgIcon icon="arrow-right" size={13} />
                </Link>
            {/if}
        </div>
    </div>
{/if}

<style>
    :global(body > form > .topNotice) {
        display: none;
    } /* hides asp.net topnotice, remove once moved fully into svelte */

    .topNotice {
        background: var(--hb-bg);
        padding: 4px 0;
    }
    :global(.tn_msg) {
        background: var(--hb-msg-bg);
        padding: 12px 15px;
        color: var(--hb-msg-text);
    }
    :global(.tn_msg *) {
        color: var(--hb-msg-text);
    }
    :global(.tn_msg:not(:first-of-type)) {
        margin-top: 3px;
    }
    :global(.tn_msg:hover) {
        opacity: 0.9;
    }
</style>
