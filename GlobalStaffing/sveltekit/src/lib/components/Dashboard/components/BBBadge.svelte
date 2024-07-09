<script lang="ts">
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	export let className = '';
</script>

<span class="br-100 fs80 text-default t-6 lh-1 ns bbCoinBadge p-r {className}" {...$$restProps}>
	<SvgIcon icon="bolt" className="bba-primary bbCoinBolt" />BB
</span>

<style>
	.bbCoinBadge {
		padding: 2px 4px;
	}
</style>
