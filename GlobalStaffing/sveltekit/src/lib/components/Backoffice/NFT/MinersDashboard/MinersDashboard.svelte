<script lang="ts">
	import { onDestroy, onMount } from 'svelte';

	import VirtualList from '$lib/components/elements/VirtualList.svelte';
	import Search from '$lib/components/elements/Search.svelte';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import Label from '$lib/components/elements/Label.svelte';
	import Checkbox from '$lib/components/elements/Checkbox.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import HoverMenu from '$lib/components/elements/HoverMenu.svelte';
	import Tabs from '$lib/components/elements/Tabs.svelte';
	import ColorSelector from '$lib/components/elements/ColorSelector.svelte';
	import TextArea from '$lib/components/elements/TextArea.svelte';
	import Link from '$lib/components/elements/Link.svelte';
	import Context from '$lib/components/elements/Context.svelte';
	import Modal from '$lib/components/elements/Modal.svelte';
	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';
	import Tags from '$lib/components/elements/Tags.svelte';
	import MutliSelect from '$lib/components/elements/MutliSelect.svelte';
	import ImageGallery from '$lib/components/elements/ImageGallery.svelte';
	import Dropzone from '$lib/components/elements/Dropzone.svelte';
	import CheckboxBasic from '$lib/components/elements/CheckboxBasic.svelte';
	import Input from '$lib/components/elements/Input.svelte';
	import Charts from '$lib/components/elements/Charts.svelte';
	import Grid from '$lib/components/elements/DataGrid/Grid.svelte';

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

	const core = new Miners();
	let data = new Data();

	$: assets = $Assets as iAccountNFTAsset[];

	let editTags = false;
	let filters = false;
	let newEmoji = '';
	let newTag = '';
	let newColor = '';
	let newDate = '';
	let tippyIntance: DelegateInstance<Props>[] = [];
	let mounted = false;
	let exportAssetsModal = false;
	let exportAssetstType = 3;
	let checkedRows: iAccountNFTAsset[];

	$: {
		checkedRows = $MinersInterface.ui.checkedRows.filter((i: iAccountNFTAsset) => i.checked);
	}
	$: checkedRowsCount = checkedRows.length;

	$: userTableItemsVisibility = {
		output: true,
		address: true,
		internal: true,
		current: true,
		average: true,
		uptime: true,
		PSU: false,
		power: false,
		serial: false,
		IP: false,
		mac: false,
		status: true,
		tasks: true
	};

	const storage = new Storage();

	onMount(async () => {
		await core.getURL();
		let assets = await core.initialLoadAssets();

		tippyIntance = delegate('body', {
			target: '[data-t]',
			content: (reference: any) => {
				return reference.getAttribute('data-t');
			},
			theme: 'translucent',
			animation: false,
			interactive: false,
			allowHTML: true,
			appendTo: document.body
		});

		if (storage.getCookie('userTableItemsVisibility')) {
			userTableItemsVisibility = JSON.parse(storage.getCookie('userTableItemsVisibility'));
		}

		mounted = true;
	});

	onDestroy(() => {
		if (tippyIntance.length > 0) {
			tippyIntance[0].destroy();
		}
	});

	let tagUpdateTmr: NodeJS.Timeout;
	const handleTagUpdate = async (tag: iAccountNFTAssetTag) => {
		clearTimeout(tagUpdateTmr);
		tagUpdateTmr = setTimeout(() => {
			core.updateTag(tag);
		}, 300);
	};

	const handleDetailsClick = async (event: UI.mouseEventH, i: number, id: number) => {
		if (!event) return;
		let target = event.target;
		if ((target as Element).classList.contains('bbCB_b') || (target as Element).closest('.bbCB_b')) return;
		await core.showDetails(i, id);
	};

	let start: number, end: number, _sortable: Sortable, sortResults: any;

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

	let lastClickedCheckbox: number | undefined = undefined;
	let shiftIsHeld = false;
	const handleRowCheckboxClicks = (index: number, checked: boolean) => {
		console.log('click');
		if (shiftIsHeld && lastClickedCheckbox !== undefined) {
			let extractRanged: iAccountNFTAsset[] = [];
			if (lastClickedCheckbox < index) {
				extractRanged = $MinersInterface.ui.checkedRows.slice(lastClickedCheckbox, index + 1);
			} else {
				extractRanged = $MinersInterface.ui.checkedRows.slice(index, lastClickedCheckbox + 1);
			}
			if (extractRanged.length) {
				for (let rA of extractRanged) {
					if (checked) {
						rA.checked = true;
					} else {
						rA.checked = false;
					}
				}
			}
			console.log(extractRanged);
			core.reinitCheckedRows();
		}
		lastClickedCheckbox = index;
	};

	const handleKeydown = (event: UI.keyboardEventW) => {
		if (event.key === 'Shift') {
			shiftIsHeld = true;
		} else {
			shiftIsHeld = false;
		}
	};
	const handleKeyup = (event: UI.keyboardEventW) => {
		if (event.key === 'Shift') {
			shiftIsHeld = false;
		}
	};

	const handleClick = (event: UI.mouseEventH, index: number, id: number) => {
		handleDetailsClick(event, index, id);
	};

	const handleSpanKeyUp = (e: UI.keyboardEventH, deleteTag: (tag: iAccountNFTAssetTag) => void, tag: iAccountNFTAssetTag) => {
		runA11yKeyup(e, deleteTag, tag);
	};

	const getFilteredTagsByDueDate = (item: iAccountNFTAsset) => {
		return item.tags.filter((i: iAccountNFTAssetTag) => i.dueDate && !i.dueDate.startsWith('000'));
	};

	const getFilteredTagsByIcon = (item: iAccountNFTAsset) => {
		return item.tags.filter((i: iAccountNFTAssetTag) => i.icon);
	};

	const getFilteredTagsByColor = (item: iAccountNFTAsset) => {
		return item.tags.filter((i: iAccountNFTAssetTag) => i.color);
	};

	const handleUserTableItemsVisibility = () => {
		storage.setCookie('userTableItemsVisibility', JSON.stringify(userTableItemsVisibility), 365);
	};
