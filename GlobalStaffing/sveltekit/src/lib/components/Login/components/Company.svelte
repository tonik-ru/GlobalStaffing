<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Button, Link, Search } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { forceuserLogoff, LoginInterface } from '../services';
	import type { Login } from '../services';
	import { onMount } from 'svelte';
	import { scale } from 'svelte/transition';
	import { circOut } from 'svelte/easing';
	import SpinLoader from '$lib/components/loaders/SpinLoader.svelte';
	import { goto } from '$app/navigation';

	export let core: Login;

	let isMounted = false;
	let companyFilter: any = undefined;
	let pinprocess = false;

	onMount(async () => {
		isMounted = true;
	});

	const customerPin = async (a: any, b: any, c: any) => {
		pinprocess = true;
		await core.customerPin(a, b, c);
		setTimeout(() => {
			pinprocess = false;
		}, 500);
	};
</script>

{#if isMounted}
	<div in:scale={{ duration: 300, start: 0.8, opacity: 1, easing: circOut }} class="_company ac-c bg-blur-thin b-r flex w-full! flex-col items-center">
		<div class="c_head p20 bg-blur b-r z10 flex w-full! flex-col items-center justify-center" class:sticky-container={!$device.desktop}>
			<h6 class="mb0">Choose a Customer</h6>
			<div class="mt-3 flex w-full! gap-2">
				<!-- {#if $LoginInterface.objects.companyList.groups.length > 0}
				<Dropdown placeholder="Filter" className="flex-1" forceDefault={[{ text: 'All', value: '' }]} items={$LoginInterface.objects.companyList.groups} bind:selectedValue={companyFilter} />
			{/if} -->
				<Search element="companyList" size="lg" className="w-full!" child="company_btn" />
			</div>
		</div>
		<div id="companyList" class="companyList p20 shadow-normal w-full!" style="overscroll-behavior: contain;">
			{#if $LoginInterface.objects.companyList['pinned'].length > 0}
				<ul>
					{#each $LoginInterface.objects.companyList['pinned'] as company, i}
						{#if !companyFilter || (companyFilter && companyFilter == company['tag'])}
							<li>
								<div
									class="br company_btn relative mb-2"
									on:click|preventDefault={async () => await core.selectCustomer(company['id'])}
									on:keyup={(e) => e.key === 'Enter' && core.selectCustomer(company['id'])}
									role="button"
									tabindex="0"
								>
									<div class="db company_btn_i flex w-full! flex-col items-center justify-center">
										<Link
											icon="pin-unset"
											className="text-muted absolute l0 l-l c_pin pin-unset active flex justify-center items-center"
											iconSize="xs"
											onClick={() => (!pinprocess ? customerPin(false, i, company['id']) : void 0)}
										/>
										{#if !pinprocess}
											<span class="tag db t-6 fs80 text-muted w-full!">{company['tag'] ? company['tag'] : ''}</span>
											<span class="name db t-6 text-muted w-full!">{company['name']}</span>
										{:else}
											<SpinLoader delay={false} className="AlignCenter my-2" />
										{/if}
									</div>
								</div>
							</li>
						{/if}
					{/each}
				</ul>
			{/if}
			{#if $LoginInterface.objects.companyList['pinned'].length > 0 && $LoginInterface.objects.companyList['notpinned'].length > 0}
				<br />
			{/if}
			{#if $LoginInterface.objects.companyList['notpinned'].length > 0}
				<ul>
					{#each $LoginInterface.objects.companyList['notpinned'] as company, i}
						{#if !companyFilter || (companyFilter && companyFilter == company['tag'])}
							<li>
								<div
									class="br company_btn relative mb-2"
									on:click|preventDefault={async () => await core.selectCustomer(company['id'])}
									on:keyup={(e) => e.key === 'Enter' && core.selectCustomer(company['id'])}
									role="button"
									tabindex="0"
								>
									<div class="db company_btn_i flex w-full! flex-col items-center justify-center">
										<Link icon="pin-set" className="text-muted absolute l0 l-l c_pin" iconSize="sm" onClick={() => (!pinprocess ? customerPin(true, i, company['id']) : void 0)} />
										{#if !pinprocess}
											<span class="tag db t-6 fs80 text-muted w-full!">{company['tag']}</span>
											<span class="name db t-6 text-muted w-full!">{company['name']}</span>
										{:else}
											<SpinLoader delay={false} className="AlignCenter my-2" />
										{/if}
									</div>
								</div>
							</li>
						{/if}
					{/each}
				</ul>
			{/if}
		</div>
	</div>
	<div class="p20 w-full!">
		<Button
			text="Logoff"
			size="sm"
			kind="default"
			className="btn-w1 AlignCenter"
			onClick={async () => {
				await forceuserLogoff();
				window.location.reload();
			}}
		/>
	</div>
{/if}

<style>
	._company {
		max-width: 500px;
	}
	.companyList {
		max-height: 50vh;
		overflow-x: hidden;
		overflow-y: auto;
	}
	.companyList ul {
		list-style: none;
		padding: 0;
		margin: 0;
	}
	.companyList ul li > div {
		background: var(--bg-white);
		border-radius: var(--border-radius);
		box-shadow: 0 5px 13px -10px rgb(23 50 109 / 19%);
		cursor: pointer;
		display: block;
		padding: 6px 12px;
		text-align: center;
		width: 100%;
		opacity: 0.8;
	}
	.companyList ul li > div:hover {
		background: var(--bg-white);
	}

	:global(html[data-theme='dark'] .companyList ul li > div) {
		background: var(--bg-default) !important;
	}
	:global(html[data-theme='dark'] .companyList ul li > div:hover) {
		background: var(--bg-default-hover) !important;
	}

	.company_btn_i {
		height: 34px;
	}
	:global(.c_pin.pin-unset) {
		width: 32px;
		height: 32px;
		margin-left: 18px;
	}

	/* mobile only and tablet */
	@media only screen and (max-width: 992px) {
		.companyList {
			max-height: none !important;
			-webkit-overflow-scrolling: touch;
			overscroll-behavior: contain !important;
			overscroll-behavior-block: contain !important;
		}
	}
</style>
