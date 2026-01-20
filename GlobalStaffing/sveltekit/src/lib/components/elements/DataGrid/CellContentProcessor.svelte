<script lang="ts">
	type T = $$Generic;
	import { onDestroy } from 'svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { device } from '$services/utilities/general';
	import { Dates } from '$services/utilities/dates';
	import Clipboard from '../Clipboard.svelte';
	import Link from '../Link.svelte';
	import SvgIcon from '../SvgIcon.svelte';
	export let header: iDataGridDynamicHeader | null = null;
	export let item: T;
	export let rowHover: boolean = false;

	$: rawValue = item?.[header?.id?.toString() ?? ''] ?? '';
	$: originalValue = rawValue;
	$: value =
		header?.maxCharacters && rawValue && rawValue.length > header.maxCharacters
			? header.truncate === 'center'
				? rawValue.substring(0, header.maxCharacters / 2) + '...' + rawValue.substring(rawValue.length - header.maxCharacters / 2)
				: rawValue.substring(0, header.maxCharacters) + '...'
			: rawValue;

	let popover: HTMLDivElement | null = null;
	let hoverTimeout: ReturnType<typeof setTimeout>;
	let hideTimeout: ReturnType<typeof setTimeout>;

	const handleMouseEnter = (event: MouseEvent) => {
		let showTip = header?.tooltip ?? originalValue;
		if (!showTip) {
			const el = event?.currentTarget as HTMLElement;
			const slotContent = el?.firstElementChild as HTMLElement;
			const isFlexCol = slotContent?.classList?.contains('flex-col');
			if (isFlexCol && slotContent?.children?.length > 1) {
				showTip = Array.from(slotContent.children)
					.map((c) => c.textContent?.trim())
					.filter(Boolean)
					.join(' | ');
			} else {
				showTip = el?.textContent;
			}
		}
		const parent_cell_text = (event?.currentTarget as HTMLElement)?.closest('.grid-cell') as HTMLElement;
		const this_nowrap = (event?.currentTarget as HTMLElement)?.closest('.nowrap') as HTMLElement;
		const this_nowrap_isTruncated = this_nowrap?.innerHTML?.includes('...');
		let contentWider = parent_cell_text && this_nowrap && this_nowrap?.offsetWidth > parent_cell_text.offsetWidth - 21;
		if (!contentWider && this_nowrap_isTruncated) contentWider = true;
		if (!contentWider) return;
		const target = event.currentTarget as HTMLElement;
		const rect = target.getBoundingClientRect();

		clearTimeout(hideTimeout);
		hoverTimeout = setTimeout(() => {
			if (popover) popover.remove();
			popover = document.createElement('div');
			popover.className = 'ccp-popover';
			popover.textContent = showTip;
			Object.assign(popover.style, {
				position: 'fixed',
				left: `${rect.left}px`,
				top: `${rect.bottom + 4}px`,
				maxWidth: '400px',
				padding: '6px 10px',
				background: '#222',
				color: '#fff',
				borderRadius: '4px',
				fontSize: '12px',
				zIndex: '99999',
				wordBreak: 'break-word',
				boxShadow: '0 2px 8px rgba(0,0,0,0.25)',
				pointerEvents: 'auto',
				userSelect: 'text'
			});
			popover.addEventListener('mouseenter', () => clearTimeout(hideTimeout));
			popover.addEventListener('mouseleave', removePopover);
			document.body.appendChild(popover);
		}, 150);
	};

	const removePopover = () => {
		if (popover) {
			popover.remove();
			popover = null;
		}
	};

	const handleMouseLeave = () => {
		clearTimeout(hoverTimeout);
		hideTimeout = setTimeout(removePopover, 100);
	};

	onDestroy(handleMouseLeave);
</script>

{#if header && header?.id && value !== undefined}
	<span class="ccp_cell nowrap">
		{#if header.dataType}
			<span class="nowrap">
				{#if header.prefix && header.dataType}
					{header.prefix}
				{/if}
				{#if header.dataType === 'number'}
					{value}
				{:else if header.dataType === 'numberFormatted'}
					{FormatString.Number(value)}
				{:else if header.dataType === 'datetime'}
					{#if value && !String(value).startsWith('000')}
						{FormatString.DateWithTime(value)}
					{:else}
						--
					{/if}
				{:else if header.dataType === 'date'}
					{#if value && !String(value).startsWith('000')}
						{FormatString.Date(value)}
					{:else}
						--
					{/if}
				{:else if header.dataType === 'timeAgo'}
					{Dates.TimeAgo(value)}
				{:else if header.dataType === 'timeSince'}
					{Dates.TimeSince(value)}
				{:else if header.dataType === 'currency'}
					{FormatString.Currency(value)}
				{:else if header.dataType === 'percentage'}
					{FormatString.Percentage(value)}
				{:else if header.dataType === 'currencyShort'}
					{FormatString.CurrencyShort(value)}
				{:else if header.dataType === 'boolean'}
					{value ? 'Yes' : 'No'}
				{:else if header.dataType === 'boolean-graphic'}
					<div class="flex items-center justify-center" style="width:20px;">
						{#if value}
							<SvgIcon icon="check-black" className="text-success" size={14} />
						{:else}
							<SvgIcon icon="close" className="text-danger" size={10} />
						{/if}
					</div>
				{:else if header.dataType === 'link'}
					<Link href={header.linkBindKey ? (item[header.linkBindKey] ?? originalValue ?? value) : (originalValue ?? value)} text={value} target="_blank" />
				{/if}

				{#if header.suffix}
					{header.suffix}
				{/if}
			</span>
		{:else}
			<span class="nowrap" role="cell" tabindex="-1" on:mouseenter={$device.desktop ? handleMouseEnter : undefined} on:mouseleave={$device.desktop ? handleMouseLeave : undefined}>
				{#if header.prefix}
					{header.prefix}
				{/if}
				{value}
				{header.suffix ?? ''}
			</span>
		{/if}
	</span>
	{#if rowHover && header?.clipboard}
		<Clipboard clipboard={originalValue} tooltip={false} size={12} iconSize={10} className="mt-auto mb-auto ms-[-7px] relative z3" />
	{/if}
{:else}
	<span class="ccp_cell nowrap truncate">
		<span class="nowrap" role="cell" tabindex="-1" on:mouseenter={$device.desktop ? handleMouseEnter : undefined} on:mouseleave={$device.desktop ? handleMouseLeave : undefined}>
			<slot />
		</span>
	</span>
{/if}
