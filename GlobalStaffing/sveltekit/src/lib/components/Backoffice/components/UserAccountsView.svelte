<script lang="ts">
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import Input from '$lib/components/elements/Input.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import Grid from '$lib/components/elements/DataGrid/Grid.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import Context from '$lib/components/elements/Context.svelte';
	import Modal from '$lib/components/elements/Modal.svelte';
	import EachBlock from '$lib/components/elements/EachBlock.svelte';
	
	import { onDestroy, onMount, tick } from 'svelte';
	import type { ComponentType, SvelteComponent } from 'svelte';
	import Format, { FormatString } from '$lib/services/utilities/format';
	import ActivityLoader from '../../loaders/ActivityLoader.svelte';
	import { ReportsFactory, type passBuild } from '../../Reports/services';
	import { permissions } from '$lib/services/utilities/permissions';
	import { Backoffice, TierChangeInterface, SelectedUser } from '../services';
	import type Reports from '../../Reports/Reports.svelte';
	import type { cUserDetails } from '$lib/services/misc/types';

	export let UserDetailsStore: cUserDetails;

	const core = new Backoffice();

	let isMounted = false;
	let kyc: User.kycView1 | undefined = undefined;
	onMount(async () => {
		kyc = UserDetailsStore.data?.kyc;
		isMounted = true;
	});
	onDestroy(() => {
		handleReset();
	});

	let account: iUserViewCustomerAccess;
	let coreReports: Reports;
	let showAccountTransactions = false;
	let reportsComponent: ComponentType, passGenerateData: passBuild, vsParent: Element;

	let nowDate = new Date();
	let activityFrom = new Date(nowDate.getTime() - 30 * 24 * 60 * 60 * 1000).toLocaleDateString('en-us'),
		activityTo = nowDate.toLocaleDateString('en-us'),
		activityTXID = '';

	const accountTransactions = async (acc: iUserViewCustomerAccess) => {
		account = acc;
		let rc = await import('../../Reports/GeneratedReport.svelte');
		reportsComponent = rc.default;
		showAccountTransactions = true;

		generateDateObject();
	};

	const generateDateObject = () => {
		return (passGenerateData = {
			id: 3,
			customerID: account.id,
			creterias: [
				{ id: ReportsFactory.activity.criteriasID.From, value: activityFrom },
				{ id: ReportsFactory.activity.criteriasID.To, value: activityTo },
				{ id: ReportsFactory.activity.criteriasID.TXID, value: activityTXID }
			]
		});
	};

	const handleGenerateReport = () => {
		generateDateObject();
		coreReports.generate(passGenerateData);
	};

	const handleReset = () => {
		activityFrom = new Date(nowDate.getTime() - 30 * 24 * 60 * 60 * 1000).toLocaleDateString('en-us');
		activityTo = nowDate.toLocaleDateString('en-us');
		activityTXID = '';
		if (coreReports) {
			coreReports.clearStore();
		}
	};

	let gasData: iGetTransactionFeesResult | undefined = undefined;
	let showGasData = false;
	const prepareGasData = async (item: iUserViewCustomerAccess) => {
		gasData = await core.getTransactionFees(item.id);
		showGasData = true;
	};

	let searchResultItems: tUserViewCustomerAccesses = $SelectedUser?.customerList;
</script>

{#key $SelectedUser}
	{#if isMounted && UserDetailsStore && $SelectedUser}
		<div class="mt-4">
			<Grid
				search={[]}
				searchItems={$SelectedUser.customerList}
				bind:searchResultItems
				headerConfiguration={{ stickyHeader: true }}
				dynamicHeaders={[
					{ text: 'ID' },
					{ text: 'Master' },
					{ text: 'Name' },
					{ text: 'Created' },
					{ text: 'Tier' },
					{ text: 'Balance' },
					{ text: '30 Days Activity' },
					{ text: 'Lifetime Activity' },
					{ text: '', class: 'w1' }
				]}
			>
				<EachBlock scrollObservingElement="OBoxWrapper" items={searchResultItems} let:item>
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
							<Context
								items={[
									{ text: 'Transactions', onClick: () => accountTransactions(item) },
									{ text: 'Paid Fees (Gas)', onClick: () => prepareGasData(item) },
									{ text: 'Change Tier', class: item.isMaster && $permissions.compliance ? '' : 'disabled', onClick: () => core.tierChange(item, false) }
								]}
							/>
						</div>
					</div>
				</EachBlock>
			</Grid>
		</div>
	{:else}
		<ActivityLoader />
	{/if}
{/key}

{#if showAccountTransactions}
	<Modal bind:open={showAccountTransactions} kind="crystal" width={1200} bind:modalBox={vsParent} message on:close={handleReset} title="Transactions">
		<div id="activityReport" class="d-flex flex-row gap-2">
			<Input label="From" type="date" required bind:value={activityFrom} />
			<Input label="To" type="date" required bind:value={activityTo} />
			<Input label="Transaction ID" bind:value={activityTXID} />
			<Button text="See Activity" className="flex-shrink-0 as-e" size="lg" validate="activityReport" on:submit={handleGenerateReport} />
		</div>
		<svelte:component this={reportsComponent} {passGenerateData} parent={vsParent} bind:core={coreReports} />
	</Modal>
{/if}

{#if showGasData && gasData && gasData['transactions']}
	<Modal bind:open={showGasData} kind="crystal" width={1200} message title="Transaction Fees (Gas)">
		<!-- search={[]}
		bind:searchItems={gasData['transactions']} -->
		<Grid
			search
			headerConfiguration={{ stickyHeader: true }}
			dynamicHeaders={[{ text: 'ID' }, { text: 'Date' }, { text: 'Name' }, { text: 'Description' }, { text: 'Type' }, { text: 'Amount' }, { text: 'Transfer Amount' }]}
		>
			{#each gasData['transactions'] as item}
				<div class="g-r">
					<div class="g-c">
						{item['transactionID']}
					</div>
					<div class="g-c">
						{FormatString.Date(item['createDate'])}
					</div>
					<div class="g-c">
						{item['name']}
					</div>
					<div class="g-c">
						{item['description']}
					</div>
					<div class="g-c">
						{item['type']}
					</div>
					<div class="g-c">
						{FormatString.Currency(item['amount'])}
					</div>
					<div class="g-c">
						{FormatString.Currency(item['transactionID'])}
					</div>
				</div>
			{/each}
		</Grid>
	</Modal>
{/if}

{#if $TierChangeInterface.open}
	<Modal bind:open={$TierChangeInterface.open} kind="crystal" width={500} on:submit={() => core.tierChange(null, true)}>
		<Dropdown
			required
			label="Tier Level"
			items={[
				{ text: '1', value: 1 },
				{ text: '2', value: 2 },
				{ text: '3', value: 3 },
				{ text: '4', value: 4 },
				{ text: '5', value: 5 }
			]}
			bind:selectedValue={$TierChangeInterface.tierLevel}
		/>
	</Modal>
{/if}

<style>
</style>
