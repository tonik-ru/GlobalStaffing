<!--
    BBA Context Menu (left mouse click and tap)
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Context items={[
            {text: "Edit", value: "1", onClick: () => functionName(optionalArg) },
            {text: "Remove", value: "0", icon: 'cross' },
            {},  // this is replaced with separator (<hr/>)
            {text: "Something", value: "1", onClick: () => location.replace("/something") }
            ]}>
        </Context>
-->
<script lang="ts">
	// import { fade, fly } from 'svelte/transition';
	import { expoOut } from 'svelte/easing';
	import { SvgIcon } from '../../services/elements';
	import { device } from '../../services/utilities/general';

	/* Element options */
	export let items = [];
	export let keepOpen = false; // if true it will keep context menu open when item is clicked
	export let activate = false; // will toggle active class on item when clicked
	export let single = false; // works with activate prop, it will only allow one item to be active at a time
	export let className: string = '';
	export let contextClass: string = '';
	export let icon = 'menu-dots';
	export let iconSize = 'xxs';
	export let kind = ''; // white
	export let size = ''; //sm
	/* End element options */

	export const text: string = '';
	export const value: string | number = '';
	export const onClick = undefined;

	export let ref = null; /** Obtain a reference to the button HTML element */
	export let open = false;

	let body = document.body;

	let mBar = document.getElementById('mBar');
	$: if (open) {
		document.addEventListener('click', documentClick, true);
		if (body) {
			body.classList.add('sheetOpen');
		}
		if ($device.mobile && mBar) {
			mBar.style.display = 'none';
		}
	} else {
		document.removeEventListener('click', documentClick, true);
		if (body) {
			body.classList.remove('sheetOpen');
		}
		if ($device.mobile && mBar) {
			mBar.style.display = '';
		}
	}

	/* document event to detect clicks outside element, will close context menu */
	const documentClick = (event) => {
		if (
			(event.target && ref && ref != event.target && !event.target.closest('.bbContext') && ref.classList.contains('active')) ||
			(event.target.classList.contains('gs_cm_item') && !keepOpen) ||
			(event.target.closest('.gs_cm_item') && !keepOpen)
		) {
			setTimeout(() => {
				open = false;
			}, 50);
		}
		if (ref && ref.classList.contains('active') && event.target.classList.contains('bbContext') && !event.target.classList.contains('active')) {
			setTimeout(() => {
				open = false;
			}, 50);
		}

		if (activate && keepOpen && (event.target.classList.contains('gs_cm_item') || event.target.closest('.gs_cm_item'))) {
			if (event.target.classList.contains('gs_cm_item')) {
				if (event.target.classList.contains('active')) {
					event.target.classList.remove('active');
				} else {
					if (single) {
						ref.querySelectorAll('.gs_cm_item').forEach((el) => {
							el.classList.remove('active');
						});
					}
					event.target.classList.add('active');
				}
			} else if (event.target.closest('.gs_cm_item')) {
				if (event.target.closest('.gs_cm_item').classList.contains('active')) {
					event.target.closest('.gs_cm_item').classList.remove('active');
				} else {
					if (single) {
						ref.querySelectorAll('.gs_cm_item').forEach((el) => {
							el.classList.remove('active');
						});
					}
					event.target.closest('.gs_cm_item').classList.add('active');
				}
			}
		}
	};

	const setMenuTopPosition = (context, position) => {
		position -= 5; // adding 5px for showing shadow
		context.style.top = position + 'px';
	};

	const handleOpen = (target) => {
		open = ref.contains(target) ? !open : false;

		if (open) {
			setTimeout(() => {
				let context = target.querySelector('.gs_cmw');
				let contextPosition = context.getBoundingClientRect();

				if (window.innerHeight < contextPosition.top + context.offsetHeight) {
					// let topPosition = (window.innerHeight + window.scrollY) - (contextPosition.top + context.offsetHeight);
					let topPosition = window.innerHeight - (contextPosition.top + context.offsetHeight);
					setMenuTopPosition(context, topPosition);
				}
			}, 50);
		}
	};

	function ddAnimate(node, params) {
		// let type = $device.mobile ? fly(node, { y: 200, duration: 600, easing: expoOut, opacity: 1 }) : fade(node, { duration: 250, easing: expoOut });
		// return type;
	}
