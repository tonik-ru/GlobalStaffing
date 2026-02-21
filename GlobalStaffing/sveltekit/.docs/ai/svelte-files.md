Applies to: **/*.svelte

```text instrutions
- Prefer keeping all logic inside services.ts files instead of svelte files. Any very tiny and UI-only logic can be kept in the .svelte files, but nothing major or computed.
- Avoid $: reactive variables in svelte file, instead stick to using stores imported from services.ts files. Exceptions are tiny UI-only variables which can be added as $ reactive variables, but nothing big or computed.
- NEVER use $: reactive statements to trigger API calls, data fetching, or call async functions. This is DANGEROUS and causes infinite loops. Instead use: onMount for initial data loading, event handlers (on:select, on:click, on:change, on:close) for user-triggered actions. BAD: `$: if (modalOpen) { fetchData(); }` GOOD: `onMount(fetchData)` or `on:open={fetchData}`
- Do NOT map or transform data in .svelte files. Store raw data as-is in the store, then use component props like itemsConstructor to bind to correct keys. Example: instead of mapping locations to {text, value}, store locations array directly and use itemsConstructor="text:name, value:id" on Dropdown.
- Do NOT create wrapper functions in .svelte just to call a service method. Call service methods directly in event handlers: on:click={() => service.doSomething()} instead of creating a local function.
- For services.ts instructions check services-ts.mdc file
- Avoid using style property on <Components/>, check if the imported component supports what you're adding, for example Dropdown.svelte $element component supports minWidth prop, which should be using instead of style="min-width:... etc"!
- Keep additional html BELOW main html logic (like <Modal>, <SideModal> etc...those should be on the bottom)
- NEVER use native HTML elements when a project component exists. Use Button.svelte instead of <button>, Input.svelte instead of <input>, etc. For icon-only buttons: <Button kind="transparent" icon="edit" iconOnly iconSize={14} onClick={handler} tip="Tooltip" />
- NEVER duplicate modal/panel code across files. If the same SideModal, Modal, or panel content is needed in multiple places, create a shared component in the nearest elements/ folder and import it. Example: LocationEditModal.svelte for location editing used in multiple views.
```

```svelte
<script lang="ts">
	import { eGetNFTStatsType, eNftContractType, eNFTHarvestDataType } from '$lib/services/misc/types';
	import { onMount } from 'svelte';
	import { device } from '$lib/services/utilities/general';
	import { PoolUIData, PoolService, PoolStore, PoolUIStore, PoolAllPackagesStore } from './services';

	import GridVirtualUnframed from '$components/elements/DataGrid/GridVirtualUnframed.svelte';
	import Dropdown from '$components/elements/Dropdown.svelte';
	import Button from '$components/elements/Button.svelte';
	import Input from '$components/elements/Input.svelte';
	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';

	const poolService = new PoolService();
	let isMounted = false;
	onMount(async () => {
		await poolService.poolPackages(true, true);
		await poolService.init();
		isMounted = true;
	});
</script>

{#if isMounted}
	<div class="flex">
		{#if $PoolStore.something?.something}
			<Input bind:value={$PoolStore.invoiceDate} />
		{/if}
	</div>
{:else}
	<ActivityLoader />
{/if}
{#if $PoolStore.payoutOriginShow}
	<Modal bind:open={$PoolStore.payoutOriginShow} width={900} kind="crystal" message on:close={() => poolService.closePayoutOrigin()}>
		{#if $PoolStore.payoutOriginLoading}
			<div class="flex w-full">
				<ActivityLoader width="100%" height={200} />
			</div>
		{:else}
			<PayoutOriginVisualizer data={$PoolStore.payoutOriginData} />
		{/if}
	</Modal>
{/if}
```
