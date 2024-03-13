<script lang="ts">
	import fetch from '$lib/services/utilities/fetch';
	import { createEventDispatcher } from 'svelte';
	import type { ComponentType } from 'svelte';

	export let id = '',
		onClick: undefined | (() => void) = undefined,
		POSTURL: string = '', // API URL where to submit serialized string after validating included form elements // checks automatically
		POSTJSON: unknown = undefined,
		POSTJSONSAVE: unknown = undefined,
		response: unknown = undefined,
		className: string = '',
		successMessage: string = '',
		validate: string = '', // pass id or class of parent that wraps fields to validate before save
		modalOpen = false;

	let valid: boolean | undefined = true, // default set to valid unless validate function returns false
		postFunction: () => void,
		validateFunction: (parent: string | Element) => boolean | undefined,
		modalComponent: ComponentType,
		modalProps: any = {},
		responseData: Array<[]> = [],
		responseOK = false;

	const dispatch = createEventDispatcher();

	// VALIDATE
	if (validate) {
		import('$lib/services/utilities/validate').then((validator) => {
			validateFunction = validator.Validate;
		});
	}

	const handleValidateOnClick = async () => {
		if (onClick && validateFunction) {
			valid = await validateFunction(validate);
			if (valid && typeof onClick == 'function') {
				onClick();
			}
		}
	};

	if (POSTURL != '' && POSTJSON) {
		postFunction = async () => {
			if (validateFunction) {
				valid = await validateFunction(validate);
				if (!valid) return;
			}

			const save = await fetch.POSTJSONSILENT(POSTURL, POSTJSON);

			let resp = await save,
				respBody = await save.json();

			if (resp.ok) {
				if (successMessage) {
					import('../modals/Success.svelte').then((res) => {
						modalProps['text'] = successMessage;
						modalComponent = res.default;
						modalOpen = true;
					});
				}
				responseOK = true;
				if (!modalOpen) {
					response = respBody;
					dispatch('submit', { detail: response });
				}
			} else {
				import('../modals/Error.svelte').then((res) => {
					responseData = respBody;
					modalComponent = res.default;
					modalOpen = true;
				});
				responseOK = false;
			}
		};
	} else if (POSTURL != '' && POSTJSONSAVE) {
		postFunction = async () => {
			if (validateFunction) {
				valid = await validateFunction(validate);
				if (!valid) return;
			}

			const save = await fetch.SAVEJSON(POSTURL, POSTJSONSAVE);

			let resp = await save,
				respBody = await save.json();

			if (resp.ok) {
				if (successMessage) {
					import('../modals/Success.svelte').then((res) => {
						modalProps['text'] = successMessage;
						modalComponent = res.default;
						modalOpen = true;
					});
				}
				responseOK = true;
				if (!modalOpen) {
					response = respBody;
					dispatch('submit', { detail: response });
				}
			} else {
				import('../modals/Error.svelte').then((res) => {
					responseData = respBody;
					modalComponent = res.default;
					modalOpen = true;
				});
				responseOK = false;
			}
		};
	}
</script>

<div id={id || undefined} class={className} on:click|preventDefault={!validate ? onClick : handleValidateOnClick} on:click|preventDefault={postFunction || undefined} {...$$restProps}>
	<slot />
</div>

<!-- OverlayBox for post response message popups-->
{#if modalOpen}
	<svelte:component this={modalComponent} bind:open={modalOpen} data={responseData} {...modalProps} on:close={() => (responseOK ? dispatch('submit') : undefined)} />
{/if}
