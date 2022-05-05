<!--
    BBA Tabs
    Developer: Kawsar Ahmed, Nate Fleimisch Bezlaj
    Example of use:
		<Tabs bind:tags on:select={(x)=>x.detail.selectedValue} />
       
-->
<script lang="ts">
	import { SvgIcon, Input } from '../../services/elements';
	import { scale } from 'svelte/transition';
	import { createEventDispatcher, onMount } from 'svelte';

	export let className = '';
	export let availableTags = [];
	export let selectedTags = [];
	export let tagsConstructor = '';
	export let search = true;

	let itemTextKey = 'text';

	const dispatch = createEventDispatcher();

	onMount(() => {
		init();
	});

	const init = () => {
		if (tagsConstructor != '') {
			let icArr = tagsConstructor.split(',');
			for (let c of icArr) {
				let cRepl = c.split(':')[1];
				c = c.split(':')[0];
				switch (c) {
					case 'text':
						itemTextKey = cRepl;
						if (availableTags.length > 0 && availableTags[0][itemTextKey] == undefined) {
							itemTextKey = 'text';
						}
						break;
					// case 'value':
					// 	itemValueKey = cRepl;
					// 	if (items.length > 0 && items[0][itemValueKey] == undefined) {
					// 		itemValueKey = 'value';
					// 	}
					// 	break;
				}
			}
		}
	};

	const handleTagSelect = (node) => {
		if (!node) return;
		let selectedTag = node.detail.selectedValue;
		if (selectedTags.filter((t) => t === selectedTag).length > 0) return;
		selectedTags.push(selectedTag);
		selectedTags = selectedTags; // updates prop
		dispatch('select', { selectedTag });
	};

	const handleTagRemove = (tag) => {
		var index = selectedTags.indexOf(tag);
		if (index !== -1) {
			selectedTags.splice(index, 1);
		}
		selectedTags = selectedTags;
	};
</script>

<div class="bbTags p-r {className}">
	<div class="d-flex flex-row flex-wrap gap-2 align-items-center">
		<div class="d-flex flex-row flex-wrap gap-1">
			{#if selectedTags.length > 0}
				{#each selectedTags as tag}
					<span class="btn btn-default round btn-xxxs p1 fs90" on:click={() => handleTagRemove(tag)}>
						{#if tagsConstructor}
							{tag[itemTextKey]}
						{:else}
							{tag}
						{/if}
						<SvgIcon icon="close" size={6} className="ml-1 svg-10" />
					</span>
				{/each}
			{/if}
		</div>
		{#if search}
			<div class="p-r d-flex justify-content-center align-items-center p-a bg-white ss" style="border-radius: 100px; width: 150px;">
				<div class="p-r">
					<div class="searchIcon p-a ms-3 l-t50 ns ni z3" style="width:16px; height:16px;">
						<SvgIcon icon="search-find" className="svg-16 align-vt" />
					</div>
					<Input
						type="text"
						size="md"
						id="searchTags"
						componentClass="pl40 br-100"
						onKeyDown={() => console.log('here')}
						placeholder="Search tags..."
						autoComplete={availableTags}
						acConstructor={tagsConstructor || ''}
						on:select={handleTagSelect} />
				</div>
			</div>
		{/if}
	</div>
</div>

<style>
</style>
