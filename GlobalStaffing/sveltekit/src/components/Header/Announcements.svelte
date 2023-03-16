<script lang="ts">
	import { onMount } from 'svelte';
	import { fly } from 'svelte/transition';
	import { quadIn } from 'svelte/easing';
	import { device, hover } from '../../services/utilities/general';
	import fetch from '../../services/utilities/fetch';
	import Storage from '../../services/utilities/storage';
	import { Dates } from '../../services/utilities/dates';
	import SvgIcon from '../elements/SvgIcon.svelte';
	import SmoothScrollbar from 'smooth-scrollbar';
	import { gotoAdvanced } from '../../services/utilities/urls';
	// import sanitizeHtml from 'sanitize-html';

	let open = false;
	let isMounted = false;
	let list: any = [];
	let showMenu = false;
	const storage = new Storage();
	const useScrollbar = (node: any) => {
		SmoothScrollbar.init(node, {});
	};

	onMount(async () => {
		let ann = storage.get('announcements');
		if (ann && ann !== 'undefined') {
			list = JSON.parse(ann);
			list = list.filter((i: any) => i.lastViewed.startsWith('000'));
			open = true;
		}
	});

	const showMenuFunc = (answer: boolean) => {
		showMenu = answer;
		console.log(showMenu);
	};

	// const sanitize = (html) => {
	// 	return sanitizeHtml(html);
	// };

	const discardAnnouncements = async (id: string) => {
		if (!list.length) return;
		let ids :Array<string|number> = [];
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
</script>

<div class="bbAnnouncements p-r"  use:hover on:in={() => showMenuFunc(true)} on:out={() => showMenuFunc(false)}>
	{#if list && list.length}
		<span class="bg-danger br-100 d-flex lh-1 bg-danger-text ai-c jc-c t-6 fs75 p-a c-p">{list.length}</span>
	{/if}
	<span>
		<SvgIcon icon="bell-o" size={18} className="c-p {$device.mobile ? 'bg-panels-text' : ''}" />
	</span>

	{#if $device.desktop && showMenu}
		<div class="bbAnn_w b-r bg-white shadow-menu p0 p-a z5 align-self-start d-flex flex-column" in:fly={{ y: 25, duration: 200, easing: quadIn }}>
			<div class="d-flex flex-row ai-c jc-between">
				<h6 class="p-3 m-0">Notifications</h6>
				{#if list && list.length}
					<span class="fs90 link pe-3" on:click={() => discardAnnouncements('all')} on:keyup>Clear all</span>
				{/if}
			</div>
			<hr class="m-0 p-0" />
			<div class="d-flex flex-column" use:useScrollbar>
				{#if list.length}
					{#each list as announce, index}
						<div class="p-3">
							<div class="d-flex flex-row gap-2">
								<SvgIcon icon={announce.type == 1 ? 'info' : 'warning-black'} size={18} className="mt-1 {announce.type == 1 ? 'text-muted-light' : 'text-warning'}" />
								<div class="d-flex flex-column c-p flex-1" on:click={() => gotoAdvanced(`/announcements`, { id: announce.id })} on:keyup>
									<span class="h-link-text">{announce.text}</span>
									<span class="fs75 text-muted mt-2">{Dates.TimeAgo(announce.dt)}</span>
								</div>
								<span class="p-1 c-p mt--1 ms-auto" data-tip="Clear" on:click={() => discardAnnouncements(announce.id)} on:keyup>
									<SvgIcon icon="close" size={12} className="" />
								</span>
							</div>
						</div>
						<hr class="m-0 p-0" />
					{/each}
				{:else}
					<div class="p-3 text-center">You have no new notifications.</div>
				{/if}
			</div>
		</div>
	{/if}
</div>

<style>
	.bbAnnouncements > span {
		width: 16px;
		height: 16px;
		top: -2px;
		right: -6px;
	}
	.bbAnn_w {
		top: 110%;
		right: 0px;
		width: 440px;
		max-height: 80vh;
	}
</style>
