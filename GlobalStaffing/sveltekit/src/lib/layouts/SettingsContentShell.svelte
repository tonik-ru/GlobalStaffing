<script lang="ts">
	import { device } from '$lib/services/utilities/general';
	import { Button, Tabs } from '$lib/services/elements';
	import { goto } from '$app/navigation';
	import { route } from '$lib/services/utilities/stores';
	export let title: string = '';
	export let action: UI.Layout.Action = [];
	export let tabs: UI.tabs[] = [];
	export let fullWidth = false;
	export let contentPadding = 4;
	export let autoScale = true;
	export let background = true;
	export let allowScroll = true;

	let activePath: string;

	let contentPaddingMobile = 3;
	$: if ($route.isDashboard) {
		contentPaddingMobile = 0;
	} else {
		contentPaddingMobile = 3;
	}


	const handleTabNav = () => {
		goto(activePath);
	};
</script>

<div class="flex-1" {...$$restProps}>
	<div class="d-flex fs120 t-6 jc-between ai-c panel_title {$device.desktop ? (tabs.length ? 'px-4 pt-3 pb-0 tabs' : 'bb-1 p-4 py-3') : ''}">
		{#if $device.desktop}
			<span class="py-2">
				{title}
			</span>
		{/if}
		{#if action?.length}
			{#if $device.desktop}
				<div class="d-flex gap-1">
					{#each action as action}
						{#if action}
							<Button size="xs" kind="primary" className="" text={action.text} onClick={action.callback} />
						{/if}
					{/each}
				</div>
			{/if}
		{/if}
	</div>
	{#key tabs.length}
		<div id="panel-tabs" class="d-flex panel_tabs fs95 p-r">
			<Tabs sub full={false} {tabs} bind:activePath on:select={handleTabNav} />
		</div>
	{/key}
	<!-- <div id="panel-content" class="p-3 mt-3">
		<slot />
	</div> -->
	<div
			id="panel-content"
			class="bbContentPanel {background ? 'bg-frame' : ''} {allowScroll ? 'allowScroll' : ''} b-r d-flex flex-column {allowScroll
				? ''
				: 'flex-1 flex-grow-1'} h-100 position-relative p-{$device.desktop ? contentPadding : contentPaddingMobile} {fullWidth || (autoScale && $device.width < 1250)
				? 'fullWidth'
				: background
					? ''
					: ''}"
		>
			<slot />
		</div>
</div>

<style>
	/* DESKTOP */
	@media (min-width: 992px) {
		.panel_title:not(.tabs) {
			height: 78px;
		}
		.panel_title.tabs {
			height: 60px;
		}
	}
</style>
