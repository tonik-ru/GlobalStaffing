<script lang="ts">
	import { Dropdown, Input, Button, Daterange, ToggleSwitch, Label, DataGrid, SvgIcon, Context, Modal, Tabs, EachBlock } from '../../../services/elements';
	import { onMount, tick } from 'svelte';
	import Format, { FormatString } from '../../../services/utilities/format';
	import ActivityLoader from '../../loaders/ActivityLoader.svelte';

	export let UserDetailsStore;
	export let user;

	let isMounted = false;
	let kyc = undefined;
	onMount(async () => {
		kyc = UserDetailsStore.data?.kyc;
		isMounted = true;
	});

	let showAccountTransactions = false;
	let reportsComponent, passGenerateData;
	const accountTransactions = async (account) => {
		let rc = await import('../../Reports/GeneratedReport.svelte');
		reportsComponent = rc.default;
		showAccountTransactions = true;

		passGenerateData = {
			id: 3,
			customerID: account.id,
			creterias: [],
		};
	};
</script>

{#if isMounted && UserDetailsStore}
	<div class="mt-4">
		<DataGrid
			search={[]}
			searchItems={user.customerList}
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
			]}
		>
			<!-- {#each user.customerList as account}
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
			{/each} -->

			<EachBlock scrollObservingElement="OBoxWrapper" items={user.customerList} let:item>
				<div class="g-r">
					<div class="g-c">
						{item.id}
					</div>
					<div class="g-c">
						{#if item.isMaster}
							<SvgIcon icon="check-circle-green" size={16} />
						{/if}
					</div>
					<div class="g-c">
						{item.name}
					</div>
					<div class="g-c">
						{FormatString.Date(item.createDate)}
					</div>
					<div class="g-c">
						{item.tierID}
					</div>
					{#if item.isMaster}
						{#if UserDetailsStore.masterAccounts}
							{#if UserDetailsStore.masterAccounts[item.id]}
								<div class="g-c">
									{FormatString.Currency(UserDetailsStore.masterAccounts[item.id].balance)}
								</div>
								<div class="g-c">
									{UserDetailsStore.masterAccounts[item.id].total30}
								</div>
								<div class="g-c">
									{UserDetailsStore.masterAccounts[item.id].total}
								</div>
							{/if}
						{/if}
					{:else}
						<div class="g-c" />
						<div class="g-c" />
						<div class="g-c" />
					{/if}
					<div class="g-c ac-e">
						<Context items={[{ text: 'Transactions', onClick: () => accountTransactions(item) }, { text: 'Gas Station' }, item.isMaster ? { text: 'Change Tier' } : null]} />
					</div>
				</div>
			</EachBlock>
		</DataGrid>
	</div>
{:else}
	<ActivityLoader />
{/if}

{#if showAccountTransactions}
	<Modal bind:open={showAccountTransactions} kind="crystal" width={1200}>
		<!-- <Input label="From" type="date" required bind:value={criteria.value} /> -->
		<svelte:component this={reportsComponent} {passGenerateData} />
	</Modal>
{/if}

<style>
</style>
