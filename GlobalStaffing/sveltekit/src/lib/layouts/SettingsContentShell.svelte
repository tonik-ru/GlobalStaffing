<script lang="ts">
	import { device } from '$lib/services/utilities/general';
	import { Button, Tabs } from '$lib/services/elements';
	import { goto } from '$app/navigation';

	export let title: string = '';
	export let action: UI.Layout.Action = [];
	export let tabs: UI.tabs[] = [];

	let activePath: string;

	const handleTabNav = () => {
		goto(activePath);
	};
</script>

<div class="flex-1 {$device.desktop ? 'bg-white shadow-ticket b-r mt-3' : ''}" {...$$restProps}>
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
						<Button size="xs" kind="primary" className="" text={action.text} onClick={action.callback} />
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
	<div id="panel-content" class="p-3 mt-3">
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
