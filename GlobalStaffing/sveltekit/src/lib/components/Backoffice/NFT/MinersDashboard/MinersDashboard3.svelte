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
	import { device, focusOnMount } from '$lib/services/utilities/general';
	import Data from '$lib/services/utilities/data';
	import { ActivityLoader } from '$lib/services/loaders';
	import { FormatString } from '$lib/services/utilities/format';
	import { afterNavigate } from '$app/navigation';
	import type Sortable from 'sortablejs';
	import Storage from '$lib/services/utilities/storage';
	import { exportAssetsModal, BulkOperationsInterface } from './services';
	import { AssetsManagementInterface, AssetsManagement, AssetDetailInterface, AssetDetails, AssetManagementLoading, CustomizeGridInterface } from './services';
	import WorkersGrid from './elements/WorkersGrid.svelte';
	import { route } from '$lib/services/utilities/stores';
	import AssetDetailsPanel from './elements/AssetDetailsPanel.svelte';
	import MobileNotAvailable from '$lib/components/MobileNotAvailable.svelte';
	import Filters from './elements/Filters.svelte';
	import CustomizePanel from './elements/CustomizePanel.svelte';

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
	let editTagsInteracted = false;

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

	// const handleCustomViewRename = (customView: Workers.CustomView & { _rename: boolean }) => {
	// 	if (customView.id === $AssetsManagementInterface.activeCustomView.id) {
	// 		customView._rename = true;
	// 		setTimeout(() => {
	// 			const el = document.getElementById(`cvname-${customView.id}`);
	// 			if (el && el instanceof HTMLInputElement) {
	// 				el.focus();
	// 				el.select();
	// 			}
	// 		}, 50);
	// 	}
	// };

	const handleCustomViewRenameSave = async (customView: Workers.CustomView) => {
		const currentName = core.selectedCustomViewName;
		if (currentName !== customView.name) {
			await core.saveCustomView(customView);
		}
	};
</script>

