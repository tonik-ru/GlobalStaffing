<script context="module" lang="ts">
	import { writable } from 'svelte/store';
	export let openNumber = writable(0);
</script>

<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import Button from '$elements/Button.svelte';
	import { device } from '$lib/services/utilities/general';
	import Portal from 'svelte-portal';
	import { fly } from 'svelte/transition';
	import { quartInOut } from 'svelte/easing';
	import Scrollbar from 'smooth-scrollbar';
	import { createEventDispatcher } from 'svelte';
	import BottomSheet from './BottomSheet.svelte';

	let randomID = Math.random().toString(36).substring(2, 15) + Math.random().toString(36).substring(2, 15);

	export let id = `bbSM-${randomID}`;
	export let open = false;
	export let title = '';
	export let width = 550;
	export let header = true;
	export let action = true;
	export let actionText = 'Save';
	export let keepOpen = false;
	export let overlay = true;
	export let actionButtonClass = '';
	export let actionSecondary = false;
	export let actionSecondaryText = 'Close';
	export let actionSecondaryButtonClass = '';
	export let actionSecondaryKind = 'default';
	export let actionSecondaryValidate = true;
	export let closeClickOutside = false;
	export let contentClass = '';
	export let className = '';

	export let validateElement = 'self';
	export let footerClass = '';

	let contentElement: HTMLElement;
	let scrollbar: any;
	let isMounted = false;
	const dispatch = createEventDispatcher();
	let backdropMouseDown = false;

	function handleEscapeKey(event: KeyboardEvent) {
		if (event.key === 'Escape' && open) {
			open = false;
		}
	}

	onMount(() => {
		if (contentElement) {
			scrollbar = Scrollbar.init(contentElement, {
				thumbMinSize: 20
			});
		}

		if (validateElement === 'self') {
			validateElement = id;
		}

		setTimeout(() => {
			openNumber.update((n) => n + 1);
		}, 200);
		isMounted = true;

		document.addEventListener('keydown', handleEscapeKey);
	});
	onDestroy(() => {
		isMounted = false;
		setTimeout(() => {
			openNumber.update((n) => n - 1);
		}, 200);
		dispatch('close');
		document.removeEventListener('keydown', handleEscapeKey);
	});
	$: if (open && contentElement && !scrollbar) {
		scrollbar = Scrollbar.init(contentElement, {
			thumbMinSize: 20
		});
	} else if (!open && scrollbar) {
		scrollbar.destroy();
		scrollbar = null;
	}

	function stopPropagation(event: Event) {
		event.stopPropagation();
	}

	function handleBackdropMouseDown(event: MouseEvent) {
		if (event.target === event.currentTarget) {
			backdropMouseDown = true;
		}
	}

	function handleBackdropMouseUp(event: MouseEvent) {
		if (event.target === event.currentTarget && backdropMouseDown && closeClickOutside) {
			open = false;
		}
		backdropMouseDown = false;
	}

	function handleAction() {
		dispatch('submit');
		if (!keepOpen) {
			open = false;
		}
	}

	function handleActionSecondary() {
		dispatch('submitSecondary');
		if (!keepOpen) {
			open = false;
		}
	}
</script>

{#if isMounted}
	<Portal target={document.body}>
		{#if open}
			<!-- svelte-ignore a11y-no-noninteractive-element-interactions -->
			<div
				{id}
				class="sideModalWrap flex items-start justify-end {className}"
				class:overlay
				data-multi={$openNumber > 1 ? 'true' : 'false'}
				on:mousedown={handleBackdropMouseDown}
				on:mouseup={handleBackdropMouseUp}
				role="dialog"
				aria-modal="true"
				aria-labelledby="sideModalTitle-{id}"
				tabindex="-1"
			>
				<div
					in:fly|global={{ duration: $openNumber > 1 ? 0 : 200, x: 100, easing: quartInOut }}
					class="sideModalInner full-height lg:p-4 flex flex-col items-start p-2"
					on:click={stopPropagation}
					style="width: {$device.desktop ? width + 'px' : '100%'}"
				>
					<div class="sideModalContent bg-frame br-15 shadow_l flex flex-col">
						{#if header}
							<div class="sideModalHeader !w-full bb-1 bg-blur br-15 flex items-center justify-between px-3 py-2" style="border-bottom-left-radius:0; border-bottom-right-radius:0">
								<div id="sideModalTitle-{id}" class="sideModalTitle t-6 fs110 lh-1 !w-full flex items-center gap-2">
									{title}
									<slot name="titleAdditional" />
								</div>
								<div class="sideModalClose">
									<Button kind="transparent" icon="close" size="sm" style="width:37px; min-width: 37px;" iconOnly iconSize={12} onClick={() => (open = false)} />
								</div>
							</div>
						{/if}
						<div bind:this={contentElement} class="sideModalForm scrollable-content scrollbar-thin !h-full p-3 {contentClass}">
							<slot />
						</div>
						{#if action}
							<div class="sideModalFooter jc-end !w-full bb-1 bg-blur br-15 flex items-center px-3 py-2 {footerClass}" style="">
								<slot name="actionButton" />
								<Button kind="primary" className="!w-full {actionButtonClass}" validate={validateElement} text={actionText} on:submit={handleAction} />
								{#if actionSecondary}
									<Button
										kind={actionSecondaryKind}
										className="!w-full {actionSecondaryButtonClass}"
										validate={actionSecondaryValidate ? validateElement : ''}
										text={actionSecondaryText}
										on:submit={handleActionSecondary}
									/>
								{/if}
							</div>
						{/if}
					</div>
				</div>
			</div>
		{/if}
	</Portal>
{/if}

<style>
	.sideModalWrap {
		position: fixed;
		top: 0;
		left: 0;
		width: 100%;
		height: 100%;

		z-index: 3;
	}
	.sideModalWrap.overlay {
		backdrop-filter: blur(1px);
		background-color: rgba(0, 0, 0, 0.1);
	}

	:global(.sideModalWrap[data-multi='true']) {
		background: none !important;
	}

	.sideModalContent {
		width: 100%;
		height: 100%;
	}
	:global(html[data-theme='dark'] .sideModalWrap:not(.overlay) .sideModalContent) {
		box-shadow: 0px 2px 49px -5px rgba(1, 4, 11, 0.372) !important;
	}

	.scrollable-content {
		flex: 1;
		overflow: hidden;
		position: relative;
		height: 100%;
	}
	:global(.sideModalForm .scroll-content) {
		height: 100%;
	}

	@media (max-width: 992px) {
		.sideModalInner {
			padding-top: max(15px, var(--sat)) !important;
		}
		.sideModalForm {
			overflow-x: hidden;
		}
	}
</style>
