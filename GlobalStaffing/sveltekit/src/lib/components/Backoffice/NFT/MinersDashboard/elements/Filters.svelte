<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { AssetsManagementInterface, AssetsManagement } from '../services';
	import { Label, Dropdown, Checkbox, MutliSelect, SvgIcon } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import { fly } from 'svelte/transition';

	export let core: AssetsManagement;
	export let paneWidth: number;

	let isMounted = false;
	let filtersWidth = 900;

	let filtersBtn: HTMLElement | null = null;
	let position: { left: number; top: number } = { left: 0, top: 0 };
	onMount(async () => {
		recalc();
		window.addEventListener('resize', recalc);
		isMounted = true;
	});

	onDestroy(() => {
		window.removeEventListener('resize', recalc);
	});

	$: if (paneWidth) {
		recalc();
	}

	const recalc = () => {
		filtersBtn = document.getElementById('filtersBtn');
		position.left = (filtersBtn?.offsetLeft ?? 0) - filtersWidth + (filtersBtn?.offsetWidth ?? 0);
		position.top = (filtersBtn?.offsetTop ?? 0) + (filtersBtn?.offsetHeight ?? 0);
	};
</script>

{#if isMounted}
	<div
		class="position-absolute z5 d-flex gap-3 mt-0 mb-3 flex-column bg-frame b-r shadow-ticket p-4 b-1"
		in:fly={{ y: -50, duration: 150, opacity: 0 }}
		bind:offsetWidth={filtersWidth}
		style="width: 900px; right:auto; bottom:auto; left:{position.left}px; top:{position.top}px;"
	>
    
		{#if $AssetsManagementInterface.search?.userTags?.length && $AssetsManagementInterface.search.userTags[0].Tags.length}
			<div>
				<div class="d-flex flex-row jc-between ai-c mb-2">
					<Label text="User Tags" className="m0 p0" />
					<div class="d-flex flex-row gap-2 ai-c">
						<span class="fs80 t-6 text-muted">Tags Operator</span>
						<Dropdown
							size="xs"
							className="wa minW15"
							items={[
								{ text: 'AND', value: 1 },
								{ text: 'OR', value: 2 },
								{ text: 'NOT', value: 3 }
							]}
							bind:selectedValue={$AssetsManagementInterface.search.apiParameters.logicalOperator}
						/>
					</div>
				</div>
				<div class="d-flex flex-row gap-1 flex-wrap">
					{#each $AssetsManagementInterface.search.userTags[0].Tags as tag}
						<Checkbox pill size="xs" name="userTags" bind:group={$AssetsManagementInterface.search.apiParameters.tagIDs} value={tag.id} on:checked={() => core.loadAssets()}>
							{#if tag.color}
								<span class="db" style="background-color:{tag.color};width:10px;height:10px;border-radius:10px"></span>
							{/if}
							{tag.icon ? tag.icon + ' ' : ''}{tag.tag}
							{#if tag.dueDate && !tag.dueDate.startsWith('000')}
								<SvgIcon icon="time" size={14} className="ms-1 me-0" data-tip={FormatString.Date(tag.dueDate)} />
							{/if}
						</Checkbox>
					{/each}
				</div>
			</div>
		{/if}
		<div class="row g-2 bg-default p-3 pb-4 b-r">
			{#each $AssetsManagementInterface.search.tags as tag, i}
				<div class="col-12 col-lg-3">
					{#if tag.Name === 'Packages'}
						<Dropdown
							label="Package"
							bind:selectedValue={$AssetsManagementInterface.search.apiParameters.nftId}
							itemsConstructor="text:tag, value:id"
							forceDefault={[{ tag: 'Any', id: 0 }]}
							items={$AssetsManagementInterface.search.tags.find((t) => t.Name === 'Packages')?.Tags ?? []}
							on:select={() => core.loadAssets(false, 1000)}
						/>
					{:else}
						<MutliSelect
							search
							label={tag.Name}
							items={tag.Tags}
							config={{ itemTextKey: 'tag', itemValueKey: 'id', item2TextKey: 'tag2' }}
							bind:selectedArray={$AssetsManagementInterface.search.apiParameters[tag.Name.toLowerCase()]}
							on:select={() => core.loadAssets(false, 1000)}
						/>
					{/if}
				</div>
			{/each}
			<div class="col-12 col-lg-3">
				<MutliSelect
					label="Status"
					items={[
						{ text: 'Running', value: 1 },
						{ text: 'Partially Running', value: 2 },
						{ text: 'Running with Interruptions', value: 3 },
						{ text: 'Not Running', value: 4 }
					]}
					config={{ itemTextKey: 'text', itemValueKey: 'value' }}
					bind:selectedArray={$AssetsManagementInterface.search.apiParameters.activeStatus}
					on:select={() => core.loadAssets(false, 1000)}
				/>
			</div>
			<div class="col-12 col-lg-3">
				<MutliSelect
					label="Locks"
					items={[
						{ text: 'Not Locked', value: 1 },
						{ text: 'Locked', value: 3 },
						{ text: 'Locked by me', value: 2 },
						{ text: 'Locked by others', value: 4 }
					]}
					config={{ itemTextKey: 'text', itemValueKey: 'value' }}
					bind:selectedArray={$AssetsManagementInterface.search.apiParameters.lockState}
					on:select={() => core.loadAssets(false, 1000)}
				/>
			</div>
			<div class="col-12 col-lg-3">
				<Dropdown
					label="Tasks"
					bind:selectedValue={$AssetsManagementInterface.search.apiParameters.taskState}
					items={[
						{ text: 'Any', value: 0 },
						{ text: 'No Tasks', value: 1 },
						{ text: 'Open Tasks', value: 2 },
						{ text: 'Closed Tasks', value: 3 }
					]}
					on:select={() => core.loadAssets(false, 1000)}
				/>
			</div>
		</div>
	</div>
{/if}