{#if $device.desktop}
	{#if isMounted}
		{#if $AssetsManagementInterface.customViews.length}
			<div class="d-flex gap-0 flex-1 px-3 ns bg-frame bb-1 w100" style="z-index:2; margin-top: -3px; position: relative;">
				<div class="d-flex gap-1" style="overflow-x: auto !important;overflow-y: clip; padding-bottom:5px; scrollbar-width: thin; padding-right:10px;">
					{#each $AssetsManagementInterface.customViews as customView}
						<div
							class="customViewTab wfc position-relative d-flex ai-c jc-c px-1 py-2 h-default c-p gap-1 b-r"
							class:active={customView.id === $AssetsManagementInterface.activeCustomView.id}
							class:editing={customView.id === $AssetsManagementInterface.activeCustomView.editNameID}
							on:click={() => core.customViewSelect(customView.id)}
							on:keyup={(e) => {
								if (e.key === 'Enter') {
									core.customViewSelect(customView.id);
								}
							}}
							role="button"
							tabindex={0}
						>
							<SvgIcon icon="document" size={12} />
							{#if customView.id === $AssetsManagementInterface.activeCustomView.editNameID}
								<div class="d-flex position-absolute ai-c gap-1" style="height:28px; width: 100px; left: 0; top: 0;">
									<input
										id={`cvname-${customView.id}`}
										type="text"
										bind:value={customView.name}
										use:focusOnMount={true}
										on:focus={(e) => {
											e.target.select();
										}}
										maxlength={15}
										on:blur={(e) => {
											const clickedRemoveBtn = e.relatedTarget?.id === 'cvRemoveBtn';
											if (!clickedRemoveBtn) {
												handleCustomViewRenameSave(customView);
												$AssetsManagementInterface.activeCustomView.editNameID = undefined;
											}
										}}
										on:keyup={(e) => {
											if (e.key === 'Enter') {
												handleCustomViewRenameSave(customView);
												$AssetsManagementInterface.activeCustomView.editNameID = undefined;
											}
										}}
										class="form-control px-1 t-6 py-1 lh-1 fs90"
										style="height:28px; width: 80px;"
									/>
									<Button id="cvRemoveBtn" icon="trash-o" kind="transparent" size="xxs" iconSize={11} onClick={(e) => core.deleteCustomView(customView.id)} />
								</div>
							{:else}
								<span class="t-6 fs80 lh-1 nowrap text-truncate">{customView.name}</span>
							{/if}
						</div>
					{/each}
				</div>
				<div class="ms-2">
					<Button icon="add-plus" data-tip="Add Custom View" kind="default" size="xxs" iconSize={11} onClick={() => core.newCustomView()} />
				</div>
				<div class="ms-auto ps-2">
					<Button icon="customize" text="Customize Grid" kind="default wire" size="xxs" iconSize={11} onClick={() => ($CustomizeGridInterface.open = true)} />
				</div>
			</div>
		{/if}

		<div class="position-relative d-flex flex-column flex-1 flex-grow-1 h-100 p-0" style="width:100%; height:calc(100% - 30px); min-width:calc(100% - 30px); min-height:calc(100% - 30px);">
			<div class="d-flex gap-1 mb-1 px-3 pt-2" style="width: calc(100% - {paneWidth}px);">
				<Search
					className="w25"
					size="sm"
					style="min-width:280px"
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

					{#if checkedRows.length}
						<div class="d-flex ai-c jc-c mx-auto">
							<Context kind="primary light" icon="edit-full" iconSize={14} round={false} size="xs" className="" items={$BulkOperationsInterface.bulkModes}
								><div slot="customButton" class="t-6 fs90">Bulk Actions</div></Context
							>
						</div>
					{/if}

					<Button
						id="filtersBtn"
						text="Filters"
						size="sm"
						kind={filters || $AssetsManagementInterface.search.activeFilters ? 'primary light' : 'white'}
						icon="outline/filter-plus"
						iconSize="sm"
						onClick={() => (filters = !filters)}
					/>
					{#if $permissions.NFTEdit}
						<Button
							text="Tags"
							tip="Edit Tags"
							kind={!editTags ? 'white' : 'primary light'}
							icon="tag"
							size="sm"
							iconSize="sm"
							onClick={() => {
								editTags = !editTags;
								enableSortable();
							}}
						/>
					{/if}
					<Button text="Save View" kind="default wire" size="sm" iconSize="sm" className="fs90" onClick={() => core.saveCustomView()} />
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
				<Filters bind:open={filters} {core} {paneWidth} />
			{/if}

			{#if $AssetsManagementInterface?.assets?.length}
				<div class="d-flex flex-row px-3 w100 jc-between">
					<span class="fs80 t-6 align-self-center mb-1">Found: {$AssetsManagementInterface?.assets?.length}</span>
					<span class="fs80 t-6 align-self-center mb-1 ms-1" class:invisible={!checkedRowsCount}>Selected: <span class="text-primary">{checkedRowsCount}</span></span>
				</div>
			{/if}

			{#if $AssetManagementLoading.loadingAssets}
				<div class="d-flex p-3">
					<ActivityLoader />
				</div>
			{:else if $AssetsManagementInterface.assets}
				<div class="d-flex flex-column flex-1 flex-grow-1 h-100 p-0" style="width: calc(100% - {paneWidth}px); height:100%;">
					<WorkersGrid bind:items={$AssetsManagementInterface.assets} bind:headerItems={$AssetsManagementInterface.headerItems} on:rowClick={(e) => handleRowClick(e.detail)} bind:activeRowAssetID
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
			{#if $CustomizeGridInterface.open}
				<CustomizePanel on:close={() => ($CustomizeGridInterface.open = false)} />
			{/if}
		</div>
	{:else}
		<div class="d-flex p-3">
			<ActivityLoader />
		</div>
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

{#if $AssetsManagementInterface.tags.edit}
	<!-- differentiateCloseClick
on:clickclose={() => alert('core.considerUnlocking()')} -->
	<Modal
		bind:open={$AssetsManagementInterface.tags.edit}
		contentClass="p0"
		title="Assign/Unassign Tags"
		width={650}
		kind="crystal"
		on:submit={() => core.assignTags($AssetsManagementInterface.isBulkOperation ? true : false)}
	>
		<div class="row g-3">
			<div class="col-12">
				{#if $AssetsManagementInterface.isBulkOperation}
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
						bind:availableTags={$AssetsManagementInterface.search.userTags[0].Tags}
						bind:assignedTags={$MinersInterface.miners.edit.bulkAssignedTags}
						tagsConstructor="text:tag,value:id,color:color,icon:icon,date:dueDate"
						search={false}
					/>
				{:else}
					<Tags
						className="p-4"
						bind:selectedTags={$AssetsManagementInterface.tags.asset.tags}
						bind:availableTags={$AssetsManagementInterface.search.userTags[0].Tags}
						tagsConstructor="text:tag,value:id,color:color,icon:icon,date:dueDate"
						search={false}
					/>
				{/if}
			</div>
		</div>
	</Modal>
{/if}

{#if editTags}
	<Modal
		bind:open={editTags}
		title="Edit Tags"
		keepOpen={false}
		message
		singleAction
		on:close={() => {
			if (editTagsInteracted) {
				core.loadAssets(true);
				editTagsInteracted = false;
			}
		}}
		kind="crystal"
		centerAlign={false}
		width={700}
	>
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
					editTagsInteracted = true;
				}}
			/>
		</div>
		<br />
		<div class="d-flex flex-column gap-1 ns" id="tags">
			{#each $AssetsManagementInterface.search.userTags[0].Tags as tag}
				<div data-id={tag.id} class="d-flex flex-row gap-1 ai-c">
					<span class="c-h p-2">
						<SvgIcon icon="bars" size={14} className="text-muted" />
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
					<span
						class="c-p p-2"
						role="button"
						tabindex="0"
						on:click={() => {
							core.deleteTag(tag);
							editTagsInteracted = true;
						}}
					>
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

{#if $AssetsManagementInterface.owner.edit}
	<Modal bind:open={$AssetsManagementInterface.owner.edit} title="Change Owner" kind="crystal" actionText="Change" width={500} validate on:submit={() => core.saveOwner()}>
		<div class="d-flex flex-column gap-2 flex-wrap">
			<Dropdown
				label="New Owner"
				required
				search
				placeholder="Select new owner"
				items={$AssetsManagementInterface.owner.listOfAllCustomers}
				itemsConstructor="text:tag,value:id,value2:parent"
				itemAddonSubText="tag2"
				bind:selectedValue={$AssetsManagementInterface.owner.nftID}
				bind:selectedValue2={$AssetsManagementInterface.owner.customerID}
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

<style>
	.customViewTab.active {
		background: none !important;
	}
	.customViewTab.editing {
		width: 100px !important;
	}
	.customViewTab.active:after {
		content: '';
		position: absolute;
		bottom: -5px;
		left: 0;
		width: 100%;
		height: 3px;
		border-radius: 2px;
		background-color: var(--text-color);
	}
</style>
