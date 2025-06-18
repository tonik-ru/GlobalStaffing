<script lang="ts">
	import SvgIcon from '$components/elements/SvgIcon.svelte';

	export let coin1: string;
	export let coin2: string;
	export let size: number = 22;
</script>

<div class="d-flex ai-c">
	<div class="d-flex ai-s jc-s overflow-hidden" style="width: {size / 2}px; height: {size}px; margin-right:1px;">
		<SvgIcon coinCode={coin1} showCoinCode={false} {size} />
	</div>
	<div class="d-flex ai-s jc-s overflow-hidden" style="width: {size / 2}px; height: {size}px;">
		<SvgIcon coinCode={coin2} showCoinCode={false} {size} style="left:-{size / 2}px; position: relative;" />
	</div>
</div>
