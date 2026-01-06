<script lang="ts">
	import { SvgIcon } from '$lib/services/elements';

	export let status: string | number;
	export let className: string = '';
	export let size: string | number = 'xxxs';
</script>

<span class="bbInvStat lh-1 flex items-center gap-1 {className}">
	{#if status == 1}
		<SvgIcon icon="check-circle-green" {size} />
		<span class="fs90 t-6">Paid</span>
	{:else if status == 7}
		<SvgIcon icon="check-circle-green" {size} />
		<span class="fs90 t-6">Paid With Loss</span>
	{:else if status == 2}
		<SvgIcon icon="warning-black" {size} className="text-danger" />
		<span class="fs90 t-6">Not Paid</span>
	{:else if status == 3}
		<SvgIcon icon="warning-black" {size} className="text-danger" />
		<span class="fs90 t-6">Expired</span>
	{:else if status == 4}
		<SvgIcon icon="warning-black" {size} className="text-warning" />
		<span class="fs90 t-6">Partially Paid</span>
	{:else if status == 5}
		<SvgIcon icon="warning-black" {size} className="text-danger" />
		<span class="fs90 t-6">Partially Paid (Expired)</span>
	{:else if status == 6}
		<SvgIcon icon="/nopack/animated-fixed-loader" {size} className="bba-primary" />
		<span class="fs90 t-6">Waiting Payment</span>
	{/if}
</span>
