<script lang="ts">
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	export let className = '';
	export let style = '';
</script>

<span
	class="b-r fs70 text-default t-6 lh-1 position-relative px-1 ns {className}"
	style="background:var(--bg-default);color:var(--bba-primary) !important;height: 12px !important;line-height: 1 !important;justify-content: center;align-items: center;display: inline-flex; {style}"
>
	<SvgIcon icon="filled/bolt" size={9} className="bba-primary bbCoinBolt" />BB
</span>

<style>
</style>
