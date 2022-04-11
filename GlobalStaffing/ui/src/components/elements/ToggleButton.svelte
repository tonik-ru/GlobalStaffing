<!--
  BBA ToggleButton
  Developer: Nejc Fleimisch Bezlaj
  Example of use:
    
-->
<script lang="ts">
	import { createEventDispatcher, onMount } from 'svelte';
	import { SvgIcon, Label, Button } from '../../services/elements';
	import { device } from '../../services/utilities/general';
	import { fly } from 'svelte/transition';
	import { circOut } from 'svelte/easing';

	export let items: any = []; // text, value, onClick
	export let required = false;
	export let disabled = false;
	export let selectedValue = undefined;
	export let className = '';
	export let buttonClass = '';
	export let size = ''; //sm
	export let componentClass = '';
	export let spread = false;
	export let label = '';
	export let itemsConstructor = '';
	export let pill = undefined;
	export let nav = undefined;
	export let ticket = undefined;
	export let preselectItem: boolean | number = nav ? true : false;
	export let coins = false;
	export let iconPosition: string = nav ? 'left' : ''; //left
	export let iconSize: number = nav ? 18 : 22;
	export let hideIcons: boolean = false;
	export let maxShowItems: number = undefined;
	export let moreItemsText: string = 'Show More';
	export let lessItemsText: string = 'Show Less';

	/* addon on items constructor */
	export let itemAddonText = ''; //similar to itemsConstructor, set key name for text
	export let itemAddonTextClass = '';
	export let itemAddonSubText = ''; //similar to itemsConstructor, set key name for text
	export let itemAddonSubTextClass = '';
	export let addonTitle = ''; //similar to itemsConstructor, set key name for title/subtitle
	export let addonTitleClass = '';
	export let addonParentClass = ''; // set class name for

	let showingAllItems = false;

	let itemTextKey = 'text';
	let itemValueKey = 'value';
	let itemSubKey = 'sub';

	let checked = false;
	let ref;
	let isMounted = false;

	let showNavSelected = true;

	const dispatch = createEventDispatcher();

	let userInteraction = false;
	const handleSelect = (value) => {
		userInteraction = true;
		selectedValue = value;
		if ((selectedValue || selectedValue === 0 || selectedValue === '0') && prevValue == selectedValue) {
			checked = true;
			dispatch('select');
			navBGSet(selectedValue);
			return;
		}
		checked = selectedValue || selectedValue === 0 || selectedValue === '0' ? true : false;

		if (checked) {
			dispatch('select');
			navBGSet(selectedValue);
		}
	};

	let preselected = undefined;
	let currentItems: any = [];

	const navBGSet = (selValue?) => {
		if (!nav) return;

		if (selValue == undefined || selValue === '' || selValue < 0) {
			showNavSelected = false;
			return;
		}
		setTimeout(() => {
			if (!ref) return;
			showNavSelected = true;
			let navBG = ref.querySelector('.nav_active_bg');
			let tab_active = ref.querySelector('.bbTB_b.active');
			if (navBG && tab_active) {
				let ta_w = tab_active.offsetWidth;
				let ta_h = tab_active.offsetHeight;
				let ta_pos_t = tab_active.offsetTop;
				let ta_pos_l = tab_active.offsetLeft;

				navBG.style.width = ta_w + 'px';
				navBG.style.height = ta_h + 'px';
				navBG.style.top = ta_pos_t + 'px';
				navBG.style.left = ta_pos_l + 'px';
			}
		}, 50);
	};

	const fastCompare = (a, b) => {
		var lookup = {};
		let equals = true;
		for (var j in b) {
			lookup[b[j]] = b[j];
		}

		if (a.length != b.length) return false;

		for (var i in a) {
			if (typeof lookup[a[i]] != 'undefined') {
			} else {
				equals = false;
			}
			break;
		}

		return equals;
	};

	let prevValue;
	$: {
		if (selectedValue || selectedValue === 0 || selectedValue === '0') {
			prevValue = selectedValue;
		}

		if (!userInteraction && isMounted) {
			// if items are updated it resets selectedValue and runs as on onMount
			if (selectedValue != undefined && items.length > 0 && !fastCompare(currentItems, items)) {
				selectedValue = undefined;
				initSelect();
				console.log('updating toggles');
			} else if (preselectItem && !selectedValue && selectedValue !== '0' && selectedValue !== 0) {
				initSelect();
				console.log('updating toggles2');
			}
		}
		currentItems = items;
		// reset userInteraction
		if (userInteraction) userInteraction = false;
	}

	const initSelect = (mount = false) => {
		if ((selectedValue || selectedValue === 0 || selectedValue === '0') && prevValue == selectedValue) {
			checked = true;
			navBGSet(selectedValue);
			return;
		}

		for (let item of items) {
			if (item.selected) {
				preselected = item[itemValueKey];
				break;
			}
		}

		if (preselected || preselected === 0 || preselected === '0') selectedValue = preselected;
		if (preselectItem && !selectedValue && selectedValue !== 0 && selectedValue !== '0') {
			// select first item if selectedValue is undefined
			selectedValue = items.length > 0 && items[0][itemValueKey] != undefined ? items[0][itemValueKey] : undefined;
		}

		checked = selectedValue || selectedValue === 0 || selectedValue === '0' ? true : false;

		if (selectedValue || selectedValue === 0 || selectedValue === '0') {
			prevValue = selectedValue;
			dispatch('select');
		}

		navBGSet(selectedValue);
	};

	const runItemsConstructor = () => {
		if (itemsConstructor != '') {
			let icArr = itemsConstructor.split(',');
			for (let c of icArr) {
				let cRepl = c.split(':')[1];
				c = c.split(':')[0];
				switch (c) {
					case 'text':
						itemTextKey = cRepl;
						if (items.length > 0 && items[0][itemTextKey] == undefined) {
							itemTextKey = 'text';
						}
						break;
					case 'value':
						itemValueKey = cRepl;
						if (items.length > 0 && items[0][itemValueKey] == undefined) {
							itemValueKey = 'value';
						}
						break;
					case 'sub':
						itemSubKey = cRepl;
						if (items.length > 0 && items[0][itemSubKey] == undefined) {
							itemSubKey = 'sub';
						}
						break;
				}
			}
		}
	};

	onMount(() => {
		runItemsConstructor();

		setTimeout(() => {
			initSelect(true);
			isMounted = true;
		}, 50);
	});

	const animate = (node, args) => (args.animateCondition ? fly(node, args) : undefined);
