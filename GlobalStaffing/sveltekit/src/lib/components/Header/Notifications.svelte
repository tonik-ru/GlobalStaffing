<script lang="ts">
	import { eApprovalType } from '$lib/services/misc/types';
	import { onMount } from 'svelte';
	import { Notifications, Approvals, AnnouncementsInterface } from './services';
	import { Link, SvgIcon } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { route } from '$lib/services/utilities/stores';

	let core = new Approvals();

	let core_notify = new Notifications();
	let notifications: User.Notifications | undefined;
	let actionLink;

	let isMounted = false;
	onMount(async () => {
		notifications = await core_notify.getNotifications();
		isMounted = true;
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
				{#if notifications && notifications.kycNeeded && ((!$device.desktop && $route.isDashboard) || $device.desktop)}
					<Link className="tn_msg flex flex-row justify-between items-center gap-2 td-n c-p b-r" kind="white" onClick={() => location.replace('/login?getKYC')}>
						<span class="flex flex-{!$device.desktop ? 'col items-start' : 'row items-center'} lh-sm mfs80 gap-2">
							<span class="t-6 flex flex-row items-center gap-2">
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
	@media (max-width: 992px) {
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
