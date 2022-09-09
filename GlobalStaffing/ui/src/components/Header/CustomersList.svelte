<script lang="ts">
	import { accountInformation } from '../../services/utilities/stores';
	import fetch from '../../services/utilities/fetch';
	import { switchCustomer, userInformation } from './services';
	import { userLogoff } from '../Login/services';
	import { Link, Button, Search, Action, SvgIcon } from '../../services/elements';
	import { onMount, createEventDispatcher } from 'svelte';
	import { scale } from 'svelte/transition';
	import { quintOut } from 'svelte/easing';
	import Storage from '../../services/utilities/storage';
	import {goto} from '@roxi/routify'

	export let customers = undefined;
	export let preventCompClose = false;
	// export let compTimer = subTmr;

	const dispatch = createEventDispatcher();

	$: preventClose = false;
	$: subTmr = undefined;

	const storage = new Storage();
	let renderCustomers = false,
		scrollBarClicked = false,
		companyFilter,
		ref;
	var scrollBar;

	const createScrollBar = (node) => {
		import('smooth-scrollbar').then((module) => {
			module.default.attachStyle();
			scrollBar = new module.default(node, { alwaysShowTracks: true });
			scrollBar.addListener((status) => {
				clearTimeout(subTmr);
			});
		});

		return {
			destroy() {
				if (scrollBar) scrollBar.destroy();
				document.removeEventListener('mousedown', handleMouseDown, true);
				document.removeEventListener('mouseup', handleMouseUp, true);
			},
		};
	};

	const resetScrollBar = () => {
		if (scrollBar) {
			scrollBar.scrollTop = 0;
			scrollBar.update();
		}
	};

	const handleMouseDown = (event) => {
		if (event.target.classList.contains('scrollbar-thumb')) {
			scrollBarClicked = true;
			preventCompClose = true;
		}
	};

	const handleMouseUp = () => {
		scrollBarClicked ? '' : (preventCompClose = false);
		scrollBarClicked = false;
	};

	const companyPin = async (pin, item, id) => {
		event.preventDefault();
		event.stopPropagation();
		let cList = customers;
		if (pin) {
			cList['pinned'].push(cList['notpinned'][item]);
			cList['notpinned'].splice(item, 1);
			cList['pinned'].sort(function (a, b) {
				if (a.name < b.name) {
					return -1;
				}
				if (a.name > b.name) {
					return 1;
				}
				return 0;
			});
		} else {
			cList['notpinned'].push(cList['pinned'][item]);
			cList['pinned'].splice(item, 1);
			cList['notpinned'].sort(function (a, b) {
				if (a.name < b.name) {
					return -1;
				}
				if (a.name > b.name) {
					return 1;
				}
				return 0;
			});
		}
		if (scrollBar) scrollBar.destroy();
		customers = cList;
		createScrollBar(ref);
		const savePin = await fetch.POSTJSON('saveCustomerPin', { id: id, pinned: pin });
	};

	let userClipboard = '';
	let darkActive: any = false;
	onMount(async () => {
		document.addEventListener('mousedown', handleMouseDown, true);
		document.addEventListener('mouseup', handleMouseUp, true);

		userClipboard = await userInformation();

		let html = document.getElementsByTagName('html')[0];
		if (html) {
			darkActive = html.getAttribute('data-theme');
		}

		setTimeout(() => {
			renderCustomers = true;
			if (scrollBar) scrollBar.destroy();
			createScrollBar(ref);
		}, 150);
	});

	let clipboard = false;

	const toggleDarkMode = () => {
		let html = document.getElementsByTagName('html')[0];
		darkActive = storage.getCookie('dark') === 'true' ? true : false;
		darkActive = !darkActive;
		storage.setCookie('dark', darkActive);
		if (html) {
			html.setAttribute('data-theme', darkActive ? 'dark' : 'light');
		}
	};

	const handleNavClick= (path) => {
		$goto(path);
		dispatch("closeMenu");
	}
</script>