</script>

<!-- in:fade={{ duration: 300 }} -->
<div
	bind:this={ref}
	class="bbContext {className != '' ? ' ' + className : ''} {kind ? 'kind-' + kind : ''} {size}"
	class:active={open}
	on:click|self={({ target }) => {
		handleOpen(target);
	}}
	{...$$restProps}>
	<SvgIcon icon={open ? 'close' : icon} size={open ? 'xxxxxs' : iconSize} className="ns ni" />
	{#if open}
		<div class="gs_cmw d-flex flex-column animated animated-fast {contextClass}">
			<!--in:ddAnimate-->
			<slot />
			{#if items.length > 0}
				{#each items as item}
					{#if item}
						{#if Object.keys(item).length == 0}
							<hr />
						{:else}
							<span class="gs_cm_item px-3 py-1 {item.class}" value={item.value} on:click={item.onClick || undefined}>
								{#if item.icon} <SvgIcon icon={item.icon} size="xs" /> {/if}
								{item.text}
							</span>
						{/if}
					{/if}
				{/each}
			{/if}
		</div>
	{/if}
</div>

<style>
	.bbContext {
		display: flex;
		align-items: center;
		justify-content: center;
		min-width: 40px;
	}
	.bbContext.btn-primary {
		background: var(--bg-primary) !important;
	} /* old code has background set and is confilcting with this case // example dashboard filter context button gets btn-primary if filters exists*/
	.bbContext.btn-primary:hover {
		background: var(--bg-primary-hover) !important;
		color: var(--bg-primary-hover-text) !important;
	} /* old code has background set and is confilcting with this case // example dashboard filter context button gets btn-primary if filters exists*/
	.bbContext.btn-primary * {
		color: var(--text-color);
	}

	:global(.bbContext.kind-white) {
		background-color: var(--bg-white);
	}

	.bbContext {
		position: relative;
		width: 40px;
		height: 40px;
		border-radius: 50%;
		cursor: pointer;
		background: var(--menu-button-bg);
		z-index: 4;
	}

	.bbContext.active {
		background-color: var(--menu-button-bg-hover);
		z-index: 11;
	}
	.gs_cmw,
	.gs_sub_cmw {
		display: none;
		position: absolute;
		z-index: 99;
		padding: 14px 0;
		right: 100%;
		top: 0;
		width: 300px;
		border-radius: 5px;
		box-shadow: 0 5px 36px rgba(7, 17, 51, 0.18);
		background: var(--input-bg);
		overflow: visible !important;
	}

	.bbContext.hasTitle .gs_cmw {
		padding-top: 0;
	}
	.bbContext.active:before {
		display: none;
	}
	.bbContext.active:after {
		display: block;
	}
	.bbContext.active .gs_cmw,
	.gs_sub_cmw.active {
		display: block;
	}
	.gs_cmw.right {
		right: auto;
		left: 100%;
	}
	.gs_cmw.top {
		top: auto;
		bottom: 100%;
	}
	.gs_cm_item,
	.gsSubMenuItem,
	.gs_cm_item > a {
		text-decoration: none !important;
	}
	.gs_cm_item > svg,
	.gs_cm_item > a > svg {
		max-height: 20px;
		margin-right: 4px;
	}
	.gs_cm_item.active {
		font-weight: 600;
	}
	.gs_cm_item.disabled {
		opacity: 0.3;
		pointer-events: none;
		touch-action: none;
	}

	.gs_cm_item.focus {
		outline-offset: -2px;
	}
	.gs_cm_item > svg {
		width: 17px;
		height: 17px;
		position: relative;
		top: -1px;
	}
	.gs_cm_ni {
		display: block;
		width: 100%;
		padding: 8px 15px;
		font-size: 14px;
		line-height: 14px;
		cursor: default;
	}
	.gs_cm_title {
		display: block;
		width: 100%;
		padding: 15px 15px;
		margin-bottom: 10px;
		font-size: 14px;
		line-height: 14px;
		font-weight: 600;
		text-decoration: none !important;
		background: #e9eaec;
		border-top-left-radius: 5px;
		border-top-right-radius: 5px;
		cursor: text;
	}
	.gs_cm_title span.usrGCID {
		font-style: italic;
		float: right;
		color: #a9a9a9;
		white-space: nowrap;
	}
	.gs_cm_subtitle {
		display: block;
		width: 100%;
		padding: 15px 15px 6px;
		font-size: 11px;
		line-height: 14px;
		font-weight: 600;
		color: var(--text-muted);
		text-decoration: none !important;
		cursor: text;
	}
	.bbContext .gs_cmw hr {
		margin: 6px 0;
	}

	.bbContext.small {
		width: 30px;
		height: 20px;
		border-radius: 5px;
	}

	.bbContext.small .gs_cmw,
	.bbContext.small .gs_sub_cmw {
		width: auto;
		min-width: 130px;
		right: 30px;
	}

	:global(.gs_cm_item, .gs_cm_item > a, .gs_cm_ni, .gs_cm_title) {
		color: var(--text-color) !important;
	}
	.gs_cm_item.active {
		color: var(--bba-primary) !important;
	}
	.gs_cm_item.text-danger {
		color: var(--color-danger) !important;
	}
	.gs_cm_item.focus {
		outline: 2px solid #91b99a;
		background: #eff5ef;
	}

	/* desktop only */
	@media only screen and (min-width: 991px) {
		.bbContext:before {
			display: none !important;
		}
		.bbContext.kind-white:hover {
			background-color: var(--menu-button-bg-hover);
		}

		:global(.bbContext.sm) {
			height: 30px;
			border-radius: var(--border-radius);
		}

		:global(.bbContext.xs) {
			height: 24px !important;
			border-radius: var(--border-radius);
			width: 32px !important;
			min-width: 32px !important;
		}

		.bbContext:hover {
			background-color: var(--menu-button-bg-hover);
		}
		.gs_cm_item:hover,
		.gsSubMenuItem:hover,
		.gs_cm_item.hover {
			font-weight: 600;
			letter-spacing: -0.2px;
		}
		.gs_cm_item.active:hover {
			letter-spacing: 0px;
		}
	}
	.bbContext:after {
		background: none !important;
	}

	/* mobile only */
	@media only screen and (max-width: 767px) {
		.bbContext.active {
			z-index: 101;
		}
		.bbContext:not(.active):before {
			display: none !important;
		}

		/* context menu */
		.bbContext.active:before {
			content: '';
			border: none;
			position: fixed;
			top: 0;
			left: 0;
			width: 100%;
			height: 100%;
			z-index: 100;
			background: #00000087 !important;
			display: block;
			-webkit-animation: bubble 0.6s forwards;
			animation: bubble 0.6s forwards;
		}
		.gs_cmw {
			z-index: 200;
		}
		.gs_cmw,
		.bbContext[data-dropdown] .gs_cmw {
			position: fixed !important;
			min-height: 35vh !important;
			max-height: 75vh !important;
			top: auto !important;
			left: 0 !important;
			right: auto !important;
			bottom: 0 !important;
			width: 100vw !important;
			max-width: 85vh !important;
			max-height: auto !important;
			-webkit-overflow-scrolling: touch !important;
			border-bottom-left-radius: 0 !important;
			border-bottom-right-radius: 0 !important;
			overflow: auto !important;
			overflow-x: hidden !important;
		}
		.gs_cmw {
			overflow: visible !important;
			overflow-y: auto !important;
		}
		.gs_cmw,
		.gs_cm_title {
			max-width: 100% !important;
			border-top-left-radius: 20px !important;
			border-top-right-radius: 20px !important;
		}

		.gs_cmw:before {
			display: none;
		}

		.gs_cm_item {
			padding: 15px;
		}
		.gs_cm_ni {
			padding: 15px;
		}
		.gs_cm_title_cmnd {
			position: absolute;
			right: 15px;
		}
	}
</style>
