<script lang="ts">
	import Status from '$lib/components/elements/Status.svelte';
	export let item: iAccountNFTAsset;
	export let header: Partial<Workers.GetTableColumnsWorkers>;
	export let className: string = '';
	export let isInGrid: boolean = true;
</script>

{#if item.activeStatus == 0}
	{#if isInGrid}
		--
	{:else}
		<span class="text-muted fs85 ns">Status not available</span>
	{/if}
{:else if item.activeStatus == 1}
	<Status kind="success" text="ACTIVE" tip="Machine is running" className="fs80 {className}" />
	<!-- <SvgIcon size={16} icon="check-circle-green" data-tip="Machine is running" /> -->
{:else if item.activeStatus == 2}
	<Status kind="warning" text="PARTIAL" tip="Machine is running partially" className="fs80 {className}" />
	<!-- <SvgIcon size={16} icon="warning-black" className="text-warning" data-tip="Machine is running partially" /> -->
{:else if item.activeStatus == 3}
	<Status kind="warning" text="INTERRUPT" tip="Machine is running - interruption detected" className="fs80 {className}" />
	<!-- <SvgIcon size={16} icon="warning-black" className="text-warning" data-tip="Machine is running - interruption detected" /> -->
{:else}
	<Status kind="error" text="DOWN" tip="Machine is down" className="fs80 {className}" />
	<!-- <SvgIcon size={16} icon="warning-red" data-tip="Machine is down" /> -->
{/if}
