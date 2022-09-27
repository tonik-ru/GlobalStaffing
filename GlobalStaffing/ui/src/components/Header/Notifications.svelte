<script lang="ts">
	import { onMount } from 'svelte';
	import { Notifications, Approvals, ApprovalsInterface } from './services';
	import { Link, SvgIcon } from '../../services/elements';
	import { device } from '../../services/utilities/general';
	import { notifications as nt } from '../../services/utilities/stores';
	import ApprovalsModal from './ApprovalsModal.svelte';
	// import { approvals } from '../../services/utilities/stores';

	let core = new Approvals();

	let core_notify = new Notifications();
	let notifications;
	let actionLink;
	let modalOpen = false;

	let isMounted = false;
	onMount(async () => {
		setTimeout(async () => {
			/* WAIT is neccesary - waits for route to do a switch, particular case login->dashboard switch */
			notifications = await core_notify.getNotifications();
			isMounted = true;
		}, 50);
		if (!notifications) return;
	});

	const showApprovalsPopup = async () => {
		//  window['approveRules']();
		await core.getApprovals();
		modalOpen = true;
	};
</script>

{#if isMounted}
	{#if ($nt && $nt.length > 0) || (notifications && notifications.showNotifications && notifications.kycNeeded)}
		<div class="topNotice" class:isMounted>
			<div class="container{$device.mobile ? '-fluid p0' : ''}">
				{#if $nt && $nt.length > 0}
					<Link className="tn_msg d-flex flex-row justify-content-between align-items-center gap-2 td-n c-p b-r" kind="white" onClick={() => showApprovalsPopup()}>
						<span class="d-flex flex-{$device.mobile ? 'column align-items-start' : 'row align-items-center'} gap-2 lh-sm mfs80">
							<span class="t-6 d-flex flex-row align-items-center gap-2"><SvgIcon icon="flag" size={14} /> Approval{$nt.length > 1 ? 's' : ''} Pending:</span>
							<span class="">{$nt.length} pending transaction{$nt.length > 1 ? 's' : ''} require{$nt.length == 1 ? 's' : ''} your approval.</span>
						</span>
						<SvgIcon icon="arrow-right" size={13} />
					</Link>
				{/if}
				<!-- {#if notifications.approvals && notifications.approvals.length > 0}
				<Link className="tn_msg d-flex flex-row justify-content-between align-items-center gap-2 td-n c-p b-r" kind="white" onClick={() => window['approveRules']()}>
					<span class="d-flex flex-{$device.mobile ? 'column align-items-start' : 'row align-items-center'} gap-2 lh-sm mfs80">
						<span class="t-6 d-flex flex-row align-items-center gap-2"><SvgIcon icon="flag" size={14} /> Approval{notifications.approvals.length > 1 ? 's' : ''} Pending:</span>
						<span class=""
							>{notifications.approvals.length} pending transaction{notifications.approvals.length > 1 ? 's' : ''} require{notifications.approvals.length == 1 ? 's' : ''} your approval.</span>
					</span>
					<SvgIcon icon="arrow-right" size={13} />
				</Link>
			{/if} -->
				{#if notifications && notifications.kycNeeded}
					<Link className="tn_msg d-flex flex-row justify-content-between align-items-center gap-2 td-n c-p b-r" kind="white" onClick={() => location.replace('/login?getKYC')}>
						<span class="d-flex flex-{$device.mobile ? 'column align-items-start' : 'row align-items-center'} gap-2 lh-sm mfs80">
							<span class="t-6 d-flex flex-row align-items-center gap-2"><SvgIcon icon="warning-black" size={14} /> <span>Action Required:</span></span>
							{#if notifications.kycRejectReasons}
								<span class="fs90">KYC Rejected. Reasons: {notifications.kycRejectReasons}. Please resubmit.</span>
							{:else}
								<span class="fs90">Please submit your KYC until September 30th 2022. Your transfers are limited to $250.00/day ($500.00 annual)</span>
							{/if}
						</span>
						<SvgIcon icon="arrow-right" size={13} />
					</Link>
				{/if}
			</div>
		</div>
	{/if}
	{#if $ApprovalsInterface.states.modalOpen}
		<ApprovalsModal bind:open={$ApprovalsInterface.states.modalOpen} />
	{/if}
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

	/* MOBILE ONLY */
	@media (max-width: 767px) {
		:global(body.dashboard .topNotice) {
			height: 0;
			max-height: 0px;
			overflow: hidden;
			transition: all 0.3s ease;
		}
		:global(body.dashboard .topNotice.isMounted) {
			height: auto;
			max-height: 100px;
		}
	}
</style>
