<script lang="ts">
	import { accountInformation, themeData } from '$lib/services/utilities/stores';
	import fetch from '$lib/services/utilities/fetch';
	import { switchCustomer, userInformation } from './services';
	import { userLogoff } from '../Login/services';
	import { Link, Button, Search, Action, SvgIcon } from '$lib/services/elements';
	import { onMount, onDestroy, createEventDispatcher } from 'svelte';
	import { scale } from 'svelte/transition';
	import { quintOut } from 'svelte/easing';
	import { gotoAdvanced } from '$lib/services/utilities/urls';
	import SmoothScrollbar from 'smooth-scrollbar';
	import { runA11yKeyup } from '$lib/services/utilities/general';

	export let customers: any = undefined;
	export let preventCompClose = false;
	// export let compTimer = subTmr;

	const dispatch = createEventDispatcher();

	$: preventClose = false;
	$: subTmr = undefined;

	let renderCustomers = false,
		scrollBarClicked = false,
		companyFilter: any,
		userClipboard = '',
		ref: any,
		clipboard = false,
		scrollBar: any,
		highlightedIndex = -1;

	const getVisibleItems = (): HTMLElement[] => {
		if (!ref) return [];
		return (Array.from(ref.querySelectorAll('li')) as HTMLElement[]).filter((li) => !li.classList.contains('dn-i'));
	};

	const handleKeydown = (event: KeyboardEvent) => {
		const items = getVisibleItems();
		if (!items.length) return;

		if (event.key === 'ArrowDown') {
			event.preventDefault();
			highlightedIndex = highlightedIndex < items.length - 1 ? highlightedIndex + 1 : 0;
			updateHighlight(items);
		} else if (event.key === 'ArrowUp') {
			event.preventDefault();
			highlightedIndex = highlightedIndex > 0 ? highlightedIndex - 1 : items.length - 1;
			updateHighlight(items);
		} else if (event.key === 'Enter' && highlightedIndex >= 0) {
			event.preventDefault();
			const actionDiv = items[highlightedIndex]?.querySelector('.company_btn') as HTMLElement;
			if (actionDiv) actionDiv.click();
		}
	};

	const updateHighlight = (items: HTMLElement[]) => {
		items.forEach((li, i) => {
			const btn = li.querySelector('.company_btn') as HTMLElement;
			if (btn) btn.classList.toggle('kb-highlight', i === highlightedIndex);
		});
		// scroll highlighted item into view
		if (scrollBar && items[highlightedIndex]) {
			const el = items[highlightedIndex];
			const containerRect = ref.getBoundingClientRect();
			const elRect = el.getBoundingClientRect();
			if (elRect.bottom > containerRect.bottom) {
				scrollBar.scrollIntoView(el, { offsetBottom: 10 });
			} else if (elRect.top < containerRect.top + 120) {
				scrollBar.scrollIntoView(el, { offsetTop: 130 });
			}
		}
	};

	const resetHighlight = () => {
		highlightedIndex = -1;
		if (ref) {
			ref.querySelectorAll('.kb-highlight').forEach((el: HTMLElement) => el.classList.remove('kb-highlight'));
		}
	};

	$: if (customers !== undefined && ref) {
		renderCustomers = true;
		createScrollBar(ref);
	}

	const createScrollBar = (node: any) => {
		if (scrollBar) scrollBar.destroy();
		setTimeout(() => {
			scrollBar = SmoothScrollbar.init(node, { alwaysShowTracks: true, continuousScrolling: false });
			scrollBar.addListener(() => {
				clearTimeout(subTmr);
			});
		}, 100);

		return {
			destroy() {
				if (scrollBar) scrollBar.destroy();
				document.removeEventListener('mousedown', handleMouseDown, true);
				document.removeEventListener('mouseup', handleMouseUp, true);
				document.removeEventListener('keydown', handleKeydown, true);
			}
		};
	};

	const resetScrollBar = () => {
		if (scrollBar) {
			scrollBar.scrollTop = 0;
			scrollBar.update();
		}
	};

	const handleMouseDown = (event: any) => {
		if (event.target.classList.contains('scrollbar-thumb')) {
			scrollBarClicked = true;
			preventCompClose = true;
		}
	};

	const handleMouseUp = () => {
		scrollBarClicked ? '' : (preventCompClose = false);
		scrollBarClicked = false;
	};

	const customerPin = async (pin: boolean, item: any, id: string) => {
		let cList = customers;
		if (pin) {
			cList['pinned'].push(cList['notpinned'][item]);
			cList['notpinned'].splice(item, 1);
			cList['pinned'].sort(function (a: any, b: any) {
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
			cList['notpinned'].sort(function (a: any, b: any) {
				if (a.name < b.name) {
					return -1;
				}
				if (a.name > b.name) {
					return 1;
				}
				return 0;
			});
		}
		customers = cList;
		// createScrollBar(ref); // this was the reason for hiding list
		await fetch.POSTJSON('saveCustomerPin', { id: id, pinned: pin });
	};

	onMount(async () => {
		document.addEventListener('mousedown', handleMouseDown, true);
		document.addEventListener('mouseup', handleMouseUp, true);
		document.addEventListener('keydown', handleKeydown, true);

		userClipboard = await userInformation();
	});

	onDestroy(() => {
		document.removeEventListener('keydown', handleKeydown, true);
	});
</script>

{#if $accountInformation}
	<div class="bg-blur w-full! z10 shadow-menu ns p15 absolute top-0 pb-4">
		<div class="w-full! flex items-center justify-center">
			<div class="w-full! mb-1">
				<div class="flex flex-col">
					<span class=" t-6 fs110 lh-1 mb-0 flex flex-row items-center gap-x-2" on:mouseover={() => (clipboard = true)} on:focus on:mouseleave={() => (clipboard = false)} tabindex="0" role="button">
						<span
							class="c-p flex flex-row items-center gap-1"
							style="max-width:200px;"
							tabindex="0"
							role="button"
							on:keyup={(e) => e.key === 'Enter' && gotoAdvanced('/settings/personal/user')}
							on:click={() => gotoAdvanced('/settings/personal/user')}
						>
							{$accountInformation.firstName}
							{#if $accountInformation.kycApproved}
								<SvgIcon icon="check-circle-green" size={12} data-tip="KYC approved" />
							{:else if !$accountInformation.kycApproved && $accountInformation.kycSubmitted}
								<SvgIcon icon="nopack/animated-fixed-loader" size={14} data-tip="KYC approval pending" />
							{:else}
								<span
									class="c-p"
									style="height:19px"
									tabindex="0"
									role="button"
									on:keyup={(e) => e.key === 'Enter' && location.replace('/login?getKYC')}
									on:click|preventDefault={() => location.replace('/login?getKYC')}
								>
									<SvgIcon icon="warning-red" size={14} data-tip="KYC not submitted" />
								</span>
							{/if}
						</span>
						<!-- {$accountInformation.firstName} -->

						<Button
							icon="clipboard"
							tip="Copy User Information to clipboard"
							size={14}
							width={14}
							maxWidth={14}
							iconSize={10}
							kind="default"
							clipboard={userClipboard}
							className="{clipboard ? 'opacity-100!' : 'opacity-0'} px-1"
						/>
					</span>
					{#if $accountInformation.customerName}
						<span class="db t-4 fs80 text-muted lh-1 truncate" style="max-width:200px; padding-top:3px;">
							{$accountInformation.customerName}
						</span>
					{/if}
				</div>
			</div>
			<div class="flex flex-1 gap-1">
				<Button
					data-tip="Change Color Scheme"
					onClick={() => gotoAdvanced('/settings/personal/appearance')}
					icon={$themeData.darkMode ? 'light' : 'dark'}
					iconSize="xxxs"
					iconAlign="center"
					kind="white"
					className="bbCSw_sc_i  "
				/>
				<!-- <Button data-tip="Settings" onClick={() => handleNavClick('/settings')} icon="settings" iconSize="xxxs" iconAlign="center" kind="primary" className="bbCSw_sc_i set " /> -->
				<Button
					data-tip="Logoff"
					onClick={() => userLogoff({ auto: false, refresh: true, force: false })}
					icon="power-off"
					iconSize="xxxs"
					iconAlign="center"
					kind="danger"
					className="bbCSw_sc_i lout"
				/>
			</div>
		</div>

		{#if customers}
			<div>
				<Search autoFocus element="bbCSw_list" child="li" className="w-full! mt-2" componentClass="bg-blur" on:complete={() => { resetScrollBar(); resetHighlight(); }} />
			</div>
		{/if}
	</div>

	{#if customers === undefined}
		<SvgIcon icon="/nopack/animated-fixed-loader" size="sm" className="AlignCenter my-3" />
	{:else if customers}
		<div class="bbCSw_list_w w-full! overflow-h hfc flex !h-full">
			<div class="bbCSw_list p15 w-full! db" bind:this={ref}>
				{#if renderCustomers}
					<div in:scale={{ start: 0.9, duration: 250, opacity: 0, easing: quintOut, delay: 50 }}>
						{#if customers['pinned'].length > 0}
							<ul>
								{#each customers['pinned'] as company, i}
									{#if !companyFilter || (companyFilter && companyFilter == company['tag'])}
										<li>
											<Action
												className="br mb-2 relative company_btn"
												POSTURL="usersLogin"
												POSTJSON={{ switchC: company['link'] }}
												on:submit={() => switchCustomer(company['link'])}
												bind:modalOpen={preventClose}
											>
												<div class="w-full! db company_btn_i flex flex-col items-center justify-center">
													<Link icon="pin-unset" className="text-muted absolute l0 l-l c_pin active" iconSize="xs" onClick={() => customerPin(false, i, company['id'])} />
													<span class="tag db t-6 fs80 text-muted w-full!">{company['tag']}</span>
													<span class="name db t-6 w-full!">{company['name']}</span>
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
												className="br mb-2 relative company_btn"
												POSTURL="usersLogin"
												POSTJSON={{ switchC: company['link'] }}
												on:submit={() => switchCustomer(company['link'])}
												bind:modalOpen={preventClose}
											>
												<div class="w-full! db company_btn_i flex flex-col items-center justify-center">
													<Link icon="pin-set" className="text-muted absolute l0 l-l c_pin" iconSize="sm" onClick={() => customerPin(true, i, company['id'])} />
													<span class="tag db t-6 fs80 text-muted w-full!">{company['tag']}</span>
													<span class="name db t-6 w-full!">{company['name']}</span>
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
		z-index: 10;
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
	:global(.company_btn:hover),
	:global(.company_btn.kb-highlight) {
		background: var(--bg-default);
	}
</style>
