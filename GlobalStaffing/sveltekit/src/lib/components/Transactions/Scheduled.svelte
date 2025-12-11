<script lang="ts">
	import { onMount } from 'svelte';
	import { Input, Button, Context, Table, ModalHandler, Grid, Daterange, Label } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import _ from '$lib/services/utilities/languages';
	import { Transactions, TransactionsInterface } from './services';
	import Dropdown from '../elements/Dropdown.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { eProfileTypes } from '$lib/services/misc/types';

	const core = new Transactions();

	onMount(async () => {});

	const getProfileType = (item: any) => {
		return eProfileTypes[item.Type as tProfileTypeKeys] || item.Type;
	};
</script>

<div class="maxW70 mmaxW100">
	<div class="row">
		<div class="col col-lg-4 col-12 mb-2">
			<Daterange label="Date Range" bind:startDate={$TransactionsInterface.ui.minTxtScheduleDate} bind:endDate={$TransactionsInterface.ui.maxTxtScheduleDate} preset="last 30 days" />
		</div>
		<div class="col col-lg-4 col-12 mb-2">
			<Dropdown
				label={_.GetLabel('Recipient')}
				id="choScheduleProfile"
				itemsConstructor="text:name,value:id"
				items={[{ name: 'Any', id: '' }, ...$TransactionsInterface.profiles]}
				bind:selectedValue={$TransactionsInterface.ui.choScheduleProfile}
			/>
		</div>
	</div>
</div>

<div>
	<Button text="Show Activity" kind="primary" size="md" className="btn-w2 my-3" onClick={() => core.search(1)} />
</div>

<div class="my-3">
	{#if $TransactionsInterface.ui.resultsLoading}
		<ActivityLoader />
	{:else if $TransactionsInterface.scheduledTransactions.length === 0}
		{#if $TransactionsInterface.scheduled.searched}
			<h6 class="!w-full db mt-3 text-center">{_.GetLabel('No records were found')}</h6>
		{/if}
	{:else}
		<div class="mb-2 flex items-center gap-6">
			<div class="flex flex-col items-center gap-1">
				<Label text={_.GetLabel('Transactions')} className="mb-0" />
				<h5>{$TransactionsInterface.scheduled.totalTransactions}</h5>
			</div>
			<div class="flex flex-col items-center gap-1">
				<Label text={_.GetLabel('Total')} className="mb-0" />
				<h5>{FormatString.Currency($TransactionsInterface.scheduled.totalMoney)}</h5>
			</div>

			<div class="ms-auto flex items-end gap-1">
				<Button text={_.GetLabel('Download')} size="lg" kind="default" onClick={() => core.download()} />
			</div>
		</div>

		<Grid
			search
			headerItems={[
				{ text: _.GetLabel('Receipient') },
				{ text: _.GetLabel('Type') },
				{ text: _.GetLabel('Next Payment') },
				{ text: _.GetLabel('Amount') },
				{ text: _.GetLabel('Coin') },
				{ text: _.GetLabel('Last Payment') },
				{ text: '', class: 'action' }
			]}
		>
			{#each $TransactionsInterface.scheduledTransactions as item}
				<div class="g-r">
					<div class="g-c">
						{#if item.profile.description !== ''}
							{item.profile.name}<br />
							<span class="muted smaller">{item.profile.description.substring(0, 20)}</span>
						{:else}
							{item.profile.name}
						{/if}
					</div>
					<div class="g-c">{getProfileType(item)}</div>
					<div class="g-c">{item.nextTransaction}</div>
					<div class="g-c">{item.amount}</div>
					<div class="g-c">{item.coinCode}</div>
					<div class="g-c">{item.lastTransaction}</div>
					<div class="g-c action">
						<Context className="hasTitle" items={[{ text: _.GetLabel('Remove'), onClick: () => {} }]}>
							<span class="gs_cm_title !w-full flex items-center">ID: {item.ID}</span>
						</Context>
					</div>
				</div>
			{/each}
		</Grid>
	{/if}
</div>
