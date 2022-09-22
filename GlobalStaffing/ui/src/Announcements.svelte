<script lang="ts">
	import { onMount } from 'svelte';
	import { announcements } from './services/utilities/stores';
	import Modal from './components/elements/Modal.svelte';
	import fetch from './services/utilities/fetch';
	import { get } from 'svelte/store';
	import { FormatString } from './services/utilities/format';
	import sanitizeHtml from 'sanitize-html';

	let open = false;
	let isMounted = false;
	let list = [];

	$: if ($announcements.length) {
		list = get(announcements);
		console.log(list);
		open = true;
	}

	onMount(async () => {});

	const sanitize = (html) => {
		return sanitizeHtml(html);
	};

	const discardAnnouncements = async (list) => {
		let ids = list.map((i) => i.ID);
		let response = await fetch.POSTJSONSILENT('saveAnnouncement', ids);
		if (response.ok) {
			let res = await response.json();
		}
	};
</script>

{#if list.length}
	<Modal bind:open differentiateCloseClick={true} on:clickclose={() => discardAnnouncements(list)} title="Announcements" message widget width={750}>
		{#each list as announce, index}
			<div class="dt mb-3 w100">
				{#if announce.Value}
					<span class="fs75 text-muted">{FormatString.Date(announce.Value)}</span>
				{/if}
				{#if announce.Data1}
					<h6 class="p-0 mb-1">{announce.Data1}</h6>
				{/if}
				{#if announce.Data2}
					{@html sanitize(announce.Data2)}
				{/if}
			</div>
		{/each}
	</Modal>
{/if}
