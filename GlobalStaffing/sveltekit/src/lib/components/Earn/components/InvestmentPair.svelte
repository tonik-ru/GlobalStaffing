<script lang="ts">
	import SvgIcon from '$components/elements/SvgIcon.svelte';

	export let coin1: string;
	export let coin2: string;
	export let size: number = 22;
</script>

<div class="flex items-center" style="border-radius: 50px; overflow: hidden;">
	{#if coin1 && coin2}
		<div class="flex items-start justify-start overflow-hidden" style="width: {size / 2}px; height: {size}px; margin-right:1px;">
			<SvgIcon coinCode={coin1} showCoinCode={false} {size} />
		</div>
		<div class="flex items-start justify-start overflow-hidden" style="width: {size / 2}px; height: {size}px;">
			<SvgIcon coinCode={coin2} showCoinCode={false} {size} style="left:-{size / 2}px; position: relative;" />
		</div>
	{:else}
		<SvgIcon coinCode={coin1} showCoinCode={false} {size} />
	{/if}
</div>
