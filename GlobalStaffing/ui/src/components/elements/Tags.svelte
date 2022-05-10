<!--
    BBA Tabs
    Developer: Kawsar Ahmed, Nate Fleimisch Bezlaj
    Example of use:
		<Tabs bind:tags on:select={(x)=>x.detail.selectedValue} />
       
-->
<script lang="ts">
	import { SvgIcon, Input, Label } from '../../services/elements';
	import { scale } from 'svelte/transition';
	import { createEventDispatcher, onMount } from 'svelte';
	import clone from 'just-clone';
	import { colors } from '../../services/misc/tagsColors';

	export let className = '';
	export let availableTags = [];
	export let selectedTags = [];
	export let tagsConstructor = '';
	export let search = true;
	export let remove = true;
	export let assign = true;
	export let size = 'xxxs';

	let itemTextKey = 'text';
	let itemValueKey = 'value';
	let itemColorKey = 'color';
	let itemIconKey = 'icon';

	const dispatch = createEventDispatcher();

	let mounted = false;
	let _availableTags = [];

	onMount(() => {
		init();
	});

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
				}
			}
		}
	};

	const init = () => {
		_availableTags = clone(availableTags);
		handleConstructor();

		if (assign) {
			let selTagsIDs = selectedTags.map((i) => i[itemValueKey]);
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

	const handleTagSelect = (tag) => {
		if (!tag) return;
		if (selectedTags.filter((t) => t === tag).length > 0) return;
		selectedTags.push(tag);
		selectedTags = selectedTags; // updates prop

		let ai = _availableTags.findIndex((t) => t[itemValueKey] == tag[itemValueKey]);
		if (ai > -1) {
			_availableTags[ai]['_hidden'] = true;
		} else {
			delete _availableTags[ai]['_hidden'];
		}
		_availableTags = _availableTags;
		dispatch('select', { tag });
	};

	const handleTagRemove = (tag) => {
		if (!remove) return;
		var index = selectedTags.indexOf(tag);
		if (index !== -1) {
			selectedTags.splice(index, 1);
		}

		let ai = _availableTags.findIndex((t) => t[itemValueKey] == tag[itemValueKey]);
		if (ai > -1) {
			delete _availableTags[ai]['_hidden'];
		}

		_availableTags = _availableTags;
		selectedTags = selectedTags;
	};

	const matchingTextColor = (bgColor) => {
		let color: any = colors.filter((c) => c.bg === bgColor);
		if (color.length) {
			return color[0].text;
		}
		return '#000';
	};
</script>

{#if mounted}
	<div class="bbTags p-r {className}">
		<div class="d-flex flex-column gap-2">
			<div class="d-flex flex-column gap-1">
				{#if assign && selectedTags.length}
					<Label text="Selected Tags" />
				{/if}
				<div class="d-flex flex-row flex-wrap gap-1">
					{#if selectedTags.length}
						{#each selectedTags as tag}
							<span
								class="btn btn-default round btn-{size} p1 fs90 "
								style={tagsConstructor && tag[itemColorKey] ? `background-color:${tag[itemColorKey]}; color:${matchingTextColor(tag[itemColorKey])}` : ''}
								on:click={() => handleTagRemove(tag)}>
								{#if tagsConstructor}
									{#if tag[itemIconKey]}
										{tag[itemIconKey]}
									{/if}
									{tag[itemTextKey]}
								{:else}
									{tag}
								{/if}
								{#if remove}
									<SvgIcon icon="close" size={6} className="ml-1 svg-10" />
								{/if}
							</span>
						{/each}
					{/if}
				</div>
			</div>

			{#if assign && _availableTags.length}
				<div class="d-flex flex-column gap-1 mt-4">
					<Label text="Available Tags" />
					<!-- {#if search}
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
				{/if} -->

					<div class="d-flex flex-row flex-wrap gap-1">
						{#each _availableTags as tag}
							{#if !tag._hidden}
								<span
									class="btn btn-default round btn-xxxs p1 fs90"
									style={tagsConstructor && tag[itemColorKey] ? `background-color:${tag[itemColorKey]}; color:${matchingTextColor(tag[itemColorKey])}` : ''}
									on:click={() => handleTagSelect(tag)}>
									{#if tagsConstructor}
										{#if tag[itemIconKey]}
											{tag[itemIconKey]}
										{/if}
										{tag[itemTextKey]}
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
