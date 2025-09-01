<script lang="ts">
	import { onDestroy, onMount } from 'svelte';

	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import Modal from '$lib/components/elements/Modal.svelte';
	import Input from '$lib/components/elements/Input.svelte';
	import Tags from '$lib/components/elements/Tags.svelte';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import Search from '$lib/components/elements/Search.svelte';
	import Link from '$lib/components/elements/Link.svelte';
	import Context from '$lib/components/elements/Context.svelte';
	import Note from '$lib/components/elements/Note.svelte';
	import ColorSelector from '$lib/components/elements/ColorSelector.svelte';
	import TextArea from '$lib/components/elements/TextArea.svelte';

	import { eBulkModes } from './services';
	import { permissions } from '$lib/services/utilities/permissions';
	import { device, focusOnMount } from '$lib/services/utilities/general';
	import { ActivityLoader } from '$lib/services/loaders';
	import type Sortable from 'sortablejs';
	import Storage from '$lib/services/utilities/storage';
	import { exportAssetsModal, BulkOperationsInterface, BulkUploadingAssets } from './services';
	import { AssetsManagementInterface, AssetsManagement, AssetDetailInterface, AssetDetails, AssetManagementLoading, CustomizeGridInterface, BulkUploadingAssetsClass } from './services';
	import WorkersGrid from './elements/WorkersGrid.svelte';
	import { route } from '$lib/services/utilities/stores';
	import AssetDetailsPanel from './elements/AssetDetailsPanel.svelte';
	import MobileNotAvailable from '$lib/components/MobileNotAvailable.svelte';
	import Filters from './elements/Filters.svelte';
	import CustomizePanel from './elements/CustomizePanel.svelte';
	import Progress from '$components/elements/Progress.svelte';

	let editTags = false;
	let filters = false;
	let newEmoji = '';
	let newTag = '';
	let newColor = '';
	let newDate = '';

	let exportAssetstType = 3;

	$: {
		$AssetsManagementInterface.checkedRows = $AssetsManagementInterface?.assets?.filter((i: iAccountNFTAsset) => i.checked) ?? [];
	}
	$: checkedRowsCount = $AssetsManagementInterface.checkedRows.length;
	$: paneWidth = 0;
	$: activeRowAssetID = 0;

	const storage = new Storage();
	let isMounted = false;
	let core = new AssetsManagement();
	let coreDetails = new AssetDetails();
	const _BulkUploadingAssetsClass = new BulkUploadingAssetsClass();

	onMount(async () => {
		$route.allowScroll = false;
		const init = await core.initialize();
		isMounted = true;
		if (init?.totalPages && init?.totalPages > 1) {
			await core.lazyLoadAdditionalAssets();
		}

		// $BulkOperationsInterface.bulkUpdateReport.open = true;
		// $BulkOperationsInterface.bulkUpdateReport.updatedAssets = [$AssetsManagementInterface.assets[0], $AssetsManagementInterface.assets[1]];
		// $BulkOperationsInterface.bulkUpdateReport.errors = [
		// 	{ ID: '1', Value: 'Error 1' },
		// 	{ ID: '2', Value: 'Error 2' },
		// 	{ ID: '3', Value: 'Error 3' },
		// 	{ ID: '4', Value: 'Error 4' },
		// 	{ ID: '5', Value: 'Error 5' },
		// 	{ ID: '6', Value: 'Error 6' },
		// 	{ ID: '7', Value: 'Error 7' },
		// 	{ ID: '8', Value: 'Error 8' },
		// 	{ ID: '9', Value: 'Error 9' },
		// 	{ ID: '10', Value: 'Error 10' }
		// ];
	});

	onDestroy(() => {
		$route.allowScroll = true;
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
			_sortable?.option('disabled', true);
			if (sortResults) {
			}
			sortResults = undefined;
		}
	};

	const handleRowClick = (index: number) => {
		activeRowAssetID = $AssetsManagementInterface.assets[index].id;
		coreDetails.openDetails(activeRowAssetID);
	};

	const handleCustomViewRenameSave = async (customView: CustomView) => {
		const currentName = core.selectedCustomViewName;
		if (currentName !== customView.name) {
			await core.saveCustomView(customView);
		}
	};

	const handleEditTags = async () => {
		await core.loadUserTags();
		editTags = !editTags;
	};
