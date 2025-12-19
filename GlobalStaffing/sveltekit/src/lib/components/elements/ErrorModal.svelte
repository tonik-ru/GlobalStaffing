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
	import Checkbox from './Checkbox.svelte';
	import { storage } from '$components/Login/services';
	import { simpleHash } from '$services/utilities/encryptor';

	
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

	const handleSilenceError = (e, modal: ErrorModal) => {
		console.log(e);
		const checked = e.detail.checked;
		const modelIDtoCryptoKey = simpleHash(modal.id.toString());
		if (checked) {
			storage.setCookie(`errs_${modelIDtoCryptoKey}`, true, 24 * 60 * 60);
		} else {
			storage.deleteCookie(`errs_${modelIDtoCryptoKey}`);
		}
	};
</script>

{#each $ErrorModal as modal, index (modal.id)}
	{#if index === 0}
		<div
			in:fly|global={{ y: -10, duration: 200, opacity: 1 }}
			out:fly={{ y: 20, duration: 250, opacity: 1 }}
			class="bbEM bg-frame b-r ss fixed relative flex flex-col"
			class:multiple={$ErrorModal.length > 1}
			data-index={index}
		>
			<div class="bbEM_close z3 absolute top-0 right-0">
				<Button icon="close" kind="transparent" size="sm" iconSize={12} onClick={() => handleErrorDismiss()} style="width:35px;" />
			</div>
			<!-- <div class="bbEM_toolbar flex items-center justify-start w-full! bg-danger b-r bbl0 bbr0 px-3 py-2 fs90 lh-1 text-white nowrap overflow-hidden">
				{modal.id}
			</div> -->
			<div class="bbEM_content w-full! !h-full fs95 z2 !h-full flex flex-1 flex-col gap-3 p-3">
				<span class="t-6 lh-sm fs130 mt-2 flex items-start justify-start gap-2 mb-3">
					{#if modal.critical}
						<SvgIcon icon="warning-red" size={20} />
					{/if}
					{modal.title}
				</span>

				{#if Array.isArray(modal.errorData) && modal.errorData.length && modal.errorData[0].Value}
					<span class="bbEM_message wb-word w-full! overflow-y-a !h-full">{modal.errorData[0].Value}</span>
				{:else}
					<span class="bbEM_message wb-word w-full! overflow-y-a !h-full">{modal.message}</span>
				{/if}
				{#if modal.trace && $permissions.tester}
					<span class="bbEM_trace wb-word w-full! fs75 text-neutral mt-auto">{modal.trace}</span>
				{/if}

				{#if modal.critical && modal.errorData && modal.errorData.length && modal.errorData[0].ID === 'abort'}
				<Checkbox text="Silence this error for 24 hours" size="sm" on:change={(e) => handleSilenceError(e, modal)} />
				{/if}
				<!-- <span>{modal.details}</span> -->
			</div>
			<div class="bbEM_footer w-full! bg-blur z3 b-r relative mt-auto flex flex-row items-center p-3 {$device.desktop ? ' bt-1 b-light justify-start' : 'justify-center'}">
				<Button
					text="Copy"
					clipboard={JSON.stringify(modal)}
					kind="default wire"
					icon="clipboard"
					className="fs90 {$device.desktop ? '' : 'mb-3 '} t-6"
					size={$device.desktop ? 'md' : 'sm'}
					style="{$device.desktop ? "" : "position: absolute !important; left:15px; top:15px;"}"
					
				/>
				<div class="flex items-center gap-2 {$device.desktop ? 'ms-auto' : ''}">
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
			<div class="z1 absolute top-0 left-0 !h-full w-full!">
				<CanvasBlobBackground blur={4} className="absolute top-0 left-0 w-full! !h-full" width="100%" height="100%" opacity={0.05} color1="#ff0000" color2="#fff" color3="#fff" />
			</div>
		</div>
	{/if}
{/each}

{#if $ErrorModal.length > 0}
	<div class="bbEM_backdrop fixed" on:click={handleErrorDismiss}></div>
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
