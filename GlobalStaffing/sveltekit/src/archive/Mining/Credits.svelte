<script lang="ts">
	import { onMount } from 'svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import Modal from '$lib/components/elements/Modal.svelte';
	import Input from '$lib/components/elements/Input.svelte';
	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import Label from '$lib/components/elements/Label.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import VirtualList from '$lib/components/elements/VirtualList.svelte';
	import Grid from '$lib/components/elements/DataGrid/Grid.svelte';
	import { CreditsInterface, Credits } from './services';
	import { permissions } from '$lib/services/utilities/permissions';
	import { ActivityLoader } from '$lib/services/loaders';
	import { FormatString } from '$lib/services/utilities/format';
	import AuthCheck from '../../../modals/AuthCheck.svelte';
	import { eTransactionStatuses } from '$lib/services/misc/types';

	let mounted = false;
	const core = new Credits();

	onMount(async () => {
		//temp move buttons until router. Use router layout when ready
		let btns = document.getElementById('w_pt_btns');
		let pageTitleSlot = document.getElementById('pt_btnSlot');
		if (btns && pageTitleSlot) {
			pageTitleSlot.appendChild(btns);
		}

		await core.loadCredits();

		mounted = true;
	});

	const getTransactionStatus = (item: iTransactionViewCredit) => {
		return eTransactionStatuses[item.status];
	};
</script>

<div id="w_pt_btns" class="fr cb">
	{#if $permissions.payment}
		<Button text="Issue Credit" size="lg" className="btn-glow btn-w2" onClick={() => core.issueNewCredit()} />
	{/if}
</div>

<div class="dt w100">
	{#if mounted}
		<h6 class="mb-3">Issued Credits</h6>
		{#if $CreditsInterface.ui.transactionGrid?.length}
			<Grid dynamicHeaders={[{ text: 'ID', class: 'w2' }, { text: 'Created' }, { text: 'Client' }, { text: 'Amount' }, { text: 'Reason' }, { text: 'Status' }]} search>
				<VirtualList items={$CreditsInterface.ui.transactionGrid} itemClass="ffff" className="g-r c-p" topElementClass="g-r" bottomElementClass="g-r" extraLoadOffset={700} let:item let:index>
					<div class="ffff g-r c-p">
						<div class="g-c">
							{item.id}
						</div>
						<div class="g-c">
							<span class="db lh-1">{FormatString.Date(item.createDate)}</span>
							<span class="db fs80 lh-1">{item.createBy}</span>
						</div>
						<div class="g-c">
							<span class="db lh-1 mb-1">{item.toUser}</span>
							<span class="db fs80 lh-1">{item.toCustomerName}</span>
						</div>
						<div class="g-c">
							{FormatString.Currency(item.amount)}
						</div>
						<div class="g-c">
							{item.reason}
						</div>
						<div class="g-c">
							{getTransactionStatus(item)}
						</div>
					</div>
				</VirtualList>
			</Grid>
		{/if}
	{:else}
		<ActivityLoader />
	{/if}
</div>

{#if $CreditsInterface.ui.issueNewCredit}
	<Modal bind:open={$CreditsInterface.ui.issueNewCredit} actionText="Issue Credit" title="Issue Credit" validate width={450} kind="crystal" on:submit={() => core.createCredit(false)}>
		<div class="row g-3">
			<div class="col-12">
				<Dropdown
					placeholder="Select a client"
					label="Client"
					required
					items={$CreditsInterface.ui.listOfCustomers}
					itemsConstructor="text:tag,value:id"
					itemAddonSubText="tag2"
					search
					bind:selectedValue={$CreditsInterface.credit.toCustomerID}
				/>
			</div>
			<div class="col-12">
				<Input label="Reason" placeholder="Reason..." required type="text" size="xl" bind:value={$CreditsInterface.credit.reason} />
			</div>
			<div class="col-12">
				<ToggleButton
					label="Coin"
					spread
					coins
					items={$CreditsInterface.ui.listOfCoins}
					itemsConstructor="text:coinCodeDisplay,value:coinCode,value2:coinCodeDisplay,sub:displayName"
					bind:selectedValue={$CreditsInterface.credit.coinCode}
					bind:selectedValue2={$CreditsInterface.credit.coinCodeDisplay}
				/>
			</div>
			<div class="col-12">
				<Label text="Amount" />
				<div class="d-flex">
					<Input
						className="flex-1"
						componentClass="bbr0 btr0 br-0 nofocus"
						placeholder="Amount..."
						type="text"
						size="xl"
						required="silent"
						format="currency"
						decimals={0}
						bind:value={$CreditsInterface.credit.amountMasked}
						bind:valueUnmasked={$CreditsInterface.credit.amount}
					/>

					<!-- <Dropdown
						coins
						className="wfc"
						elementClass="btl0 bbl0 bl-0"
						size="xl"
						items={$CreditsInterface.ui.listOfCoins}
						bind:selectedValue={$CreditsInterface.credit.coinCode}
						itemsConstructor="text:coinCode,value:coinCode" /> -->
				</div>
			</div>
			<div class="col-12">
				{#if $CreditsInterface.credit.coinCode}
					<span class="w100 db text-center t-6 fs90">Credit will be issued in {$CreditsInterface.credit.coinCodeDisplay}!</span>
					<span class="AlignCenter mt-2"><SvgIcon coinCode={$CreditsInterface.credit.coinCodeDisplay} coinAmount={$CreditsInterface.credit.amount} /></span>
				{/if}
			</div>
		</div>
	</Modal>
{/if}

{#if $CreditsInterface.ui.openAuth}
	<AuthCheck bind:open={$CreditsInterface.ui.openAuth} bind:data={$CreditsInterface.credit.authentication} on:submit={() => core.createCredit(true)} />
{/if}

<style>
</style>
