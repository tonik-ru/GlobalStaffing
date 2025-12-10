<script lang="ts">
	import { eApprovalType } from '$lib/services/misc/types';
	import { onDestroy, onMount } from 'svelte';
	import { fly } from 'svelte/transition';
	import { quadIn } from 'svelte/easing';
	import { device, hover } from '$lib/services/utilities/general';
	import fetch from '$lib/services/utilities/fetch';
	import Storage from '$lib/services/utilities/storage';
	import { Dates } from '$lib/services/utilities/dates';
	import SmoothScrollbar from 'smooth-scrollbar';
	import { gotoAdvanced } from '$lib/services/utilities/urls';
	import { AnnouncementsInterface, Approvals } from './services';
	import { SvgIcon } from '$lib/services/elements';
	import ApprovalTicket from '$lib/components/Header/elements/ApprovalTicket.svelte';
	import { BottomSheet } from '$lib/services/elements';
	import { permissions } from '$lib/services/utilities/permissions';
	import { Button } from '$lib/services/elements';
	import { goto } from '$app/navigation';
	import { page } from '$app/stores';
	import { scale } from 'svelte/transition';
	import { route } from '$lib/services/utilities/stores';

	export let buttonClass = '';
	export let bellIconSize = 18;
	export let bellIconClass = '';

	let open = false;
	let isMounted = false;
	let list: any = [];
	let showMenu = false;
	let inDuration = 200;
	let inFly = 25;
	let core = new Approvals();
	const storage = new Storage();
	const useScrollbar = (node: any) => {
		SmoothScrollbar.init(node, { alwaysShowTracks: true, continuousScrolling: false });
	};

	onMount(async () => {
		await core.getApprovals(true, eApprovalType.Admin);
		let ann = storage.get('announcements');
		if (ann && ann !== 'undefined') {
			list = JSON.parse(ann);
			list = list.filter((i: any) => i.lastViewed.startsWith('000'));
			open = true;
		}
		await startGetApprovalsInterval();

		if (document.visibilityState) {
			document.addEventListener('visibilitychange', handleVisibilityChange, false);
		}
	});

	onDestroy(() => {
		clearInterval(approvalsInterval);
		document.removeEventListener('visibilitychange', handleVisibilityChange, false);
	});

	let approvalsInterval;
	const startGetApprovalsInterval = async () => {
		approvalsInterval = setInterval(async () => {
			if (!$permissions.isLoggedIn) {
				clearInterval(approvalsInterval);
				return;
			}
			await core.getApprovals(true);
		}, 1000 * 60);
	};

	function handleVisibilityChange() {
		if (document.visibilityState == 'visible') {
			startGetApprovalsInterval();
		} else {
			clearInterval(approvalsInterval);
		}
	}

	const showMenuFunc = (answer: boolean) => {
		showMenu = answer;
		if (answer) {
			document.addEventListener('click', documentClick, true);
		} else {
			document.removeEventListener('click', documentClick, true);
		}
	};

	const discardAnnouncements = async (id: string) => {
		if (!list.length) return;
		let ids: Array<string | number> = [];
		if (id === 'all') {
			ids = list.map((i: any) => i.id);
		} else {
			ids.push(id);
		}
		let response = await fetch.POSTJSONSILENT('saveAnnouncement', { id: ids });
		if (response.ok) {
			list = list.filter((i: any) => i.id != id && i.lastViewed.startsWith('000'));
		}
	};

	$: pendingApprovalsAndSignatures = $AnnouncementsInterface.approvals.data.length + $AnnouncementsInterface.mpcSignatures.data.length + $AnnouncementsInterface.otherApprovals.data.length;

	const documentClick = (event: any) => {
		if (!event) return;
		let t = event.target;
		if (t.closest('.bbAnnouncements') || t.classList.contains('bbAnnouncements') || t.closest('.bbModal') || t.closest('.cupertino-pane')) {
			if (t.closest('.btn') || t.classList.contains('btn') || t.getAttribute('role') === 'button' || t.getAttribute('on:click') || t.getAttribute('onClick')) {
				setTimeout(() => {
					showMenuFunc(false);
				}, 300);
			} else {
				return;
			}
		} else {
			return showMenuFunc(false);
		}
	};

	const handleGoToApprovals = () => {
		showMenuFunc(false);

		goto('/approvals');
	};

	if ($route.travelling) {
		showMenuFunc(false);
	}
