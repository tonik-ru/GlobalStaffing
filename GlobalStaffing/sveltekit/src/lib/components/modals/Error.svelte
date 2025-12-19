<svelte:options accessors={true} />

<script lang="ts">
	import { Modal } from '$lib/services/elements';
	import { createEventDispatcher, onMount } from 'svelte';
	import Button from '$elements/Button.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';

	export let open = false;
	export let title = 'Error Occurred';
	export let text = '';
	export let data: any = [];
	export let width = 600;
	export let kind: 'crystal' | 'full' | 'page' | 'message' | 'warning' | 'form' | 'noaction' | 'success' | 'error' | 'iframe' | '' = 'error';

	let systemError = false;
	let bigError = false;
	let securityError = false;
	let replaceTitleWithText = false;
	let criticalError = false;
	let abortError = false;
	$: showDetails = false;

	onMount(() => {
		if (Array.isArray(data) && data?.[0]?.ID == 'critical') {
			criticalError = true;
		} else if (Array.isArray(data) && data?.[0]?.ID == 'abort') {
			abortError = true;
		}
		if (data.length && Array.isArray(data) && data.length && data[0] && data[0].ID) {
			if (data[0].ID == 'info') {
				// info error type doesn't show a error box to user, instead it's used by code to handle it uniquely
				open = false;
			} else {
				systemError = true;
				if (data[0].Value && data[0].Value.length > 200) {
					width = 750;
					bigError = true;
				} else if (data[0].Value && data[0].Value.length < 100) {
					title = data[0].Value;
					if (data[0].Value2) {
						text = data[0].Value2;
					}
					replaceTitleWithText = true;
				}
			}
		} else if (data && data['errors'] && data['errors'].length > 0 && data['errors'][0].ID && data['errors'][0].ID == 'info') {
			systemError = false;
			open = false;
		} else if (!data.length && text) {
			if (text.length > 100) {
				data = [{ ID: 'Error', Value: text }];
				text = '';
				systemError = true;
				width = 750;
				bigError = true;
			}
		}

		if (!systemError && data['errors'] && data['errors'].length == 1) {
			if (data['errors'][0].Value && data['errors'][0].Value.length < 80) {
				title = data['errors'][0].Value;
				if (data['errors'][0].Value2) {
					text = data['errors'][0].Value2;
				}
			} else {
				title = 'Error Occurred';
				if (data['errors'][0].Value) {
					text = data['errors'][0].Value;
					if (data['errors'][0].Value2) {
						text = data['errors'][0].Value2;
					}
				}
			}
		}

		if (data['Message']) {
			securityError = true;
			title = 'Error Occurred';
			text = data['Message'];
		}

		if (open && !title && !text && !data.length) {
			open = false;
		}
	});

	const dispatch = createEventDispatcher();
</script>

{#if open}
	<svelte:component
		this={Modal}
		bind:open
		{...$$restProps}
		{title}
		{kind}
		{text}
		hideContent={abortError ? false : replaceTitleWithText}
		{width}
		contentClass="pb-0"
		on:close={() => dispatch('close')}
		on:clickclose={() => dispatch('clickclose')}
	>
		{#if systemError}
			{#if !replaceTitleWithText}
				<span class="db text-break userselect-all mb-1 text-wrap {bigError ? 'fs80' : 'text-center'} sysError">
					{#if data.length}
						{data[0]['Value']}
					{:else if text}
						{text}
					{/if}
				</span>
			{/if}
		{:else if data && data['errors'] && data['errors'].length > 1}
			{#each data['errors'] as error}
				<span class="db text-break userselect-all mb-1 text-center text-wrap">{error['Value']}</span>
			{/each}
		{/if}
		{#if abortError}
			<div class="w-full! flex flex-row items-center gap-2 {showDetails ? 'justify-between' : 'justify-center'} mb-1">
				<Button icon="add-plus" iconSize={10} text="{showDetails ? 'Hide' : 'Show'} Details" kind="default" size="xxs" onClick={() => (showDetails = !showDetails)} />
				{#if showDetails}
					<Button icon="clipboard" text="Copy to Clipboard" kind="default" size="xxs" iconSize={10} clipboard={JSON.stringify(data)} />
				{/if}
			</div>
			{#if showDetails}
				<textarea name="fullErrorLog" id="fullErrorLog" class="w-full! form-control" style="max-height: 300px; height:150px; overflow: auto; font-size: 11px;"
					>{JSON.stringify(data, null, 0).trim()}</textarea
				>
			{/if}
		{/if}
	</svelte:component>
{/if}

<style>
	.sysError {
		max-height: 300px;
		overflow: auto;
	}
</style>
