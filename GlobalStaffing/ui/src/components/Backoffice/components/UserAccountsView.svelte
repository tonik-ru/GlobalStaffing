<script lang="ts">
	import { Dropdown, Input, Button, Daterange, ToggleSwitch, Label, DataGrid, SvgIcon, Context, Modal, Tabs, ImageGallery } from '../../../services/elements';
	import { onMount } from 'svelte';
	import Format, { FormatString } from '../../../services/utilities/format';

	export let UserDetailsStore;
	export let user;

	let isMounted = false;
	let kyc = undefined;

	onMount(async () => {
		isMounted = true;
		kyc = UserDetailsStore.data?.kyc;
		console.log(UserDetailsStore);
		console.log(user);
	});
</script>

{#if isMounted && UserDetailsStore}
	<div class="mt-4">
		<DataGrid
			stickyHeader
			dynamicHeaders={[
				{ text: 'ID' },
				{ text: 'Master' },
				{ text: 'Name' },
				{ text: 'Created' },
				{ text: 'Tier' },
				{ text: 'Balance' },
				{ text: '30 Days Activity' },
				{ text: 'Lifetime Activity' },
				{ text: '', class: 'w1' },
			]}>
			{#each user.customerList as account}
				<div class="g-r">
					<div class="g-c">
						{account.id}
					</div>
					<div class="g-c">
						{#if account.isMaster}
							<SvgIcon icon="check-circle-green" size={16} />
						{/if}
					</div>
					<div class="g-c">
						{account.name}
					</div>
					<div class="g-c">
						{FormatString.Date(account.createDate)}
					</div>
					<div class="g-c">
						{account.tierID}
					</div>
					{#if account.isMaster}
						{#if UserDetailsStore.masterAccounts}
							{#if UserDetailsStore.masterAccounts[account.id]}
								<div class="g-c">
									{FormatString.Currency(UserDetailsStore.masterAccounts[account.id].balance)}
								</div>
								<div class="g-c">
									{UserDetailsStore.masterAccounts[account.id].total30}
								</div>
								<div class="g-c">
									{UserDetailsStore.masterAccounts[account.id].total}
								</div>
							{/if}
						{/if}
					{:else}
						<div class="g-c" />
						<div class="g-c" />
						<div class="g-c" />
					{/if}
					<div class="g-c ac-e">
						<Context items={[{ text: 'Details' }, { text: 'Change Tier' }]} />
					</div>
				</div>
			{/each}
		</DataGrid>
	</div>
{/if}

<style>
</style>
