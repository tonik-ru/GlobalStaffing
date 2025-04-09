<script lang="ts">
	import { onMount } from 'svelte';
	import { device } from '$lib/services/utilities/general';
	import { Button, Tabs } from '$lib/services/elements';
	import { goto } from '$app/navigation';
	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';
	import { route } from '$lib/services/utilities/stores';

	export let title: string = '';
	export let titleComponent: UI.Layout.TitleComponent | undefined = undefined;
	export let action: UI.Layout.Action = [];
	export let tabs: UI.tabs[] = [];
	export let fullWidth = false;
	export let contentPadding = 4;
	export let contentPaddingMobile = 3;
	export let autoScale = true;
	export let background = true;
	export let allowScroll = true;
	let activePath: string;
	let isMounted = false;

	// $: if ($route.isDashboard) {
	// 	contentPaddingMobile = 0;
	// } else if ($$props.contentPaddingMobile !== undefined) {
	// 	contentPaddingMobile = $$props.contentPaddingMobile;
	// } else {
	// 	contentPaddingMobile = 3;
	// }

	$: titleBar = title || action?.length ? true : false;

	onMount(() => {
		isMounted = true;
	});

	const handleTabNav = () => {
		goto(activePath);
	};
</script>

{#if isMounted}
	<div class="bbContentShell position-relative d-flex flex-1 flex-column fullWidth" class:bg-frame={title && background !== false} class:overflow-visible={!allowScroll} class:h-100={!allowScroll} {...$$restProps}>
		{#if titleBar}
			<div class="d-flex flex-grow-0 fs110 t-6 jc-between ai-c bg-frame panel_title {$device.desktop ? (tabs.length ? 'px-4 tabs' : 'bb-1 px-4 py-3') : ''}">
				{#if $device.desktop}
					<div class="d-flex gap-3">
						<span class="py-2">
							{title}
						</span>
						<!-- {#if titleComponent?.component === 'ToggleButton'}
							<ToggleButton
								nav={true}
								size="sm"
								items={titleComponent.values}
								bind:selectedValue={titleComponent.selectedValue}
								on:select={() => titleComponent.callback(titleComponent.selectedValue)}
							/>
						{/if} -->
					</div>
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
		{/if}
		{#if tabs.length}
			{#key tabs.length}
				<div id="panel-tabs" class="d-flex bg-frame panel_tabs fs90 p-r flex-grow-0">
					<Tabs sub full={false} {tabs} bind:activePath on:select={handleTabNav} />
				</div>
			{/key}
		{/if}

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
			padding-top: 15px;
			height: 45px;
		}
	}
</style>
