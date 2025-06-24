<script lang="ts" context="module">
	import { writable } from 'svelte/store';

	interface ErrorModal {
		id: string | number;
		title: string;
		message: string;
		details: string;
	}

	export const ErrorModal = writable<ErrorModal[]>([]);
	export const ErrorModalRemove = (id: string | number) => {
		ErrorModal.update((modals) => modals.filter((modal) => modal.id !== id));
	};
	export const ErrorModalAdd = (modal: ErrorModal) => {
		ErrorModal.update((modals) => {
			// prevent the same id from being added twice
			if (modals.some((m) => m.id === modal.id)) {
				return modals;
			}
			return [...modals, modal];
		});
	};
</script>

<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { viewportSize } from '$lib/services/misc/window-stores/viewport';
	import { fly } from 'svelte/transition';
	import { device } from '$lib/services/utilities/general';
	import Button from '$lib/components/elements/Button.svelte';
	import { SvgIcon } from '$lib/services/elements';

	const handleErrorDismiss = () => {
		// remove first item from array
		ErrorModal.update((modals) => modals.slice(1));
	};

	onMount(() => {
		document.addEventListener('keydown', handleEscapeKeyDocumentLevel);
	});
	onDestroy(() => {
		document.removeEventListener('keydown', handleEscapeKeyDocumentLevel);
	});

	const handleEscapeKeyDocumentLevel = (e: KeyboardEvent) => {
		if (e.key === 'Escape') {
			handleErrorDismiss();
		}
	};
</script>

{#each $ErrorModal as modal, index (modal.id)}
	{#if index === 0}
		<div
			in:fly|global={{ y: -10, duration: 200, opacity: 1 }}
			out:fly={{ y: 20, duration: 250, opacity: 1 }}
			class="bbEM p-f bg-frame d-flex flex-column b-r ss"
			class:multiple={$ErrorModal.length > 1}
			data-index={index}
		>
			<div class="bbEM_close p-a top-0 right-0">
				<Button icon="close" kind="white" size="sm" iconSize={12} onClick={() => handleErrorDismiss()} />
			</div>
			<!-- <div class="bbEM_toolbar d-flex ai-c jc-s w100 bg-danger b-r bbl0 bbr0 px-3 py-2 fs90 lh-1 text-white nowrap overflow-hidden">
				{modal.id}
			</div> -->
			<div class="bbEM_content d-flex flex-column gap-3 w100 h100 p-3 fs95">
				<span class="t-6 lh-sm fs120 d-flex ai-s jc-s gap-2 mt-2">
					<SvgIcon icon="warning-red" size={20} />
					{modal.title}
				</span>
				<span class="bbEM_message break-all w100 h-100 overflow-y-a">{modal.message}</span>
				<!-- <span>{modal.details}</span> -->
			</div>
			<div class="bbEM_footer flex-column flex-md-row d-flex ai-c jc-s w100 p-3 mt-auto {$device.desktop ? ' bt-1 b-light' : ''}">
				<Button text="Error Details" kind="default wire" icon="clipboard" className="fs90 {$device.desktop ? '' : 'mb-3'} t-6" size={$device.desktop ? 'md' : 'sm'} />
				<div class="d-flex ai-c gap-2 {$device.desktop ? 'ms-auto' : ''}">
					<Button text="Dismiss" kind="danger wire" className="fs90 {$device.desktop ? 'btn-w1' : 'btn-w3'} t-6" size={$device.desktop ? 'md' : 'lg'} onClick={() => handleErrorDismiss()} />
				</div>
			</div>
		</div>
	{/if}
{/each}

{#if $ErrorModal.length > 0}
	<div class="bbEM_backdrop p-f" on:click={handleErrorDismiss}></div>
{/if}

<span
	on:click={() => {
		ErrorModalAdd({
			id: 'MPC Signature Error',
			title: 'Failed preparing transaction - Reserves not allowed',
			message:
				'This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test errorThis is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test errorThis is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error',
			details: 'This is a test error details'
		});
		ErrorModalAdd({
			id: 'MPC Signature Error',
			title: 'Failed preparing transaction 12312 - Reserves not allowed',
			message:
				'This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error This is a test error',
			details: 'This is a test error details'
		});
	}}>error</span
>

<style>
	.bbEM {
		z-index: 12;
		width: 600px;
		min-height: 180px;
		top: 50%;
		left: 50%;
		transform: translate(-50%, -50%);
	}
	.bbEM.multiple::before {
		content: '';
		position: absolute;
		width: 96%;
		height: 11px;
		background-color: white;
		z-index: 11;
		border-radius: var(--border-radius);
		top: -11px;
		background: white;
		box-shadow: inset 0px -7px 11px rgb(13 16 58 / 22%);
		left: 2%;
		border-bottom-left-radius: 0;
		border-bottom-right-radius: 0;
		animation: flyInTop 200ms ease-in-out;
	}
	.bbEM_toolbar {
		height: 36px;
	}
	.bbEM_message {
		max-height: 300px;
	}
	.bbEM_backdrop {
		background-color: #18181db7;
		z-index: 11;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		width: 100%;
		height: 100%;
	}

	/* mobile only */
	@media (max-width: 768px) {
		.bbEM {
			width: 96%;
			left: 2%;
			transform: translate(0, -50%);
			max-height: 50vh;
		}
		.bbEM_message {
			max-height: 200px;
		}
	}

	@keyframes flyInTop {
		from {
			transform: translateY(10px);
		}
		to {
			transform: translateY(0);
		}
	}
</style>
