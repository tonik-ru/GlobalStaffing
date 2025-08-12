<script lang="ts">
	import { calculatePercentDifference } from '$services/utilities/math';
	import SvgIcon from '$components/elements/SvgIcon.svelte';
	export let className: string = '';
	export let previousValue: number;
	export let currentValue: number;
	export let decimals: number = 2;
	export let suffix: string = '%';
	export let showIcon: boolean = false;
	export let showZero: boolean = false;
	$: output = calculatePercentDifference(previousValue, currentValue, decimals);
</script>

<span class="d-inline-flex ai-c jc-c gap-1 {className}">
	{#if showIcon && (output > 0 || output < 0 || showZero)}
		<SvgIcon icon="outline/trending-{output > 0 ? 'up' : 'down'}" className="text-{output > 0 ? 'success' : 'danger'}" size={14} />
	{/if}
	{#if showZero || output > 0 || output < 0}
		<span class:text-success={output > 0} class:text-danger={output < 0}>
			{output > 0 ? '+' : ''}{output}{suffix}
		</span>
	{/if}
</span>
