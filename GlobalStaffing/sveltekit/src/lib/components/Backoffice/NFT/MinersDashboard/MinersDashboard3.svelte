<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import {
		SvgIcon,
		Modal,
		Dropzone,
		Checkbox,
		CheckboxBasic,
		Input,
		ChartsMinimal,
		Charts,
		ToggleButton,
		Tags,
		Dropdown,
		MutliSelect,
		Label,
		Button,
		ImageGallery,
		VirtualList,
		VirtualListTemp,
		Grid,
		Search,
		ColorSelector,
		TextArea,
		Link,
		Context,
		HoverMenu,
		Tabs,
		Note
	} from '$lib/services/elements';
	import { Miners, MinersInterface, Assets } from './services';
	import { permissions } from '$lib/services/utilities/permissions';
	import { delegate, type DelegateInstance, type Props } from 'tippy.js';
	import { fly } from 'svelte/transition';
	import { device, runA11yKeyup } from '$lib/services/utilities/general';
	import Data from '$lib/services/utilities/data';
	import { ActivityLoader } from '$lib/services/loaders';
	import { FormatString } from '$lib/services/utilities/format';
	import { afterNavigate } from '$app/navigation';
	import type Sortable from 'sortablejs';
	import Storage from '$lib/services/utilities/storage';
	import { exportAssetsModal } from './services';
	import { AssetsManagementInterface, AssetsManagement, AssetDetailInterface, AssetDetails, AssetManagementLoading } from './services';
	import WorkersGrid from './elements/WorkersGrid.svelte';
	import { route } from '$lib/services/utilities/stores';
	import AssetDetailsPanel from './elements/AssetDetailsPanel.svelte';
	import MobileNotAvailable from '$lib/components/MobileNotAvailable.svelte';

	// const oldcore = new Miners();
	// let data = new Data();

	// $: assets = $Assets as iAccountNFTAsset[];

	let editTags = false;
	let filters = false;
	let newEmoji = '';
	let newTag = '';
	let newColor = '';
	let newDate = '';
	// let tippyIntance: DelegateInstance<Props>[] = [];

	let exportAssetstType = 3;
	let checkedRows: iAccountNFTAsset[];

	$: {
		checkedRows = $AssetsManagementInterface?.assets?.filter((i: iAccountNFTAsset) => i.checked) ?? [];
	}
	$: checkedRowsCount = checkedRows.length;
	$: paneWidth = 0;
	$: activeRowAssetID = 0;

	const storage = new Storage();
	let isMounted = false;
	let core = new AssetsManagement();
	let coreDetails = new AssetDetails();

	onMount(async () => {
		$route.allowScroll = false;
		await core.initialize();
		isMounted = true;
	});

	onDestroy(() => {
		$route.allowScroll = true;
		// if (tippyIntance.length > 0) {
		// 	tippyIntance[0].destroy();
		// }
	});

	let tagUpdateTmr: NodeJS.Timeout;
	const handleTagUpdate = async (tag: iAccountNFTAssetTag) => {
		clearTimeout(tagUpdateTmr);
		tagUpdateTmr = setTimeout(() => {
			core.updateTag(tag);
		}, 300);
	};

	let _sortable: Sortable, sortResults: any;
	const enableSortable = () => {
		if (editTags) {
			import('sortablejs').then((module) => {
				let Sortable = module.default;
				setTimeout(() => {
					const el: HTMLElement | null = document.querySelector('#tags');
					if (el) {
						if (typeof _sortable !== 'undefined') {
							_sortable.destroy();
						}
						sortResults = undefined;
						_sortable = Sortable.create(el, {
							animation: 250,
							delay: 80,
							delayOnTouchOnly: true,
							dataIdAttr: 'data-id',
							scroll: document.body, // or HTMLElement
							forceFallback: true,
							dragoverBubble: true,
							fallbackTolerance: $device.desktop ? 30 : 0,
							scrollSensitivity: 150, // px, how near the mouse must be to an edge to start scrolling.
							scrollSpeed: 200, // px
							onEnd: async () => {
								let ids: string[] = [];
								let children = _sortable.el.querySelectorAll('div[data-id]');
								if (children.length > 0) {
									children.forEach((c) => {
										const dataId = c.getAttribute('data-id');
										if (dataId) ids.push(dataId);
									});
									if (ids.length > 0) {
										sortResults = await core.sortTags(ids);
									}
								}
							}
						});
					}
				}, 100);
			});
		} else {
			_sortable.option('disabled', true);
			if (sortResults) {
			}
			sortResults = undefined;
		}
	};

	const handleRowClick = (index: number) => {
		activeRowAssetID = $AssetsManagementInterface.assets[index].id;
		coreDetails.openDetails(activeRowAssetID);
	};
