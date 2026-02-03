<script lang="ts">
	import { onMount } from 'svelte';
	import { eAppType, eDestinationTypes } from '$lib/services/misc/types';
	import { getApps } from '$lib/components/Accounts/services';
	import { NewProfile, PaymentsStore, eDestinationsWizard } from '../services';
	import Dropdown from '$components/elements/Dropdown.svelte';
	import Input from '$components/elements/Input.svelte';
	import Button from '$components/elements/Button.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import { goto } from '$app/navigation';

	let availableApps: AddressBook.app[] = [];
	let isLoading = false;

	const ensureWithdrawType = () => {
		if ($PaymentsStore.ui.settings.destinations.type === eDestinationTypes.Withdraw && $NewProfile.type !== eDestinationTypes.Withdraw) {
			$NewProfile.type = eDestinationTypes.Withdraw;
		}
	};

	const applySelectedApp = (appId: number | undefined, allowNamePrefill: boolean) => {
		if (!appId) return;
		const app = availableApps.find((item) => item.id === appId);
		if (!app) return;

		if (allowNamePrefill || !$NewProfile.name) {
			$NewProfile.name = app.bankName || app.name || $NewProfile.name;
		}
		$NewProfile.withdrawBankName = app.bankName ?? '';
		$NewProfile.withdrawBankID = app.bankID ?? '';
	};

	const handleAppSelect = () => {
		ensureWithdrawType();
		applySelectedApp($NewProfile.withdrawAppID, $PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.New);
	};

	const loadApps = async () => {
		isLoading = true;
		const apps = await getApps();
		availableApps = (apps ?? []).filter((app) => app.type === eAppType.Exchange && app.bankID && app.bankName);
		isLoading = false;
		ensureWithdrawType();
		applySelectedApp($NewProfile.withdrawAppID, $PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.New);
	};

	onMount(() => {
		void loadApps();
	});
</script>

<div class="flex flex-col gap-3">
	{#if !isLoading && !availableApps.length}
		<div class="bg-default b-r b-1 p-3 flex flex-col gap-3 lg:flex-row lg:items-center">
			<div class="flex items-center gap-3">
				<div class="bg-white br-100 flex items-center justify-center shrink-0" style="width:34px; height:34px;">
					<SvgIcon icon="bank" size={16} />
				</div>
				<div class="flex flex-1 flex-col gap-1">
					<span class="db fs90 t-6 lh-sm">No bank account integrations found</span>
					<span class="db fs85 text-muted lh-sm">Add an exchange integration with a linked withdrawal bank account to use this destination.</span>
				</div>
			</div>
			<div class="flex items-center lg:ms-auto">
				<Button
					kind="white"
					size="xs"
					icon="add-plus"
					iconAlign="right"
					iconSize={12}
					text="Integrations"
					className="w-full! lg:wfc"
					onClick={() => goto('/settings/integrations')}
				/>
			</div>
		</div>
	{:else}
		<Dropdown
			label="Withdrawal Bank Account"
			required
			placeholder={isLoading ? 'Loading bank accounts...' : 'Select linked bank account'}
			items={availableApps}
			itemsConstructor="text:bankName,value:id"
			isLoading={isLoading}
			disabled={isLoading}
			bind:selectedValue={$NewProfile.withdrawAppID}
			on:select={handleAppSelect}
		/>
	{/if}

	{#if availableApps.length}
		<Input label="Destination Name" required bind:value={$NewProfile.name} />
	{/if}
</div>
