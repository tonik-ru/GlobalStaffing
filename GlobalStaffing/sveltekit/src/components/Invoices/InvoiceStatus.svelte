<script lang="ts">
	import { SvgIcon } from '../../services/elements';

	export let status: string | number;
	export let className: string = '';
</script>

<span class="bbInvStat {className}">
	{#if status == 1}
		<SvgIcon icon="check-circle-green" size="xxxs" text="Paid" />
	{:else if status == 7}
		<SvgIcon icon="check-circle-green" size="xxxs" text="Paid With Loss" />
	{:else if status == 2}
		<SvgIcon icon="warning-black" size="xxxs" className="text-danger" text="Not Paid" />
	{:else if status == 3}
		<SvgIcon icon="warning-black" size="xxxs" className="text-danger" text="Expired" />
	{:else if status == 4}
		<SvgIcon icon="warning-black" size="xxxs" className="text-warning" text="Partially Paid" />
	{:else if status == 5}
		<SvgIcon icon="warning-black" size="xxxs" className="text-danger" text="Partially Paid (Expired)" />
	{:else if status == 6}
		<SvgIcon icon="/nopack/animated-fixed-loader" size="xxxs" className="bba-primary" text="Waiting Payment" />
	{/if}
</span>