</script>

{#if $device.desktop}
	{#if isMounted}
		<div class="d-flex gap-1 mb-2 px-3 pt-2" style="width: calc(100% - {paneWidth}px);">
			<Search
				className="w25"
				style="min-width:250px"
				searchCategories={$AssetsManagementInterface.search.categories}
				bind:searchString={$AssetsManagementInterface.search.apiParameters.searchPhrase}
				bind:selectedCategory={$AssetsManagementInterface.search.apiParameters.searchType}
				api="getNFTAsset"
				apiPayload={$AssetsManagementInterface.search.apiParameters}
				on:apiReponse={(detail) => core.handleAPIResponse(detail)}
				on:apiSearchStart={() => ($AssetManagementLoading.loadingAssets = true)}
			/>

			<div class="d-flex ms-auto gap-1 flex-1 jc-e ai-c">
				<!-- {#if checkedRowsCount}
				<div class="d-flex me-2">
					{#if $permissions.NFTEdit}
						<Button
							icon={checkedRows.length && checkedRows[0].lock.LockBy ? 'unlock-alt' : 'lock'}
							data-tip={checkedRows.length && checkedRows[0].lock.LockBy ? 'Unlock' : 'Lock'}
							kind="transparent"
							className={checkedRows.length && checkedRows[0].lock.LockBy ? 'text-success' : 'text-danger'}
							onClick={() => oldcore.lockAsset()}
						/>
						<Button icon="edit-full" kind="transparent" data-tip="Edit" onClick={() => oldcore.editMinerBulk()} />
						<Button icon="tag" kind="transparent" data-tip="Assign/Unassign Tags" onClick={() => oldcore.editMinerTagsBulk()} />
						<Button icon="payees" kind="transparent" data-tip="Change Owner" onClick={() => oldcore.changeOwner()} />
					{/if}
					<Button icon="nopack/asana" kind="transparent" data-tip="Assign Asana Task" onClick={() => oldcore.viewAsana()} />
					<Button icon="equalizer" kind="transparent" data-tip="Stats" onClick={() => oldcore.showStats()} />
				</div>
			{/if} -->

				<Button text="Filters" size="sm" kind={filters ? 'primary light' : 'default wire'} icon="outline/filter-plus" iconSize="sm" onClick={() => (filters = !filters)} />
				{#if $permissions.NFTEdit}
					<Button
						text="Tags"
						kind={editTags ? 'primary' : 'default'}
						icon="tag"
						size="sm"
						iconSize="sm"
						onClick={() => {
							editTags = !editTags;
							enableSortable();
						}}
					/>
				{/if}
				<!-- <Dropdown
					className="wfc ms-2"
					size="sm"
					items={[
						{ text: 50, value: 50 },
						{ text: 100, value: 100 },
						{ text: 300, value: 300 },
						{ text: 1000, value: 1000 },
						{ text: 10000, value: 10000 }
					]}
					bind:selectedValue={$AssetsManagementInterface.search.apiParameters.itemPerPage}
					on:select={() => core.loadAssets()}
				/> -->

				<!-- <Button icon="minimize" kind="default" iconSize={24} onClick={() => (compactView = !compactView)} /> -->
			</div>
		</div>

		{#if filters}
			<div class="d-flex gap-3 mt-0 mb-3 flex-column" in:fly={{ y: -50, duration: 150, opacity: 0 }}>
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

		<div class="d-flex flex-row px-3">
			<span class="fs80 t-6 align-self-center mb-1">Found: {$AssetsManagementInterface?.assets?.length}</span>
			<span class="fs80 t-6 align-self-center mb-1 ms-1" class:invisible={!checkedRowsCount}>Selected: {checkedRowsCount}</span>
			<!-- <div class="ms-auto d-flex gap-1"> -->
			<!-- <Button text="Clear Filters" icon="trash-o" iconSize={9} size={10} kind="default round" className="fs80 px-2" onClick={() => core.clearFilters()} /> -->
			<!-- <HoverMenu title="Customize Workers Grid" click items={[]}>
				<svelte:fragment slot="trigger">
					<Button text="Customize" icon="table" iconSize={10} size={10} kind="default round" className="fs80 px-2" />
				</svelte:fragment>
				<svelte:fragment slot="menu">
					{#each Object.keys(userTableItemsVisibility) as column, i}
						<Checkbox text={column} bind:checked={userTableItemsVisibility[column]} size="sm" className="text-capitalize" on:change={handleUserTableItemsVisibility} />
					{/each}
				</svelte:fragment>
			</HoverMenu> -->
			<!-- </div> -->
		</div>
		{#if $AssetManagementLoading.loadingAssets}
			<ActivityLoader />
		{:else if $AssetsManagementInterface.assets}
			<div class="d-flex flex-column flex-1 flex-grow-1 h-100 p-0" style="width: calc(100% - {paneWidth}px); height:100%;">
				<WorkersGrid bind:items={$AssetsManagementInterface.assets} headerItems={$AssetsManagementInterface.headerItems} on:rowClick={(e) => handleRowClick(e.detail)} bind:activeRowAssetID
				></WorkersGrid>
			</div>
		{:else}
			<div class="d-flex flex-column gap-1 bg-white shadow_s b-r p-3 ai-c jc-c text-center fs90">
				<span class=" t-6">No workers found</span>
				<Link className="t-4" onClick={() => core.clearFilters()} class="ms-2">Clear Filters</Link>
			</div>
		{/if}
		{#if $permissions.NFTEdit}
			<label id="w_csvFilelbl" for="w_csvFile">
				<!-- <span class="btn btn-lg btn-primary btn-glow btn-w2">Upload CSV</span> -->
				<input
					id="w_csvFile"
					type="file"
					class="dn-i"
					on:change={() => core.uploadCSV()}
					bind:files={$AssetsManagementInterface.csv.files}
					accept=".csv, application/vnd.openxmlformats-officedocument.spreadsheetml.sheet, application/vnd.ms-excel"
				/>
			</label>
		{/if}
		{#if $AssetDetailInterface.open}
			<AssetDetailsPanel bind:width={paneWidth} on:close={() => (activeRowAssetID = 0)} />
		{/if}
	{:else}
		<ActivityLoader />
	{/if}
{:else}
	<MobileNotAvailable />
{/if}

{#if $AssetsManagementInterface.ui.csvImportError?.open}
	<Modal bind:open={$AssetsManagementInterface.ui.csvImportError.open} title="CSV Import Report" kind="crystal" message width={800}>
		{#if $AssetsManagementInterface.ui.csvImportError.response}
			<div class="d-flex flex-row gap-4 jc-c">
				<div class="d-flex flex-column gap-1 jc-c ai-c">
					<h3 class="t-6">{$AssetsManagementInterface.ui.csvImportError.response.totalEntries}</h3>
					<span class="fs90">Total Entries</span>
				</div>
				<div class="d-flex flex-column gap-1 jc-c ai-c">
					<h3 class="t-6">{$AssetsManagementInterface.ui.csvImportError.response.skipped}</h3>
					<span class="fs90">Skipped</span>
				</div>
				<div class="d-flex flex-column gap-1 jc-c ai-c">
					<h3 class="t-6">{$AssetsManagementInterface.ui.csvImportError.response.matchFound?.join(', ') ?? '0'}</h3>
					<span class="fs90">Match Found</span>
				</div>
				<div class="d-flex flex-column gap-1 jc-c ai-c">
					<h3 class="t-6">{$AssetsManagementInterface.ui.csvImportError.response.matchNotFound?.join(', ') ?? '0'}</h3>
					<span class="fs90">Match Not Found</span>
				</div>
			</div>
			{#if $AssetsManagementInterface.ui.csvImportError.response?.errors?.length}
				<div class="d-flex flex-column gap-2 mt-3">
					{#each $AssetsManagementInterface.ui.csvImportError.response?.errors as error}
						<Note title={error.ID} text={error.Value} kind="danger" shortenMessage />
					{/each}
				</div>
			{/if}
		{/if}
	</Modal>
{/if}

<!-- {#if $MinersInterface.miners.edit && $MinersInterface.miners.edit.edit && ($MinersInterface.miners.edit.data || $MinersInterface.miners.edit.bulk)}
	<Modal
		bind:open={$MinersInterface.miners.edit.edit}
		title="Edit Worker{$MinersInterface.miners.edit.bulk && checkedRowsCount > 1 ? 's' : ''}"
		on:submit={() => core.saveMiner($MinersInterface.miners.edit.bulk)}
		differentiateCloseClick
		on:clickclose={() => core.considerUnlocking()}
	>
		<div id="w_dzone" class="row g-3">
			<div class="col-12">
				<Input label="Description:" bind:value={$MinersInterface.miners.edit.data.description} />
			</div>
			{#if !$MinersInterface.miners.edit.bulk}
				<div class="col-12">
					<Input label="Internal Name:" bind:value={$MinersInterface.miners.edit.data.internalName} />
				</div>
			{/if}
			<div class="col-12">
				<Input label="Address:" bind:value={$MinersInterface.miners.edit.data.address} />
			</div>
			{#if !$MinersInterface.miners.edit.bulk}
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
					<Label text="Images:" />
					<ImageGallery
						images={$MinersInterface.miners.edit.data?.images}
						pathPrefix="/asset/"
						itemsConstructor="image:filename"
						className="mb-3"
						allowRemove
						disallowFirstImageRemoval
						bind:removedImages={$MinersInterface.miners.edit.removedImages}
					/>
					<Dropzone
						dropParent="w_dzone"
						maxSize="20000000"
						bind:acceptedFiles={$MinersInterface.miners.edit.newImages}
						bind:existingFiles={$MinersInterface.miners.edit.existingImages}
						imageFormat="jpeg"
					/>
				</div>
			{/if}
		</div>
	</Modal>
{/if} -->

<!-- {#if $MinersInterface.miners.edit && $MinersInterface.miners.edit.editTags && $MinersInterface.miners.edit.data}
	<Modal
		bind:open={$MinersInterface.miners.edit.editTags}
		contentClass="p0"
		title="Assign/Unassign Tags"
		width={650}
		kind="crystal"
		on:submit={() => core.assignTags($MinersInterface.miners.edit.bulk ? true : false)}
		differentiateCloseClick
		on:clickclose={() => core.considerUnlocking()}
	>
		<div class="row g-3">
			<div class="col-12">
				{#if $MinersInterface.miners.edit.bulk}
					<Tabs
						bind:activeComponent={$MinersInterface.ui.bulkAssignTagTab}
						tabs={[
							{ name: 'assign', title: 'Assign Tags' },
							{ name: 'remove', title: 'Unassign Tags' }
						]}
					/>

					<Tags
						className="p-4"
						assign={$MinersInterface.ui.bulkAssignTagTab == 'assign' ? true : false}
						showSelectedTags={$MinersInterface.ui.bulkAssignTagTab == 'assign' ? false : true}
						showLabels={false}
						bind:selectedTags={$MinersInterface.miners.edit.data.tags}
						bind:availableTags={$MinersInterface.search.userTags[0].Tags}
						bind:assignedTags={$MinersInterface.miners.edit.bulkAssignedTags}
						tagsConstructor="text:tag,value:id,color:color,icon:icon,date:dueDate"
						search={false}
					/>
				{:else}
					<Tags
						className="p-4"
						bind:selectedTags={$MinersInterface.miners.edit.data.tags}
						bind:availableTags={$MinersInterface.search.userTags[0].Tags}
						tagsConstructor="text:tag,value:id,color:color,icon:icon,date:dueDate"
						search={false}
					/>
				{/if}
			</div>
		</div>
	</Modal>
{/if} -->

{#if editTags}
	<Modal bind:open={editTags} title="Edit Tags" keepOpen={false} message singleAction on:close={() => core.loadAssets()} kind="crystal" centerAlign={false} width={700}>
		<div class="d-flex flex-row gap-1 mb-3">
			<ColorSelector bind:selectedColor={newColor} className="align-self-center" />
			<div class="w15 p-r">
				<Input placeholder="Emoji..." className="w100" nativeAutocomplete={false} bind:value={newEmoji} />
				<span class="fs70 p-a" style="left:0; bottom:-20px;">
					{#if navigator.platform.toUpperCase().indexOf('MAC') >= 0}
						Ctrl + Cmd + Space
					{:else}
						WIN + .
					{/if}
				</span>
			</div>
			<Input placeholder="New tag..." className="flex-1" nativeAutocomplete={false} bind:value={newTag} />
			<Input placeholder="Expire date..." type="date" min={new Date(Date.now() - 86400000)} maxYear={2} className="w20" style="min-width:130px" bind:value={newDate} />
			<Button
				text="Add Tag"
				onClick={() => {
					core.addNewTag(newTag, newEmoji, newColor, newDate);
					newTag = '';
					newEmoji = '';
					newColor = '';
					newDate = '';
				}}
			/>
		</div>
		<br />
		<div class="d-flex flex-column gap-1 ns" id="tags">
			{#each $AssetsManagementInterface.search.userTags[0].Tags as tag}
				<div data-id={tag.id} class="d-flex flex-row gap-1 ai-c">
					<span class="c-p p-2">
						<SvgIcon icon="bars" size={18} />
					</span>
					<ColorSelector bind:selectedColor={tag.color} on:select={() => handleTagUpdate(tag)} />
					<Input bind:value={tag.icon} size="sm" placeholder="Emoji" nativeAutocomplete={false} className="w15" onInput={() => handleTagUpdate(tag)} />
					<Input bind:value={tag.tag} size="sm" placeholder="Tag" nativeAutocomplete={false} className="flex-2" onKeyUp={() => handleTagUpdate(tag)} />
					<Input
						bind:value={tag.dueDate}
						size="sm"
						min={new Date(Date.now() - 86400000)}
						maxYear={2}
						placeholder="Expire date..."
						type="date"
						className="w20"
						style="min-width:130px"
						onInput={() => handleTagUpdate(tag)}
					/>
					<span class="c-p p-2" role="button" tabindex="0" on:click={() => core.deleteTag(tag)}>
						<SvgIcon icon="trash-o" size={18} />
					</span>
					<!-- <span class="btn btn-default" on:click={() => core.deleteTag(tag)}><SvgIcon icon="trash-o" size={18} className="text-danger m0 p0" /></span> -->
				</div>
			{/each}
		</div>
	</Modal>
{/if}

{#if $MinersInterface.miners.history.open && $MinersInterface.miners.history.data.length}
	<Modal bind:open={$MinersInterface.miners.history.open} title="Asset History" kind="crystal" message width={1000}>
		<div class="d-flex flex-row gap-1">
			<div class="d-flex flex-column gap-2 flex-wrap flex-1">
				{#each $MinersInterface.miners.history.data as history, i}
					<div class="d-flex flex-column gap-1 flex-wrap mb-2">
						<div class="d-flex flex-row gap-2 lh-1">
							<span class="fs90 text-muted">{FormatString.Date(history.createDate)} by {history.createBy} -</span>
							<span class="fs90">
								{#if history.type === 0}
									Unknown operation
								{:else if history.type === 1}
									Worker unlocked
								{:else if history.type === 2}
									Worker locked
								{:else if history.type === 3}
									Tags removed
								{:else if history.type === 4}
									Tags changed
								{:else if history.type === 5}
									Asset changed
								{:else if history.type === 6}
									Custom note
								{:else if history.type === 7}
									Owner changed
								{:else if history.type === 8}
									Physical move
								{/if}
							</span>
						</div>
						{#if history.notes}
							<span class="fs85 lh-sm d-flex gap-1 flex-row flex-wrap">
								{history.type === 6 ? 'Note: ' : ''}
								{#each history.notes.split(' / ') as note}
									<span class="bg-default px-2 py-1 br-100 d-flex gap-1 flex-row">
										{#if note.indexOf('->') > -1}
											<span>{note.split('->')[0]}</span>
											<span class="fs110 lh-1 px-1">→</span>
											<span>{note.split('->')[1]}</span>
										{:else}
											{note}
										{/if}
									</span>
								{/each}
								<!-- {history.notes.replace(/->/g, ' → ')} -->
							</span>
						{/if}
					</div>
				{/each}
			</div>

			{#if $MinersInterface.miners.history.tasks && $MinersInterface.miners.history.tasks.length}
				<div class="bg-default ms-auto b-r p-3 minW30 maxW30 align-self-start">
					<Label text="Asana Tasks" />
					<div class="d-flex flex-column gap-2">
						{#each $MinersInterface.miners.history.tasks as task}
							<div class="w100">
								<span class="fs70 dt w100 text-muted">
									{#if task.closeDate && !task.closeDate.startsWith('000')}
										<SvgIcon icon="check-circle-green" className="me-1" size={12} data-tip={`Task closed on ${FormatString.Date(task.closeDate)}`} />
									{/if}
									{FormatString.Date(task.createDate)} by {task.createBy}
								</span>
								<div class="d-flex flex-row gap-1">
									<span class="fs90 flex-1">{task.title}</span>
									<Button icon="network" size="sm" kind="default" className="align-self-center" onClick={() => window.open(task.url, '_blank')} iconSize={14} />
								</div>
							</div>
						{/each}
					</div>
				</div>
			{/if}
		</div>
	</Modal>
{/if}

{#if $MinersInterface.asana.open && $MinersInterface.asana.data && $MinersInterface.asana.data.length}
	<Modal
		bind:open={$MinersInterface.asana.open}
		title="Asana Tasks"
		kind="crystal"
		actionText="Assign Task"
		width={600}
		icon="nopack/asana"
		validate
		on:submit={() => core.assignAsana()}
		iconSize={30}
	>
		<div class="d-flex flex-column gap-2 flex-wrap">
			<Dropdown
				required
				placeholder="Department"
				items={$MinersInterface.asana.projects}
				itemsConstructor="text:name,value:id"
				search
				allowInitialRun
				className={$MinersInterface.asana.fields && $MinersInterface.asana.fields.length ? 'mb-4' : ''}
				bind:selectedValue={$MinersInterface.asana.apiParameters.projectID}
				on:select={() => core.prepareAsanaProject($MinersInterface.asana.apiParameters.projectID)}
			/>
			{#if $MinersInterface.asana.apiParameters.projectID !== undefined}
				<Dropdown
					required
					placeholder="Assignee"
					search
					items={$MinersInterface.asana.projectUsers}
					itemsConstructor="text:name,value:id"
					bind:selectedValue={$MinersInterface.asana.apiParameters.userID}
				/>
				<Input type="date" required placeholder="Due date" bind:value={$MinersInterface.asana.apiParameters.dueDate} />
				{#if $MinersInterface.asana.fields && $MinersInterface.asana.fields.length}
					{#each $MinersInterface.asana.fields as field}
						<Dropdown required={field.Required} search items={field.Choices} placeholder={field.Name} itemsConstructor="text:name,value:id" bind:selectedValue={field['_selectedValue']} />
					{/each}

					<Input required placeholder="Title" bind:value={$MinersInterface.asana.apiParameters.title} />
					<TextArea placeholder="Description" height={120} bind:value={$MinersInterface.asana.apiParameters.description} />
				{/if}
			{/if}

			<!-- {#each $MinersInterface.asana.data as asana}
			{/each} -->
		</div>
	</Modal>
{/if}

{#if $exportAssetsModal}
	<Modal bind:open={$exportAssetsModal} title="Assets Export" kind="crystal" actionText="Download" width={400} on:submit={() => core.exportAssets(exportAssetstType)}>
		<div class="d-flex flex-column gap-2 flex-wrap">
			<span class="t-6">
				{#if checkedRowsCount}
					Export {checkedRowsCount} selected assets
				{:else}
					Export all assets ({$AssetsManagementInterface.assets.length})
				{/if}
			</span>
			<Dropdown
				label="Export format"
				required
				items={[
					{ text: 'PDF', value: 2 },
					{ text: 'CSV', value: 3 },
					{ text: 'TAB', value: 4 },
					{ text: 'Excel', value: 5 }
				]}
				bind:selectedValue={exportAssetstType}
			/>
		</div>
	</Modal>
{/if}

{#if $MinersInterface.miners.owner.edit}
	<Modal bind:open={$MinersInterface.miners.owner.edit} title="Change Owner" kind="crystal" actionText="Change" width={400} validate on:submit={() => core.saveOwner()}>
		<div class="d-flex flex-column gap-2 flex-wrap">
			<Dropdown
				label="New Owner"
				required
				search
				placeholder="Select new owner"
				items={$MinersInterface.miners.owner.listOfAllCustomers}
				itemsConstructor="text:tag,value:parent,value2:id"
				itemAddonSubText="tag2"
				bind:selectedValue={$MinersInterface.miners.owner.customerID}
				bind:selectedValue2={$MinersInterface.miners.owner.nftID}
			/>
		</div>
	</Modal>
{/if}

<!-- {#if $MinersInterface.miners.stats.open}
	<Modal bind:open={$MinersInterface.miners.stats.open} title="Asset Stats" kind="crystal" message width={900}>
		<ToggleButton
			nav
			size="sm"
			iconPosition="left"
			iconSize={18}
			className="AlignCenter p-r"
			items={[
				{ text: 'Hourly', value: 1, icon: 'equalizer' },
				{ text: 'Daily', value: 2, icon: 'graph' }
			]}
			bind:selectedValue={$MinersInterface.miners.stats.type}
			on:select={() => core.showStats()}
		/>

		{#key $MinersInterface.miners.stats.data?.categories}
			<div class="row g-2 mt-3">
				<div class="col col-12 col-md-6">
					<Label text="Active Units" />
					<Charts categories={$MinersInterface.miners.stats.data?.categories} series={$MinersInterface.miners.stats.data?.activeMinerData} height={210} title="Active Units" />
				</div>
				<div class="col col-12 col-md-6">
					<Label text="Average Hash Rate" />
					<Charts categories={$MinersInterface.miners.stats.data?.categories} series={$MinersInterface.miners.stats.data?.hashrateData} height={210} title="Hash Rate" />
				</div>
			</div>
		{/key}
	</Modal>
{/if} -->
