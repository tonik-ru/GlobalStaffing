<!--
    BBA Modal Handler
    Developer: Nejc 
    *This component has two different approaches to usage. It can be used to easily trigger a modal box from services/js/ts files.
    ** One instance is added on App.svelte which serves as a universal modal box component, it is accessed using stores, class to use it is ModalCreate
        -> This method supports all features, except dispatching into parent component. If you need dispatch, use second approach
    *** Second way of using it is by adding it as component into your component <ModalHandler/> and accessing normally using props. Dispatch will work normally.
-->
<script lang="ts">
	import { modalHandler, modalReset } from './modalHandler';
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';
	import Empty from './Empty.svelte';
	import Error from './Error.svelte';
	import HelpdeskModal from './HelpdeskModal.svelte';
	import Modal from '../elements/Modal.svelte';
	import PageEmpty from './PageEmpty.svelte';
	import Success from './Success.svelte';
	import Iframe from './Iframe.svelte';
	import Warning from './Warning.svelte';

	// export let type: string = '';
	export let kind: '' | 'success' | 'form' | 'iframe' | 'warning' | 'error' | 'crystal' | 'full' | 'page' | 'message' | 'noaction' | undefined = '';
	export let open: boolean = false; // recommended to two-way bind this in case stores are used for modal data, to avoid modal reopen after store update if open false wasn't specified -- common bug
	export let data: any = undefined;
	export let title: string = '';
	export let text: string = '';
	export let html: string = '';
	export let keepOpen: boolean = false;
	export let uniqueID: string | number = 0;
	// SEE src\lib\components\elements\Modal.svelte for more supported props

	let component: any = undefined;

	let isInsert = false;
	let beforeMount = true;

	let uniqueIDMount: string | number;
	onMount(async () => {
		isInsert = true;
		await importModule(kind);
		uniqueIDMount = uniqueID;
		beforeMount = false;
	});

	const dispatch = createEventDispatcher();

	let propKind: string | number | undefined;

	let armTmr;
	const importModule = async (kind: UI.ModalKind) => {
		propKind = undefined;
		component = undefined;
		let type = kind?.toString().toLowerCase();
		switch (type) {
			case 'modal':
				component = Modal;
				break;
			case 'empty':
			case '':
				component = Empty;
				break;
			case 'error':
				component = Error;
				break;
			case 'warning':
				component = Warning;
				break;
			case 'success':
				component = Success;
				break;
			case 'pageempty':
				component = PageEmpty;
				break;
			case 'helpdesk':
				component = HelpdeskModal;
				break;
			case 'iframe':
				component = Iframe;
				break;
			default:
				// send kind to modal component in case of no specific component case is called
				component = Modal;
				propKind = kind ? kind : type;
				break;
		}

		if (kind || propKind) {
			propKind = propKind ? propKind : kind;
		}
	};

	$: if (uniqueID && uniqueIDMount == uniqueID && $modalHandler.modalOpen && !beforeMount) {
		importModule($modalHandler.modalKind);
	}

	const handleClose = async (d: any, onClose?: any) => {
		if (onClose) {
			onClose();
		}
		await modalReset();
		dispatch(d);
	};

	const handleSubmit = async (keepOpen = false) => {
		dispatch('submit');
		if (!keepOpen) {
			dispatch('close');
			// await modalReset();
		}
	};

	onDestroy(async () => {
		open = false;
	});
</script>

<!-- MODAL INSERT VERSION -->
{#if component && open && !uniqueID}
	<svelte:component
		this={component}
		bind:open
		{...$$restProps}
		data={data ? data : undefined}
		title={title ? title : undefined}
		text={text ? text : undefined}
		html={html ? html : undefined}
		caller="mh-i"
		kind={propKind || undefined}
		{uniqueID}
		{keepOpen}
		on:submit={handleSubmit}
		on:clickclose={() => {
			dispatch('clickclose');
		}}
		on:close={() => {
			dispatch('close');
		}}
	>
		{#if $$slots.aboveTitle}
			<slot name="aboveTitle" />
		{/if}
		{#if $$slots.subtitle}
			<slot name="subtitle" />
		{/if}
		{#if $$slots.aboveContent}
			<slot name="aboveContent" />
		{/if}
		<slot />
		{#if $$slots.footSlot}
			<slot name="footSlot" />
		{/if}
	</svelte:component>
{/if}

<!-- MODAL CREATE VERSION -->
{#if component && $modalHandler.modalOpen && uniqueID && uniqueIDMount == uniqueID}
	{#key $modalHandler.modalVersion}
		<svelte:component
			this={component}
			bind:open={$modalHandler.modalOpen}
			{...$$restProps}
			id={$modalHandler.modalVersion}
			data={$modalHandler.modalData ? $modalHandler.modalData : undefined}
			title={$modalHandler.modalTitle ? $modalHandler.modalTitle : undefined}
			text={$modalHandler.modalText ? $modalHandler.modalText : undefined}
			html={$modalHandler.modalHTML ? $modalHandler.modalHTML : undefined}
			actionText={$modalHandler.modalActionText ? $modalHandler.modalActionText : undefined}
			caller="mh-c"
			keepOpen={!$modalHandler.modalCloseOnSubmit}
			kind={propKind || undefined}
			{uniqueID}
			iframeConfig={$modalHandler.modalIframeConfig ?? undefined}
			{...$modalHandler.modalProps}
			differentiateCloseClick={$modalHandler.modalOnClickClose ? true : false}
			on:close={$modalHandler.modalOnClose ? $modalHandler.modalOnClose : undefined}
			on:close={() => handleClose('close')}
			on:submit={$modalHandler.modalOnSubmit ? $modalHandler.modalOnSubmit : undefined}
			on:submit={() => handleSubmit(!$modalHandler.modalCloseOnSubmit)}
			on:clickclose={() => handleClose('clickclose', $modalHandler.modalOnClickClose)}
			on:close={() => dispatch('close')}
		/>
	{/key}
{/if}
