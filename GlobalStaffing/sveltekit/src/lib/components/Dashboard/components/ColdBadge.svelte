<script lang="ts">
	import { searchFeaturedKey } from '$lib/components/elements/Search.svelte';
	import SvgIcon from '$components/elements/SvgIcon.svelte';
	import { device } from '$services/utilities/general';
	import { DashboardGroupsStore } from '$lib/components/Dashboard/services';
	export let style = '';
	export let className = '';
	export let account: iAccountView3 | undefined = undefined;
	export let allowShowKey = true;

	$: console.log($DashboardGroupsStore.selectedGroupObject);

	$: showKey =
		$device.desktop && account && allowShowKey && ($searchFeaturedKey === 'coldStorageID' || $DashboardGroupsStore.selectedGroupObject?.data?.some((d) => d.target === 'exposure' && d.value1 === '1'));
</script>

<span class="d-inline-flex ai-c gap-1" style="display: inline-flex; {style}" data-tip="Cold Wallet, requires a key to sign transactions. Required Key ID: {account?.id}-{account?.name}">
	<span
		class="b-r fs70 text-default t-6 lh-1 position-relative px-1 ns d-flex ai-c gap-1 {className}"
		style="background:#006eff;color:white !important;height: 12px !important;line-height: 1 !important;justify-content: center;align-items: center;display: inline-flex;">Cold</span
	>
	{#if showKey && account}
		<span class="t-5 lh-1" style="max-width: 150px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap;">
			<span class="d-inline-flex ai-c jc-c" style="top:-2px;">
				<SvgIcon icon="key" size={10} className="svg-warning" />
			</span>
			{account.id}-{account.name}
		</span>
	{/if}
</span>
