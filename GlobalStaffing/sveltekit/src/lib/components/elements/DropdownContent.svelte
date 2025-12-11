<script lang="ts">
	import { Search, SvgIcon, Label, Image } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import { device } from '$lib/services/utilities/general';
	import { createEventDispatcher } from 'svelte';
	import DeFiBadge from '../Dashboard/components/DeFiBadge.svelte';
	import ColdBadge from '../Dashboard/components/ColdBadge.svelte';

	type T = $$Generic;
	interface $$Slots {
		ddItem: { item?: T | null; i?: number };
		dropdownItem: { item?: T | null; i?: number };
	}

	export let items: Array<T>,
		id: string,
		itemAddonText: string,
		itemAddonSubText: string,
		selectedValue: string | number | null | undefined,
		selectedItem: object,
		itemValueKey: string,
		itemTextKey: string,
		itemValue2Key: string,
		itemClass: string,
		itemIconKey: string,
		hideSelectedFromList: boolean,
		hoverItem: object,
		flags: boolean,
		coins: boolean,
		icon: boolean,
		accounts: (iAccountView3 & { hidden: boolean; _group_hidden: boolean })[],
		codes: boolean,
		addonParentClass: string,
		itemAddonTextClass: string,
		itemAddonSubTextClass: string,
		itemSvgIconKey: string,
		itemSvgCoinCodeKey: string,
		addonTitle: string,
		addonTitleClass: string,
		addonFlexDirection: 'row' | 'col',
		interacted: boolean,
		itemFunction1Icon: string,
		itemFunction1ClassName: string,
		itemFunction1IconSize: number,
		itemFunction2Icon: string,
		itemFunction2ClassName: string,
		itemFunction2IconSize: number,
		slots: any;

	const dispatch = createEventDispatcher();

	const handleItemClick = async (selValue: string | number) => {
		interacted = true;
		selectedValue = selValue;
		dispatch('select');
	};

	const handleACOption = async (event, item: any, number: 1 | 2) => {
		// event.stopPropagation();
		// event.preventDefault();
		if (number === 1) {
			dispatch('itemF1Click', { ...item });
		} else {
			dispatch('itemF2Click', { ...item });
		}
	};

	// TEST: CHANGED THIS ON LIKE 42: FROM value={item[itemValueKey]} TO data-value={item[itemValueKey]}
</script>

