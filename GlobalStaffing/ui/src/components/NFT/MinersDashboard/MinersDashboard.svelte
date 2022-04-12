<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Modal, ToggleButton, Input, Dropdown, Tags, Step, Label, Button, ModalHandler, Context, DataGrid } from '../../../services/elements';
	import { Miners, MinersInterface } from './services';
	import PageTitle from '../../PageTitle.svelte';

	const core = new Miners();

	onMount(async () => {
		let assets = await core.loadAssets();
	});

	const handleTagsInput = (node) => {
		if (node && node.key == 'Enter') {
			// core.saveTags
		}
	};
</script>

<PageTitle title="Wattum Workers">
	<svelte:fragment slot="button">
		<Button text="Edit Tags" size="lg" className="btn-glow btn-w2" icon="add-plus" />
	</svelte:fragment>
</PageTitle>

<div class="container">
	{#if $MinersInterface.miners.assets.length > 0}
		<DataGrid search kind="minimal">
			<div class="grid-header">
				<div class="grid-column">Name</div>
				<div class="grid-column">Miner</div>
				<div class="grid-column">Hash Rate</div>
				<div class="grid-column">Power</div>
				<div class="grid-column">Status</div>
				<div class="grid-column action" />
			</div>
			{#each $MinersInterface.miners.assets as miner}
				<div class="grid-row flex-wrap">
					<div class="grid-column flex-1 align-vm"><span class="db fs90">{miner.name}</span><span class="db fs80">{miner.serialNumber}</span></div>
					<div class="grid-column flex-1 fs90 align-vm">{miner.minerName}</div>
					<div class="grid-column flex-1 align-vm">{miner.OutputTH} TH/s</div>
					<div class="grid-column flex-1 align-vm">{miner.power} kW</div>
					<div class="grid-column flex-1 align-vm">
						{miner.status}
						<SvgIcon icon="check-circle-green" data-tip="Machine is running" />
						<SvgIcon icon="warning-red" data-tip="Machine is down" />
					</div>
					<div class="grid-column action align-vm">
						<div class="d-flex gap-1 justify-content-end">
							<Context items={[{ text: 'Edit Miner', onClick: () => core.editMiner(miner) }]} />
						</div>
					</div>
				</div>
			{/each}
		</DataGrid>
	{/if}
</div>

{#if $MinersInterface.miners.edit && $MinersInterface.miners.edit.edit}
	<Modal bind:open={$MinersInterface.miners.edit.edit} title="Edit Worker">
		<div class="row g-3">
			<div class="col-12">
				<Input label="Description:" bind:value={$MinersInterface.miners.edit.data.description} />
			</div>
			<div class="col-12">
				<Input label="Internal Name:" bind:value={$MinersInterface.miners.edit.data.internalName} />
			</div>
			<div class="col-12">
				<Input label="Address:" bind:value={$MinersInterface.miners.edit.data.address} />
			</div>
			<div class="col-12">
				<Input label="IP Address:" bind:value={$MinersInterface.miners.edit.data.ipAddress} />
			</div>
			<div class="col-12">
				<Input label="MAC Address:" bind:value={$MinersInterface.miners.edit.data.macAddress} />
			</div>
			<div class="col-12">
				<Input label="PSU Serial Number:" bind:value={$MinersInterface.miners.edit.data.psuSerialNumber} />
			</div>
			<div class="col-12">
				<Label text="Tags:" />
				<div class="d-flex flex-row gap-2">
					<div id="m_tags" class="d-flex flex-row gap-1" />
					<!-- <Input placeholder="New Tag..." size="sm" onKeyPress={handleTagsInput} /> -->
					<Tags />
				</div>
			</div>
		</div>
	</Modal>
{/if}