</script>

{#if items.length > 0}
	<div
		bind:this={ref}
		class="bbToggleButton {!$device.desktop && nav ? 'w100' : ''} {className}"
		class:nav
		class:mount={!isMounted}
		aria-required={required || undefined}
		aria-checked={checked}
		class:disabled
		aria-disabled={disabled || undefined}>
		{#if label}
			<Label text={label} />
		{/if}
		<div class="bbTB_w d-flex flex-{ticket ? 'column gap-2' : 'row gap-1'}  ns {size} {nav ? 'nav' : ''} {nav ? 'br-100' : ''} {ticket ? 'ticket' : ''} {componentClass}" {...$$restProps}>
			{#each items as item, i}
				{#if !maxShowItems || showingAllItems || (ticket && maxShowItems && i < maxShowItems)}
					{#if item[itemValueKey] || item[itemValueKey] === 0 || item[itemValueKey] === '0'}
						<span
							class="bbTB_b c-p d-flex {iconPosition == 'left' ? 'flex-row gap-2' : 'flex-row'} align-items-center justify-content-{ticket ? 'start' : 'center'} lh-1 {spread
								? 'flex-grow-1 basis-0'
								: ''} {size} {buttonClass}"
							class:active={selectedValue == item[itemValueKey]}
							class:icon={item.icon && !hideIcons}
							class:pill={pill || undefined}
							class:disabled={item.disabled}
							class:ni={item.disabled}
							class:sub={item[itemSubKey]}
							in:animate={{ animateCondition: maxShowItems && showingAllItems ? true : false, duration: i < 10 ? 200 + i * 25 : 400, y: -20, easing: circOut }}
							on:click={() => handleSelect(item[itemValueKey])}>
							{#if item.icon && !coins && !hideIcons}
								<SvgIcon
									icon={item.icon}
									size={item.size ? ($device.mobile ? item.size - 4 : item.size) : $device.mobile ? iconSize - 4 : iconSize}
									className={iconPosition == 'left' ? '' : 'mb-2'} />
							{/if}
							{#if coins}
								<SvgIcon coinCode={item[itemValueKey]} size={14} />
							{:else}
								<span class="lh-1 mfs90">
									<span class={ticket ? 'fs110' : ''}>{item[itemTextKey]}</span>
									{#if item[itemSubKey]}
										<span class="db w100 clear subtext t-4 fs90 mt-1">{item[itemSubKey]}</span>
									{/if}
								</span>
							{/if}

							<!-- ADDON -->
							{#if itemAddonText && item[itemAddonText]}
								<div class="bbTB_addon ms-auto text-end d-flex flex-column {addonParentClass}">
									{#if item[itemAddonText]}
										<span class="bbTB_addon_title fs90 {item[itemAddonTextClass] || undefined}">
											{item[itemAddonText]}
										</span>
									{/if}
									{#if itemAddonSubText && item[itemAddonSubText]}
										<span class="bbTB_addon_subtitle fs80 {item[itemAddonSubTextClass] || undefined}">
											{item[itemAddonSubText]}
										</span>
									{/if}
									{#if addonTitle}
										<span class="bbTB_addon_title fs70 {addonTitleClass || undefined}">
											{addonTitle}
										</span>
									{/if}
								</div>
							{/if}
						</span>
					{/if}
				{/if}
			{/each}
			{#if nav}
				<span class="nav_active_bg" class:opacity-0={!isMounted || !showNavSelected} />
			{/if}
		</div>
		{#if ticket && maxShowItems && items.length > maxShowItems}
			<span class="BBSR_trig c-p text-center ns p-r AlignCenter mt-2" on:click={() => (showingAllItems = !showingAllItems)} class:active={showingAllItems}>
				<span class="AlignCenter br-100 p-r t-6 z2 lh-1 d-inline-flex align-self-center flex-row align-content-center justify-content-center gap-2">
					<span>{!showingAllItems ? moreItemsText + ' (' + Number(items.length - maxShowItems) + ')' : lessItemsText}</span>
					<SvgIcon icon="arrow-down" className={showingAllItems ? 'r180' : ''} size={13} />
				</span>
			</span>
		{/if}
	</div>
{/if}

<svelte:window on:resize={nav ? () => navBGSet(selectedValue) : undefined} />

<style>
	.bbTB_b {
		padding: 12px;
		font-size: 13px;
		font-weight: 400;
		border-radius: var(--border-radius);
		background: var(--bg-white);
		color: var(--text-color);
		height: 40px;
	}

	.bbTB_w:not(.nav) .bbTB_b {
		border: 1px solid var(--border-color);
	}

	.bbTB_b.sm {
		height: 28px;
		padding: 6px 10px;
	}

	.bbTB_b.icon {
		padding: 8px 15px;
	}
	.bbTB_b:not(.active):hover {
		/* background: rgba(var(--bg-primary-rgb), 0.1); */
		background: var(--bg-default);
	}
	.bbTB_b.active {
		color: var(--bg-primary-text);
	}
	.bbTB_w:not(.nav) .bbTB_b.active {
		background: rgba(var(--bg-primary-rgb), 0.02);
		border: 1px solid var(--bg-primary);
		outline: 2px solid var(--bg-primary);
		outline-offset: -2px;
		color: var(--text-color);
		font-weight: 600;
	}

	/* TICKET MODE */
	.bbTB_w.ticket .bbTB_b {
		padding: 6px 15px;
		height: 42px;
	}

	/* PILL MODE */
	.bbTB_b.pill {
		border-radius: 25px;
		height: 30px;
	}

	/* NAV MODE */
	.bbTB_w.nav .bbTB_b {
		font-weight: 600;
	}
	.bbTB_w.nav .bbTB_b.sm {
		height: 31px;
		padding: 6px 12px;
	}

	.bbToggleButton.nav {
		display: table;
		width: auto;
		position: relative;
	}
	.bbToggleButton.nav .bbTB_w {
		background: var(--bg-default);
		padding: 4px;
		overflow: hidden;
	}
	.bbToggleButton.nav .bbTB_b {
		background: transparent !important;
		color: var(--text-muted);
		border-color: transparent;
		padding-left: 20px;
		padding-right: 20px;
		z-index: 2;
		white-space: nowrap;
	}
	.bbToggleButton.nav .bbTB_b:not(.active):hover {
		color: var(--text-color);
	}
	.bbToggleButton.nav .bbTB_b.active {
		color: var(--text-color);
	}
	:global(.bbToggleButton.nav .bbTB_b svg) {
		transition: all 0.15s ease;
	}
	:global(.bbToggleButton.nav .bbTB_b.active svg) {
		fill: var(--bg-primary);
	}
	.mount .nav_active_bg {
		transition: none !important;
	}
	.nav_active_bg {
		background: var(--bg-white);
		box-shadow: var(--shadow-menu);
		display: block;
		width: 100px;
		height: 0;
		border-radius: 25px;
		position: absolute;
		top: 0;
		left: 0;
		z-index: 1;
		transition: left 0.2s ease, width 0.15s ease;
	}

	/* mobile only */
	@media only screen and (max-width: 767px) {
		.bbToggleButton.nav .bbTB_w {
			padding: 4px;
		}
		.bbToggleButton.nav .bbTB_b.icon {
			padding-top: 9px;
			padding-bottom: 9px;
		}
		.bbToggleButton.nav .bbTB_b {
			padding-left: 7px;
			padding-right: 7px;
			flex: 1;
		}
	}
</style>
