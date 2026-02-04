<script lang="ts">
	import { onMount } from 'svelte';
	import { eAppType, eDestinationTypes } from '$lib/services/misc/types';
	import { getApps } from '$lib/components/Accounts/services';
	import { NewProfile, PaymentsStore, eDestinationsWizard } from '../services';
	import Dropdown from '$components/elements/Dropdown.svelte';
	import Input from '$components/elements/Input.svelte';
	import Button from '$components/elements/Button.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import Note from '$components/elements/Note.svelte';
	import Tip from '$components/elements/Tip.svelte';
	import { device } from '$lib/services/utilities/general';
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

<div class="flex flex-col gap-5">
	{#if !isLoading && !availableApps.length}
		<div class="flex flex-col items-center justify-center gap-4 rounded-xl border border-dashed border-gray-300 bg-whitesmoke p-6 text-center dark:border-gray-700">
			<div class="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-white shadow-sm dark:bg-gray-800">
				<SvgIcon icon="bank" size={20} className="text-primary" />
			</div>
			<div class="flex flex-col gap-2">
				<span class="text-base font-semibold text-default">No bank account found</span>
				<p class="text-sm text-muted max-w-[340px] mx-auto leading-relaxed">
					To withdraw funds, you must first connect an exchange integration (e.g. Binance, Coinbase) that has a verified bank account linked to it.
				</p>
			</div>

			<Note 
				kind="info" 
				text="Connected integrations will automatically sync your available withdrawal destinations here."
				className="max-w-[360px]"
			/>

			<Button
				kind="primary"
				size="sm"
				icon="add-plus"
				iconAlign="right"
				iconSize={14}
				text="Manage Integrations"
				className="mt-2"
				style={$device.mobile ? 'width: 100%' : ''}
				onClick={() => goto('/settings/integrations')}
			/>
		</div>
	{:else}
		<div class="flex flex-col gap-6">
			<Note 
				kind="info" 
				title="Bank Withdrawal Information"
				text="Funds will be transferred directly to your selected bank account. Processing times may vary depending on the provider."
			/>

			<Dropdown
				label="Withdrawal Bank Account"
				required
				placeholder={isLoading ? 'Loading bank accounts...' : 'Select linked bank account'}
				items={availableApps}
				itemsConstructor="text:bankName,value:id"
				{isLoading}
				disabled={isLoading}
				bind:selectedValue={$NewProfile.withdrawAppID}
				on:select={handleAppSelect}
			/>

			{#if availableApps.length}
				<div class="flex flex-col gap-1">
					<div class="flex items-center gap-1">
						<span class="fs95 fw-600">Destination Name</span>
						<Tip 
							title="Destination Name" 
							text="This is a private label to help you identify this bank account in your transaction history (e.g. 'Main Savings Account')." 
						/>
					</div>
					<Input 
						required 
						placeholder="e.g. My Personal Bank"
						bind:value={$NewProfile.name} 
					/>
				</div>
			{/if}

			<div class="flex items-center gap-2 border-t border-gray-100 pt-4 dark:border-gray-800">
				<SvgIcon icon="lock" size={14} className="text-muted" />
				<span class="fs85 text-muted">Secure bank withdrawal configuration</span>
			</div>
		</div>
	{/if}
</div>