{#if accounts.length}
	{#each accounts as item, i}
		{#if !item.hidden && !item._group_hidden}
			<span
				class="gs_cm_item minW100 maxW100 lh-sm flex px-3 {!itemAddonText && itemAddonSubText ? 'flex-col' : 'flex-row items-center justify-start gap-2'} {$device.desktop
					? 'wfc py-2'
					: 'b-r-medium py-3'} {itemClass}"
				class:active={selectedValue == item[itemValueKey]}
				class:dn-i={(hideSelectedFromList && selectedItem == item) || item.hidden || item._group_hidden}
				class:hover={hoverItem == item}
				data-value={item[itemValueKey]}
				on:click={() => handleItemClick(item[itemValueKey])}
				on:click={item['click'] || undefined}
				on:keyup={(e) => {
					if (e.key === 'Enter') {
						handleItemClick(item[itemValueKey]);
						item['click']?.();
					}
				}}
				role="button"
				tabindex="0"
			>
				{#if flags}
					<div class="fflag fflag-{item[itemValueKey].toUpperCase()} db me-2" />
				{/if}
				{#if coins}
					<span class="wfc nowrap flex items-center"><SvgIcon showCoinCode={false} coinCode={item[itemValueKey]} /></span>
				{/if}
				{#if icon && item[itemIconKey]}
					<span class="wfc nowrap flex items-center"><Image src={item[itemIconKey]} height={25} width={25} /></span>
				{/if}
				{#if accounts.length > 0 && accounts[i]}
					<span class="flex flex-col gap-1">
						<span class="flex flex-row items-center gap-2">
							{item[itemTextKey]}
							{#if accounts[i].isBB}
								<span class="fs70 flex flex-row items-center gap-0">
									<SvgIcon icon="bolt" size={11} className="bba-primary bbCoinBolt" />BB
								</span>
							{/if}
							{#if accounts[i].autoReplenish}
								<DeFiBadge className="mt-1" style="top:-1px" />
							{/if}
							{#if accounts[i].coldStorageID}
								<ColdBadge className="mt-1" style="top:-1px" account={accounts[i]} allowShowKey={false} />
							{/if}
							<span class="dn-i">{item[itemValue2Key]}</span>
						</span>
						{#if accounts[i]?.coins?.[0] && accounts[i]?.coins?.[0]?.balanceFiat != undefined}
							<div class="flex flex-row items-center gap-2">
								<span class="text-muted fs90 t-6 lh-1">
									{FormatString.Currency(accounts[i].coins[0].balanceFiat)}
								</span>
								<span class="text-muted fs90 lh-1">
									<SvgIcon fiatAmountHide size={16} coinCode={accounts[i].coins[0].coinCode} coinAmount={accounts[i].coins[0].balanceCoin} />
								</span>
								<span class="text-muted fs75 lh-1" style="margin-top:1px;">
									({accounts[i].coins[0].network})
								</span>
							</div>
						{/if}
					</span>
				{:else}
					<!-- GENERAL ITEM DISPLAY -->
					<span class="wfc text-break" class:nowrap={$device.desktop}>
						{item[itemTextKey]}
					</span>
				{/if}

				{#if flags && codes && item['phoneCode']}
					<span class="muted-light ms-2">+{item['phoneCode']}</span>
				{/if}

				<!-- ADDON -->
				{#if (itemAddonText && item[itemAddonText]) || (itemAddonSubText && item[itemAddonSubText])}
					<div class="BBdd_addon text-break {!itemAddonText && itemAddonSubText ? '' : 'ms-auto text-right'} flex flex-col {addonParentClass}">
						{#if item[itemAddonText]}
							<span class="BBdd_addon_title text-break fs90 {item[itemAddonTextClass] || undefined}">
								{item[itemAddonText]}
							</span>
						{/if}
						{#if itemAddonSubText && item[itemAddonSubText]}
							<span class="BBdd_addon_subtitle fs80 text-break {item[itemAddonSubTextClass] || undefined}">
								{item[itemAddonSubText]}
							</span>
						{/if}
						{#if addonTitle}
							<span class="BBdd_addon_title fs70 text-break {addonTitleClass || undefined}">
								{addonTitle}
							</span>
						{/if}
					</div>
				{/if}
			</span>
		{/if}
	{/each}
{:else}
	{#each items as item, i}
		{#if !item['hidden'] && !item['_group_hidden']}
			<span
				class="gs_cm_item minW100 maxW100 !w-full lh-sm flex px-3 {!itemAddonText && itemAddonSubText ? 'flex-col' : 'flex-row items-center justify-start gap-2'} {$device.desktop
					? 'wfc py-2'
					: 'b-r-medium py-3'} {itemClass}"
				class:active={selectedValue == item[itemValueKey]}
				class:dn-i={(hideSelectedFromList && selectedItem == item) || item['hidden'] || item['_group_hidden']}
				class:hover={hoverItem == item}
				data-value={item[itemValueKey]}
				on:click={() => handleItemClick(item[itemValueKey])}
				on:click={item['click'] || undefined}
				on:keyup={(e) => {
					if (e.key === 'Enter') {
						handleItemClick(item[itemValueKey]);
						item['click']?.();
					}
				}}
				role="button"
				tabindex="0"
			>
				<div class="!w-full flex justify-start gap-1">
					<div class="flex flex-{addonFlexDirection} !w-full !w-full flex-1 flex-grow-1 items-center justify-start gap-1 truncate">
						{#if slots?.dropdownItem}
							<slot name="dropdownItem" {item} {i} />
						{:else}
							<!-- <div class="flex flex-row gap-1 items-center"> -->
							{#if flags}
								<div class="fflag fflag-{item[itemValueKey].toUpperCase()} db me-2" />
							{/if}
							{#if coins}
								<span class="wfc nowrap me-1 flex items-center"><SvgIcon showCoinCode={false} coinCode={item[itemValueKey]} /></span>
							{/if}
							{#if itemSvgIconKey}
								<span class="wfc nowrap flex items-center"><SvgIcon icon={item[itemSvgIconKey]} /></span>
							{/if}
							{#if itemSvgCoinCodeKey}
								<span class="wfc nowrap flex items-center"><SvgIcon showCoinCode={false} coinCode={item[itemSvgCoinCodeKey]} /></span>
							{/if}
							{#if icon && item[itemIconKey]}
								<span class="wfc nowrap flex items-center"><Image src={item[itemIconKey]} height={25} width={25} /></span>
							{/if}
							<!-- </div> -->
							<!-- GENERAL ITEM DISPLAY -->
							<span class="wfc text-break" class:nowrap={$device.desktop}>
								{item[itemTextKey]}
							</span>

							{#if flags && codes && item['phoneCode']}
								<span class="muted-light ms-2">+{item['phoneCode']}</span>
							{/if}

							<!-- ADDON -->
							{#if (itemAddonText && item[itemAddonText]) || (itemAddonSubText && item[itemAddonSubText])}
								<div class="BBdd_addon word-break text-break {!itemAddonText && itemAddonSubText ? '' : 'ms-auto text-right'} flex flex-col {addonParentClass}">
									{#if item[itemAddonText]}
										<span class="BBdd_addon_title fs90 text-break {item[itemAddonTextClass] || undefined}">
											{item[itemAddonText]}
										</span>
									{/if}
									{#if itemAddonSubText && item[itemAddonSubText]}
										<span class="BBdd_addon_subtitle fs80 text-break overflow-x-hidden {item[itemAddonSubTextClass] || undefined}">
											{item[itemAddonSubText]}
										</span>
									{/if}
									{#if addonTitle}
										<span class="BBdd_addon_title fs70 text-break {addonTitleClass || undefined}">
											{addonTitle}
										</span>
									{/if}
								</div>
							{/if}
						{/if}
					</div>

					{#if (itemFunction1Icon || itemFunction2Icon) && $device.desktop}
						<div class="BBdd_itemF_wrap ms-auto flex flex-shrink-0 flex-grow-0 gap-1" style="min-width: 0;">
							{#if itemFunction1Icon}
								<span
									on:click|preventDefault|stopPropagation={(event) => handleACOption(event, item, 1)}
									on:keyup={(e) => {
										if (e.key === 'Enter' || e.key === ' ') {
											handleACOption(e, item, 1);
										}
									}}
									role="button"
									tabindex="0"
								>
									<SvgIcon icon={itemFunction1Icon} size={itemFunction1IconSize} className={itemFunction1ClassName} />
								</span>
							{/if}
							{#if itemFunction2Icon}
								<span
									on:click|preventDefault|stopPropagation={(event) => handleACOption(event, item, 2)}
									on:keyup={(e) => {
										if (e.key === 'Enter' || e.key === ' ') {
											handleACOption(e, item, 2);
										}
									}}
									role="button"
									tabindex="0"
								>
									<SvgIcon icon={itemFunction2Icon} size={itemFunction2IconSize} className={itemFunction2ClassName} />
								</span>
							{/if}
						</div>
					{/if}
				</div>
			</span>
		{/if}
	{/each}
{/if}

<style>
	/* bordered style // accounts example */

	:global(.gs_cmw_i .scroll-content) {
		width: 100%;
		min-width: 100%;
	}
	:global(.bbDropDown.bordered .gs_cmw) {
		padding: 0;
	}
	:global(.bbDropDown.bordered .gs_cm_item) {
		border-bottom: 1px solid var(--border-color);
	}
	:global(.bbDropDown.bordered .gs_cm_item:first-of-type) {
		border-top: 1px solid var(--border-color);
	}
	:global(.bbDropDown.bordered .gs_cm_item:last-of-type) {
		border-bottom: none;
	}

	:global(.gs_cm_item) {
		width: 100%;
		text-align: left;
		font-weight: 400 !important;
	}

	.BBdd_addon span {
		max-height: 30px;
		overflow: hidden;
	}

	/* DESKTOP ONLY */
	@media only screen and (min-width: 992px) {
		.gs_cm_item:hover {
			/* font-weight: 600; */
			background: var(--bg-whitesmoke);
		}

		:global(.bbDropDown.bordered .gs_cm_item:hover) {
			background: var(--bg-whitesmoke);
		}
	}
</style>
