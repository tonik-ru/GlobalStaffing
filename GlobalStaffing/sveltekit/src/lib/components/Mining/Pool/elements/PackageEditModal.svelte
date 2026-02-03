<script lang="ts">
	import { PoolAllPackagesManageStore, PoolAllPackagesManageService } from '../services';
	import SideModal from '$components/elements/SideModal.svelte';
	import Input from '$components/elements/Input.svelte';
	import Dropdown from '$components/elements/Dropdown.svelte';
	import Label from '$components/elements/Label.svelte';

	const poolAllPackagesManageService = new PoolAllPackagesManageService();
</script>

{#if $PoolAllPackagesManageStore.editModalOpen}
	<SideModal
		bind:open={$PoolAllPackagesManageStore.editModalOpen}
		title="Edit Package"
		actionText={$PoolAllPackagesManageStore.saving ? 'Saving...' : 'Save'}
		width={450}
		on:submit={() => poolAllPackagesManageService.savePackage($PoolAllPackagesManageStore.editPackage)}
	>
		<div class="flex flex-col gap-4">
			<Input
				label="Package Name"
				bind:value={$PoolAllPackagesManageStore.editName}
				placeholder="Enter package name"
			/>

			<Dropdown
				label="Facility Location"
				items={$PoolAllPackagesManageStore.locations}
				bind:selectedValue={$PoolAllPackagesManageStore.editLocationID}
				placeholder="Select facility"
				itemsConstructor="text:name, value:id"
				searchable
			/>

			<div class="flex flex-col gap-3">
				<Label text="Cost Settings (¢/kW)" className="fs90 m0" />
				
				<div class="grid grid-cols-2 gap-3">
					<Input
						label="Admin Cost"
						type="number"
						bind:valueUnmasked={$PoolAllPackagesManageStore.editCostAdmin}
						suffix="¢/kW"
					/>
					<Input
						label="Remote Cost"
						type="number"
						bind:valueUnmasked={$PoolAllPackagesManageStore.editCostRemote}
						suffix="¢/kW"
					/>
					<Input
						label="Onsite Cost"
						type="number"
						bind:valueUnmasked={$PoolAllPackagesManageStore.editCostOnsite}
						suffix="¢/kW"
					/>
					<Input
						label="Host Cost"
						type="number"
						bind:valueUnmasked={$PoolAllPackagesManageStore.editCostHost}
						suffix="¢/kW"
					/>
				</div>
			</div>
		</div>
	</SideModal>
{/if}
