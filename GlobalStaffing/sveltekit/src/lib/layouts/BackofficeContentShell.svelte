<script lang="ts">
	import { device } from '$lib/services/utilities/general';
	import { Button, Tabs } from '$lib/services/elements';
	import { goto } from '$app/navigation';
	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';

	export let title: string = '';
	export let titleComponent: UI.Layout.TitleComponent | undefined = undefined;
	export let action: UI.Layout.Action = [];
	export let tabs: UI.tabs[] = [];
	export let contentPadding = 3;

	let activePath: string;

	const handleTabNav = () => {
		goto(activePath);
	};
</script>

<div class="flex-1 position-relative {$device.desktop ? 'd-flex flex-column bg-frame' : ''}" {...$$restProps}>
	<div class="d-flex flex-grow-0 fs110 t-6 jc-between ai-c panel_title {$device.desktop ? (tabs.length ? 'px-3 tabs' : 'bb-1 p-3 py-2') : ''}">
		{#if $device.desktop}
			<div class="d-flex gap-3">
				<span class="py-2">
					{title}
				</span>
				{#if titleComponent?.component === 'ToggleButton'}
					<ToggleButton nav={true} size="sm" items={titleComponent.values} bind:selectedValue={titleComponent.selectedValue} on:select={() => titleComponent.callback(titleComponent.selectedValue)} />
				{/if}
			</div>
		{/if}
		{#if action?.length}
			{#if $device.desktop}
				<div class="d-flex gap-1">
					{#each action as action}
						<Button size="xs" kind="primary" className="" text={action.text} onClick={action.callback} />
					{/each}
				</div>
			{/if}
		{/if}
	</div>
	{#if tabs.length}
		{#key tabs.length}
			<div id="panel-tabs" class="d-flex panel_tabs fs95 p-r flex-grow-0">
				<Tabs sub full={false} {tabs} bind:activePath on:select={handleTabNav} />
			</div>
		{/key}
	{/if}
	<div id="panel-content" class="d-flex flex-column flex-1 flex-grow-1 h-100 p-{contentPadding} position-relative">
		<slot />
	</div>
</div>

<style>
	/* DESKTOP */
	@media (min-width: 992px) {
		.panel_title:not(.tabs) {
			height: 60px;
		}
		.panel_title.tabs {
			height: 60px;
		}
	}
</style>
