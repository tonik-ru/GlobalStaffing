<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import Modal from '$lib/components/elements/Modal.svelte';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { AppSettingsInterface, AccountsInterface, appSettingsSave } from './services';
	import { device } from '$lib/services/utilities/general';
	import { accountInformation, publicTokensConsolidated, apps } from '$lib/services/utilities/stores';
	import { eAccountType, eExchangeTypes } from '$lib/services/misc/types';

	export let open = false;

	let mounted = false;

	onMount(async () => {
		mounted = true;
	});

	onDestroy(async () => {
		mounted = false;
	});
</script>

{#if mounted && $AppSettingsInterface.app}
	<Modal bind:open allowFootSlot={true} kind="crystal" title="Wallet Application Edit" on:submit={appSettingsSave}>
		<div slot="subtitle" class="!w-full">
			{#if $device.desktop}
				<div class="!w-full flex flex-col flex-row gap-1 md:flex-row">
					<div class="!w-full flex items-center justify-between gap-1">
						<div class="!w-full md:p-0 flex flex-col items-center justify-center gap-6 p-4 md:flex-row">
							<div class="mw100 gap-1">
								<h5 class="mb-1">Edit {$AppSettingsInterface.app.name}</h5>
							</div>
						</div>
					</div>
				</div>
			{:else}
				<div class="col-12 pt-3 text-center">
					<h5 class="mb-1">{$AppSettingsInterface.app.name}</h5>
				</div>
			{/if}
		</div>

		<div class="mpt-3 col-12">
			<Dropdown
				label="Auto-Forward To"
				disabled
				forceDefault={[{ displayNameShort: 'Off', GroupID: 0 }]}
				items={$AccountsInterface.objects.forwardToWallets}
				itemsConstructor="text:displayNameShort,value:GroupID"
				bind:selectedValue={$AppSettingsInterface.app.forwardToGroupID}
			/>
		</div>

		{#if $AppSettingsInterface.ui.message}
			<div class="fs90 maxW90 dt mx-auto mt-3 text-center">
				{$AppSettingsInterface.ui.message}
			</div>
		{/if}

		<!-- <div
			slot="footSlot"
			class="!w-full">
		</div> -->
	</Modal>
{/if}