{#if $accountInformation}
	<div class="p-a top-0 bg-blur w100 z10 shadow-menu msn ns p15 pb-4">
		<div class="d-flex align-items-center justify-content-center w100">
			<div class="w100 mb-1">
				<div class="d-flex flex-column">
					<span class="db t-6 fs110 d-flex flex-row gap-x-2 lh-1 mb-0 align-items-center" on:mouseover={() => (clipboard = true)} on:focus on:mouseleave={() => (clipboard = false)}>
						<span class="d-flex flex-row gap-1 align-items-center">
							{$accountInformation.firstName}
							{#if $accountInformation.kycApproved}
								<SvgIcon icon="check-circle-green" size={12} data-tip="KYC approved" />
							{:else if !$accountInformation.kycApproved && $accountInformation.kycSubmitted}
								<SvgIcon icon="nopack/animated-fixed-loader" size={14} data-tip="KYC approval pending" />
							{:else}
								<span class="c-p" style="height:19px" on:click|preventDefault={()=>location.replace('/login?getKYC')}>
									<SvgIcon icon="warning-red" size={14} data-tip="KYC not submitted" />
								</span>
							{/if}
						</span>
						<!-- {$accountInformation.firstName} -->

						<Button icon="clipboard" size="xs" kind="default" clipboard={userClipboard} className={clipboard ? 'opacity-1' : 'opacity-0'} />
					</span>
					{#if $accountInformation.customerName}
						<span class="db t-4 fs80 text-muted lh-1" style="padding-top:3px;">
							{$accountInformation.customerName}
						</span>
					{/if}
				</div>
			</div>
			<div class="flex-1 d-flex gap-1">
				<Button data-tip="Dark Mode (BETA)" onClick={toggleDarkMode} icon="darkmode" iconSize="xxxs" iconAlign="center" kind="white" className="bbCSw_sc_i  " />
				<Button data-tip="Settings" onClick={() => handleNavClick("/settings")} icon="settings" iconSize="xxxs" iconAlign="center" kind="primary" className="bbCSw_sc_i set " />
				<Button data-tip="Logoff" onClick={() => userLogoff(false, true, false)} icon="power-off" iconSize="xxxs" iconAlign="center" kind="danger" className="bbCSw_sc_i lout" />
			</div>
		</div>

		{#if customers}
			<div>
				<Search autoFocus element="bbCSw_list" child="li" className="w100 mt-2" componentClass="bg-blur" on:complete={resetScrollBar} />
			</div>
		{/if}
	</div>

	{#if customers}
		<div class="bbCSw_list_w d-flex w100 h-100 overflow-h hfc">
			<div class="bbCSw_list p15 w100 db" bind:this={ref}>
				{#if renderCustomers}
					<div in:scale={{ start: 0.9, duration: 250, opacity: 0, easing: quintOut, delay: 50 }}>
						{#if customers['pinned'].length > 0}
							<ul>
								{#each customers['pinned'] as company, i}
									{#if !companyFilter || (companyFilter && companyFilter == company['tag'])}
										<li in:scale={{ start: 0.5, duration: i < 8 ? 250 + i * 80 : 500, opacity: 0, easing: quintOut, delay: 50 }}>
											<Action
												className="br mb-2 p-r company_btn"
												POSTURL="usersLogin"
												POSTJSON={{ switchC: company['link'] }}
												on:submit={() => switchCustomer(company['link'])}
												bind:modalOpen={preventClose}>
												<div class="w100 db company_btn_i d-flex flex-column justify-content-center align-items-center">
													<Link icon="pin-unset" className="text-muted p-a l0 l-l c_pin active" iconSize="xs" onClick={() => companyPin(false, i, company['id'])} />
													<span class="tag db t-6 fs80 text-muted w100">{company['tag']}</span>
													<span class="name db t-6 w100">{company['name']}</span>
												</div>
											</Action>
										</li>
									{/if}
								{/each}
							</ul>
						{/if}
						{#if customers['pinned'].length > 0 && customers['notpinned'].length > 0}
							<br />
						{/if}
						{#if customers['notpinned'].length > 0}
							<ul>
								{#each customers['notpinned'] as company, i}
									{#if !companyFilter || (companyFilter && companyFilter == company['tag'])}
										<li>
											<Action
												className="br mb-2 p-r company_btn"
												POSTURL="usersLogin"
												POSTJSON={{ switchC: company['link'] }}
												on:submit={() => switchCustomer(company['link'])}
												bind:modalOpen={preventClose}>
												<div class="w100 db company_btn_i d-flex flex-column justify-content-center align-items-center">
													<Link icon="pin-set" className="text-muted p-a l0 l-l c_pin" iconSize="sm" onClick={() => companyPin(true, i, company['id'])} />
													<span class="tag db t-6 fs80 text-muted w100">{company['tag']}</span>
													<span class="name db t-6 w100">{company['name']}</span>
												</div>
											</Action>
										</li>
									{/if}
								{/each}
							</ul>
						{/if}
					</div>
				{:else}
					<SvgIcon icon="/nopack/animated-fixed-loader" className="AlignCenter" size="xs" />
				{/if}
			</div>
		</div>
	{/if}
{/if}

<style>
	.bbCSw_list_w {
		max-height: 70vh;
	}
	:global(.bbCSw_sc_i) {
		border-radius: 50px;
		padding: 0;
		width: 32px;
		height: 32px;
		display: flex;
		align-items: center;
		justify-content: center;
	}
	:global(.bbCSw_list_w .scroll-content) {
		padding-top: 120px;
	}
	:global(.bbCSw_list_w .scrollbar-track-y) {
		z-index: 11;
	}
	.bbCSw_list_w ul {
		list-style: none;
		margin: 0;
		padding: 0;
	}
	.bbCSw_list_w ul li {
		margin: 0;
		padding: 0;
	}
	:global(.company_btn) {
		cursor: pointer;
		min-height: 32px;
		padding: 3px 1px;
		border-radius: var(--border-radius);
		text-align: center;
		display: flex;
		align-items: center;
		justify-content: center;
	}
	:global(.company_btn:hover) {
		background: var(--bg-default);
	}
</style>
