<script lang="ts">
	import { onMount } from 'svelte';
	import { Notifications, Approvals, ApprovalsInterface } from './services';
	import { Link, SvgIcon } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { notifications as nt, route } from '$lib/services/utilities/stores';
	import ApprovalsModal from './ApprovalsModal.svelte';

	let core = new Approvals();

	let core_notify = new Notifications();
	let notifications: any;
	let actionLink;
	let modalOpen = false;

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
		await core.getApprovals();
		modalOpen = true;
	};
</script>

{#if isMounted}
	{#if ($nt && $nt.length) || (notifications && notifications.showNotifications && notifications.kycNeeded)}
		<div class="topNotice" class:isMounted>
			<div class="container">
				{#if $nt && $nt.length}
					<Link className="tn_msg d-flex flex-row jc-between ai-c gap-2 td-n c-p b-r" kind="white" onClick={() => showApprovalsPopup()}>
						<span class="d-flex flex-{!$device.desktop ? 'column ai-s' : 'row ai-c'} gap-2 lh-sm mfs80">
							<span class="t-6 d-flex flex-row ai-c gap-2"><SvgIcon icon="flag" size={14} /> Approval{$nt.length > 1 ? 's' : ''} Pending:</span>
							<span class="">{$nt.length} pending transaction{$nt.length > 1 ? 's' : ''} require{$nt.length == 1 ? 's' : ''} your approval.</span>
						</span>
						<SvgIcon icon="arrow-right" size={13} />
					</Link>
				{/if}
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
	/* ==========================================================================
   DESKTOP AND TABLETS ONLY
   ========================================================================== */
	@media (min-width: 768px) {
		.topNotice {
			background: var(--hb-bg);
			padding: 4px 0;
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
	}
	:global(.tn_msg:not(:first-of-type)) {
		margin-top: 3px;
	}
	:global(.tn_msg:hover) {
		opacity: 0.9;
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
