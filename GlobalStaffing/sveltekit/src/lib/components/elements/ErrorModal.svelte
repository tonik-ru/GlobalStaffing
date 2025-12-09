<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { fly } from 'svelte/transition';
	import { ErrorModal, ErrorModalAdd, ErrorModalRemove } from './services';
	import { device } from '$lib/services/utilities/general';
	import Button from '$elements/Button.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';
	import { accountInformation } from '$services/utilities/stores';
	import { permissions } from '$services/utilities/permissions';

	const handleErrorDismiss = () => {
		// remove first item from array
		const modals = $ErrorModal;
		ErrorModal.update((modals) => modals.slice(1));
		if (modals[0]?.onClose) {
			modals[0].onClose();
		}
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

	const handleSubmit = (modal: ErrorModal) => {
		if (modal.onSubmit) {
			modal.onSubmit();
		}
		handleErrorDismiss();
	};
</script>

{#each $ErrorModal as modal, index (modal.id)}
	{#if index === 0}
		<div
			in:fly|global={{ y: -10, duration: 200, opacity: 1 }}
			out:fly={{ y: 20, duration: 250, opacity: 1 }}
			class="bbEM position-fixed bg-frame d-flex flex-column b-r ss position-relative"
			class:multiple={$ErrorModal.length > 1}
			data-index={index}
		>
			<div class="bbEM_close position-absolute top-0 right-0 z3">
				<Button icon="close" kind="transparent" size="sm" iconSize={12} onClick={() => handleErrorDismiss()} style="width:35px;" />
			</div>
			<!-- <div class="bbEM_toolbar d-flex ai-c jc-s w100 bg-danger b-r bbl0 bbr0 px-3 py-2 fs90 lh-1 text-white nowrap overflow-hidden">
				{modal.id}
			</div> -->
			<div class="bbEM_content d-flex flex-column gap-3 w100 h100 p-3 fs95 z2 h100 flex-1">
				<span class="t-6 lh-sm fs130 d-flex ai-s jc-s gap-2 mt-2">
					{#if modal.critical}
						<SvgIcon icon="warning-red" size={20} />
					{/if}
					{modal.title}
				</span>

				{#if Array.isArray(modal.errorData) && modal.errorData.length && modal.errorData[0].Value}
					<span class="bbEM_message wb-word w100 h-100 overflow-y-a">{modal.errorData[0].Value}</span>
				{:else}
					<span class="bbEM_message wb-word w100 h-100 overflow-y-a">{modal.message}</span>
				{/if}
				{#if modal.trace && $permissions.tester}
					<span class="bbEM_trace wb-word w100 fs75 mt-auto text-neutral">{modal.trace}</span>
				{/if}
				<!-- <span>{modal.details}</span> -->
			</div>
			<div class="bbEM_footer flex-row d-flex ai-c w100 bg-blur position-relative p-3 mt-auto z3 b-r {$device.desktop ? ' bt-1 b-light jc-s' : 'jc-c'}">
				<Button
					text="Clipboard"
					clipboard={JSON.stringify(modal)}
					kind="default wire"
					icon="clipboard"
					className="fs90 {$device.desktop ? '' : 'mb-3 '} t-6"
					size={$device.desktop ? 'md' : 'sm'}
					style="position: absolute !important; left:15px; top:20px;"
				/>
				<div class="d-flex ai-c gap-2 {$device.desktop ? 'ms-auto' : ''}">
					{#if modal.onSubmit}
						<Button
							text={modal.submitText || 'Submit'}
							kind="primary"
							className="fs90 {$device.desktop ? 'btn-w1' : 'btn-w3'} t-6"
							size={$device.desktop ? 'md' : 'md'}
							onClick={() => handleSubmit(modal)}
						/>
					{/if}
					<Button text="Dismiss" kind="default" className="fs90 {$device.desktop ? 'btn-w1' : 'btn-w3'} t-6" size={$device.desktop ? 'md' : 'md'} onClick={() => handleErrorDismiss()} />
				</div>
			</div>
			<div class="position-absolute top-0 left-0 w-100 h-100 z1">
				<CanvasBlobBackground blur={4} className="position-absolute top-0 left-0 w-100 h-100" width="100%" height="100%" opacity={0.05} color1="#ff0000" color2="#fff" color3="#fff" />
			</div>
		</div>
	{/if}
{/each}

{#if $ErrorModal.length > 0}
	<div class="bbEM_backdrop position-fixed" on:click={handleErrorDismiss}></div>
{/if}

<!-- test open error modal -->
<!-- <div class="p-3">
	<Button
		text="Test"
		kind="danger wire"
		className="fs90 {$device.desktop ? 'btn-w1' : 'btn-w3'} t-6"
		size={$device.desktop ? 'md' : 'lg'}
		onClick={() => ErrorModalAdd({ id: 'test', title: 'Test', message: 'Test', onClose: () => alert('onClose') })}
	/>
</div> -->

<style>
	.bbEM {
		z-index: 12;
		width: 500px;
		min-height: 200px;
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
		font-size: 15px;
	}
	.bbEM_backdrop {
		background-color: #14141b80;
		z-index: 11;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		width: 100%;
		height: 100%;
		backdrop-filter: blur(10px);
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
