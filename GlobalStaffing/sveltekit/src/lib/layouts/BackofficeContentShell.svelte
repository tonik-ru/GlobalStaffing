<script lang="ts">
	import { onMount } from 'svelte';
	import { device } from '$lib/services/utilities/general';
	import { Button, Tabs } from '$lib/services/elements';
	import { goto } from '$app/navigation';
	import { route } from '$lib/services/utilities/stores';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';
	import DashboardLoader from '$components/loaders/layouts/DashboardLoader.svelte';

	export let title: string = '';
	export let titleComponent: UI.Layout.TitleComponent | undefined = undefined;
	export let titleDesktop: boolean = true;
	export let titleMobile: boolean = true;
	export let action: UI.Layout.Action = [];
	export let tabs: UI.tabs[] = [];
	export let fullWidth = false;
	export let contentPadding = 6;
	export let contentPaddingMobile = 5;
	export let autoScale = true;
	export let background = true;
	export let allowScroll = true;
	export let allowScrollMobile = true;

	let activePath: string;
	let isMounted = false;

	$: titleBar = title || action?.length ? true : false;
	$: if (titleBar) {
		if (titleDesktop && $device.desktop) {
			titleBar = true;
		} else if (titleMobile && !$device.desktop) {
			titleBar = true;
		} else {
			titleBar = false;
		}
	}

	onMount(() => {
		isMounted = true;
	});

	const handleTabNav = () => {
		goto(activePath);
	};

	$: scrollingAllowed = $device.desktop ? allowScroll : allowScrollMobile;
</script>

{#if isMounted}
	<div
		class="bbContentShell fullWidth relative flex flex-1 flex-col"
		class:bg-frame-alt={title && background !== false}
		class:overflow-visible={!scrollingAllowed}
		class:!h-full={!scrollingAllowed}
		{...$$restProps}
	>
		{#if titleBar}
			<div class="fs110 t-6 bg-frame-alt panel_title flex grow-0 items-center justify-between {$device.desktop ? (tabs.length ? 'tabs px-4' : 'bb-1 px-4 py-3') : ''}">
				{#if $device.desktop}
					<div class="flex gap-6">
						<span class="py-2">
							{title}
						</span>
					</div>
				{/if}
				{#if action?.length}
					{#if $device.desktop}
						<div class="flex gap-1">
							{#key action}
								{#each action as action}
									{#if action}
										<Button size="xs" kind="{action.kind ? action.kind : 'primary'} " className="" text={action.text} onClick={action.callback} />
									{/if}
								{/each}
							{/key}
						</div>
					{/if}
				{/if}
			</div>
		{/if}
		{#if tabs.length}
			{#key tabs.length}
				<div id="panel-tabs" class="bg-frame-alt panel_tabs fs90 relative flex grow-0">
					<Tabs sub full={false} {tabs} bind:activePath on:select={handleTabNav} />
				</div>
			{/key}
		{/if}

		<div
			id="panel-content"
			class="bbContentPanel {background ? 'bg-frame-alt' : ''} {scrollingAllowed ? 'allowScroll' : ''} b-r flex flex-col {scrollingAllowed ? '' : 'flex-1 grow-1'} relative !h-full p-{$device.desktop
				? contentPadding
				: contentPaddingMobile} {fullWidth || (autoScale && $device.width < 1250) ? 'fullWidth' : background ? '' : ''}"
		>
			{#if !$device.desktop && $route.travelling && $route.navigation?.from?.route?.id !== $route.navigation?.to?.route?.id}
				<div class="travelling full-height fixed flex w-full! flex-col" style=" top:0; left: 0; right: 0; bottom: 0; z-index: 5;">
					{#if $route.page === '/(dashboard)'}
						<div class="!h-full w-full! p-3">
							<DashboardLoader />
						</div>
					{:else}
						<div class="!h-full w-full! p-4 pt-5">
							<ActivityLoader width="100%" />
						</div>
					{/if}
				</div>
			{:else}
				<slot />
			{/if}
		</div>
	</div>
{/if}

<style>
	.bbContentShell {
		width: 100%;
		max-width: 1150px;
		margin-left: auto;
		margin-right: auto;
	}
	.bbContentShell.fullWidth {
		width: 100%;
		max-width: 100%;
	}

	.bbContentPanel:not(.allowScroll) {
		overflow: visible !important;
	}

	/* DESKTOP */
	@media (min-width: 992px) {
		.bbContentPanel {
			width: 100%;
			max-width: 1150px;
			margin-left: auto;
			margin-right: auto;
			margin-top: 20px;
		}
		.bbContentPanel.fullWidth {
			width: 100%;
			max-width: 100%;
			margin-top: 0;
		}
		.panel_title:not(.tabs) {
			height: 60px;
		}
		.panel_title.tabs {
			padding-top: 10px;
			height: 45px;
		}
	}

	/* MOBILE ONLY */
	@media (max-width: 992px) {
		:global(html.pwa .bbContentPanel) {
			padding-bottom: 100px !important;
		}
	}
</style>
