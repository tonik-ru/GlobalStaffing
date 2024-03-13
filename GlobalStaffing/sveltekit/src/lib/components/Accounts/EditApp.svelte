<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Button, ToggleButton, Context, Grid, Label, Link, Device, ModalHandler, Modal, Ticket, Tabs, Input, Dropdown, SvgIcon, ToggleSwitch } from '$lib/services/elements';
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
		<div slot="subtitle" class="w100">
			{#if $device.desktop}
				<div class="d-flex w100 flex-row gap-1 flex-column flex-md-row">
					<div class="d-flex ai-c jc-between gap-1 w100">
						<div class="d-flex ai-c jc-c gap-4 flex-column flex-md-row w100 p-4 p-md-0">
							<div class="mw100 gap-1">
								<h5 class="mb-1">Edit {$AppSettingsInterface.app.name}</h5>
							</div>
						</div>
					</div>
				</div>
			{:else}
				<div class="col-12 text-center pt-3">
					<h5 class="mb-1">{$AppSettingsInterface.app.name}</h5>
				</div>
			{/if}
		</div>

		<div class="col-12 mpt-3">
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
			<div class="text-center mt-3 fs90 maxW90 dt mx-auto">
				{$AppSettingsInterface.ui.message}
			</div>
		{/if}

		<!-- <div
			slot="footSlot"
			class="w100">
		</div> -->
	</Modal>
{/if}