</script>

<div
	class="bbAnnouncements relative flex items-center justify-center gap-1 {pendingApprovalsAndSignatures && $device.desktop ? 'bg-default br-100 p-1 ' : ''} {buttonClass}"
	use:hover={{ enabled: true, ignoreElements: ['bbModal', 'loadingAnimation'] }}
	on:in={() => showMenuFunc(true)}
	on:out={() => showMenuFunc(false)}
	on:click={(e) => !e?.target?.closest('.btn') && showMenuFunc(true)}
	role="menu"
	tabindex="0"
	on:keyup={(e) => e.key === 'Enter' && showMenuFunc(true)}
>
	<div id="bbAnnouncements" class=" relative flex items-center justify-center gap-1">
		{#if $device.desktop}
			{#if pendingApprovalsAndSignatures}
				<span class="pending br-100 bg-default fs70 t-6 lh-1 ns c-p flex items-center justify-center gap-1">
					<SvgIcon icon="nopack/animated-loader.svg" size={16} />
					<span>Pending Approvals</span>
				</span>
			{/if}
		{/if}

		{#if (list && list.length) || pendingApprovalsAndSignatures}
			<span in:scale={{ start: 0, duration: 400, delay: 200 }} class="dot bg-danger br-100 lh-1 bg-danger-text t-6 c-p absolute flex items-center justify-center"
				>{list.length + $AnnouncementsInterface.approvals.data.length + $AnnouncementsInterface.mpcSignatures.data.length + $AnnouncementsInterface.otherApprovals.data.length}</span
			>
		{/if}
		<span class={bellIconClass}>
			<SvgIcon icon="bell-o" size={bellIconSize} className="c-p " />
		</span>
	</div>
	{#if $device.desktop && showMenu}
		<div class="bbAnn_w b-r bg-frame shadow-menu p0 z5 absolute flex flex-col self-start" in:fly={{ y: inFly, duration: inDuration, easing: quadIn }}>
			<div class="flex flex-row items-center justify-between">
				<h6 class="m-0 p-3">Notifications</h6>
				{#if list && list.length}
					<span class="fs90 link pe-3" on:click={() => discardAnnouncements('all')} on:keyup={(e) => e.key === 'Enter' && discardAnnouncements('all')}>Clear all</span>
				{/if}
			</div>
			<hr class="m-0 p-0" />

			<div class="p-3 pt-0" use:useScrollbar>
				<div class="flex flex-col gap-1 pt-2">
					{#if $AnnouncementsInterface.mpcSignatures.data.length || $AnnouncementsInterface.approvals.data.length}
						<div class="mb-1 flex flex-row items-center justify-between">
							<span class="t-6 fs85 py-1">Transactions Approval</span>
							<!-- {#if $page.url.pathname.includes('approvals')} -->
							<Button text="Approve Multiple" kind="white" size={25} icon="arrow-right" iconAlign="right" iconSize={5} iconSizeH={5} className="fs80 px-2" onClick={handleGoToApprovals} />
							<!-- {/if} -->
						</div>
					{/if}
					{#if $AnnouncementsInterface.mpcSignatures.data.length}
						{#each $AnnouncementsInterface.mpcSignatures.data as signature, index}
							<ApprovalTicket approval={signature} {core} size="sm" />
						{/each}
					{/if}
					{#if $AnnouncementsInterface.approvals.data.length}
						{#each $AnnouncementsInterface.approvals.data as approval, index}
							<ApprovalTicket {approval} {core} size="sm" />
						{/each}
					{/if}
					{#if $AnnouncementsInterface.otherApprovals.data.length}
						<span class="t-6 fs85">Other Approvals</span>
						{#each $AnnouncementsInterface.otherApprovals.data as approval, index}
							<ApprovalTicket {approval} {core} size="sm" />
						{/each}
					{/if}
				</div>
				{#if list.length}
					{#each list as announce, index}
						<div class="p-3">
							<div class="flex flex-row gap-2">
								<SvgIcon icon={announce.type == 1 ? 'info' : 'warning-black'} size={18} className="mt-1 {announce.type == 1 ? 'text-muted-light' : 'text-warning'}" />
								<div
									class="c-p flex flex-1 flex-col"
									on:click={() => gotoAdvanced(`/announcements`, { id: announce.id })}
									on:keyup={(e) => e.key === 'Enter' && gotoAdvanced(`/announcements`, { id: announce.id })}
									role="button"
									tabindex="0"
								>
									<span class="h-link-text">{announce.text}</span>
									<span class="fs75 text-muted mt-2">{Dates.TimeAgo(announce.dt)}</span>
								</div>
								<span
									class="c-p mt--1 ms-auto p-1"
									data-tip="Clear"
									on:click={() => discardAnnouncements(announce.id)}
									on:keyup={(e) => e.key === 'Enter' && discardAnnouncements(announce.id)}
									role="button"
									tabindex="0"
								>
									<SvgIcon icon="close" size={12} className="" />
								</span>
							</div>
						</div>
						<hr class="m-0 p-0" />
					{/each}
				{:else if !$AnnouncementsInterface.mpcSignatures.data.length && !$AnnouncementsInterface.approvals.data.length && !$AnnouncementsInterface.otherApprovals.data.length}
					<div class="p-3 text-center">You have no new notifications.</div>
				{/if}
			</div>
		</div>
	{/if}
</div>

{#if !$device.desktop}
	<BottomSheet bind:open={showMenu} fullHeight>
		{#if $AnnouncementsInterface.mpcSignatures.data.length || $AnnouncementsInterface.approvals.data.length}
			<span class="t-6 fs85 py-1">Transactions Approval</span>
		{/if}
		<div class="flex flex-col gap-2">
			{#if $AnnouncementsInterface.mpcSignatures.data.length}
				{#each $AnnouncementsInterface.mpcSignatures.data as signature, index}
					<ApprovalTicket approval={signature} {core} size="sm" />
				{/each}
			{/if}
			{#if $AnnouncementsInterface.approvals.data.length}
				{#each $AnnouncementsInterface.approvals.data as approval, index}
					<ApprovalTicket {approval} {core} size="sm" />
				{/each}
			{/if}
			{#if $AnnouncementsInterface.otherApprovals.data.length}
				<span class="t-6 fs85">Other Approvals</span>
				{#each $AnnouncementsInterface.otherApprovals.data as approval, index}
					<ApprovalTicket {approval} {core} size="sm" />
				{/each}
			{/if}
		</div>
	</BottomSheet>
{/if}

<style>
	.bbAnnouncements {
		min-height: 32px;
	}
	:global(body .bbAnnouncements .dot) {
		width: 20px;
		height: 20px;
		top: -6px;
		right: -9px;
		transition: all 0.2s ease;
		transform: translateZ(0);
		font-size: 11px;
		line-height: 11px;
		box-shadow: 0 1px 15px 2px rgba(236, 5, 5, 0.35);
	}
	:global(html[data-theme='dark'] .bbAnnouncements .dot) {
		box-shadow: 0 1px 10px 2px rgba(236, 5, 5, 0.55);
	}
	span.pending {
		padding: 4px 5px;
	}
	.bbAnn_w {
		top: 110%;
		right: 0px;
		width: 480px;
		max-height: 80vh;
	}
</style>
