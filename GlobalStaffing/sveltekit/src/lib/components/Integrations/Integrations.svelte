<script lang="ts">
	import { IntegrationsServices, IntegrationsStore, IntegrationsUIStore, IntegrationsData } from "./services";
	import { onMount } from "svelte";
	import { eExchangeTypes } from "$lib/services/misc/types";
	import { protectGenericClickableElements } from "$lib/services/utilities/general";
	import Modal from "$lib/components/elements/Modal.svelte";
	import Input from "$lib/components/elements/Input.svelte";
	import Dropdown from "$lib/components/elements/Dropdown.svelte";
	import Button from "$lib/components/elements/Button.svelte";
	import Context from "$lib/components/elements/Context.svelte";
	import ActivityLoader from "$lib/components/loaders/ActivityLoader.svelte";

	const core = new IntegrationsServices();
	const data = new IntegrationsData();
	let isMounted = false;

	onMount(async () => {
		await core.init();
		isMounted = true;
	});

	function getExchangeName(exchangeID: number): string {
		const exchange = data.exchangeOptions.find((e) => e.value === exchangeID);
		return exchange?.text ?? 'Unknown';
	}

	function generateContextItems(app: AddressBook.app) {
		return [
			{ text: 'Edit', value: 'edit', onClick: () => core.openEdit(app) },
			{ text: 'Delete', value: 'delete', onClick: () => core.delete(app) }
		];
	}

	const usBasedExchanges = [eExchangeTypes.Coinbase, eExchangeTypes.Kraken] as number[];
	$: isUSExchange = usBasedExchanges.includes($IntegrationsStore.selectedApp.exchangeID as number);
	$: whitelistIP = isUSExchange ? '66.216.39.154' : '45.91.171.52';
	$: whitelistLabel = isUSExchange ? 'USA Server' : 'Non-USA Proxy';
</script>

{#if isMounted}
	<div class="flex flex-col gap-2">
		<div class="fs100 t-6 flex">API Integrations</div>
		<div class="flex flex-col gap-2">
			{#each $IntegrationsStore.apps as app}
				<div class="db w-full! ss b-r b-1 bg-white p-0" on:click={(e) => protectGenericClickableElements(e) && core.openEdit(app)} on:keydown={(e) => e.key === 'Enter' && protectGenericClickableElements(e) && core.openEdit(app)} role="button" tabindex={0}>
					<div class="flex items-center justify-between gap-2 px-3 py-2">
						<div class="flex flex-col">
							<span class="fs80 text-muted lh-1">{getExchangeName(app.exchangeID)}</span>
							<span class="t-6 fs90 lh-sm">{app.name}</span>
						</div>
						<div class="flex items-center gap-2">
							<span class="fs80 text-muted">{app.apiKey ? '••••' + app.apiKey.slice(-4) : ''}</span>
							<Context size="xs" kind="white" items={generateContextItems(app)} />
						</div>
					</div>
				</div>
			{:else}
				<div class="fs90 text-muted text-center py-4">No integrations found. Add one to get started.</div>
			{/each}
		</div>
	</div>
{:else}
	<ActivityLoader />
{/if}

{#if $IntegrationsUIStore.modalOpen}
	<Modal
		bind:open={$IntegrationsUIStore.modalOpen}
		kind="crystal"
		title={$IntegrationsUIStore.isNew ? 'New Integration' : 'Edit Integration'}
		on:submit={() => core.save()}
		on:close={() => core.closeModal()}
        validate
	>
		<div class="flex flex-col gap-3">
			<Dropdown
				label="Exchange"
                required
				items={data.exchangeOptions}
				bind:selectedValue={$IntegrationsStore.selectedApp.exchangeID}
			/>
			<Input
				label="Name"
				required
				bind:value={$IntegrationsStore.selectedApp.name}
			/>
			<Input
				label="API Key"
				required
				disabled={!$IntegrationsUIStore.isNew}
				bind:value={$IntegrationsStore.selectedApp.apiKey}
			/>
			<Input
				label="Secret Key"
				required
				disabled={!$IntegrationsUIStore.isNew}
				bind:value={$IntegrationsStore.selectedApp.secretKey}
			/>
			<div class="bg-default b-r p-3 flex flex-col gap-1">
				<span class="fs80 t-6">IP Whitelist Required</span>
				<span class="fs80 text-muted">Add this IP to your exchange API whitelist:</span>
				<span class="fs90 t-6 font-mono">{whitelistIP}</span>
			</div>
			<Button text="Test Connection" disabled kind="secondary" />
		</div>
	</Modal>
{/if}

