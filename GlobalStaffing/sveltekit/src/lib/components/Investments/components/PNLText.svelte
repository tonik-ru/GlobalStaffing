<script lang="ts">
	import { calculatePercentDifference } from '$services/utilities/math';
	import SvgIcon from '$components/elements/SvgIcon.svelte';
	export let className: string = '';
	export let previousValue: number;
	export let currentValue: number;
	export let decimals: number = 2;
	export let suffix: string = '%';
	export let showIcon: boolean = false;
	$: output = calculatePercentDifference(previousValue, currentValue, decimals);
</script>

<span class="d-inline-flex ai-c jc-c {className}">
	{#if showIcon}
		<SvgIcon icon="arrow-up" className="text-success" />
	{/if}
	<span class:text-success={output > 0} class:text-danger={output < 0}>
		{output > 0 ? '+' : '-'}{output}{suffix}
	</span>
</span>
