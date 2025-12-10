<script lang="ts">
	import SvgIcon from '$components/elements/SvgIcon.svelte';

	export let style = '';
	export let className = '';
</script>

<span class="inline-flex items-center gap-1" style="display: inline-flex; {style}">
	<span
		class="b-r fs70 text-default t-6 lh-1 ns relative flex items-center gap-1 px-1 {className}"
		style="background:#6c1ffd;color:white !important;height: 12px !important;line-height: 1 !important;justify-content: center;align-items: center;display: inline-flex;">Stake</span
	>
</span>