</script>

{#if $device.desktop}
	{#if isMounted}
		{#if $AssetsManagementInterface.customViews.length}
			<div class="d-flex gap-0 px-3 ns bg-frame bb-1 w100" style="z-index:2; margin-top: -3px; position: relative;">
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
					<Button icon="add-plus" data-tip="Add New Personal Custom View" kind="default" size="xxs" iconSize={11} onClick={() => core.newCustomView()} />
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
					apiPayload={{ ...$AssetsManagementInterface.search.apiParameters, mode: $AssetsManagementInterface.search.mode }}
					on:apiReponse={(detail) => core.handleAPIResponse(detail)}
					on:apiSearchStart={() => ($AssetManagementLoading.loadingAssets = true)}
				/>

				<div class="d-flex ms-auto gap-1 flex-1 jc-e ai-c">
					{#if $AssetsManagementInterface.checkedRows.length}
						<div class="d-flex ai-c jc-c ms-auto">
							<Context kind="primary light" icon="edit-full" iconSize={14} itemsIconSize={14} round={false} size="xs" className="" items={$BulkOperationsInterface.bulkModes}
								><div slot="customButton" class="t-6 d-flex ai-c jc-c gap-1"><SvgIcon icon="bars" size={11} /><span class="fs90 lh-1">Bulk Actions</span></div></Context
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
								handleEditTags();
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
				<div class="d-flex flex-row px-3 w100 jc-s gap-2">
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
					{#key $AssetsManagementInterface.csv?.uploadID}
						<input
							id="w_csvFile"
							type="file"
							class="dn-i"
							on:change={() => core.uploadCSV()}
							bind:files={$AssetsManagementInterface.csv.files}
							accept=".csv, application/vnd.openxmlformats-officedocument.spreadsheetml.sheet, application/vnd.ms-excel"
						/>
					{/key}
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

{#if $BulkOperationsInterface.bulkUpdateReport.open}
	<Modal bind:open={$BulkOperationsInterface.bulkUpdateReport.open} title="Bulk Update Report" kind="crystal" message width={700}>
		<div class="d-flex flex-row gap-4 w100 jc-c ai-c mb-4">
			<div class="d-flex flex-column gap-2 jc-c ai-c">
				<h4 class="t-6 m0 p0">{$BulkOperationsInterface.bulkUpdateReport.updatedAssets.length}</h4>
				<span class="fs80 text-muted t-5 lh-1">Updated Assets</span>
			</div>
			<div class="d-flex flex-column gap-2 jc-c ai-c">
				<h4 class="t-6 m0 p0">{$BulkOperationsInterface.bulkUpdateReport.errors.length}</h4>
				<span class="fs80 text-muted t-5 lh-1">Errors</span>
			</div>
		</div>
		<!-- <div class="d-flex flex-column gap-2">
			{#each $BulkOperationsInterface.bulkUpdateReport.errors as error}
				<Note title={error.ID} text={error.Value} kind="danger" titleClassName="text-capitalize" shortenMessage />
			{/each}
		</div> -->
		<div class="d-flex w100 bg-frame p-0 b-r ss b-1 w100" style="max-height: 60vh; overflow-y: auto;">
			<table class="w100 confirmTable fs90 tlf">
				<thead>
					<tr class="bg-blur sticky-container">
						<th style="width: 70px;">Status</th>
						<th style="width: 100px;">ID</th>
						<th>Assert</th>
					</tr>
				</thead>
				<tbody>
					{#each $BulkOperationsInterface.bulkUpdateReport.errors as error}
						<tr>
							<td class="ps-3"><SvgIcon icon="warning-red" size={14} /></td>
							<td class="t-6">{error.Value2}</td>
							<td class="t-5">{error.Value}</td>
						</tr>
					{/each}
					{#each $BulkOperationsInterface.bulkUpdateReport.updatedAssets as asset}
						<tr>
							<td class="ps-3"><SvgIcon icon="check-circle-green" size={14} /></td>
							<td class="t-6">{asset.id}</td>
							<td class="t-5">{asset.serialNumber} - {asset.name}</td>
						</tr>
					{/each}
				</tbody>
				<!-- <tr>
					<td class="text-neutral">Transaction</td>
					<td class="t-6">Stake - {$InvestmentsTransactionStore.investment.newInvestment.type}</td>
				</tr> -->
			</table>
		</div></Modal
	>
{/if}

{#if $AssetsManagementInterface.ui.csvImportReport?.open}
	<Modal bind:open={$AssetsManagementInterface.ui.csvImportReport.open} title="CSV Import Report" kind="crystal" message width={800}>
		{#if $AssetsManagementInterface.ui.csvImportReport.response}
			<div class="d-flex flex-column gap-3">
				<div class="d-flex flex-row gap-4 jc-c">
					<div class="d-flex flex-column gap-1 jc-c ai-c">
						<h3 class="t-6">{$AssetsManagementInterface.ui?.csvImportReport?.response?.totalEntries ?? 0}</h3>
						<span class="fs90">Total Entries</span>
					</div>
					<div class="d-flex flex-column gap-1 jc-c ai-c">
						<h3 class="t-6">{$AssetsManagementInterface.ui?.csvImportReport?.response?.skipped ?? 0}</h3>
						<span class="fs90">Skipped</span>
					</div>
					<div class="d-flex flex-column gap-1 jc-c ai-c">
						<h3 class="t-6">{$AssetsManagementInterface.ui?.csvImportReport?.response?.matchFound?.length ?? 0}</h3>
						<span class="fs90">Match Found</span>
					</div>
					<div class="d-flex flex-column gap-1 jc-c ai-c">
						<h3 class="t-6">{$AssetsManagementInterface.ui?.csvImportReport?.response?.matchNotFound?.length ?? 0}</h3>
						<span class="fs90">Match Not Found</span>
					</div>
				</div>

				{#if $AssetsManagementInterface.ui.csvImportReport.response?.errors?.length}
					<div class="d-flex flex-column gap-2 mt-3 mb-2">
						<div class="d-flex flex-row gap-2 ai-c mb-2">
							<SvgIcon icon="warning-red" size={18} />
							<h6 class="m-0 p-0">Failed Items</h6>
						</div>
						{#each $AssetsManagementInterface.ui.csvImportReport.response?.errors as error}
							<Note title={error.ID} text={error.Value} kind="danger" titleClassName="text-capitalize" shortenMessage />
						{/each}
					</div>
				{/if}

				{#if $AssetsManagementInterface.ui.csvImportReport.response?.matchFound?.length}
					<div class="d-flex flex-column">
						<div class="d-flex flex-row gap-2 ai-c mb-3">
							<SvgIcon icon="check-circle-green" size={18} />
							<h6 class="m-0 p-0">Updated Items</h6>
						</div>
						<table class="table-basic fs80 w100">
							<thead>
								<tr>
									<th class="w5">#</th>
									<th>Asset Address</th>
								</tr>
							</thead>
							<tbody>
								{#each $AssetsManagementInterface.ui.csvImportReport.response?.matchFound as match, index}
									<tr>
										<td class="fs80 text-muted">{index + 1}</td>
										<td>
											{match}
										</td>
									</tr>
								{/each}
							</tbody>
						</table>
					</div>
				{/if}
				{#if $AssetsManagementInterface.ui.csvImportReport.response?.matchNotFound?.length}
					<div class="d-flex flex-column">
						<div class="d-flex flex-row gap-2 ai-c mb-3">
							<SvgIcon icon="warning-black" className="text-warning" size={18} />
							<h6 class="m-0 p-0">Not Found Items</h6>
						</div>
						<table class="table-basic fs80 w100">
							<thead>
								<tr>
									<th class="w5">#</th>
									<th>Asset Address</th>
								</tr>
							</thead>
							<tbody>
								{#each $AssetsManagementInterface.ui.csvImportReport.response?.matchNotFound as match, index}
									<tr>
										<td class="fs80 text-muted">{index + 1}</td>
										<td>
											{match}
										</td>
									</tr>
								{/each}
							</tbody>
						</table>
					</div>
				{/if}
			</div>
		{/if}
	</Modal>
{/if}

{#if $AssetsManagementInterface.tags.edit}
	<Modal
		bind:open={$AssetsManagementInterface.tags.edit}
		contentClass="p0"
		title={$AssetsManagementInterface.tags.assets.length === 1 ? 'Assign/Unassign Tags' : $AssetsManagementInterface.tags.bulkAssignTagTab == eBulkModes.AssignTags ? 'Assign Tags' : 'Unassign Tags'}
		width={650}
		kind="crystal"
		on:submit={() => core.assignTags()}
	>
		<div class="row g-3">
			<div class="col-12">
				{#if $AssetsManagementInterface.tags.assets.length > 1}
					{#if $AssetsManagementInterface.search.userTags[0].Tags.length}
						{#if $AssetsManagementInterface.tags.bulkAssignTagTab === eBulkModes.AssignTags}
							<Tags
								className="p-4"
								assign={true}
								showSelectedTags={false}
								bind:assignedTags={$AssetsManagementInterface.tags.bulkSelectedTags}
								bind:availableTags={$AssetsManagementInterface.search.userTags[0].Tags}
								tagsConstructor="text:tag,value:id,color:color,icon:icon,date:dueDate"
								search={false}
							/>
						{:else if $AssetsManagementInterface.tags.bulkSelectedTags.length}
							<Tags
								assign={false}
								showSelectedTags={true}
								className="p-4"
								bind:unassignedTags={$AssetsManagementInterface.tags.bulkUnassignTags}
								bind:selectedTags={$AssetsManagementInterface.tags.bulkSelectedTags}
								bind:availableTags={$AssetsManagementInterface.search.userTags[0].Tags}
								tagsConstructor="text:tag,value:id,color:color,icon:icon,date:dueDate"
								search={false}
							/>
						{:else}
							<div class="d-flex flex-column gap-1 jc-c ai-c p-4">
								<span class="t-6">No tags available to unassign</span>
							</div>
						{/if}
					{:else}
						<div class="d-flex flex-column gap-1 jc-c ai-c p-4">
							<span class="t-6">No tags available</span>
							<Button
								text="Create New Tags"
								kind="default wire"
								size="sm"
								iconSize="sm"
								className="fs90"
								onClick={() => {
									$AssetsManagementInterface.tags.edit = false;
									handleEditTags();
								}}
							/>
						</div>
					{/if}
				{:else if $AssetsManagementInterface.tags.assets?.length}
					<Tags
						className="p-4"
						bind:selectedTags={$AssetsManagementInterface.tags.assets[0].tags}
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
				<Input
					data-tip={navigator.platform.toUpperCase().indexOf('MAC') >= 0 ? 'Key Shortcut: Ctrl + Cmd + Space' : 'Key Shortcut: WIN + .'}
					placeholder="Emoji..."
					className="w100"
					nativeAutocomplete={false}
					bind:value={newEmoji}
				/>
				<span class="fs70 p-a text-center AlignCenter" style="left:0; bottom:-20px;"> </span>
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
			{#if $AssetsManagementInterface.search.userTags[0].Tags.length}
				{#each $AssetsManagementInterface.search.userTags[0].Tags as tag}
					<div data-id={tag.id} class="d-flex flex-row gap-1 ai-c jc-c">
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
							class=" p-2 {tag.usedCount ? 'text-muted' : 'text-danger c-p'}"
							data-tip={tag.usedCount ? 'Tag is assigned to assets. Please unassign it first.' : 'Delete tag'}
							role="button"
							tabindex="0"
							on:click={() => {
								core.deleteTag(tag);
								editTagsInteracted = true;
							}}
							on:keyup={(e) => {
								if (e.key === 'Enter') {
									core.deleteTag(tag);
									editTagsInteracted = true;
								}
							}}
						>
							<SvgIcon icon="trash-o" size={16} />
						</span>
						<!-- <span class="btn btn-default" on:click={() => core.deleteTag(tag)}><SvgIcon icon="trash-o" size={18} className="text-danger m0 p0" /></span> -->
					</div>
				{/each}
			{:else}
				<div class="d-flex flex-column gap-1 jc-c ai-c">
					<span class="t-6">No tags found</span>
				</div>
			{/if}
		</div>
	</Modal>
{/if}

{#if $AssetsManagementInterface.asana.open && $AssetsManagementInterface.asana.data && $AssetsManagementInterface.asana.data.length}
	<Modal
		bind:open={$AssetsManagementInterface.asana.open}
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
				items={$AssetsManagementInterface.asana.projects}
				itemsConstructor="text:name,value:id"
				search
				allowInitialRun
				className={$AssetsManagementInterface.asana.fields && $AssetsManagementInterface.asana.fields.length ? 'mb-4' : ''}
				bind:selectedValue={$AssetsManagementInterface.asana.apiParameters.projectID}
				on:select={() => core.prepareAsanaProject($AssetsManagementInterface.asana.apiParameters.projectID)}
			/>
			{#if $AssetsManagementInterface.asana.apiParameters.projectID !== undefined}
				<Dropdown
					required
					placeholder="Assignee"
					search
					items={$AssetsManagementInterface.asana.projectUsers}
					itemsConstructor="text:name,value:id"
					bind:selectedValue={$AssetsManagementInterface.asana.apiParameters.userID}
				/>
				<Input type="date" required placeholder="Due date" bind:value={$AssetsManagementInterface.asana.apiParameters.dueDate} />
				{#if $AssetsManagementInterface.asana.fields && $AssetsManagementInterface.asana.fields.length}
					{#each $AssetsManagementInterface.asana.fields as field}
						<Dropdown required={field.Required} search items={field.Choices} placeholder={field.Name} itemsConstructor="text:name,value:id" bind:selectedValue={field['_selectedValue']} />
					{/each}

					<Input required placeholder="Title" bind:value={$AssetsManagementInterface.asana.apiParameters.title} />
					<TextArea placeholder="Description" height={120} bind:value={$AssetsManagementInterface.asana.apiParameters.description} />
				{/if}
			{/if}
		</div>
	</Modal>
{/if}

{#if $exportAssetsModal}
	<Modal
		bind:open={$exportAssetsModal}
		title="Assets Export"
		kind="crystal"
		actionText="Download"
		disabledAction={checkedRowsCount === 0}
		width={400}
		on:submit={() => core.exportAssets(exportAssetstType)}
	>
		<div class="d-flex flex-column gap-2 flex-wrap">
			<span class="t-6">
				{#if checkedRowsCount}
					Export {checkedRowsCount} selected assets
				{:else}
					No assets selected to export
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

{#if $BulkUploadingAssets.loading}
	<Modal bind:open={$BulkUploadingAssets.loading} title="Bulk Updating Assets" kind="message" actionText="Cancel" width={500} on:close={() => _BulkUploadingAssetsClass.cancelBulkUpload()}>
		<div class="d-flex flex-row gap-2 ai-c jc-c">
			<SvgIcon icon="nopack/animated-loader" size={20} className="text-muted" />
			<span class="t-6">Updating assets in progress</span>
		</div>
		<div class="d-flex flex-row gap-2 ai-c jc-c mt-3">
			<div class="w50 mW100 bg-default p-2 br-100">
				<Progress progress={$BulkUploadingAssets.current} />
			</div>
		</div>
	</Modal>
{/if}

{#if $BulkOperationsInterface.open}
	{#if $BulkOperationsInterface.bulkMode === eBulkModes.ChangePackage}
		<Modal
			bind:open={$BulkOperationsInterface.open}
			title="Change Package"
			kind="crystal"
			actionText="Change"
			width={500}
			validate
			on:submit={() => core.bulkOperationSubmit($BulkOperationsInterface.bulkMode)}
		>
			<div class="d-flex flex-column gap-2 flex-wrap">
				<Dropdown
					search
					label="New Package"
					placeholder="Select new package"
					required
					items={$AssetsManagementInterface?.search?.tags?.find((i) => i.Name === 'Packages')?.Tags ?? []}
					itemsConstructor="text:tag,value:id"
					bind:selectedValue={$BulkOperationsInterface.bulk_changePackage_nftID}
				/>
			</div>
		</Modal>
	{/if}
{/if}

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

	.confirmTable tr td {
		padding: 10px 10px;
	}
	.confirmTable tr th {
		padding: 10px 10px;
		font-weight: 500;
		font-size: 0.7rem;
		border-bottom: 2px solid var(--border-color);
		z-index: 2;
	}
	.confirmTable tr:not(:last-child) td {
		border-bottom: 1px solid var(--border-color);
	}
	.confirmTable tr td:first-child {
		max-width: 150px;
		width: 150px;
		font-weight: 500;
		font-size: 0.7rem;
	}
</style>
