<script lang="ts">
	import { IntegrationsServices, IntegrationsStore, IntegrationsUIStore, IntegrationsData } from './services';
	import { onMount } from 'svelte';
	import { eExchangeTypes } from '$lib/services/misc/types';
	import { protectGenericClickableElements } from '$lib/services/utilities/general';
	import Modal from '$lib/components/elements/Modal.svelte';
	import Input from '$lib/components/elements/Input.svelte';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import Context from '$lib/components/elements/Context.svelte';
	import ToggleSwitch from '$lib/components/elements/ToggleSwitch.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';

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
			{ text: 'Test IP Whitelist', value: 'test', onClick: () => core.testConnectionWithFeedback(app.id) },
			{ text: 'Delete', value: 'delete', onClick: () => core.delete(app) }
		];
	}

	const usBasedExchanges = [eExchangeTypes.Coinbase, eExchangeTypes.Kraken] as number[];
	$: isUSExchange = usBasedExchanges.includes($IntegrationsStore.selectedApp.exchangeID as number);
	$: isSupportBankWithdrawal = ($IntegrationsStore.selectedApp.exchangeID as number) === eExchangeTypes.Kraken;
	$: isOKX = ($IntegrationsStore.selectedApp.exchangeID as number) === eExchangeTypes.OKX;
	$: requiresDestinationWalletWhitelist = isSupportBankWithdrawal || isOKX;
	$: canRefreshBankAccountLookup = isSupportBankWithdrawal
		? $IntegrationsUIStore.isNew
			? Boolean($IntegrationsStore.selectedApp.apiKey?.trim() && $IntegrationsStore.selectedApp.secretKey?.trim())
			: Boolean(($IntegrationsStore.selectedApp.id ?? 0) > 0)
		: false;
	$: bankAccountOptionalItem = $IntegrationsStore.bankAccounts.length ? [{ Data1: 'None', ID: null }] : [];
	$: whitelistIP = isUSExchange ? '66.216.39.154,144.168.49.251' : '45.91.171.52';
	$: whitelistIPs = whitelistIP
		.split(',')
		.map((ip) => ip.trim())
		.filter(Boolean);
</script>

