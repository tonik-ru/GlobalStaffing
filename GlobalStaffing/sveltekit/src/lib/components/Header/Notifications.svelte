<script lang="ts">
	import { eApprovalType } from '$lib/services/misc/types';
	import { onMount } from 'svelte';
	import { Notifications, Approvals, AnnouncementsInterface } from './services';
	import { Link, SvgIcon } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { route } from '$lib/services/utilities/stores';
	import { assets } from '$lib/services/utilities/general';
	import ApprovalsModal from './ApprovalsModal.svelte';

	let core = new Approvals();

	let core_notify = new Notifications();
	let notifications: User.Notifications | undefined;
	let actionLink;

	let isMounted = false;
	onMount(async () => {
		notifications = await core_notify.getNotifications();
		isMounted = true;
		// setTimeout(async () => {
		// 	/* WAIT is neccesary - waits for route to do a switch, particular case login->dashboard switch */
		// }, 50);
		// if (!notifications) return;
	});

	const showApprovalsPopup = async () => {
		//  window['approveRules']();
		await core.getApprovals(false, eApprovalType.Admin);
	};

	const showMPCSignPopup = async () => {
		//  window['approveRules']();
		await core.getApprovals(false, eApprovalType.MPCSign);
	};
</script>

{#if isMounted}
	{#if notifications && notifications.showNotifications && notifications.kycNeeded}
		<div class="topNotice" class:isMounted>
			<div class="container">
				<!-- {#if notifications?.approvals?.length}
					<Link className="tn_msg d-flex flex-row jc-between ai-c gap-2 td-n c-p b-r" kind="white" onClick={() => showApprovalsPopup()}>
						<span class="d-flex flex-{!$device.desktop ? 'column ai-s' : 'row ai-c'} gap-2 lh-sm mfs80">
							<span class="t-6 d-flex flex-row ai-c gap-2"><SvgIcon icon="flag" size={14} /> Approval{notifications.approvals.length > 1 ? 's' : ''} Pending:</span>
							<span class=""
								>{notifications.approvals.length} pending transaction{notifications.approvals.length > 1 ? 's' : ''} require{notifications.approvals.length == 1 ? 's' : ''} your approval.</span
							>
						</span>
						<SvgIcon icon="arrow-right" className="arrowr" size={13} />
					</Link>
				{/if}
				{#if notifications?.mpcSignatures?.length}
					<Link className="tn_msg mpcsign d-flex flex-row jc-between ai-c gap-2 td-n c-p b-r" kind="white" onClick={() => showMPCSignPopup()}>
						<span class="d-flex flex-{!$device.desktop ? 'column ai-s' : 'row ai-c'} gap-2 lh-sm mfs80">
							<span class="t-6 d-flex flex-row ai-c gap-2"><SvgIcon icon="key" size={14} /> Approval{notifications.mpcSignatures.length > 1 ? 's' : ''} Pending:</span>
							<span class=""
								>{notifications.mpcSignatures.length} pending transaction{notifications.mpcSignatures.length > 1 ? 's' : ''} require{notifications.mpcSignatures.length == 1 ? 's' : ''} your signature.</span
							>
						</span>
						<SvgIcon icon="arrow-right" className="arrowr" size={13} />
					</Link>
				{/if} -->
				{#if notifications && notifications.kycNeeded && ((!$device.desktop && $route.isDashboard) || $device.desktop)}
					<Link className="tn_msg d-flex flex-row jc-between ai-c gap-2 td-n c-p b-r" kind="white" onClick={() => location.replace('/login?getKYC')}>
						<span class="d-flex flex-{!$device.desktop ? 'column ai-s' : 'row ai-c'} gap-2 lh-sm mfs80">
							<span class="t-6 d-flex flex-row ai-c gap-2">
								<SvgIcon icon="warning-black" size={14} />
								<span>Action Required:</span>
							</span>
							{#if notifications.kycRejectReasons}
								<span class="fs90">KYC Rejected. Reasons: {notifications.kycRejectReasons}. Please resubmit.</span>
							{:else}
								<span class="fs90">Please submit your KYC. Transactions are limited to $250.00/day ($500.00 annual).</span>
							{/if}
						</span>
						<SvgIcon icon="arrow-right" className="arrowr" size={13} />
					</Link>
				{/if}
			</div>
		</div>
	{/if}
	<!-- {#if $AnnouncementsInterface.approvals.states.modalOpen}
		<ApprovalsModal bind:open={$AnnouncementsInterface.approvals.states.modalOpen} />
	{/if} -->
{/if}

<style>
	/* ==========================================================================
   DESKTOP AND TABLETS ONLY
   ========================================================================== */
	@media (min-width: 768px) {
		.topNotice {
			background: var(--hb-bg);
			padding: 4px 0;
		}

		:global(.tn_msg:hover) {
			opacity: 0.9;
		}
		:global(.tn_msg:hover svg.arrowr) {
			opacity: 0.9;
			transform: translateX(5px);
		}
	}

	:global(body > form > .topNotice) {
		display: none;
	} /* hides asp.net topnotice, remove once moved fully into svelte */

	:global(.tn_msg) {
		background: var(--hb-msg-bg);
		padding: 12px 15px;
		color: var(--hb-msg-text);
	}
	:global(.tn_msg *) {
		color: var(--hb-msg-text);
		transition: all 0.2s ease;
	}
	:global(.tn_msg.mpcsign) {
		background: #280451;
	}
	:global(.tn_msg:not(:first-of-type)) {
		margin-top: 3px;
	}

	/* MOBILE ONLY */
	@media (max-width: 767px), only screen and (max-width: 991px) and (orientation: landscape) {
		:global(.tn_msg) {
			margin-top: 15px;
		}
		:global(body.dashboard .topNotice) {
			height: 0;
			max-height: 0px;
			overflow: hidden;
		}
		:global(body.dashboard .topNotice.isMounted) {
			height: auto;
			max-height: 100px;
		}
	}
</style>
