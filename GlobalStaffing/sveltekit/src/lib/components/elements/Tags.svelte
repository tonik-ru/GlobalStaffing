<!--
    BBA Tabs
    Developer: ,  
    Example of use:
		<Tabs bind:tags on:select={(x)=>x.detail.selectedValue} />
       
-->
<script lang="ts">
	import { SvgIcon, Input, Label } from '$lib/services/elements';
	import { scale } from 'svelte/transition';
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';
	import clone from 'just-clone';
	import { colors } from '$lib/services/misc/tagsColors';
	import { FormatString } from '$lib/services/utilities/format';
	import { ErrorModalAdd } from './services';

	export let className = '',
		availableTags: any = [],
		selectedTags: iAccountNFTAssetTag[] = [],
		assignedTags: any = [], // used in case where showing selected is disabled and assigned is collected from "active" tags, ie bulk tags update in workers
		unassignedTags: any = [],
		tagsConstructor = '',
		search = true,
		remove = true,
		assign = true,
		showSelectedTags = true,
		size = 'xs',
		showLabels = true;

	let itemTextKey = 'text',
		itemValueKey = 'value',
		itemColorKey = 'color',
		itemIconKey = 'icon',
		itemDateKey = 'date',
		mounted = false,
		_availableTags: any = [];

	const dispatch = createEventDispatcher();

	onMount(() => {
		init();
	});

	onDestroy(() => {});

	const handleConstructor = () => {
		if (tagsConstructor != '') {
			let icArr = tagsConstructor.split(',');
			for (let c of icArr) {
				let cRepl = c.split(':')[1];
				c = c.split(':')[0];
				switch (c) {
					case 'text':
						itemTextKey = cRepl;
						if (_availableTags.length > 0 && _availableTags[0][itemTextKey] == undefined && selectedTags.length > 0 && selectedTags[0][itemTextKey] == undefined) {
							itemTextKey = 'text';
						}
						break;
					case 'value':
						itemValueKey = cRepl;
						if (_availableTags.length > 0 && _availableTags[0][itemValueKey] == undefined && selectedTags.length > 0 && selectedTags[0][itemValueKey] == undefined) {
							itemValueKey = 'value';
						}
						break;
					case 'color':
						itemColorKey = cRepl;
						if (_availableTags.length > 0 && _availableTags[0][itemColorKey] == undefined && selectedTags.length > 0 && selectedTags[0][itemColorKey] == undefined) {
							itemColorKey = 'color';
						}
						break;
					case 'icon':
						itemIconKey = cRepl;
						if (_availableTags.length > 0 && _availableTags[0][itemIconKey] == undefined && selectedTags.length > 0 && selectedTags[0][itemIconKey] == undefined) {
							itemIconKey = 'icon';
						}
						break;
					case 'date':
						itemDateKey = cRepl;
						if (_availableTags.length > 0 && _availableTags[0][itemDateKey] == undefined && selectedTags.length > 0 && selectedTags[0][itemDateKey] == undefined) {
							itemDateKey = 'date';
						}
						break;
				}
			}
		}
	};

	const init = () => {
		_availableTags = clone(availableTags);
		handleConstructor();

		unassignedTags = [];
		let selTagsIDs = selectedTags.map((i: any) => i[itemValueKey]);

		const newSelTagsArray = new Set(selTagsIDs);
		if (selTagsIDs.length !== newSelTagsArray.size) {
			let newArray: iAccountNFTAssetTag[] = [];
			let newArrayIDs: any = [];
			for (let tag of selectedTags) {
				if (newArrayIDs.includes(tag[itemValueKey])) continue;
				newArray.push(tag);
				newArrayIDs.push(tag[itemValueKey]);
			}
			selectedTags = newArray;
			selTagsIDs = selectedTags.map((i: any) => i[itemValueKey]);
		}

		if (assign && showSelectedTags) {
			if (selTagsIDs.length) {
				for (let at of _availableTags) {
					if (selTagsIDs.includes(at[itemValueKey])) {
						at['_hidden'] = true;
					} else {
						delete at['_hidden'];
					}
				}
				_availableTags = _availableTags;
			}
		}

		mounted = true;
	};

	const handleTagSelect = (tag: any) => {
		if (!tag) return;
		if (showSelectedTags) {
			if (selectedTags.filter((t: any) => t === tag).length > 0) return;
			selectedTags.push(tag);
			selectedTags = selectedTags;
		}

		let ai = _availableTags.findIndex((t: any) => t[itemValueKey] == tag[itemValueKey]);
		if (ai > -1) {
			if (showSelectedTags) {
				_availableTags[ai]['_hidden'] = true;
			} else {
				if (_availableTags[ai]['_active']) {
					_availableTags[ai]['_active'] = false;
				} else {
					_availableTags[ai]['_active'] = true;
				}
			}
		} else {
			if (showSelectedTags) {
				delete _availableTags[ai]['_hidden'];
			} else {
				delete _availableTags[ai]['_active'];
			}
		}

		assignedTags = _availableTags.filter((i: any) => i._active);

		_availableTags = _availableTags;
		dispatch('select', { tag });
	};

	const handleTagRemove = (tag: any) => {
		if (!remove) return;
		const tagExists = availableTags.find((t: any) => t[itemValueKey] == tag[itemValueKey] && t.id === tag.id) ? true : false;
		if (!tagExists) {
			// alert("User can't remove this tag");
			ErrorModalAdd({
				id: 'tags-remove',
				title: 'Cannot Remove Tag',
				message: 'This tag belongs to another owner and cannot be removed from your account.',
				trace: 'Tags - L165',
				critical: false
			});
			return;
		}

		var index = selectedTags.indexOf(tag);
		if (index !== -1) {
			selectedTags.splice(index, 1);
		}

		let ai = _availableTags.findIndex((t: any) => t[itemValueKey] == tag[itemValueKey]);
		if (ai > -1) {
			delete _availableTags[ai]['_hidden'];
		}

		_availableTags = _availableTags;
		selectedTags = selectedTags;
		unassignedTags.push(tag);
	};

	const matchingTextColor = (bgColor: string) => {
		let color: any = colors.filter((c) => c.bg === bgColor);
		if (color.length) {
			return color[0].text;
		}
		return '#000';
	};

	const getAvailableFilteredTags = () => {
		return _availableTags.filter((i: any) => !i._hidden);
	};