{#if isMounted}
	<div class="flex flex-col gap-2">
		<div class="fs100 t-6 flex">API Integrations</div>
		<div class="flex flex-col gap-2">
			{#each $IntegrationsStore.apps as app}
				<div
					class="db ss b-r b-1 w-full! bg-white p-0"
					on:click={(e) => protectGenericClickableElements(e) && core.openEdit(app)}
					on:keydown={(e) => e.key === 'Enter' && protectGenericClickableElements(e) && core.openEdit(app)}
					role="button"
					tabindex={0}
				>
					<div class="flex items-center justify-between gap-2 px-3 py-2">
						<div class="flex flex-col">
							<div class="flex items-center gap-2">
								<span class="fs80 text-muted lh-1">{getExchangeName(app.exchangeID)}</span>
								{#if $IntegrationsStore.defaultExchangeAppID === app.id}
									<span class="fs70 bg-success b-r lh-sm t-6 px-1 py-0 text-white">Default</span>
								{/if}
							</div>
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
			<Dropdown label="Exchange" required items={data.exchangeOptions} bind:selectedValue={$IntegrationsStore.selectedApp.exchangeID} on:select={() => core.handleBankAccountLookup()} />
			<Input label="Name" required bind:value={$IntegrationsStore.selectedApp.name} />
			<Input label="API Key" required disabled={!$IntegrationsUIStore.isNew} bind:value={$IntegrationsStore.selectedApp.apiKey} onInput={() => core.handleBankAccountLookup()} />
			<div class="flex items-end gap-2">
				<div class="flex-1">
					<Input label="Secret Key" required disabled={!$IntegrationsUIStore.isNew} bind:value={$IntegrationsStore.selectedApp.secretKey} onInput={() => core.handleBankAccountLookup()} />
				</div>
				{#if isSupportBankWithdrawal}
					<Button
						text="Refresh"
						icon="refresh"
						kind="default"
						iconSize={12}
						size="md"
						disabled={!canRefreshBankAccountLookup || $IntegrationsStore.bankAccountsLoading}
						loading={$IntegrationsStore.bankAccountsLoading}
						tip="Retry bank account lookup"
						onClick={() => core.refreshBankAccountLookup()}
					/>
				{/if}
			</div>
			{#if isOKX}
				<Input
					label="Passphrase"
					required={$IntegrationsUIStore.isNew}
					disabled={!$IntegrationsUIStore.isNew}
					bind:value={$IntegrationsStore.passphrase}
					onInput={() => core.handleBankAccountLookup()}
				/>
			{/if}
			{#if isSupportBankWithdrawal}
				<Dropdown
					label="Withdrawal Bank Account"
					placeholder="Select Withdrawal Bank Account"
					forceDefault={bankAccountOptionalItem}
					items={$IntegrationsStore.bankAccounts}
					itemsConstructor="text:Data1,value:ID"
					isLoading={$IntegrationsStore.bankAccountsLoading}
					bind:selectedValue={$IntegrationsStore.selectedApp.bankID}
				/>
			{/if}
			<ToggleSwitch label="Set as default exchange" bind:checked={$IntegrationsStore.setAsDefault} />
			<div
				class="ss b-r relative mt-3 flex flex-col gap-4 overflow-hidden border border-[rgba(15,23,42,0.08)] bg-[radial-gradient(circle_at_top_right,rgba(148,163,184,0.16),transparent_34%),linear-gradient(180deg,#ffffff_0%,#f8fafc_100%)] p-4"
			>
				<div class="flex flex-1 flex-col gap-4">
					<div class="flex items-start gap-3">
						<div
							class="flex h-[42px] w-[42px] shrink-0 items-center justify-center rounded-[14px] border border-[rgba(15,23,42,0.08)] bg-[rgba(255,255,255,0.92)] shadow-[0_8px_18px_rgba(15,23,42,0.08)]"
						>
							<SvgIcon icon="lock" size={16} className="text-default" />
						</div>
						<div class="flex flex-col gap-1">
							<div class="flex flex-wrap items-center gap-2">
								<span class="fs95 t-6 lh-1">Security Setup</span>
								<span class="inline-flex items-center rounded-full bg-[rgba(15,23,42,0.06)] px-[10px] py-1 text-[11px] font-semibold tracking-[0.04em] text-[#0f172a] uppercase">
									Required before use
								</span>
							</div>
							<span class="fs80 text-muted lh-sm">Complete these whitelist steps before testing or sending withdrawals through this integration.</span>
						</div>
					</div>

					<div class={requiresDestinationWalletWhitelist ? 'grid gap-3 md:grid-cols-2' : 'grid gap-3'}>
						<div class="flex flex-col gap-[6px] rounded-[14px] border border-[rgba(148,163,184,0.22)] bg-[rgba(255,255,255,0.86)] p-[14px] shadow-[inset_0_1px_0_rgba(255,255,255,0.85)]">
							<div class="mb-1 flex items-center gap-2">
								<span class="flex h-[22px] w-[22px] shrink-0 items-center justify-center rounded-full bg-[#0f172a] text-[11px] leading-none font-bold text-white">1</span>
								<span class="text-[12px] leading-none font-bold tracking-[0.06em] text-[#0f172a] uppercase">API IP whitelist</span>
							</div>
							<span class="fs80 text-muted lh-sm">Add these IPs to your exchange API whitelist.</span>
							<div class="flex flex-wrap gap-2 pt-2">
								{#each whitelistIPs as ip}
									<span
										class="inline-flex items-center rounded-[10px] border border-[rgba(148,163,184,0.28)] bg-[#f8fafc] px-[10px] py-[7px] font-mono text-[12px] leading-[1.2] font-semibold text-[#0f172a]"
									>
										{ip}
									</span>
								{/each}
							</div>
							{#if !$IntegrationsUIStore.isNew}
								<div class="pt-2">
									<Button
										text="Test Connection"
										kind="default"
										size="xs"
										icon={$IntegrationsUIStore.connectionTestResult === 'success' ? 'check-black' : $IntegrationsUIStore.connectionTestResult === 'failed' ? 'close' : 'lucide/plug'}
										iconClass={$IntegrationsUIStore.connectionTestResult === 'success' ? 'text-success' : 'text-danger'}
										onClick={() => core.testConnection()}
									/>
								</div>
							{/if}
						</div>

						{#if requiresDestinationWalletWhitelist}
							<div class="flex flex-col gap-[6px] rounded-[14px] border border-[rgba(148,163,184,0.22)] bg-[rgba(255,255,255,0.86)] p-[14px] shadow-[inset_0_1px_0_rgba(255,255,255,0.85)]">
								<div class="mb-1 flex items-center gap-2">
									<span class="flex h-[22px] w-[22px] shrink-0 items-center justify-center rounded-full bg-[#0f172a] text-[11px] leading-none font-bold text-white">2</span>
									<span class="text-[12px] leading-none font-bold tracking-[0.06em] text-[#0f172a] uppercase">Destination wallet whitelist</span>
								</div>
								<span class="fs90 text-muted lh-md">
									Whitelist your <span class="t-6">destination wallets in {isOKX ? 'OKX' : 'Kraken'}</span> before they can be used for withdrawals.
								</span>
							</div>
						{/if}
					</div>
				</div>
			</div>
		</div>
	</Modal>
{/if}
