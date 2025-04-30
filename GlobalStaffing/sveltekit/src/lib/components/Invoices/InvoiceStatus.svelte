<script lang="ts">
	import { SvgIcon } from '$lib/services/elements';

	export let status: string | number;
	export let className: string = '';
	export let size: string | number = 'xxxs';
</script>

<span class="bbInvStat {className}">
	{#if status == 1}
		<SvgIcon icon="check-circle-green" {size} text="Paid" />
	{:else if status == 7}
		<SvgIcon icon="check-circle-green" {size} text="Paid With Loss" />
	{:else if status == 2}
		<SvgIcon icon="warning-black" {size} className="text-danger" text="Not Paid" />
	{:else if status == 3}
		<SvgIcon icon="warning-black" {size} className="text-danger" text="Expired" />
	{:else if status == 4}
		<SvgIcon icon="warning-black" {size} className="text-warning" text="Partially Paid" />
	{:else if status == 5}
		<SvgIcon icon="warning-black" {size} className="text-danger" text="Partially Paid (Expired)" />
	{:else if status == 6}
		<SvgIcon icon="/nopack/animated-fixed-loader" {size} className="bba-primary" text="Waiting Payment" />
	{/if}
</span>