</script>

{#if mounted}
	<div class="bbTags position-relative {className}">
		<div class="d-flex flex-column gap-2">
			{#if showSelectedTags && selectedTags.length}
				<div class="d-flex flex-column gap-1">
					{#if showLabels && showSelectedTags && assign && selectedTags.length}
						<Label text="Assigned Tags" />
					{/if}
					<div class="d-flex flex-row flex-wrap gap-1">
						{#each selectedTags as tag}
							<span
								data-tip="Unassign Tag"
								class="btn btn-default round btn-{size} p-0 ps-2 fs90 lh-sm d-flex ai-c"
								style={tagsConstructor && tag[itemColorKey] ? `background-color:${tag[itemColorKey]}; color:${matchingTextColor(tag[itemColorKey])}` : ''}
								on:click={() => handleTagRemove(tag)}
								on:keyup={(e) => e.key === 'Enter' && handleTagRemove(tag)}
								role="button"
								tabindex="0"
							>
								{#if tagsConstructor}
									{#if tag[itemIconKey]}
										{tag[itemIconKey]}
									{/if}
									{tag[itemTextKey]}
									{#if tag[itemDateKey] && !tag[itemDateKey].startsWith('000')}
										<SvgIcon icon="time" size={12} data-tip={FormatString.Date(tag[itemDateKey])} className="ms-1 me-0" />
									{/if}
								{:else}
									{tag}
								{/if}
								{#if remove}
									<div class="bg-default text-default round d-flex ai-c jc-c ms-2 ps-2 pe-2" style="border-top-right-radius:50px; border-bottom-right-radius:50px; height:100%;">
										<SvgIcon icon="close" size={10} className="" />
									</div>
								{/if}
							</span>
						{/each}
					</div>
				</div>
			{/if}

			{#if assign && _availableTags.length && getAvailableFilteredTags().length > 0}
				<div class="d-flex flex-column gap-1 {showSelectedTags && selectedTags.length ? 'mt-4' : ''}">
					{#if showLabels}
						<Label text="Available Tags To Assign" />
					{/if}
					<div class="d-flex flex-row flex-wrap gap-1">
						{#each _availableTags as tag}
							{#if !tag._hidden}
								<span
									class="btn round btn-{size} p1 fs90 lh-sm {tag._active ? 'btn-primary active' : 'btn-default'}"
									class:active={tag._active}
									style={tagsConstructor && tag[itemColorKey] && !tag._active ? `background-color:${tag[itemColorKey]}; color:${matchingTextColor(tag[itemColorKey])}` : ''}
									on:click={() => handleTagSelect(tag)}
									on:keyup={(e) => e.key === 'Enter' && handleTagSelect(tag)}
									role="button"
									tabindex="0"
								>
									{#if tagsConstructor}
										{#if tag[itemIconKey]}
											{tag[itemIconKey]}
										{/if}
										{tag[itemTextKey]}
										{#if tag[itemDateKey] && !tag[itemDateKey].startsWith('000')}
											<SvgIcon icon="time" size={14} data-tip={FormatString.Date(tag[itemDateKey])} className="ms-1 ps-1 me-0" />
										{/if}
									{:else}
										{tag}
									{/if}
								</span>
							{/if}
						{/each}
					</div>
				</div>
			{/if}
		</div>
	</div>
{/if}

<style>
</style>
