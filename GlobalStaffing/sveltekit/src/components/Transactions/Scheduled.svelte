<script lang="ts">
	import { onMount } from 'svelte';
	import { Input, Button, Context, Table, ModalHandler, DataGrid, Daterange, Label } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';
	import _ from '../../services/utilities/languages';
	import { Transactions, TransactionsInterface } from './services';
	import Dropdown from '../elements/Dropdown.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	// import { profileTypes, type tProfileTypesKeys } from '../../services/misc/types';

	const core = new Transactions();

	onMount(async () => {});

	const getProfileType = (item: any) => {
		return eProfileTypes[item.Type as tProfileTypesKeys] || item.Type;
	}
</script>

<div class="maxW70 mmaxW100">
	<div class="row">
		<div class="col col-12 col-md-4 mb-2">
			<Daterange label="Date Range" bind:startDate={$TransactionsInterface.ui.minTxtScheduleDate} bind:endDate={$TransactionsInterface.ui.maxTxtScheduleDate} preset="last 30 days" />
		</div>
		<div class="col col-12 col-md-4 mb-2">
			<Dropdown
				label={_.GetLabel('Recipient')}
				id="choScheduleProfile"
				itemsConstructor="text:name,value:id"
				items={[{ name: 'Any', id: '' }, ...$TransactionsInterface.data.profiles]}
				bind:selectedValue={$TransactionsInterface.ui.choScheduleProfile} />
		</div>
	</div>
</div>

<Button text="Show Activity" kind="primary" size="lg" className="btn-w2 btn-glow my-3" onClick={() => core.search(1)} />

<div class="my-3">
	{#if $TransactionsInterface.ui.resultsLoading}
		<ActivityLoader />
	{:else if $TransactionsInterface.data.scheduled.transactions.length === 0}
		{#if $TransactionsInterface.data.scheduled.searched}
			<h6 class="w100 db text-center mt-3">{_.GetLabel('No records were found')}</h6>
		{/if}
	{:else}
		<div class="d-flex ai-c gap-4 mb-2">
			<div class="d-flex flex-column gap-1 ai-c">
				<Label text={_.GetLabel('Transactions')} className="mb-0" />
				<h5>{$TransactionsInterface.data.scheduled.totalTransactions}</h5>
			</div>
			<div class="d-flex flex-column gap-1 ai-c">
				<Label text={_.GetLabel('Total')} className="mb-0" />
				<h5>{FormatString.Currency($TransactionsInterface.data.scheduled.totalMoney)}</h5>
			</div>

			<div class="d-flex ms-auto ai-e gap-1">
				<Button text={_.GetLabel('Download')} size="lg" kind="default" onClick={() => core.download()} />
			</div>
		</div>

		<DataGrid
			search
			dynamicHeaders={[
				{ text: _.GetLabel('Receipient') },
				{ text: _.GetLabel('Type') },
				{ text: _.GetLabel('Next Payment') },
				{ text: _.GetLabel('Amount') },
				{ text: _.GetLabel('Coin') },
				{ text: _.GetLabel('Last Payment') },
				{ text: '', class: 'action' },
			]}>
			{#each $TransactionsInterface.data.scheduled.transactions as item}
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
							<span class="gs_cm_title d-flex ai-c w100">ID: {item.ID}</span>
						</Context>
					</div>
				</div>
			{/each}
		</DataGrid>
	{/if}
</div>
