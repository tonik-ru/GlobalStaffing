<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { AssetsManagementInterface, AssetsManagement } from '../services';
	import Label from '$lib/components/elements/Label.svelte';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import Checkbox from '$lib/components/elements/Checkbox.svelte';
	import MutliSelect from '$lib/components/elements/MultiSelect.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import Button from '$lib/components/elements/Button.svelte';

	import { FormatString } from '$lib/services/utilities/format';
	import { fly } from 'svelte/transition';

	export let core: AssetsManagement;
	export let paneWidth: number;

	export let open: boolean = false;
	let isMounted = false;
	let filtersWidth = 900;
	let filtersContainer: HTMLElement | null = null;
	let filtersBtn: HTMLElement | null = null;
	let position: { left: number; top: number } = { left: 0, top: 0 };
	onMount(async () => {
		recalc();
		window.addEventListener('resize', recalc);
		window.addEventListener('click', documentClick);
		isMounted = true;
	});

	onDestroy(async () => {
		open = false;
		window.removeEventListener('resize', recalc);
		window.removeEventListener('click', documentClick);
	});

	$: if (paneWidth) {
		recalc();
	}

	const recalc = () => {
		filtersBtn = document.getElementById('filtersBtn');
		let calculatedLeft = (filtersBtn?.offsetLeft ?? 0) - filtersWidth + (filtersBtn?.offsetWidth ?? 0);

		// Ensure the container doesn't go beyond the left edge
		position.left = Math.max(0, calculatedLeft);
		position.top = (filtersBtn?.offsetTop ?? 0) + (filtersBtn?.offsetHeight ?? 0);
	};

	const isInside = (element: HTMLElement, target: HTMLElement) => {
		let current: HTMLElement | null = target;
		let parent = current.parentElement?.parentElement ?? null;
		console.log('%csrclibcomponentsBackofficeNFTMinersDashboardelementsFilters.svelte:43 parent', 'color: #007acc;', parent);
		while (current) {
			if (current === element) return true;
			if (current.closest('#filtersContainer') || parent?.closest('#filtersContainer') || parent === null) return true;
			current = current.parentElement;
		}
		return false;
	};

	const documentClick = (e: MouseEvent) => {
		if (filtersContainer && !isInside(filtersContainer, e.target as HTMLElement) && filtersBtn && !filtersBtn.contains(e.target as Node)) {
			isMounted = false;
			open = false;
		}
	};
</script>

{#if isMounted && open}
	<div
		id="filtersContainer"
		bind:this={filtersContainer}
		class="z5 bg-frame b-r shadow-ticket b-1 absolute mt-0 mb-3 flex flex-col gap-2 p-3"
		in:fly={{ y: -50, duration: 150, opacity: 0 }}
		bind:offsetWidth={filtersWidth}
		style="width: 900px; right:auto; bottom:auto; left:{position.left}px; top:{position.top}px;"
	>
		<div class="mb-1 flex items-center justify-between">
			<h6 class="t-6 m-0 p-0">Filters</h6>
			<div>
				<Button text="Clear Filters" kind="default wire" size="xxs" iconSize={12} onClick={() => core.clearFilters()} />
				<Button icon="close" kind="white wire" size="xxs" iconSize={12} onClick={() => (open = false)} />
			</div>
		</div>
		<div class="bg-whitesmoke flex flex-row items-center gap-2 p-3">
			<span class="filterOperatorPlaceholder t-6 text-muted"> Where </span>
			<div class="row g-2">
				{#each $AssetsManagementInterface.search.tags as tag, i}
					<div class="col-lg-3 col-12">
						{#if tag.Name === 'Packages'}
							<Dropdown
								label="Package"
								labelClass="fs80"
								elementClass="fs90"
								size="sm"
								bind:selectedValue={$AssetsManagementInterface.search.apiParameters.nftId}
								itemsConstructor="text:tag, value:id"
								forceDefault={[{ tag: 'Any', id: 0 }]}
								items={$AssetsManagementInterface.search.tags.find((t) => t.Name === 'Packages')?.Tags ?? []}
								on:select={() => core.loadAssets({ refresh: false, timeout: 50 })}
							/>
						{:else}
							<MutliSelect
								search
								size="sm"
								label={tag.Name}
								labelClass="fs80"
								elementClass="fs90"
								items={tag.Tags}
								config={{ itemTextKey: 'tag', itemValueKey: 'id', item2TextKey: 'tag2' }}
								bind:selectedArray={$AssetsManagementInterface.search.apiParameters[tag.Name.toLowerCase()]}
								on:select={() => core.loadAssets({ refresh: false, timeout: 1000 })}
							/>
						{/if}
					</div>
				{/each}
				<div class="col-lg-3 col-12">
					<MutliSelect
						label="Status"
						labelClass="fs80"
						elementClass="fs90"
						size="sm"
						items={[
							{ text: 'Not Available', value: 0 },
							{ text: 'Running', value: 1 },
							{ text: 'Partially Running', value: 2 },
							{ text: 'Running with Interruptions', value: 3 },
							{ text: 'Not Running', value: 4 }
						]}
						config={{ itemTextKey: 'text', itemValueKey: 'value' }}
						bind:selectedArray={$AssetsManagementInterface.search.apiParameters.activeStatus}
						on:select={() => core.loadAssets({ refresh: false, timeout: 1000 })}
					/>
				</div>
				<div class="col-lg-3 col-12">
					<Dropdown
						label="Locks"
						labelClass="fs80"
						elementClass="fs90"
						size="sm"
						items={[
							{ text: 'Any', value: 0 },
							{ text: 'Not Locked', value: 1 },
							{ text: 'Locked', value: 3 },
							{ text: 'Locked by me', value: 2 },
							{ text: 'Locked by others', value: 4 }
						]}
						config={{ itemTextKey: 'text', itemValueKey: 'value' }}
						bind:selectedValue={$AssetsManagementInterface.search.apiParameters.lockState}
						on:select={() => core.loadAssets({ refresh: false, timeout: 1000 })}
					/>
				</div>
				<div class="col-lg-3 col-12">
					<Dropdown
						label="Tasks"
						labelClass="fs80"
						elementClass="fs90"
						size="sm"
						bind:selectedValue={$AssetsManagementInterface.search.apiParameters.taskState}
						items={[
							{ text: 'Any', value: 0 },
							{ text: 'No Tasks', value: 1 },
							{ text: 'Open Tasks', value: 2 },
							{ text: 'Closed Tasks', value: 3 }
						]}
						on:select={() => core.loadAssets({ refresh: false, timeout: 1000 })}
					/>
				</div>
			</div>
		</div>

		{#if $AssetsManagementInterface.search?.userTags?.length && $AssetsManagementInterface.search.userTags[0].Tags.length}
			<div class="bg-whitesmoke flex flex-row items-center gap-2 p-3">
				<span class="filterOperatorPlaceholder text-muted z">
					<Dropdown
						size="xs"
						elementClass="fs80 wa t-6"
						items={[
							{ text: 'AND', value: 1 },
							{ text: 'OR', value: 2 },
							{ text: 'NOT', value: 3 }
						]}
						bind:selectedValue={$AssetsManagementInterface.search.apiParameters.logicalOperator}
					/>
				</span>

				<div>
					<div class="mb-2 flex flex-row items-center justify-between">
						<Label text="User Tags" className="m0 p0" />
					</div>
					<div class="flex flex-row flex-wrap gap-1">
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
			</div>
		{/if}
	</div>
{/if}

<style>
	.filterOperatorPlaceholder {
		min-width: 80px;
	}
</style>