</script>

{#if mounted}
	<div class="d-flex jc-e mb-3 gap-2">
		{#if checkedRowsCount > 0}
			<Button text="Download" size="lg" className="btn-glow btn-w2" onClick={() => (exportAssetsModal = true)} />
		{/if}
		{#if $permissions.NFTEdit}
			<label id="w_csvFilelbl" for="w_csvFile">
				<!-- <span class="btn btn-lg btn-primary btn-glow btn-w2">Upload CSV</span> -->
				<input
					id="w_csvFile"
					type="file"
					class="dn-i"
					on:change={() => core.uploadCSV()}
					bind:files={$MinersInterface.csv.files}
					accept=".csv, application/vnd.openxmlformats-officedocument.spreadsheetml.sheet, application/vnd.ms-excel"
				/>
			</label>
		{/if}
	</div>
	<div class="d-flex gap-1 mb-2">
		<Search
			className="w35"
			searchCategories={$MinersInterface.search.categories}
			bind:searchString={$MinersInterface.search.apiParameters.searchPhrase}
			bind:selectedCategory={$MinersInterface.search.apiParameters.searchType}
			api="getNFTAsset"
			apiPayload={$MinersInterface.search.apiParameters}
			on:apiReponse={(detail) => core.handleAPIResponse(detail)}
		/>

		<div class="d-flex ms-auto gap-1 flex-1 jc-e ai-c">
			{#if checkedRowsCount}
				<div class="d-flex me-2">
					{#if $permissions.NFTEdit}
						<Button
							icon={checkedRows.length && checkedRows[0].lock.LockBy ? 'unlock-alt' : 'lock'}
							data-tip={checkedRows.length && checkedRows[0].lock.LockBy ? 'Unlock' : 'Lock'}
							kind="transparent"
							className={checkedRows.length && checkedRows[0].lock.LockBy ? 'text-success' : 'text-danger'}
							onClick={() => core.lockAsset()}
						/>
						<Button icon="edit-full" kind="transparent" data-tip="Edit" onClick={() => core.editMinerBulk()} />
						<Button icon="tag" kind="transparent" data-tip="Assign/Unassign Tags" onClick={() => core.editMinerTagsBulk()} />
						<Button icon="payees" kind="transparent" data-tip="Change Owner" onClick={() => core.changeOwner()} />
					{/if}
					<Button icon="nopack/asana" kind="transparent" data-tip="Assign Asana Task" onClick={() => core.viewAsana()} />
					<Button icon="equalizer" kind="transparent" data-tip="Stats" onClick={() => core.showStats()} />
				</div>
			{/if}

			<Button text="Filters" size="sm" kind={filters ? 'primary' : 'default'} icon="filter" iconSize="sm" onClick={() => (filters = !filters)} />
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
			<Dropdown
				className="wfc ms-2"
				size="sm"
				items={[
					{ text: 50, value: 50 },
					{ text: 100, value: 100 },
					{ text: 300, value: 300 },
					{ text: 1000, value: 1000 },
					{ text: 10000, value: 10000 }
				]}
				bind:selectedValue={$MinersInterface.search.apiParameters.itemPerPage}
				on:select={() => core.loadAssets()}
			/>

			<!-- <Button icon="minimize" kind="default" iconSize={24} onClick={() => (compactView = !compactView)} /> -->
		</div>
	</div>

	{#if filters}
		<div class="d-flex gap-3 mt-4 mb-3 flex-column" in:fly={{ y: -50, duration: 150, opacity: 0 }}>
			{#if $MinersInterface.search.userTags[0].Tags.length}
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
								bind:selectedValue={$MinersInterface.search.apiParameters.logicalOperator}
							/>
						</div>
					</div>
					<div class="d-flex flex-row gap-1 flex-wrap bg-white b-r p-3 shadow-ticket">
						{#each $MinersInterface.search.userTags[0].Tags as tag}
							<Checkbox pill size="xs" name="userTags" bind:group={$MinersInterface.search.apiParameters.tagIDs} value={tag.id} on:checked={() => core.loadAssets()}>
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
				{#each $MinersInterface.search.tags as tag, i}
					<div class="col-12 col-lg-3">
						<MutliSelect
							search
							label={tag.Name}
							items={tag.Tags}
							config={{ itemTextKey: 'tag', itemValueKey: 'id' }}
							bind:selectedArray={$MinersInterface.search.apiParameters[tag.Name.toLowerCase()]}
							on:select={() => core.loadAssets(false, 1000)}
						/>
					</div>
				{/each}

				<!-- <div class="col-12 col-lg-3">
					<MutliSelect
						search
						label="Brands"
						items={$MinersInterface.search.tags[0].Tags}
						config={{ itemTextKey: 'tag', itemValueKey: 'id' }}
						bind:selectedArray={$MinersInterface.search.apiParameters.brands}
						on:select={() => core.loadAssets(false, 1000)}
					/>
				</div>
				<div class="col-12 col-lg-3">
					<MutliSelect
						search
						label="Models"
						items={$MinersInterface.search.tags[1].Tags}
						config={{ itemTextKey: 'tag', itemValueKey: 'id' }}
						bind:selectedArray={$MinersInterface.search.apiParameters.models}
						on:select={() => core.loadAssets(false, 1000)}
					/>
				</div>
				<div class="col-12 col-lg-3">
					<MutliSelect
						search
						label="Locations"
						items={$MinersInterface.search.tags[2].Tags}
						config={{ itemTextKey: 'tag', itemValueKey: 'id' }}
						bind:selectedArray={$MinersInterface.search.apiParameters.locations}
						on:select={() => core.loadAssets(false, 1000)}
					/>
				</div>

				<div class="col-12 col-lg-3">
					<MutliSelect
						search
						label="Clients"
						items={$MinersInterface.search.tags[3].Tags}
						config={{ itemTextKey: 'tag', itemValueKey: 'id' }}
						bind:selectedArray={$MinersInterface.search.apiParameters.clients}
						on:select={() => core.loadAssets(false, 1000)}
					/>
				</div>

				<div class="col-12 col-lg-3">
					<MutliSelect
						search
						label="Clients"
						items={$MinersInterface.search.tags[3].Tags}
						config={{ itemTextKey: 'tag', itemValueKey: 'id' }}
						bind:selectedArray={$MinersInterface.search.apiParameters.clients}
						on:select={() => core.loadAssets(false, 1000)}
					/>
				</div> -->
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
						bind:selectedArray={$MinersInterface.search.apiParameters.activeStatus}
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
						bind:selectedArray={$MinersInterface.search.apiParameters.lockState}
						on:select={() => core.loadAssets(false, 1000)}
					/>
				</div>
				<div class="col-12 col-lg-3">
					<Dropdown
						label="Tasks"
						bind:selectedValue={$MinersInterface.search.apiParameters.taskState}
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

	<div class="d-flex flex-row">
		<span class="fs80 t-6 align-self-center mb-1">Found: {assets.length}</span>
		<span class="fs80 t-6 align-self-center mb-1 ms-1" class:invisible={!checkedRowsCount}>Selected: {checkedRowsCount}</span>

		<div class="ms-auto d-flex gap-1">
			<Button text="Clear Filters" icon="trash-o" iconSize={9} size={10} kind="default round" className="fs80 px-2" onClick={() => core.clearFilters()} />
			<HoverMenu title="Customize Workers Grid" click items={[]}>
				<svelte:fragment slot="trigger">
					<Button text="Customize" icon="table" iconSize={10} size={10} kind="default round" className="fs80 px-2" />
				</svelte:fragment>
				<svelte:fragment slot="menu">
					{#each Object.keys(userTableItemsVisibility) as column, i}
						<Checkbox text={column} bind:checked={userTableItemsVisibility[column]} size="sm" className="text-capitalize" on:change={handleUserTableItemsVisibility} />
					{/each}
				</svelte:fragment>
			</HoverMenu>
		</div>
	</div>

	{#if assets.length > 0}
		<Grid
			id="workersGrid"
			kind="minimal"
			compact
			dynamicHeaders={[
				{ text: '', component: 'CheckboxBasic', class: 'w2 minW1' },
				{ text: '', class: 'w1 minW1' },
				{ text: 'Name', class: 'w15', id: '1' },
				{ text: '', class: 'w10 text-center' },
				{ text: 'Output', class: 'w5 nowrap text-center', id: '2', visible: userTableItemsVisibility.output },
				{ text: 'Address', class: '', id: '3', visible: userTableItemsVisibility.address },
				{ text: 'Internal', class: 'w15', id: '5', visible: userTableItemsVisibility.internal },
				{ text: 'Current', class: 'w5 nowrap text-center', id: '6', visible: userTableItemsVisibility.current },
				{ text: 'Average', class: 'w5 nowrap text-center', id: '7', visible: userTableItemsVisibility.average },
				{ text: 'Uptime', class: 'w5 nowrap text-center', id: '8', visible: userTableItemsVisibility.uptime },
				{ text: 'PSU', class: 'w5 nowrap text-center', id: '9', visible: userTableItemsVisibility.PSU },
				{ text: 'Power', class: 'w5 nowrap text-center', id: '10', visible: userTableItemsVisibility.power },
				{ text: 'Serial', class: 'w5 nowrap text-center', id: '11', visible: userTableItemsVisibility.serial },
				{ text: 'IP', class: 'w5 nowrap text-center', id: '12', visible: userTableItemsVisibility.IP },
				{ text: 'Mac', class: 'w5 nowrap text-center', id: '13', visible: userTableItemsVisibility.mac },
				{ text: 'Status', class: 'w3', visible: userTableItemsVisibility.status },
				{ text: '', class: 'w0', visible: userTableItemsVisibility.tasks }
			]}
			sortable
			bind:sortingID={$MinersInterface.search.apiParameters.sortColumn}
			bind:sortDecending={$MinersInterface.search.apiParameters.sortDecending}
			on:sorted={() => core.loadAssets()}
			on:check={() => {
				core.checkAllRows(true);
				lastClickedCheckbox = undefined;
			}}
			on:uncheck={() => {
				core.checkAllRows(false);
				lastClickedCheckbox = undefined;
			}}
		>
			<VirtualList
				itemClass="ffff"
				activeItemClass="ffff2"
				className="g-r c-p"
				topElementClass="g-r"
				bottomElementClass="g-r"
				items={assets}
				let:item
				let:index
				on:refresh={() => core.handleActiveRowWidth()}
			>
				<div
					role="button"
					tabindex="0"
					class="ffff g-r c-p"
					on:click={(event) => handleClick(event, index, item.id)}
					on:keyup={(event) => (event.key === 'Enter' ? handleClick(event, index, item.id) : null)}
					class:active={item.ui_active}
				>
					<div class="g-c wrkr_cb align-vm">
						<CheckboxBasic
							bind:checked={$MinersInterface.ui.checkedRows[index]['checked']}
							on:check={() => handleRowCheckboxClicks(index, true)}
							on:uncheck={() => handleRowCheckboxClicks(index, false)}
							size={18}
						/>
					</div>
					<div class="g-c align-vm" data-tip={item.lock.LockBy ? 'Locked by: ' + item.lock.LockBy.Value : undefined}>
						<SvgIcon className={item.lock.LockBy ? 'text-warning' : 'text-muted-light opacity-25'} icon={item.lock.LockBy ? 'lock' : 'unlock-alt'} size={14} />
					</div>
					<div class="g-c align-vm nowrap">
						<span class="db fs90">
							{item.brand ? item.brand + ' ' : ''}
							{item.name}
						</span>
						{#each item.tags as tag}
							<span class="dn-i">{tag.tag}</span>
						{/each}
					</div>
					<div class="g-c align-vm fs90 text-center nowrap">
						<div class="d-flex ai-c">
							{#each getFilteredTagsByDueDate(item) as tag, i}
								{#if i == 0}
									<div class="d-flex flex-row flex-wrap">
										<SvgIcon icon="time" size={14} data-tip={FormatString.Date(tag.dueDate)} />
									</div>
								{/if}
							{/each}
							<div class="d-flex flex-row flex-wrap me-1">
								{#each getFilteredTagsByIcon(item) as tag, i}
									{#if i < 3}
										<span>{tag.icon}</span>
									{/if}
								{/each}
							</div>

							<div class="d-flex flex-row flex-wrap gap-xxs" style="max-width:40px;">
								{#each getFilteredTagsByColor(item) as tag, i}
									<span class="db br-100" style="width:6px; height:6px; background:{tag.color}" />
								{/each}
							</div>
						</div>
					</div>
					{#if userTableItemsVisibility.output}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.OutputTH}
							<span class="fs70">{item._HashratePresentation}H</span>
						</div>
					{/if}
					{#if userTableItemsVisibility.address}
						<!-- <div class="g-c align-vm fs90"><QuickEditInline>{item.address}</QuickEditInline></div> -->
						<div class="g-c align-vm fs90">{item.address}</div>
					{/if}
					{#if userTableItemsVisibility.internal}
						<div class="g-c fs80 align-vm">{item.internalName}</div>
					{/if}
					{#if userTableItemsVisibility.current}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.currentHashrate}
							<span class="fs70">{item._HashratePresentation}H</span>
						</div>
					{/if}
					{#if userTableItemsVisibility.average}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.avgHashrate}
							<span class="fs70">{item._HashratePresentation}H</span>
						</div>
					{/if}
					{#if userTableItemsVisibility.uptime}
						<div class="g-c align-vm fs80 text-center nowrap {item.upTimeMinutes < 0 ? 'bg-danger-light' : ''}" style="letter-spacing: -0.15px;">{item.upTime}</div>
					{/if}

					{#if userTableItemsVisibility.PSU}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.psuSerialNumber}
						</div>
					{/if}

					{#if userTableItemsVisibility.power}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.power}
						</div>
					{/if}

					{#if userTableItemsVisibility.serial}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.serialNumber}
						</div>
					{/if}

					{#if userTableItemsVisibility.IP}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.ipAddress}
						</div>
					{/if}

					{#if userTableItemsVisibility.mac}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.macAddress}
						</div>
					{/if}

					{#if userTableItemsVisibility.status}
						<div class="g-c align-vm text-center">
							<div class="d-flex gap-1 flex-row ai-c jc-c">
								{#if item.activeStatus == 0}
									--
								{:else if item.activeStatus == 1}
									<SvgIcon size={16} icon="check-circle-green" data-tip="Machine is running" />
								{:else if item.activeStatus == 2}
									<SvgIcon size={16} icon="warning-black" className="text-warning" data-tip="Machine is running partially" />
								{:else if item.activeStatus == 3}
									<SvgIcon size={16} icon="warning-black" className="text-warning" data-tip="Machine is running - interruption detected" />
								{:else}
									<SvgIcon size={16} icon="warning-red" data-tip="Machine is down" />
								{/if}
							</div>
						</div>
					{/if}
					{#if userTableItemsVisibility.tasks}
						<div class="g-c align-vm text-center">
							<div class="d-flex flex-row ai-c jc-c">
								{#if item.tasksCount != undefined && item.tasksCount > 0}
									<SvgIcon icon="screwdriver" size={14} data-tip="Asana Task Assigned" />
								{/if}
							</div>
						</div>
					{/if}
				</div>
				{#if item.ui_active}
					<div in:fly={{ y: -20, duration: 100, opacity: 0 }} class="ffff2 g-r p-r no-shadow g-r-active-temp" style="">
						<div class="" style="max-width:0px; overflow:visible;">
							<div class="g-r-active-temp-content px-4 py-2 bg-whitesmoke">
								<div class="d-flex flex-row mb-3">
									{#if $permissions.NFTEdit}
										<Button
											icon={!item.lock.LockBy ? 'lock' : 'unlock-alt'}
											size="xs"
											kind="transparent"
											className={!item.lock.LockBy ? 'text-danger' : 'text-success'}
											data-tip={!item.lock.LockBy ? 'Lock Worker' : 'Unlock Worker'}
											onClick={() => core.lockAsset(item.id)}
										/>
										<Button icon="edit-full" kind="transparent" data-tip="Edit Worker" size="xs" onClick={() => core.editMiner(item)} />
										<Button icon="tag" size="xs" kind="transparent" data-tip="Assign Tags" onClick={() => core.editMinerTags(item)} />
										<Button icon="payees" size="xs" kind="transparent" data-tip="Change Owner" onClick={() => core.changeOwner(item)} />
									{/if}
									<Button icon="nopack/asana" size="xs" kind="transparent" data-tip="Assign Asana Task" onClick={() => core.viewAsana(item)} />

									<div class="d-flex ms-auto">
										<Button icon="equalizer" size="xs" kind="transparent" data-tip="Stats" onClick={() => core.showStats(item)} />
										<Button icon="log" size="xs" kind="transparent" data-tip="History" onClick={() => core.showHistory(item)} />
										{#if item._poolURLsContext?.length}
											<Context size="xs" kind="transparent" items={item._poolURLsContext} />
											<!-- <Button text="Pool" size="sm" kind="default" className="px-2 round" data-tip="Pool" onClick={() => window.open(item.poolURL, '_blank')} /> -->
										{/if}
									</div>
								</div>
								<div class="d-flex flex-row gap-4 fs90 mb-2 bg-white p-3 shadow-ticket b-r">
									{#if item.lock.LockBy}
										<div class="d-flex flex-column">
											<Label text="Locks" className="fs70 mb-2" />
											<span class="fs80">{item.lock.LockBy.Value}</span>
											<span class="fs80">{FormatString.Date(item.lock.LockDate)}</span>
										</div>
									{/if}
									<div class="d-flex flex-column minW10">
										<Label text="Ownership" className="fs70 mb-2" />
										{#each item.owners as owner}
											<span class="lh-1 mb-1 db">
												{owner.customerName} ({owner.ownershipPercent}%)
											</span>
											<span class="lh-1 mb-1 db fs80">
												<span class="text-muted-light">NFT:</span>
												{owner.nftName} - {FormatString.Date(owner.nftDate)}
											</span>
										{/each}
									</div>
									<div class="d-flex flex-column flex-1 fs90">
										<Label text="Details" className="fs70 mb-2" />
										<div class="d-flex flex-row gap-4">
											<div>
												<span class="db lh-1 mb-1 nowrap">
													<span class="text-muted">Power:</span>
													{item.power}
												</span>
											</div>
											<div>
												<span class="db lh-1 mb-1 nowrap">
													<span class="text-muted">PSU:</span>
													{item.psuSerialNumber}
												</span>
												<span class="db lh-1 mb-1 nowrap">
													<span class="text-muted">S/N:</span>
													{item.serialNumber}
												</span>
											</div>
											<div>
												{#if item.ipAddress}
													<span class="db lh-1 mb-1 nowrap">
														<span class="text-muted">IP:</span>
														{item.ipAddress}
													</span>
												{/if}
												{#if item.macAddress}
													<span class="db lh-1 nowrap">
														<span class="text-muted">MAC:</span>
														{item.macAddress}
													</span>
												{/if}
											</div>
											{#if item.description}
												<div>
													<span class="db lh-1 mb-1 d-flex flex-row gap-1">
														<span class="text-muted">Description:</span>
														{item.description}
													</span>
												</div>
											{/if}
										</div>
									</div>
								</div>
								<div class="d-flex flex-row gap-1 mt-2">
									{#if $Assets[index].tags && $Assets[index].tags.length}
										<span class="text-muted t-6 fs80 align-self-center">Tags:</span>
										<Tags
											bind:selectedTags={$Assets[index].tags}
											bind:availableTags={$MinersInterface.search.userTags[0].Tags}
											className="zoom-09"
											size="xs"
											tagsConstructor="text:tag,value:id,color:color,icon:icon,date:dueDate"
											search={false}
											remove={false}
											assign={false}
										/>
									{/if}
								</div>
							</div>
						</div>
					</div>
				{/if}
			</VirtualList>
		</Grid>
	{:else}
		<div class="d-flex flex-column gap-1 bg-white shadow_s b-r p-3 ai-c jc-c text-center fs90">
			<span class=" t-6">No workers found</span>
			<Link className="t-4" onClick={() => core.clearFilters()} class="ms-2">Clear Filters</Link>
		</div>
	{/if}
{:else}
	<ActivityLoader />
{/if}

{#if $MinersInterface.miners.edit && $MinersInterface.miners.edit.edit && ($MinersInterface.miners.edit.data || $MinersInterface.miners.edit.bulk)}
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
{/if}

{#if $MinersInterface.miners.edit && $MinersInterface.miners.edit.editTags && $MinersInterface.miners.edit.data}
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
{/if}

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
			{#each $MinersInterface.search.userTags[0].Tags as tag}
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
					<span class="c-p p-2" role="button" tabindex="0" on:keyup={(event) => handleSpanKeyUp(event, core.deleteTag, tag)} on:click={() => core.deleteTag(tag)}>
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

{#if exportAssetsModal}
	<Modal bind:open={exportAssetsModal} title="Assets Export" kind="crystal" actionText="Download" width={400} on:submit={() => core.exportAssets(exportAssetstType)}>
		<div class="d-flex flex-column gap-2 flex-wrap">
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

{#if $MinersInterface.miners.stats.open}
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
{/if}

<svelte:window on:resize={() => core.handleActiveRowWidth()} on:keydown={(e) => handleKeydown(e)} on:keyup={(e) => handleKeyup(e)} />

<style>
	.ffff.active > .g-c {
		background: var(--bg-whitesmoke);
	}
</style>
